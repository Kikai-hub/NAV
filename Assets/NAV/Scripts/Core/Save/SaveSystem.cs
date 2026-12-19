using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace NAV.Core.Save
{
    /// <summary>
    /// Plain file I/O for save games (JsonUtility, one file per save slot under
    /// Application.persistentDataPath/Saves/) plus the small bit of state that has to survive a
    /// scene load (MainMenu -> gameplay scene) without a DontDestroyOnLoad object: which save (if
    /// any) is pending a load, and which save id/seed the current play session is writing
    /// autosaves to. Static fields survive SceneManager.LoadScene within the same Play session
    /// (they only reset on a fresh domain reload, i.e. actually stopping Play or a build restart),
    /// which is the whole point here - see SaveManager, the only thing that reads/writes these.
    ///
    /// A static class, not a MonoBehaviour/singleton - nothing here needs a GameObject or a
    /// per-frame Update, so a persistent scene object would just be unnecessary global state (see
    /// CLAUDE.md's Architecture Rules).
    /// </summary>
    public static class SaveSystem
    {
        private const string SaveFolderName = "Saves";
        private const string BackupSuffix = SafeFileWriter.BackupSuffix;

        /// <summary>Version of the SaveGameData layout. Bump it when a field is renamed, removed
        /// or changes meaning, and add the matching step to Migrate. Adding a new field with a safe
        /// default doesn't need a bump - JsonUtility leaves it at its default for older files.</summary>
        // 2 (2026-11-17): character profiles - the player's things travel with the character
        // (Characters/), the world keeps only where each character stands (CharacterPlaces).
        public const int FormatVersion = 2;

        /// <summary>Version of world generation. The world isn't stored, it's regenerated from
        /// the seed, so ANY change that moves terrain or resources for the same seed (code in
        /// WorldGenerator, values in a WorldGenerationSettings or BiomeDefinition asset) must
        /// bump this. Older saves then still load, but SaveManager treats their depleted resource
        /// ids as invalid and lifts the player back onto the ground, and the Load list warns that
        /// buildings may be out of place.</summary>
        // FROZEN for the Steam demo (2026-11-14, v16 since 2026-11-30 at the developer's request): v16 is what the demo ships with - no changes to
        // HybridWorldShape / HybridWorldSettings / biome rules / chunk placement until the demo is
        // out, or the demo players' worlds change under their buildings.
        public const int WorldGenerationVersion = 19; // 19: four wild herbs in the forests, plains and birch groves (the herbalist, VILLAGE_PLAN V8, 2026-12-19); 18: woodcutter, hunter and carpenter meeting spots (lowest priorities, their clear radius changes trees around them; 2026-12-18); 17: herbalist camps - the first meeting point of interest, lowest priority so the other POIs keep their spots, but its clear radius changes trees around it (VILLAGE_PLAN V6, decision 13: raised together with the demo, 2026-12-18); 16: the ordinary and the dense forest three times denser, trees ~40 % taller, clearance between trunks (developer, 2026-11-30 - lifts the demo freeze once, before the demo is out); 15: hills between the continent swell and the bumps, ledges and rock on steep slopes, ragged biome borders that follow the terrain (2026-11-14); 2: birch groves (2026-10-22); 3: copper and bog iron ore (2026-10-24); 4: tin ore (2026-10-24); 5: old oaks (2026-10-24); 6: dense forest, ancient trees, denser forests, small trees and bushes on the plains (2026-10-24); 7: chunk streaming - per-chunk node ids (2026-10-25); 8: world 2.56 x 2.56 km, centred (2026-10-25); 9: round world in an endless sea, sea islands, tin only there (2026-10-25); 10: hybrid world - radius 15 km, continents + archipelagos, terrain tiles, sea level Y 0 (2026-10-25); 11: swamp content - bog iron only in the swamp, dead trees, sunken logs (2026-10-25); 12: wild rosemary in the swamp, swamp boss slot POI (2026-10-25); 13: mountains - silver veins, snowy peaks above 175 m, snow leopards (2026-10-25); 14: black forest - a climate band between the dense forest and the sea islands, bog oaks, black ore, volkolaks (2026-11-06)

        /// <summary>Set by MainMenuUIController's Load list before loading the gameplay scene;
        /// null means "start a new game instead". SaveManager reads and immediately clears this
        /// on Start.</summary>
        public static string PendingLoadSaveId { get; set; }

        /// <summary>Name/seed chosen on the Create World screen, set together right before the
        /// gameplay scene loads (only meaningful when PendingLoadSaveId is null). SaveManager
        /// reads and immediately clears PendingNewGameName on Start, same pattern as
        /// PendingLoadSaveId - an empty/null name means "no Create World screen was used" (e.g.
        /// testing the gameplay scene directly), which SaveManager falls back to a fully random
        /// seed and a default name for.</summary>
        public static string PendingNewGameName { get; set; }
        public static int PendingNewGameSeed { get; set; }

        /// <summary>The save slot this play session's autosaves overwrite. Set once by
        /// SaveManager (new random id for a new game, or the loaded save's own id) and never
        /// changed after - this is what makes "the world saves into its own old save" true: every
        /// autosave targets the same file.</summary>
        public static string CurrentSaveId { get; set; }

        public static int CurrentSeed { get; set; }

        /// <summary>True while playing as a guest in another player's online world - SaveManager
        /// then writes nothing (the world and its save belong to the host). Set by
        /// NAV.Network.NetworkGameManager, cleared when the session ends.</summary>
        public static bool SavingSuspended { get; set; }
        public static string CurrentWorldName { get; set; }

        private static string SaveFolder => Path.Combine(Application.persistentDataPath, SaveFolderName);

        public static void Save(SaveGameData data)
        {
            if (data == null || string.IsNullOrEmpty(data.SaveId))
            {
                Debug.LogError($"{nameof(SaveSystem)}.Save was called with no SaveId - refusing to write an unaddressable file.");
                return;
            }

            // The world being saved was always generated by this build, even when it was loaded
            // from an outdated save - so a re-save is current again.
            data.FormatVersion = FormatVersion;
            data.WorldGenerationVersion = WorldGenerationVersion;

            // Crash-safe write (temp file, then replace keeping the previous save as .bak).
            SafeFileWriter.Write(GetPath(data.SaveId), JsonUtility.ToJson(data, true));
        }

        /// <summary>Permanently deletes one save (with its backup). Safe to call with an id that
        /// doesn't exist (no-op) - callers don't need to check File.Exists themselves first.</summary>
        public static void DeleteSave(string saveId)
        {
            SafeFileWriter.Delete(GetPath(saveId));
        }

        /// <summary>Reads a save, falling back to its .bak copy when the main file is missing or
        /// unreadable. Returns null (and logs) if neither can be read, or if the save was written
        /// by a newer build of the game.</summary>
        public static SaveGameData Load(string saveId)
        {
            string path = GetPath(saveId);
            SaveGameData data = ReadWithBackup(path);
            if (data == null)
            {
                Debug.LogError($"{nameof(SaveSystem)}: no readable save file for id '{saveId}' at '{path}'.");
                return null;
            }

            if (IsFromNewerGame(data))
            {
                Debug.LogError($"{nameof(SaveSystem)}: save '{saveId}' has format version {data.FormatVersion}, this build only knows up to {FormatVersion} - not loading it.");
                return null;
            }

            return data;
        }

        /// <summary>True when the save was written by a newer build (format this build can't
        /// read safely). The Load list shows it but doesn't let it load.</summary>
        public static bool IsFromNewerGame(SaveGameData data)
        {
            return data.FormatVersion > FormatVersion;
        }

        /// <summary>True when the save was made with a different world generation than this
        /// build's (see WorldGenerationVersion) - the terrain under its buildings may differ.</summary>
        public static bool IsWorldGenerationOutdated(SaveGameData data)
        {
            return data.WorldGenerationVersion != WorldGenerationVersion;
        }

        /// <summary>Brings an older save's data up to the current FormatVersion. Each future bump
        /// adds one "if (data.FormatVersion &lt; N)" step here, applied in order.</summary>
        private static void Migrate(SaveGameData data)
        {
            if (data.FormatVersion < 1)
            {
                // Saves from before versioning: the layout is identical, only the version fields
                // are missing. Their world generation is unknown - it was the only one that existed
                // then, i.e. version 1.
                data.WorldGenerationVersion = 1;
                data.FormatVersion = 1;
            }

            if (data.FormatVersion < 2)
            {
                // Before character profiles the world's Player held the player's things. Nothing to
                // rewrite here: SaveManager moves them out the first time a character enters the world
                // (into an "Old Belongings" stone next to where the player stood), so nothing is lost or
                // copied. The bump only stops older builds from loading a save whose Player is empty.
                data.FormatVersion = 2;
            }
        }

        /// <summary>Main file first, then its .bak - also covers a crash in Save's copy fallback
        /// between deleting the old file and moving the new one in (only .bak/.tmp left).</summary>
        private static SaveGameData ReadWithBackup(string path)
        {
            SaveGameData data = TryRead(path);
            if (data != null)
            {
                return data;
            }

            data = TryRead(path + BackupSuffix);
            if (data != null)
            {
                Debug.LogWarning($"{nameof(SaveSystem)}: '{path}' is missing or unreadable - using its backup.");
            }

            return data;
        }

        private static SaveGameData TryRead(string file)
        {
            if (!File.Exists(file))
            {
                return null;
            }

            try
            {
                SaveGameData data = JsonUtility.FromJson<SaveGameData>(File.ReadAllText(file));
                // A truncated/garbage file can parse into an empty object - no SaveId means unusable.
                if (data == null || string.IsNullOrEmpty(data.SaveId))
                {
                    Debug.LogError($"{nameof(SaveSystem)}: save file '{file}' has no SaveId - treating it as corrupt.");
                    return null;
                }

                Migrate(data);
                return data;
            }
            catch (Exception e)
            {
                // Logged loudly per CLAUDE.md's Error Handling rule; the caller decides whether a
                // backup can stand in.
                Debug.LogError($"{nameof(SaveSystem)}: failed to read save file '{file}': {e.Message}");
                return null;
            }
        }

        /// <summary>All saves on disk, newest first - what MainMenu's Load list displays.</summary>
        public static List<SaveGameData> ListSaves()
        {
            var result = new List<SaveGameData>();
            if (!Directory.Exists(SaveFolder))
            {
                return result;
            }

            // Every save is "<id>.json" and/or "<id>.json.bak"; collect the ids from both so a save
            // whose main file was lost still shows up through its backup.
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in Directory.GetFiles(SaveFolder, "*.json"))
            {
                paths.Add(file);
            }
            foreach (string file in Directory.GetFiles(SaveFolder, "*.json" + BackupSuffix))
            {
                paths.Add(file.Substring(0, file.Length - BackupSuffix.Length));
            }

            foreach (string path in paths)
            {
                // One corrupt file shouldn't hide every other save - TryRead logs it and this one
                // is skipped (or replaced by its backup).
                SaveGameData data = ReadWithBackup(path);
                if (data != null)
                {
                    result.Add(data);
                }
            }

            result.Sort((a, b) => b.SavedAtUnixSeconds.CompareTo(a.SavedAtUnixSeconds));
            return result;
        }

        private static string GetPath(string saveId)
        {
            return Path.Combine(SaveFolder, saveId + ".json");
        }
    }
}

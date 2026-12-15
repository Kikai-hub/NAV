using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using NAV.Core.Save;

namespace NAV.Core.Characters
{
    /// <summary>
    /// Character profiles on disk (2026-11-17): one JSON file per character in
    /// Application.persistentDataPath/Characters/ (next to Saves/), written crash-safe like the
    /// world saves (SafeFileWriter: .tmp, then replace keeping .bak). A static class like
    /// SaveSystem - plain file I/O plus the bit of state that has to survive the scene load from
    /// MainMenu into the game: <see cref="Current"/>, the character chosen at the campfire.
    /// </summary>
    public static class CharacterProfileStore
    {
        private const string FolderName = "Characters";
        private const string SelectedFileName = "selected.txt";

        /// <summary>Version of the CharacterProfile layout (same rules as SaveSystem.FormatVersion).</summary>
        // 2 (2026-12-11): State.Skills added - additive, format-1 files load with no skills.
        public const int FormatVersion = 2;

        /// <summary>Longest name the creation screen accepts.</summary>
        public const int MaxNameLength = 20;

        /// <summary>The character the next world is played with - set by the main menu right before
        /// the game scene loads, read by SaveManager. Null when the game scene was started
        /// directly (editor tests): the world then keeps the player's things itself, as before
        /// profiles existed.</summary>
        public static CharacterProfile Current { get; set; }

        private static string Folder => Path.Combine(Application.persistentDataPath, FolderName);

        private static string GetPath(string id) => Path.Combine(Folder, id + ".json");

        /// <summary>A new character with a fresh id, saved at once.</summary>
        public static CharacterProfile Create(string name, CharacterAppearance appearance)
        {
            var profile = new CharacterProfile
            {
                Id = Guid.NewGuid().ToString(),
                Name = CleanName(name),
                CreatedAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                Appearance = appearance != null ? appearance.Clone() : new CharacterAppearance()
            };
            Save(profile);
            return profile;
        }

        /// <summary>Trims, cuts to <see cref="MaxNameLength"/>; empty becomes "Wanderer".</summary>
        public static string CleanName(string name)
        {
            string trimmed = string.IsNullOrWhiteSpace(name) ? string.Empty : name.Trim();
            if (trimmed.Length > MaxNameLength)
            {
                trimmed = trimmed.Substring(0, MaxNameLength);
            }

            return trimmed.Length > 0 ? trimmed : NAV.Core.Localization.Loc.T("Wanderer");
        }

        public static void Save(CharacterProfile profile)
        {
            if (profile == null || string.IsNullOrEmpty(profile.Id))
            {
                Debug.LogError($"{nameof(CharacterProfileStore)}.Save was called with no profile id - refusing to write an unaddressable file.");
                return;
            }

            profile.FormatVersion = FormatVersion;
            SafeFileWriter.Write(GetPath(profile.Id), JsonUtility.ToJson(profile, true));
        }

        /// <summary>The profile with this id (falling back to its .bak), or null when there is
        /// none (logged only if a file exists but can't be read).</summary>
        public static CharacterProfile Load(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            string path = GetPath(id);
            CharacterProfile profile = TryRead(path);
            if (profile == null)
            {
                profile = TryRead(path + SafeFileWriter.BackupSuffix);
                if (profile != null)
                {
                    Debug.LogWarning($"{nameof(CharacterProfileStore)}: '{path}' is missing or unreadable - using its backup.");
                }
            }

            return profile;
        }

        public static bool Exists(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            string path = GetPath(id);
            return File.Exists(path) || File.Exists(path + SafeFileWriter.BackupSuffix);
        }

        /// <summary>Deletes a character for good (its worlds stay; their stones and chests too).</summary>
        public static void Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return;
            }

            SafeFileWriter.Delete(GetPath(id));
            if (SelectedId == id)
            {
                SelectedId = null;
            }

            if (Current != null && Current.Id == id)
            {
                Current = null;
            }
        }

        /// <summary>Every readable character, the last played first (then the newest).</summary>
        public static List<CharacterProfile> List()
        {
            var result = new List<CharacterProfile>();
            if (!Directory.Exists(Folder))
            {
                return result;
            }

            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in Directory.GetFiles(Folder, "*.json"))
            {
                ids.Add(Path.GetFileNameWithoutExtension(file));
            }

            foreach (string file in Directory.GetFiles(Folder, "*.json" + SafeFileWriter.BackupSuffix))
            {
                ids.Add(Path.GetFileNameWithoutExtension(file.Substring(0, file.Length - SafeFileWriter.BackupSuffix.Length)));
            }

            foreach (string id in ids)
            {
                CharacterProfile profile = Load(id);
                if (profile != null)
                {
                    result.Add(profile);
                }
            }

            result.Sort((a, b) =>
            {
                int byPlayed = b.LastPlayedUnixSeconds.CompareTo(a.LastPlayedUnixSeconds);
                return byPlayed != 0 ? byPlayed : b.CreatedAtUnixSeconds.CompareTo(a.CreatedAtUnixSeconds);
            });
            return result;
        }

        /// <summary>The character last picked at the campfire (Characters/selected.txt) - the one
        /// the character screen opens on. Null when none was picked or the file is gone.</summary>
        public static string SelectedId
        {
            get
            {
                string path = Path.Combine(Folder, SelectedFileName);
                if (!File.Exists(path))
                {
                    return null;
                }

                try
                {
                    string id = File.ReadAllText(path).Trim();
                    return id.Length > 0 ? id : null;
                }
                catch (IOException e)
                {
                    Debug.LogWarning($"{nameof(CharacterProfileStore)}: could not read '{path}': {e.Message}");
                    return null;
                }
            }
            set
            {
                string path = Path.Combine(Folder, SelectedFileName);
                try
                {
                    if (string.IsNullOrEmpty(value))
                    {
                        if (File.Exists(path))
                        {
                            File.Delete(path);
                        }

                        return;
                    }

                    Directory.CreateDirectory(Folder);
                    File.WriteAllText(path, value);
                }
                catch (IOException e)
                {
                    Debug.LogWarning($"{nameof(CharacterProfileStore)}: could not write '{path}': {e.Message}");
                }
            }
        }

        private static CharacterProfile TryRead(string file)
        {
            if (!File.Exists(file))
            {
                return null;
            }

            try
            {
                CharacterProfile profile = JsonUtility.FromJson<CharacterProfile>(File.ReadAllText(file));
                if (profile == null || string.IsNullOrEmpty(profile.Id))
                {
                    Debug.LogError($"{nameof(CharacterProfileStore)}: character file '{file}' has no Id - treating it as corrupt.");
                    return null;
                }

                if (profile.FormatVersion > FormatVersion)
                {
                    Debug.LogError($"{nameof(CharacterProfileStore)}: '{file}' was written by a newer version of the game (format {profile.FormatVersion}) - not loading it.");
                    return null;
                }

                profile.Appearance ??= new CharacterAppearance();
                profile.State ??= new CharacterStateSaveData();
                return profile;
            }
            catch (Exception e)
            {
                Debug.LogError($"{nameof(CharacterProfileStore)}: failed to read character file '{file}': {e.Message}");
                return null;
            }
        }
    }
}

using System.Collections.Generic;
using NAV.Presentation.Audio;
using UnityEditor;
using UnityEngine;

namespace NAV.Editor
{
    /// <summary>NAV > Audio > Set Up Music: fills Resources/MusicLibrary with the chosen tracks of the two "Free 25
    /// Fantasy RPG Tracks" packs and imports them as streamed Vorbis. Safe to run again (it rewrites the lists).</summary>
    internal static class MusicSetup
    {
        private const string LibraryPath = "Assets/NAV/Resources/MusicLibrary.asset";
        private const string V1 = "Assets/Free 25 Fantasy RPG Tracks Vol. 1/";
        private const string V3 = "Assets/Free 25 Fantasy RPG Tracks Vol. 3/Tracks/";
        private const float TargetRmsDb = -34f;

        [MenuItem("NAV/Audio/Set Up Music")]
        public static void SetUp()
        {
            var library = AssetDatabase.LoadAssetAtPath<MusicLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<MusicLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            // Path, measured loudness (dB RMS) - picked by key, brightness and how busy they are (2026-12-20).
            library.Menu = Tracks((V1 + "Ambient 5", -22.5f), (V3 + "Ambient 4", -22.1f), (V1 + "Ambient 8", -27.0f), (V1 + "Ambient 7", -28.4f));
            library.Day = Tracks((V1 + "Light Ambience 2", -28.4f), (V1 + "Light Ambience 4", -32.6f), (V1 + "Ambient 4", -29.9f),
                (V1 + "Ambient 2", -27.6f), (V1 + "Ambient 6", -28.3f));
            library.Night = Tracks((V1 + "Ambient 1", -32.0f), (V1 + "Ambient 3", -32.2f), (V1 + "Ambient 9", -33.9f),
                (V1 + "Light Ambience 5", -37.4f), (V3 + "Ambient 6", -36.6f));
            library.Village = Tracks((V1 + "Light Ambience 1", -31.6f), (V1 + "Light Ambience 3", -33.9f), (V3 + "Ambient 1", -31.9f));
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log($"MusicSetup: menu {library.Menu.Count}, day {library.Day.Count}, night {library.Night.Count}, village {library.Village.Count} tracks.");
        }

        private static List<MusicLibrary.Track> Tracks(params (string path, float rmsDb)[] entries)
        {
            var list = new List<MusicLibrary.Track>();
            foreach ((string path, float rmsDb) in entries)
            {
                string file = path + ".wav";
                if (AssetImporter.GetAtPath(file) is not AudioImporter importer)
                {
                    Debug.LogError($"MusicSetup: no track '{file}'.");
                    continue;
                }

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (settings.loadType != AudioClipLoadType.Streaming || settings.compressionFormat != AudioCompressionFormat.Vorbis)
                {
                    settings.loadType = AudioClipLoadType.Streaming;
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = 0.6f;
                    settings.preloadAudioData = false;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }

                list.Add(new MusicLibrary.Track
                {
                    Clip = AssetDatabase.LoadAssetAtPath<AudioClip>(file),
                    Gain = Mathf.Clamp01(Mathf.Pow(10f, (TargetRmsDb - rmsDb) / 20f)),
                });
            }

            return list;
        }
    }
}

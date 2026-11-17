using System;
using System.IO;
using UnityEngine;

namespace NAV.Core.Save
{
    /// <summary>
    /// Crash-safe text file writes shared by world saves (SaveSystem) and character profiles
    /// (CharacterProfileStore): the new text goes to "&lt;path&gt;.tmp" first, then replaces the real
    /// file in one step that keeps the previous one as "&lt;path&gt;.bak". A crash mid-write leaves at
    /// worst a broken .tmp - the real file and its backup are never half-written.
    /// </summary>
    public static class SafeFileWriter
    {
        public const string BackupSuffix = ".bak";
        public const string TempSuffix = ".tmp";

        public static void Write(string path, string text)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = path + TempSuffix;
            string backupPath = path + BackupSuffix;
            File.WriteAllText(tempPath, text);
            if (File.Exists(path))
            {
                try
                {
                    File.Replace(tempPath, path, backupPath);
                    return;
                }
                catch (Exception e) when (e is PlatformNotSupportedException || e is IOException)
                {
                    // File.Replace isn't available on every platform/file system - fall back to
                    // copy-then-move, which still never leaves the real file half-written.
                    Debug.LogWarning($"{nameof(SafeFileWriter)}: File.Replace failed ({e.Message}), using copy fallback.");
                    File.Copy(path, backupPath, true);
                    File.Delete(path);
                }
            }

            File.Move(tempPath, path);
        }

        /// <summary>Deletes the file with its .bak and .tmp (no-op for the ones that don't exist).</summary>
        public static void Delete(string path)
        {
            foreach (string file in new[] { path, path + BackupSuffix, path + TempSuffix })
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
        }
    }
}

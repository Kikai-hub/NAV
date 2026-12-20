using UnityEngine;

namespace NAV.Presentation.Audio
{
    /// <summary>
    /// Real recordings over the synthesised placeholders, with no code and no wiring: any audio files put into
    /// Assets/NAV/Resources/Audio/&lt;name&gt;/ are used (picked at random) instead of the generated clips of that name.
    /// The names and what each should sound like: ProjectTitle/SOUNDS_v0.1.md.
    /// </summary>
    public static class SoundFiles
    {
        public static AudioClip[] Or(string name, params AudioClip[] placeholders)
        {
            AudioClip[] files = Resources.LoadAll<AudioClip>("Audio/" + name);
            return files.Length > 0 ? files : placeholders;
        }

        private static readonly System.Collections.Generic.Dictionary<AudioClip[], int> Last = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Last.Clear();

        /// <summary>A random variant, never the same one twice in a row (developer, 2026-12-20: "чтоб они звучали
        /// рандомно").</summary>
        public static AudioClip Pick(AudioClip[] clips)
        {
            if (clips.Length < 2)
            {
                return clips[0];
            }

            int index;
            if (Last.TryGetValue(clips, out int last))
            {
                index = Random.Range(0, clips.Length - 1);
                if (index >= last)
                {
                    index++;
                }
            }
            else
            {
                index = Random.Range(0, clips.Length);
            }

            Last[clips] = index;
            return clips[index];
        }
    }
}

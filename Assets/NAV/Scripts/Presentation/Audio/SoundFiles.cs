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
    }
}

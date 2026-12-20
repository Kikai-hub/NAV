using System;
using System.Collections.Generic;
using UnityEngine;

namespace NAV.Presentation.Audio
{
    /// <summary>
    /// Which track plays where (developer, 2026-12-20: temporary music from the "Free 25 Fantasy RPG Tracks" packs).
    /// Lives in Resources/MusicLibrary; only the tracks listed here go into a build. Filled by NAV > Audio > Set Up
    /// Music - edit the lists there or in the Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "MusicLibrary", menuName = "NAV/Audio/Music Library")]
    public class MusicLibrary : ScriptableObject
    {
        [Serializable]
        public class Track
        {
            public AudioClip Clip;
            [Tooltip("Evens out the tracks' loudness (before the Music volume setting).")]
            [Range(0f, 1f)] public float Gain = 0.5f;
        }

        public List<Track> Menu = new();
        public List<Track> Day = new();
        public List<Track> Night = new();
        public List<Track> Village = new();
    }
}

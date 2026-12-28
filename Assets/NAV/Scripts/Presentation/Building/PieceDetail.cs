using System.Collections.Generic;
using NAV.Core.Settings;
using NAV.Gameplay.Building;
using NAV.World.Generation;
using UnityEngine;

namespace NAV.Presentation.Building
{
    /// <summary>
    /// Built pieces far away (2026-12-28, the developer's ask): near ones are drawn as they are, further off their simpler
    /// mesh levels take over by size on the screen (Mesh LODs made on import - NAV > Building > Make Piece Mesh Levels), past
    /// EffectsDistance the fire and smoke go, and beyond the loaded woods the piece is not drawn at all. By distance and the
    /// same for every piece, so a house doesn't come apart. Only drawing: colliders, supports and stations go on.
    /// </summary>
    public sealed class PieceDetail : MonoBehaviour
    {
        private const float EffectsDistance = 140f;
        // A level once left comes back this much nearer - no flicker on the line.
        private const float ReturnShare = 0.94f;
        // All pieces are looked at once in this many frames.
        private const int Frames = 20;

        private sealed class Entry
        {
            public BuildingPiece Piece;
            public Renderer[] Solid;
            public Renderer[] Effects;
            public int Level;
        }

        private readonly List<Entry> _entries = new();
        private readonly Dictionary<BuildingPiece, Entry> _known = new();
        private int _version = -1;
        private int _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var host = new GameObject(nameof(PieceDetail)) { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(host);
            host.AddComponent<PieceDetail>();
        }

        private void LateUpdate()
        {
            if (_version != BuildingPiece.Version)
            {
                _version = BuildingPiece.Version;
                Collect();
            }

            UnityEngine.Camera camera = UnityEngine.Camera.main;
            if (_entries.Count == 0 || camera == null)
            {
                return;
            }

            Vector3 eye = camera.transform.position;
            float gone = WorldGenerator.ResourceDrawDistance(GameSettings.Current);
            for (int i = Mathf.CeilToInt(_entries.Count / (float)Frames); i > 0; i--)
            {
                _next = (_next + 1) % _entries.Count;
                Entry entry = _entries[_next];
                if (entry.Piece == null)
                {
                    continue;
                }

                float distance = Vector3.Distance(entry.Piece.transform.position, eye);
                int level = Level(distance, gone);
                if (level < entry.Level)
                {
                    level = Mathf.Min(entry.Level, Level(distance / ReturnShare, gone));
                }

                if (level != entry.Level)
                {
                    entry.Level = level;
                    Hide(entry.Solid, level >= 2);
                    Hide(entry.Effects, level >= 1);
                }
            }
        }

        private static int Level(float distance, float gone) => distance > gone ? 2 : distance > Mathf.Min(EffectsDistance, gone) ? 1 : 0;

        private static void Hide(Renderer[] renderers, bool hide)
        {
            foreach (Renderer renderer in renderers)
            {
                if (renderer != null)
                {
                    renderer.forceRenderingOff = hide;
                }
            }
        }

        private void Collect()
        {
            _entries.Clear();
            foreach (BuildingPiece piece in BuildingPiece.AllPieces)
            {
                if (!_known.TryGetValue(piece, out Entry entry))
                {
                    var solid = new List<Renderer>();
                    var effects = new List<Renderer>();
                    foreach (Renderer renderer in piece.GetComponentsInChildren<Renderer>(true))
                    {
                        (renderer is ParticleSystemRenderer ? effects : solid).Add(renderer);
                    }

                    entry = new Entry { Piece = piece, Solid = solid.ToArray(), Effects = effects.ToArray() };
                }

                _entries.Add(entry);
            }

            _known.Clear();
            foreach (Entry entry in _entries)
            {
                _known[entry.Piece] = entry;
            }
        }
    }
}

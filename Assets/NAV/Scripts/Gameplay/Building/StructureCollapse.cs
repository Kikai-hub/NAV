using System.Collections.Generic;
using NAV.Gameplay.Settlements;
using UnityEngine;

namespace NAV.Gameplay.Building
{
    /// <summary>
    /// What loses its hold falls (B2, second part, 2026-12-28). When a piece is taken down or broken,
    /// everything its building held up until then and no longer does comes down in waves, dropping its
    /// materials. Only what stood a moment before can fall: a house that floated already in an old save
    /// stays, and nothing is ever checked on loading. Pieces inside the village are spared - the residents
    /// live in them. Makes itself, there is nothing to put in the scene.
    /// </summary>
    public class StructureCollapse : MonoBehaviour
    {
        private const float FirstWaveSeconds = 0.4f;
        private const float WaveSeconds = 0.25f;
        private const int PiecesPerWave = 8;

        // The pieces of the buildings something was taken from that stood until then.
        private readonly HashSet<BuildingPiece> _stood = new();
        private readonly List<BuildingPiece> _falling = new();
        private float _nextWave;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var host = new GameObject(nameof(StructureCollapse));
            DontDestroyOnLoad(host);
            host.AddComponent<StructureCollapse>();
        }

        private void OnEnable() => BuildingPiece.AnyRemoving += HandleRemoving;

        private void OnDisable() => BuildingPiece.AnyRemoving -= HandleRemoving;

        private void HandleRemoving(BuildingPiece piece)
        {
            if (piece.Definition.StructureMaterial == null)
            {
                return;
            }

            if (_stood.Count == 0)
            {
                _nextWave = Time.time + FirstWaveSeconds;
            }

            // Falling itself: its building is on the list already.
            if (!_stood.Contains(piece))
            {
                StructureSystem.CollectStanding(piece, _stood);
            }

            _stood.Remove(piece);
        }

        private void Update()
        {
            if (_stood.Count == 0 || Time.time < _nextWave)
            {
                return;
            }

            _nextWave = Time.time + WaveSeconds;
            _stood.RemoveWhere(piece => piece == null || !piece.IsPlaced);
            _falling.Clear();
            foreach (BuildingPiece piece in _stood)
            {
                if (!StructureSystem.Read(piece).Stands && !IsSpared(piece))
                {
                    _falling.Add(piece);
                }
            }

            if (_falling.Count == 0)
            {
                _stood.Clear();
                return;
            }

            // The lowest first: the rest is seen to come down after what carried it.
            _falling.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));
            for (int i = 0; i < _falling.Count && i < PiecesPerWave; i++)
            {
                _falling[i].Collapse();
            }
        }

        private static bool IsSpared(BuildingPiece piece) =>
            Settlement.Instance != null && Settlement.Instance.Contains(piece.transform.position);
    }
}

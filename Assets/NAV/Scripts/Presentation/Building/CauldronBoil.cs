using NAV.Gameplay.Crafting;
using UnityEngine;

namespace NAV.Presentation.Building
{
    /// <summary>The cauldron steams and bubbles while there is a fire under it (Workbench.HasFire). A build ghost has its
    /// behaviours switched off, so the preview stays quiet.</summary>
    public class CauldronBoil : MonoBehaviour
    {
        private const float CheckSeconds = 0.5f;

        [SerializeField] private Workbench _station;
        [Tooltip("Steam and the bubbling sound - off in the prefab.")]
        [SerializeField] private GameObject _boiling;

        private float _nextCheck;

        private void Awake()
        {
            if (_station == null || _boiling == null)
            {
                Debug.LogError($"{nameof(CauldronBoil)} on '{name}' is missing its Station or Boiling object.", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (Time.time < _nextCheck)
            {
                return;
            }

            _nextCheck = Time.time + CheckSeconds;
            _boiling.SetActive(_station.HasFire);
        }

        public void EditorConfigure(Workbench station, GameObject boiling)
        {
            _station = station;
            _boiling = boiling;
        }
    }
}

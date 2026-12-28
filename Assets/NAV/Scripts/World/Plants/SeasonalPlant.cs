using System.Collections.Generic;
using NAV.Gameplay.Items;
using NAV.World.Seasons;
using UnityEngine;

namespace NAV.World.Plants
{
    /// <summary>
    /// A small plant that dies in autumn (SeasonSystem.PlantsGrow): herbs, berries and mushrooms can't be seen or picked until
    /// spring, then stand on the same spot again; scenery flowers and toadstools likewise. It isn't gathered, so nothing is
    /// saved. On the pickups' prefabs and added to scenery by WorldGenerator (BiomeDecorSpawn Dies In Autumn). One that was
    /// dropped (ItemPickup.Dropped) is just an item and stays.
    /// </summary>
    public class SeasonalPlant : MonoBehaviour
    {
        // Looked up now and then: SeasonChanged isn't raised when a world opens or the clock jumps.
        private const float CheckSeconds = 3f;

        private bool _shown = true;
        private ItemPickup _pickup;
        // What was on when it was hidden - scenery's colliders are off for good.
        private readonly List<Renderer> _renderers = new();
        private readonly List<Collider> _colliders = new();

        private void Start()
        {
            if (TryGetComponent(out _pickup) && ItemPickup.Dropped.Contains(_pickup))
            {
                Destroy(this);
                return;
            }

            Look();
            InvokeRepeating(nameof(Look), Random.Range(0f, CheckSeconds), CheckSeconds);
        }

        private void Look()
        {
            bool show = SeasonSystem.PlantsGrow;
            if (show == _shown)
            {
                return;
            }

            _shown = show;
            if (!show)
            {
                _renderers.Clear();
                _colliders.Clear();
                foreach (Renderer part in GetComponentsInChildren<Renderer>())
                {
                    if (part.enabled)
                    {
                        _renderers.Add(part);
                    }
                }

                foreach (Collider part in GetComponentsInChildren<Collider>())
                {
                    if (part.enabled)
                    {
                        _colliders.Add(part);
                    }
                }
            }

            foreach (Renderer part in _renderers)
            {
                part.enabled = show;
            }

            foreach (Collider part in _colliders)
            {
                part.enabled = show;
            }

            if (_pickup != null)
            {
                _pickup.enabled = show; // the herbalist passes it by too
            }
        }
    }
}

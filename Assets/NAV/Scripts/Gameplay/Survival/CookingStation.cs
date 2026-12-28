using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using NAV.Core.Localization;
using NAV.Gameplay.Building;
using NAV.Gameplay.Environment;
using NAV.Gameplay.Interaction;
using NAV.Gameplay.Inventory;
using NAV.Gameplay.Items;

namespace NAV.Gameplay.Survival
{
    /// <summary>One thing a CookingStation can cook: Input -> Output after CookSeconds.</summary>
    [Serializable]
    public class CookingRecipe
    {
        [SerializeField] private ItemDefinition _input;
        [SerializeField] private ItemDefinition _output;
        [SerializeField, Min(0.1f)] private float _cookSeconds = 10f;

        public ItemDefinition Input => _input;
        public ItemDefinition Output => _output;
        public float CookSeconds => _cookSeconds;
    }

    /// <summary>
    /// The cooking rack (таганок): a bar on crossed branches, built over a campfire (developer, 2026-12-28: meat put on
    /// the fire floated above it - this used to be a part of the campfire with one place). Each of its places cooks by
    /// itself: E hangs one thing from the bag, E on something done takes it (dropped beside it when the bag is full).
    /// Nothing cooks without an open fire under it; what hangs there waits. With several kinds in the bag the first in
    /// slot order goes on, food before anything else (bones for glue), and the prompt names it. A roast forgotten on it
    /// burns to charcoal (developer: "as in Valheim"). CookingRackView shows what hangs; what hangs is saved with the piece (IPieceState).
    /// </summary>
    public class CookingStation : MonoBehaviour, IInteractable, IPieceState
    {
        private const float FireCheckSeconds = 0.5f;
        // How far (m) the fire may be from its middle, along the ground.
        private const float FireReach = 0.6f;

        private sealed class Place
        {
            public CookingRecipe Recipe;
            // Seconds until it is done; below zero - how long it has hung there done.
            public float Left;
            public bool Ready => Recipe != null && Left <= 0f;
        }

        [SerializeField] private List<CookingRecipe> _recipes = new();
        [SerializeField, Min(1)] private int _placeCount = 3;
        [Tooltip("What a forgotten roast turns into (charcoal).")]
        [SerializeField] private ItemDefinition _burnt;
        [Tooltip("Seconds over the fire after it is done before food burns. 0 = never.")]
        [SerializeField, Min(0f)] private float _burnSeconds = 40f;
        [SerializeField] private float _dropDistance = 0.8f;

        private Place[] _places;
        private float _nextFireCheck;
        // Whoever aims at it, for the prompt.
        private PlayerInventory _cook;

        public int PlaceCount => _placeCount;
        public bool HasFire { get; private set; }
        public bool AnyReady => FirstReady() != null;

        /// <summary>Something was hung, taken or got done.</summary>
        public event Action Changed;

        /// <summary>What hangs at a place now: the raw thing, the cooked one once it is done, null when empty.</summary>
        public ItemDefinition ItemAt(int place)
        {
            Place at = _places[place];
            return at.Recipe == null ? null : at.Ready ? ResultOf(at) : at.Recipe.Input;
        }

        private bool Burnt(Place place) => _burnt != null && _burnSeconds > 0f && place.Recipe != null && place.Recipe.Output.IsEdible && place.Left <= -_burnSeconds;

        private ItemDefinition ResultOf(Place place) => Burnt(place) ? _burnt : place.Recipe.Output;

        public string InteractionPrompt
        {
            get
            {
                Place ready = FirstReady();
                if (ready != null)
                {
                    return Loc.F("Take {0}", ResultOf(ready).DisplayName);
                }

                if (!HasFire)
                {
                    return Loc.T("It needs a campfire under it");
                }

                CookingRecipe next = FirstEmpty() != null && _cook != null ? Choose(_cook) : null;
                if (next != null)
                {
                    return Loc.F("Cook ({0})", next.Input.DisplayName);
                }

                Place soonest = null;
                foreach (Place place in _places)
                {
                    if (place.Recipe != null && (soonest == null || place.Left < soonest.Left))
                    {
                        soonest = place;
                    }
                }

                return soonest != null ? Loc.F("Cooking {0}... {1}s", soonest.Recipe.Output.DisplayName, Mathf.CeilToInt(soonest.Left)) : Loc.T("Nothing to cook");
            }
        }

        private void Awake()
        {
            _places = new Place[_placeCount];
            for (int i = 0; i < _placeCount; i++)
            {
                _places[i] = new Place();
            }

            _recipes.RemoveAll(r => r == null || r.Input == null || r.Output == null);
            if (_recipes.Count == 0)
            {
                Debug.LogError($"{nameof(CookingStation)} on '{name}' has no valid recipes (each needs Input and Output).", this);
                enabled = false;
            }
        }

        private void Update()
        {
            if (Time.time >= _nextFireCheck)
            {
                _nextFireCheck = Time.time + FireCheckSeconds;
                HasFire = HeatSource.TryNearestOpen(transform.position, FireReach, out _);
            }

            if (!HasFire)
            {
                return;
            }

            bool turned = false;
            foreach (Place place in _places)
            {
                if (place.Recipe != null)
                {
                    bool wasReady = place.Ready;
                    bool wasBurnt = Burnt(place);
                    place.Left -= Time.deltaTime;
                    turned |= place.Ready != wasReady || Burnt(place) != wasBurnt;
                }
            }

            if (turned)
            {
                Changed?.Invoke();
            }
        }

        private Place FirstReady() => Array.Find(_places, p => p.Ready);

        private Place FirstEmpty() => Array.Find(_places, p => p.Recipe == null);

        /// <summary>What goes on next from this bag, or null.</summary>
        private CookingRecipe Choose(PlayerInventory inventory)
        {
            CookingRecipe other = null;
            foreach (ItemStack stack in inventory.Inventory.Slots)
            {
                CookingRecipe recipe = stack.IsEmpty ? null : _recipes.Find(r => r.Input == stack.Definition);
                if (recipe != null && recipe.Output.IsEdible)
                {
                    return recipe;
                }

                other ??= recipe;
            }

            return other;
        }

        public bool CanInteract(GameObject interactor)
        {
            if (_cook == null || _cook.gameObject != interactor)
            {
                _cook = interactor.GetComponent<PlayerInventory>();
            }

            return enabled;
        }

        public void Interact(GameObject interactor)
        {
            if (!interactor.TryGetComponent(out PlayerInventory inventory))
            {
                return;
            }

            Place ready = FirstReady();
            if (ready != null)
            {
                Take(ready, inventory);
                return;
            }

            Place empty = FirstEmpty();
            CookingRecipe recipe = empty != null && HasFire ? Choose(inventory) : null;
            if (recipe == null)
            {
                return; // the prompt says why
            }

            inventory.Inventory.RemoveItem(recipe.Input, 1);
            empty.Recipe = recipe;
            empty.Left = recipe.CookSeconds;
            Debug.Log($"{name}: cooking {recipe.Input.DisplayName} -> {recipe.Output.DisplayName} ({recipe.CookSeconds}s).", this);
            Changed?.Invoke();
        }

        private void Take(Place place, PlayerInventory inventory)
        {
            ItemDefinition output = ResultOf(place);
            place.Recipe = null;
            int leftover = inventory.Inventory.AddItem(output, 1);
            if (leftover > 0)
            {
                ItemPickup.SpawnInWorld(output, leftover, transform.position + transform.forward * _dropDistance + Vector3.up * 0.5f, Quaternion.identity, Vector3.zero);
            }

            Changed?.Invoke();
        }

        // ---- The save: "RawMeat:7.5" per place, empty ones too, joined with "|" ----

        public string SaveState()
        {
            if (Array.TrueForAll(_places, p => p.Recipe == null))
            {
                return null;
            }

            return string.Join("|", Array.ConvertAll(_places, p => p.Recipe == null ? string.Empty
                : $"{p.Recipe.Input.Id}:{p.Left.ToString("0.##", CultureInfo.InvariantCulture)}"));
        }

        public void RestoreState(string state)
        {
            string[] saved = (state ?? string.Empty).Split('|');
            for (int i = 0; i < _places.Length; i++)
            {
                string[] parts = i < saved.Length ? saved[i].Split(':') : Array.Empty<string>();
                _places[i].Recipe = parts.Length == 2 ? _recipes.Find(r => r.Input.Id == parts[0]) : null;
                _places[i].Left = parts.Length == 2 && float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float left) ? left : 0f;
            }

            Changed?.Invoke();
        }
    }
}

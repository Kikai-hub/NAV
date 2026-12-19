using System.Collections.Generic;
using UnityEngine;

namespace NAV.Core
{
    /// <summary>
    /// Places marked on the world map (VILLAGE_PLAN V6: the meetings found and the village) - any
    /// system sets a pin by id and takes it away; MapUI draws them (a coloured diamond with its name).
    /// Neither side knows the other. Pins are rebuilt by their owners after a load.
    /// </summary>
    public static class MapPins
    {
        public sealed class Pin
        {
            public string Id;
            public Vector3 Position;
            /// <summary>Shown as it is (already translated).</summary>
            public string Label;
            public Color Color;
        }

        private static readonly List<Pin> List = new();

        public static IReadOnlyList<Pin> All => List;

        /// <summary>Raised when pins are added, moved or removed.</summary>
        public static event System.Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            List.Clear();
            Changed = null;
        }

        public static void Set(string id, Vector3 position, string label, Color color)
        {
            Pin pin = List.Find(p => p.Id == id);
            if (pin == null)
            {
                pin = new Pin { Id = id };
                List.Add(pin);
            }
            else if (pin.Position == position && pin.Label == label && pin.Color == color)
            {
                return;
            }

            pin.Position = position;
            pin.Label = label;
            pin.Color = color;
            Changed?.Invoke();
        }

        public static void Remove(string id)
        {
            if (List.RemoveAll(p => p.Id == id) > 0)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>Removes every pin whose id starts with the prefix (an owner's own pins).</summary>
        public static void RemoveAll(string idPrefix)
        {
            if (List.RemoveAll(p => p.Id.StartsWith(idPrefix)) > 0)
            {
                Changed?.Invoke();
            }
        }
    }
}

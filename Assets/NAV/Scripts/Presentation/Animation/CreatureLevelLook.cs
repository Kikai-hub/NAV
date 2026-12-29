using NAV.Gameplay.AI;
using UnityEngine;

namespace NAV.Presentation.Animation
{
    /// <summary>
    /// How a raised creature (Creature.Level 2 and 3) is told from an ordinary one at a distance: bigger, darker, and
    /// from the third on with a reddish coat. Its materials are copied, so the hit flash (HitFeedback) returns to
    /// the right colour. Added to the creature by itself, for any kind that can have levels.
    /// </summary>
    public class CreatureLevelLook : MonoBehaviour
    {
        private const string BaseColor = "_BaseColor";
        private const float GrowthPerLevel = 0.12f;
        private static readonly Color Second = new(0.62f, 0.6f, 0.62f);
        private static readonly Color Third = new(0.62f, 0.34f, 0.3f);

        private Material[] _copies = System.Array.Empty<Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            Creature.AnyLevelChanged -= Show;
            Creature.AnyLevelChanged += Show;
        }

        private static void Show(Creature creature)
        {
            if (creature.Level > 1 && !creature.TryGetComponent(out CreatureLevelLook _))
            {
                creature.gameObject.AddComponent<CreatureLevelLook>().Apply(creature);
            }
        }

        private void Apply(Creature creature)
        {
            transform.localScale *= 1f + GrowthPerLevel * (creature.Level - 1);
            Color tint = creature.Level == 2 ? Second : Third;
            var copies = new System.Collections.Generic.List<Material>();
            foreach (Renderer renderer in GetComponentsInChildren<Renderer>())
            {
                if (renderer is ParticleSystemRenderer)
                {
                    continue;
                }

                Material[] materials = renderer.materials; // copies of its own
                foreach (Material material in materials)
                {
                    if (material != null && material.HasProperty(BaseColor))
                    {
                        Color colour = material.GetColor(BaseColor);
                        material.SetColor(BaseColor, new Color(colour.r * tint.r, colour.g * tint.g, colour.b * tint.b, colour.a));
                    }

                    copies.Add(material);
                }
            }

            _copies = copies.ToArray();
        }

        private void OnDestroy()
        {
            foreach (Material material in _copies)
            {
                Destroy(material);
            }
        }
    }
}

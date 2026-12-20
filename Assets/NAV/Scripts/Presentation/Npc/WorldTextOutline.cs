using UnityEngine;

namespace NAV.Presentation.Npc
{
    /// <summary>
    /// Turns a world label's drop shadow into a dark outline all round (developer, 2026-12-20: the text washed out
    /// against the sky): three copies of the shadow at the other corners, following its text. Put on the shadow, which
    /// sits at (+offset, -offset) from the text.
    /// </summary>
    public class WorldTextOutline : MonoBehaviour
    {
        private TextMesh _source;
        private readonly TextMesh[] _copies = new TextMesh[3];
        private readonly MeshRenderer[] _copyRenderers = new MeshRenderer[3];
        private MeshRenderer _sourceRenderer;

        public static void Add(TextMesh shadow, float offset)
        {
            var outline = shadow.gameObject.AddComponent<WorldTextOutline>();
            outline._source = shadow;
            Vector3[] at = { new(-2f, 0f, 0f), new(-2f, 2f, 0f), new(0f, 2f, 0f) };
            var sourceRenderer = shadow.GetComponent<MeshRenderer>();
            outline._sourceRenderer = sourceRenderer;
            for (int i = 0; i < at.Length; i++)
            {
                var go = new GameObject("Outline");
                go.transform.SetParent(shadow.transform, false);
                go.transform.localPosition = at[i] * offset;
                TextMesh copy = go.AddComponent<TextMesh>();
                copy.font = shadow.font;
                copy.fontSize = shadow.fontSize;
                copy.fontStyle = shadow.fontStyle;
                copy.characterSize = shadow.characterSize;
                copy.anchor = shadow.anchor;
                copy.alignment = shadow.alignment;
                copy.color = shadow.color;
                copy.text = shadow.text;
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = sourceRenderer.sharedMaterial;
                renderer.sortingOrder = sourceRenderer.sortingOrder;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                outline._copies[i] = copy;
                outline._copyRenderers[i] = renderer;
            }
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _copies.Length; i++)
            {
                TextMesh copy = _copies[i];
                _copyRenderers[i].enabled = _sourceRenderer.enabled; // the gravestone's name hides by renderer

                if (copy.text != _source.text)
                {
                    copy.text = _source.text;
                }

                if (copy.color != _source.color)
                {
                    copy.color = _source.color;
                }
            }
        }
    }
}

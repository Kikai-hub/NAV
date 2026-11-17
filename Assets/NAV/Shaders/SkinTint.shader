// Character creation (2026-11-17): tints the skin of the hero's base map. Graphics.Blit runs it
// once per look change (CharacterAppearanceView) into a render texture that replaces _BaseMap on
// the body - the body keeps its own URP Lit material. _MaskTex R = skin (1) / clothing (0), so the
// trousers, belt, wraps and shoes keep their colours. _Scale = wanted skin colour / the map's
// average skin colour, both linear.
Shader "Hidden/NAV/SkinTint"
{
    Properties
    {
        _MainTex ("Base Map", 2D) = "white" {}
        _MaskTex ("Skin Mask", 2D) = "black" {}
        _Scale ("Skin Scale", Vector) = (1, 1, 1, 0)
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _MaskTex;
            float4 _Scale;

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 color = tex2D(_MainTex, i.uv);
                float skin = tex2D(_MaskTex, i.uv).r;
                color.rgb = lerp(color.rgb, saturate(color.rgb * _Scale.rgb), skin);
                return color;
            }
            ENDCG
        }
    }

    Fallback Off
}

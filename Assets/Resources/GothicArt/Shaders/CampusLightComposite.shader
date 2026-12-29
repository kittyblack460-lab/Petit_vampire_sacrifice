Shader "Hidden/CrimsonCampus/CampusLightComposite"
{
    // Multiplie l'image deja dessinee par la carte de lumiere : resultat = 2 x source x image.
    // 0,5 en sortie = neutre, au-dessus = eclaircit, en dessous = assombrit.
    Properties
    {
        _LightTex ("Light Accumulation", 2D) = "black" {}
        _LightView ("View Center XY / Half Size ZW", Vector) = (0, 0, 1, 1)
        _LightAmbient ("Ambient Multiplier", Vector) = (1, 1, 1, 1)
        _LightNeutral ("Ambient Near Lamps", Vector) = (1, 1, 1, 1)
        _LightCap ("Max Multiplier", Float) = 1.3
        _LightCoverage ("Coverage Gain", Float) = 1.6
        _LightStrength ("Layer Strength", Float) = 0
        _LightGamma ("Multiplier Exponent (1 Gamma, 2.2 Linear)", Float) = 1
        _LightDither ("Dither Amplitude", Float) = 0.006
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend DstColor SrcColor
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv     : TEXCOORD0;
            };

            sampler2D_half _LightTex;
            float4 _LightView;
            half4 _LightAmbient;
            half4 _LightNeutral;
            half _LightCap;
            half _LightCoverage;
            half _LightStrength;
            half _LightGamma;
            half _LightDither;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                // Position monde recalculee depuis la vue exacte de ce rendu (l'objet Unity ne bouge jamais).
                // UNITY_MATRIX_VP applique lui-meme l'inversion verticale eventuelle de la cible.
                float2 world = _LightView.xy + IN.vertex.xy * _LightView.zw;
                OUT.vertex = mul(UNITY_MATRIX_VP, float4(world, 0.0, 1.0));
                OUT.uv = IN.vertex.xy * 0.5 + 0.5;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 lit = tex2D(_LightTex, IN.uv);

                // Pres d'une lampe, le bleu de la nuit s'efface pour laisser sa couleur chaude
                half coverage = 1.0 - exp(-lit.a * _LightCoverage);
                half3 ambient = lerp(_LightAmbient.rgb, _LightNeutral.rgb, coverage);

                // Montee douce vers le plafond : pas de disque blanc quand plusieurs halos se superposent
                // Une lumiere de pouvoir retire les autres couleurs (canal negatif) et peut eclaircir davantage la sienne
                half3 taken = max(-lit.rgb, 0.0);
                half power = saturate(max(taken.r, max(taken.g, taken.b)) * 2.6);
                half cap = lerp(_LightCap, 1.95, power);
                half3 headroom = max(half3(0.05, 0.05, 0.05), half3(cap, cap, cap) - ambient);
                half3 m = ambient + headroom * (1.0 - exp(-max(lit.rgb, 0.0) / headroom));
                m -= min(taken, 0.42);

                m = lerp(half3(1.0, 1.0, 1.0), m, _LightStrength);
                m = pow(max(m, half3(0.001, 0.001, 0.001)), half3(_LightGamma, _LightGamma, _LightGamma));

                // Bruit de gradient entrelace, fixe a l'ecran, sous le seuil visible : casse les bandes 8 bits
                float2 px = floor(IN.vertex.xy);
                float noise = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715))));
                m += (noise - 0.5) * _LightDither * _LightStrength;

                return half4(saturate(m * 0.5), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}

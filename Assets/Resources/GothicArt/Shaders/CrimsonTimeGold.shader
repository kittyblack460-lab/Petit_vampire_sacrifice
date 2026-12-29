Shader "Hidden/CrimsonCampus/TimeGold"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed4 _Color;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = TRANSFORM_TEX(IN.texcoord, _MainTex);
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half3 Ramp(half k)
            {
                // Encre, bronze, vieil or, or vif, lumiere : les ombres du dessin restent des ombres
                half3 c = lerp(half3(0.094, 0.035, 0.063), half3(0.400, 0.195, 0.090), saturate(k / 0.22));
                c = lerp(c, half3(0.770, 0.475, 0.115), saturate((k - 0.22) / 0.28));
                c = lerp(c, half3(0.975, 0.755, 0.235), saturate((k - 0.50) / 0.26));
                return lerp(c, half3(1.000, 0.950, 0.750), saturate((k - 0.76) / 0.24));
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 tex = tex2D(_MainTex, IN.texcoord);
                half3 src = tex.rgb;
                half3 tone = IN.color.rgb; // r = ton le plus sombre du personnage, g = le plus clair, b = courbe
                #ifndef UNITY_COLORSPACE_GAMMA
                src = LinearToGammaSpace(src);
                tone = LinearToGammaSpace(tone);
                #endif

                half lum = dot(src, half3(0.35, 0.45, 0.20));
                half k = pow(saturate((lum - tone.r) / max(0.05, tone.g - tone.r)), tone.b);
                half3 gold = Ramp(k);

                // Yeux, gueule et eclats magiques (couleurs vives et claires) gardent leur couleur
                half mx = max(src.r, max(src.g, src.b));
                half sat = (mx - min(src.r, min(src.g, src.b))) / max(mx, 0.001);
                half cool = smoothstep(0.10, 0.25, src.b - src.r) * smoothstep(0.45, 0.65, sat) * smoothstep(0.45, 0.65, mx);
                half red = smoothstep(0.45, 0.60, src.r - max(src.g, src.b)) * smoothstep(0.60, 0.75, sat);
                half yellow = smoothstep(0.35, 0.50, src.g - src.b) * smoothstep(0.70, 0.85, sat) * smoothstep(0.80, 0.92, mx);
                gold = lerp(gold, saturate(src * 1.08), max(cool, red));
                gold = lerp(gold, half3(1.0, 0.985, 0.72), yellow); // des yeux jaunes se perdraient dans l'or : ils brillent

                #ifndef UNITY_COLORSPACE_GAMMA
                gold = GammaToLinearSpace(gold);
                #endif
                // Opaque body only : the soft ground shadow keeps its own look
                return half4(gold, step(0.72, tex.a) * IN.color.a);
            }
            ENDCG
        }
    }
}

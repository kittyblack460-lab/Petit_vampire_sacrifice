Shader "Hidden/CrimsonCampus/CampusMoonReflection"
{
    // Reflet geant de la Lune de Sang dans le sol mouille : sous les personnages et les zones de danger.
    // Le disque suit la vue (un reflet suit celui qui regarde), les nappes d'eau restent a leur place dans le monde.
    Properties
    {
        _MainTex ("Moon", 2D) = "black" {}
        _WetTex ("Water Film (tileable noise)", 2D) = "gray" {}
        _View ("View Center XY / Half Size ZW", Vector) = (0, 0, 1, 1)
        _Moon ("Center XY / Radius / Ripple", Vector) = (0, 0, 1, 0.1)
        _Force ("Cover / Dry Part / Glow / Time", Vector) = (0, 0.2, 0, 0)
        _GlowColor ("Glow", Color) = (0.75, 0.06, 0.12, 1)
        _Exponent ("Color Exponent (1 Gamma, 2.2 Linear)", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcAlpha
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 world  : TEXCOORD0;
            };

            sampler2D _MainTex;
            sampler2D _WetTex;
            float4 _View;
            float4 _Moon;
            half4 _Force;
            half4 _GlowColor;
            half _Exponent;

            v2f vert(float4 vertex : POSITION)
            {
                v2f OUT;
                OUT.world = _View.xy + vertex.xy * _View.zw;
                OUT.vertex = mul(UNITY_MATRIX_VP, float4(OUT.world, 0.0, 1.0));
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                // Pixels de la taille de ceux du decor : 37,5 par unite
                float2 w = (floor(IN.world * 37.5) + 0.5) / 37.5;
                float t = _Force.w;
                float2 p = w - _Moon.xy;

                half film = tex2D(_WetTex, w * float2(0.043, 0.071)).r * 0.65 + tex2D(_WetTex, w * float2(0.137, 0.211) + 0.37).r * 0.35;
                half wet = smoothstep(0.40, 0.60, film);

                // L'eau decale chaque ligne du reflet
                float ripple = sin(w.y * 6.4 + t * 1.9) + 0.5 * sin(w.y * 15.4 - t * 3.1) + 1.1 * sin(w.y * 1.7 + t * 0.9);
                p.x += ripple * _Moon.w;

                float2 uv = p / (2.1 * _Moon.z) + 0.5;
                half4 moon = tex2D(_MainTex, uv);
                half inside = moon.a * step(abs(uv.x - 0.5), 0.499) * step(abs(uv.y - 0.5), 0.499);

                // La face sombre laisse voir la pierre : seule la lumiere se reflete
                half cover = inside * _Force.x * lerp(_Force.y, 1.0, wet) * lerp(0.35, 1.0, saturate(moon.r * 1.7));
                float r = length(p) / _Moon.z;
                half glow = _Force.z * exp(-max(0.0, r - 0.92) * 3.4) * (1.0 - inside) * lerp(0.45, 1.0, wet);

                half3 c = moon.rgb * cover + _GlowColor.rgb * glow;
                #if defined(SHADER_API_MOBILE) && defined(UNITY_COLORSPACE_GAMMA)
                c = max(c, half3(0.0001, 0.0001, 0.0001)); // en Gamma, l'exposant vaut 1
                #else
                c = pow(max(c, half3(0.0001, 0.0001, 0.0001)), half3(_Exponent, _Exponent, _Exponent));
                #endif
                return half4(c, cover * 0.82);
            }
            ENDCG
        }
    }
    Fallback Off
}

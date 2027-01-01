Shader "Hidden/CrimsonCampus/CampusNightGround"
{
    // Ombre de la nuit posee sur le sol seul, sous l'autel, les zones de danger et tous les personnages :
    // le sol plonge dans le noir, eux gardent leur clarte. Les lampes de CampusLightLayer y percent leur ilot.
    // resultat = 2 x source x image.
    Properties
    {
        _LightTex ("Light Accumulation", 2D) = "black" {}
        _View ("View Center XY / Half Size ZW", Vector) = (0, 0, 1, 1)
        _Ambient ("Ground Multiplier", Vector) = (1, 1, 1, 1)
        _Lamp ("Ground Multiplier Near Lamps", Vector) = (1, 1, 1, 1)
        _Edge ("Edge Multiplier", Vector) = (1, 1, 1, 1)
        _Moon ("Moon Center XY / Reach / Strength", Vector) = (0, 0, 1, 0)
        _Far ("Multiplier Away From The Moon", Vector) = (1, 1, 1, 1)
        _Strength ("Strength", Float) = 0
        _Gamma ("Multiplier Exponent (1 Gamma, 2.2 Linear)", Float) = 1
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
            #pragma multi_compile_local __ CAMPUS_LIGHT_READ
            #include "UnityCG.cginc"

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 ndc    : TEXCOORD0;
                float2 world  : TEXCOORD1;
            };

            sampler2D_half _LightTex;
            float4 _View;
            half4 _Ambient;
            half4 _Lamp;
            half4 _Edge;
            float4 _Moon;
            half4 _Far;
            half _Strength;
            half _Gamma;

            v2f vert(float4 vertex : POSITION)
            {
                v2f OUT;
                OUT.world = _View.xy + vertex.xy * _View.zw;
                OUT.vertex = mul(UNITY_MATRIX_VP, float4(OUT.world, 0.0, 1.0));
                OUT.ndc = vertex.xy;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 lit = tex2D(_LightTex, IN.ndc * 0.5 + 0.5);
                #if defined(CAMPUS_LIGHT_READ)
                half coverage = lit.a;
                #else
                half coverage = 1.0 - exp(-lit.a * 1.6);
                #endif

                half3 m = _Ambient.rgb;
                #if defined(SHADER_API_MOBILE)
                if (_Moon.w > 0.0)
                #endif
                {
                    float2 d = (IN.world - _Moon.xy) / _Moon.z;
                    half away = (1.0 - exp(-dot(d, d))) * _Moon.w;
                    m *= lerp(half3(1.0, 1.0, 1.0), _Far.rgb, away);
                }
                half edge = smoothstep(0.62, 1.38, length(IN.ndc));
                m *= lerp(half3(1.0, 1.0, 1.0), _Edge.rgb, edge);
                m = lerp(m, _Lamp.rgb, coverage);

                m = lerp(half3(1.0, 1.0, 1.0), m, _Strength);
                #if defined(SHADER_API_MOBILE) && defined(UNITY_COLORSPACE_GAMMA)
                m = max(m, half3(0.001, 0.001, 0.001)); // en Gamma, l'exposant vaut 1
                #else
                m = pow(max(m, half3(0.001, 0.001, 0.001)), half3(_Gamma, _Gamma, _Gamma));
                #endif

                float noise = frac(52.9829189 * frac(dot(floor(IN.vertex.xy), float2(0.06711056, 0.00583715))));
                m += (noise - 0.5) * 0.008 * _Strength;
                return half4(saturate(m * 0.5), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}

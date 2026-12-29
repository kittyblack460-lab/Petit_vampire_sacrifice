Shader "Hidden/CrimsonCampus/CampusLightHalo"
{
    // Halos visibles dans l'air autour des flammes. Melange additif doux (ecran) : image + halo x (1 - image).
    // Des halos superposes s'approchent de leur couleur sans jamais saturer en disque blanc.
    Properties
    {
        _HaloTex ("Halo Shape (World/V2/halo_rond)", 2D) = "white" {}
        _HaloMix ("0 = computed falloff, 1 = halo texture", Float) = 0
        _HaloUv ("Texture Rect XY / Size ZW", Vector) = (0, 0, 1, 1)
        _HaloCoreSize ("Core Size / Veil Size", Float) = 0.24
        _HaloStrength ("Strength", Float) = 0
        _HaloGamma ("Exponent (1 Gamma, 1.6 Linear)", Float) = 1
        _HaloDither ("Dither Amplitude", Float) = 0.004
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend One OneMinusSrcColor
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;  // position monde
                float2 corner : TEXCOORD0; // coin -1..1
                float4 veil   : TEXCOORD1; // rgb du grand voile
                float4 core   : TEXCOORD2; // rgb du coeur
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 corner : TEXCOORD0;
                half3 veil    : TEXCOORD1;
                half3 core    : TEXCOORD2;
            };

            sampler2D _HaloTex;
            half _HaloMix;
            float4 _HaloUv;
            float _HaloCoreSize;
            half _HaloStrength;
            half _HaloGamma;
            half _HaloDither;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = mul(UNITY_MATRIX_VP, float4(IN.vertex.xy, 0.0, 1.0));
                OUT.corner = IN.corner;
                OUT.veil = IN.veil.rgb;
                OUT.core = IN.core.rgb;
                return OUT;
            }

            // Meme profil que l'image Blender : demi-lumiere a 36 % du rayon, zero au bord
            half Falloff(float2 p)
            {
                float d2 = dot(p, p);
                half computed = saturate((exp(-5.35 * d2) - 0.0047) * 1.0047);
                half4 tex = tex2D(_HaloTex, _HaloUv.xy + saturate(p * 0.5 + 0.5) * _HaloUv.zw);
                return lerp(computed, tex.a * tex.r, _HaloMix) * step(d2, 1.0);
            }

            half4 frag(v2f IN) : SV_Target
            {
                half3 c = IN.veil * Falloff(IN.corner) + IN.core * Falloff(IN.corner / _HaloCoreSize);
                c = pow(max(c, half3(0.0001, 0.0001, 0.0001)), half3(_HaloGamma, _HaloGamma, _HaloGamma));

                // Tramage fixe a l'ecran, nul la ou le halo est nul : ni bandes, ni bord de quad visible
                float2 px = floor(IN.vertex.xy);
                float noise = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715))));
                half level = max(c.r, max(c.g, c.b));
                c += (noise - 0.5) * _HaloDither * saturate(level * 60.0);

                return half4(saturate(c * _HaloStrength), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}

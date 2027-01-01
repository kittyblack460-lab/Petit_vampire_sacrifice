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
            #pragma multi_compile_local __ CAMPUS_MOBILE_HALO
            #pragma target 3.0 CAMPUS_MOBILE_HALO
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
                #if defined(CAMPUS_MOBILE_HALO)
                // halo_rond n'a pas de mipmaps. LOD explicite pour la branche du coeur.
                half4 tex = tex2Dlod(_HaloTex, float4(_HaloUv.xy + saturate(p * 0.5 + 0.5) * _HaloUv.zw, 0, 0));
                #else
                half4 tex = tex2D(_HaloTex, _HaloUv.xy + saturate(p * 0.5 + 0.5) * _HaloUv.zw);
                #endif
                #if defined(SHADER_API_MOBILE) || defined(CAMPUS_MOBILE_HALO)
                if (_HaloMix > 0.5) return tex.a * tex.r * step(d2, 1.0);
                #endif
                half computed = saturate((exp(-5.35 * d2) - 0.0047) * 1.0047);
                return lerp(computed, tex.a * tex.r, _HaloMix) * step(d2, 1.0);
            }

            half4 frag(v2f IN) : SV_Target
            {
                #if defined(CAMPUS_MOBILE_HALO)
                // Hors du disque, Falloff vaut zero. Le coeur n'occupe que 4,5 % du quad.
                float d2 = dot(IN.corner, IN.corner);
                UNITY_BRANCH
                if (d2 > 1.0) return 0;
                half3 c = IN.veil * Falloff(IN.corner);
                UNITY_BRANCH
                if (d2 <= _HaloCoreSize * _HaloCoreSize + 0.0001)
                    c += IN.core * Falloff(IN.corner / _HaloCoreSize);
                #else
                half3 c = IN.veil * Falloff(IN.corner) + IN.core * Falloff(IN.corner / _HaloCoreSize);
                #endif
                #if defined(SHADER_API_MOBILE) && defined(UNITY_COLORSPACE_GAMMA)
                c = max(c, half3(0.0001, 0.0001, 0.0001)); // en Gamma, l'exposant vaut 1
                #else
                c = pow(max(c, half3(0.0001, 0.0001, 0.0001)), half3(_HaloGamma, _HaloGamma, _HaloGamma));
                #endif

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

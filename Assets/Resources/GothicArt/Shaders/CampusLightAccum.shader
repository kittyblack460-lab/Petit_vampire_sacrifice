Shader "Hidden/CrimsonCampus/CampusLightAccum"
{
    // Dessine chaque lampe (un quad doux) en additif dans la petite texture de CampusLightLayer.
    // Les sommets arrivent deja en coordonnees de vue normalisees (-1..1) : aucune matrice utilisee.
    Properties
    {
        _HaloTex ("Halo Shape (World/V2/halo_rond)", 2D) = "white" {}
        _HaloMix ("0 = computed falloff, 1 = halo texture", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 corner : TEXCOORD0; // xy = coin -1..1, zw = position dans la texture de halo
                float4 light  : TEXCOORD1; // rgb = couleur x intensite, a = couverture
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 corner : TEXCOORD0;
                half4 light   : TEXCOORD1;
            };

            sampler2D _HaloTex;
            half _HaloMix;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                float2 ndc = IN.vertex.xy;
                // Toujours rendu dans une RenderTexture : v = (y + 1) / 2 doit rester vrai a la lecture
                #if UNITY_UV_STARTS_AT_TOP
                ndc.y = -ndc.y;
                #endif
                OUT.vertex = float4(ndc, 0.5, 1.0);
                OUT.corner = IN.corner;
                OUT.light = IN.light;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 halo = tex2D(_HaloTex, IN.corner.zw);
                #if defined(SHADER_API_MOBILE)
                if (_HaloMix > 0.5) return IN.light * (halo.a * halo.r);
                #endif
                half d2 = dot(IN.corner.xy, IN.corner.xy);
                // Meme profil que l'image Blender : demi-lumiere a 36 % du rayon, zero au bord
                half computed = saturate((exp(-5.35 * d2) - 0.0047) * 1.0047);
                half f = lerp(computed, halo.a * halo.r, _HaloMix);
                return IN.light * f;
            }
            ENDCG
        }
    }
    Fallback Off
}

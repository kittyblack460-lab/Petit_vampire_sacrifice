// Flaques de pluie : elles grandissent et retrecissent avec _WetRain.z, bord net en pixels, eau sombre qui renvoie les lumieres.
// Le tampon stencil (valeur 64) marque l'eau : les reflets des personnages ne se dessinent que la.
Shader "Hidden/CrimsonCampus/WetPuddle"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "DisableBatching"="True" }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask RGB
        Stencil { Ref 64 Comp Always Pass Replace }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "CampusWet.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;  // position monde
                float4 shape  : TEXCOORD0; // centre xy, rayons zw
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 world  : TEXCOORD0;
                float4 shape  : TEXCOORD1;
            };

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.world = IN.vertex.xy;
                OUT.shape = IN.shape;
                return OUT;
            }

            // Hauteur d'eau : positive au milieu, contour irregulier propre a chaque flaque
            float depthAt(float2 w, float4 s)
            {
                float lumps = wetNoise(w * float2(1.15, 1.9) + s.xy * 3.7) - 0.5;
                float small = wetNoise(w * float2(3.1, 4.6) + s.yx) - 0.5;
                return 1.0 - length((w - s.xy) / s.zw) + lumps * 0.50 + small * 0.16;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 w = (floor(IN.world * WET_PPU) + 0.5) / WET_PPU;
                float px = 1.0 / WET_PPU;
                float shore = lerp(1.05, 0.10, _WetRain.z);
                float d = depthAt(w, IN.shape) - shore;
                clip(d);

                float above = depthAt(w + float2(0, 2.0 * px), IN.shape) - shore;
                float below = depthAt(w - float2(0, 2.0 * px), IN.shape) - shore;
                float blood = _WetState.w;

                // Memes bleus que decal_flaque, rouges sous la pluie de sang
                float3 edge = lerp(float3(0.045, 0.060, 0.115), float3(0.110, 0.020, 0.045), blood);
                float3 low = lerp(float3(0.060, 0.098, 0.190), float3(0.150, 0.022, 0.055), blood);
                float3 deep = lerp(float3(0.082, 0.142, 0.255), float3(0.200, 0.032, 0.075), blood);
                float3 rim = lerp(float3(0.300, 0.450, 0.660), float3(0.560, 0.130, 0.200), blood);

                float3 c = d < 0.16 ? low : deep;
                float row = floor(w.y * WET_PPU * 0.5);
                float glint = step(0.64, wetNoise(float2(w.x * 2.6 + row * 5.3, _WetState.z * 0.7))) * step(0.66, wetHash(float2(row, 11.0)));
                float3 glow;
                float3 light = WetReflect(w, 1.0, glow);
                c = lerp(c, rim + glow * 0.8, glint * 0.60);
                c += (light * 1.25 + glow * 0.10) * (1.0 - c * 0.6);
                rim += glow * 0.7;

                if (above < 0.0) c = edge;                                    // berge nord dans l'ombre
                else if (below < 0.0) c = lerp(c, rim, 0.75 * step(0.34, wetHash(floor(w.xx * WET_PPU / 6.0) + IN.shape.yy)));  // rive sud qui brille

                return float4(WetFromGamma(saturate(c)), 0.90);
            }
            ENDCG
        }
    }
}

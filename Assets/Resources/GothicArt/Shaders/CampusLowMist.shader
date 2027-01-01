// Brume rasante du cimetiere et de la lisiere : nappes en coordonnees du monde, sans bord d'image ni repetition visible.
// Dessinee au ras du sol, sous les tombes, les troncs et tous les personnages. Elle s'ecarte devant _Clear.
Shader "Hidden/CrimsonCampus/LowMist"
{
    Properties
    {
        _MainTex ("Noise in alpha, tileable", 2D) = "black" {}
        _Color ("Tint", Color) = (0.6, 0.62, 0.95, 0.5)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            #define MAX_CLEAR 14

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _World;              // largeur, hauteur du campus, temps, pixels par unite
            float4 _Grave;              // cimetiere : centre, demi-tailles
            float4 _Clear[MAX_CLEAR];   // position, rayon, force
            float _ClearCount;

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 world  : TEXCOORD0;
            };

            v2f vert(float4 vertex : POSITION)
            {
                v2f OUT;
                float4 w = mul(unity_ObjectToWorld, vertex);
                OUT.vertex = mul(UNITY_MATRIX_VP, float4(w.xy, 0.0, 1.0));
                OUT.world = w.xy;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                float2 w = (floor(IN.world * _World.w) + 0.5) / _World.w;
                float t = _World.z;

                // Bosses lentes : bords des nappes et de la zone, jamais droits
                float slow = tex2Dlod(_MainTex, float4(w * float2(0.031, 0.043) + float2(t * 0.0016, 0.37), 0, 0)).a;

                float2 g = abs(w - _Grave.xy) - _Grave.zw;
                float grave = length(max(g, 0.0)) + min(max(g.x, g.y), 0.0);
                float zone = smoothstep(1.3, -4.2, grave + (slow - 0.5) * 6.0);

                float2 side = min(w, _World.xy - w);
                float2 mid = abs(w - _World.xy * 0.5);
                float gates = smoothstep(4.5, 9.0, side.x < side.y ? mid.y : mid.x); // rien sur les allees des portails
                float edge = min(side.x, side.y) + (slow - 0.5) * 3.6;
                zone = max(zone, smoothstep(8.2, 2.2, edge) * gates);
                if (w.y > _World.y - 1.65) zone *= 0.35; // derriere les barreaux de la grille nord
                if (zone < 0.004) return 0;

                float open = 1.0;
                float2 push = 0.0;
                int count = (int)_ClearCount;
                for (int i = 0; i < count; i++)
                {
                    float2 d = (w - _Clear[i].xy) * float2(1.0, 1.32);
                    float r = _Clear[i].z;
                    #if defined(SHADER_API_MOBILE)
                    // Au-dela de la poussee maximale, les deux smoothstep sont nuls.
                    float reach = r * 1.9 + 0.25;
                    if (dot(d, d) > reach * reach) continue;
                    #endif
                    float len = length(d) + (slow - 0.5) * 0.5;
                    open *= 1.0 - _Clear[i].w * smoothstep(r, r * 0.62, len);
                    push += d / max(len, 0.3) * _Clear[i].w * smoothstep(r * 1.9, r * 0.6, len);
                }

                // Deux couches qui glissent l'une sur l'autre ; push les repousse au lieu de les effacer sur place
                float2 q = w - push * 0.3;
                float a = tex2D(_MainTex, q * float2(0.066, 0.118) + float2(t * 0.0105, t * 0.0012)).a;
                float b = tex2D(_MainTex, q * float2(0.113, 0.205) + float2(t * 0.0190, 0.41 - t * 0.0021)).a;
                float n = a * 0.62 + b * 0.38;
                float veil = smoothstep(0.30, 0.86, n * (0.72 + 0.42 * slow) + zone * 0.10);

                half alpha = saturate(veil * zone * open) * _Color.a;
                return half4(_Color.rgb * (0.86 + 0.28 * n), alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}

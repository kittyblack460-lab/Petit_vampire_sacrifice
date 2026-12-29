// Ruban de lumiere derriere le vampire (Temps Ralenti) : suit la trajectoire, mais reste dessine en vrais pixels (37,5 par unite)
Shader "Hidden/CrimsonCampus/TimeRibbon"
{
    Properties
    {
        _MainTex ("Ribbon", 2D) = "black" {}
        _Flow ("Flow (px)", Float) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; float4 data : COLOR; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Flow;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.world = mul(unity_ObjectToWorld, IN.vertex).xy * 37.5;
                OUT.uv = IN.texcoord;   // x = distance parcourue en pixels, y = -1 a 1 en travers
                OUT.data = IN.color;    // r = age, g = force
                return OUT;
            }

            float hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }

            half4 frag(v2f IN) : SV_Target
            {
                // Toutes les valeurs sont lues au centre du pixel dessine
                float2 cell = floor(IN.world);
                float2 to = cell + 0.5 - IN.world;
                float2 s = float2(to.x / ddx(IN.world.x), to.y / ddy(IN.world.y));
                float2 uv = IN.uv + ddx(IN.uv) * s.x + ddy(IN.uv) * s.y;
                float2 data = saturate(IN.data.xy + ddx(IN.data.xy) * s.x + ddy(IN.data.xy) * s.y);
                float age = data.x, power = data.y;

                float width = (0.35 + 0.55 * power) * (1.0 - 0.75 * age);
                float v = uv.y / max(0.05, width);
                clip(1.0 - abs(v));

                float2 size = _MainTex_TexelSize.zw;
                float2 t = float2(floor(frac((uv.x + _Flow) / size.x) * size.x) + 0.5, floor((v * 0.5 + 0.5) * size.y) + 0.5);
                float4 tex = tex2Dlod(_MainTex, float4(t / size, 0, 0));
                #ifndef UNITY_COLORSPACE_GAMMA
                tex.rgb = LinearToGammaSpace(tex.rgb);
                #endif

                // S'effiloche en longs brins vers la queue
                float grain = hash(float2(floor(uv.x / 15.0), floor((v * 0.5 + 0.5) * 8.0))) * 0.94 + hash(cell) * 0.06;
                float life = saturate(1.08 - age) * power;
                float cloth = tex.a * step(grain * 0.80 + 0.06, life * 2.1);
                half3 gold = lerp(tex.rgb, half3(0.72, 0.36, 0.10) * (tex.g + 0.45), saturate(age * age));

                // Lueur en trois paliers autour du trace
                float halo = saturate(1.0 - abs(v));
                halo = floor(halo * 3.0 + 0.35) / 3.0;
                float glow = halo * life * life * 0.30;
                half3 warm = half3(0.98, 0.62, 0.16);

                // Fil de lumiere : trace le chemin exact, du vampire jusqu'au bout de la queue
                float core = step(abs(uv.y) * 20.0, lerp(1.6, 0.6, age)) * step(age, 0.92) * step(0.15, power);
                gold = lerp(gold, lerp(half3(1.0, 0.95, 0.74), half3(0.98, 0.70, 0.22), age), core);
                cloth = max(cloth, core * 0.9);

                half3 rgb = gold * cloth * (0.35 + 0.65 * life) * 0.95 + warm * glow;
                float a = cloth * (0.35 + 0.65 * life) * 0.85 + glow * 0.35;
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = GammaToLinearSpace(rgb);
                #endif
                return half4(rgb, saturate(a));
            }
            ENDCG
        }
    }
}

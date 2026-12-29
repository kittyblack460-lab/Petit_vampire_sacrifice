// Echo de la course du vampire (Temps Ralenti) : sa vraie pose, coulee dans l'or, qui s'etire puis s'effrite en sable
Shader "Hidden/CrimsonCampus/TimeTrail"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        [PerRendererData] _Shape ("Texture w, h, texels per pixel, seed", Vector) = (64, 64, 1, 0)
        [PerRendererData] _Cell ("uv min, uv max", Vector) = (0, 0, 1, 1)
        [PerRendererData] _Run ("Direction x, y, age, power", Vector) = (1, 0, 0, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            float4 _Shape, _Cell, _Run;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.texcoord;
                OUT.color = IN.color;
                return OUT;
            }

            float hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }

            half3 Ramp(half k)
            {
                half3 c = lerp(half3(0.235, 0.090, 0.075), half3(0.486, 0.267, 0.090), saturate(k / 0.25));
                c = lerp(c, half3(0.725, 0.463, 0.122), saturate((k - 0.25) / 0.25));
                c = lerp(c, half3(0.933, 0.698, 0.173), saturate((k - 0.50) / 0.25));
                return lerp(c, half3(1.000, 0.905, 0.600), saturate((k - 0.75) / 0.25));
            }

            half4 frag(v2f IN) : SV_Target
            {
                float2 grid = _Shape.xy / _Shape.z;      // taille de la texture en vrais pixels du personnage
                float2 lo = _Cell.xy * grid, hi = _Cell.zw * grid;
                float2 cell = floor(IN.uv * grid - lo);
                float2 dir = _Run.xy;
                float age = _Run.z;

                // Repere de la course : u le long, v en travers. Les rangees de 2 px s'etirent chacune a sa facon.
                float u = dot(cell, dir), v = floor(dot(cell, float2(-dir.y, dir.x)) * 0.5 + 64.0);
                float r = hash(float2(v, _Shape.w));
                float pull = floor(r * r * 20.0 * age);
                float2 src = floor(cell + 0.5 + dir * pull);
                float2 size = hi - lo;
                clip(min(min(src.x, src.y), min(size.x - src.x, size.y - src.y) - 0.5));
                float4 tex = tex2Dlod(_MainTex, float4((lo + src + 0.5) / grid, 0, 0));
                clip(tex.a - 0.72);

                // S'effrite depuis l'arriere, grain par grain
                float back = saturate(dot(cell - size * 0.5, dir) / size.x + 0.5);
                // Longs copeaux dans le sens de la course, puis un peu de grain : une trainee, pas de la neige
                float chip = hash(float2(floor((u + r * 40.0) / 13.0) + 32.0, v + _Shape.w * 5.0));
                float hold = chip * 0.54 + hash(cell + _Shape.w * 17.0) * 0.06 + back * 0.40;
                float left = hold - (age * 1.30 - 0.30);
                clip(left);

                half3 c = tex.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
                #endif
                half lum = saturate(dot(c, half3(0.35, 0.45, 0.20)) * 1.05 + 0.16);
                lum = floor(lum * 6.0 + 0.5) / 6.0;
                half3 gold = lerp(Ramp(lum * (1.0 - 0.45 * age)), half3(0.36, 0.13, 0.16) * (0.5 + lum), age * age * 0.85 + age * 0.10); // or vif, puis bronze, puis prune
                gold = lerp(gold, half3(1.0, 0.93, 0.66) * (1.0 - 0.45 * age), step(left, 0.05) * step(0.12, age)); // le grain qui se detache brille
                #ifndef UNITY_COLORSPACE_GAMMA
                gold = GammaToLinearSpace(gold);
                #endif
                return half4(gold, IN.color.a * _Run.w);
            }
            ENDCG
        }
    }
}

// Sol mouille : pose sur les images du sol pendant et apres la pluie, puis retire. A sec, le sol garde son materiau d'origine.
// Pierre : plus sombre, aretes brillantes, trainees de lumiere cassees par les joints (lus dans l'image elle-meme).
// Herbe et terre (_Stone 0, ou pixels verts d'une bordure) : seulement un peu plus sombres.
Shader "Hidden/CrimsonCampus/WetGround"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Stone ("1 = stone, 0 = grass or soil", Float) = 1
        _Mossy ("1 = green pixels are not stone", Float) = 1
        _ReliefMap ("Normal Map (asset_relief, linear)", 2D) = "gray" {}
        _Levels ("Luminance: joint, face, bevel, bright bevel", Vector) = (0.13, 0.20, 0.27, 0.36)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }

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
            #pragma multi_compile_local __ CAMPUS_MOBILE_RELIEF
            #include "UnityCG.cginc"
            #include "CampusWet.cginc"
            #include "CampusRelief.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float2 world    : TEXCOORD1;
            };

            sampler2D _MainTex;
            float _Stone;
            float _Mossy;
            float4 _Levels;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.world = mul(unity_ObjectToWorld, IN.vertex).xy;
                OUT.color = IN.color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float4 c = tex2D(_MainTex, IN.texcoord) * IN.color;
                float wet = _WetState.x;
                float3 g = WetToGamma(c.rgb);

                float stone = _Stone * lerp(1.0, smoothstep(0.02, 0.07, max(g.r, g.b) - g.g), _Mossy);
                if (stone < 0.01)
                {
                    g *= lerp(1.0, 0.86, wet);
                }
                else
                {
                    float lum = dot(g, float3(0.30, 0.59, 0.11));
                    float face = smoothstep(_Levels.x, _Levels.y, lum);
                    float bevel = smoothstep(_Levels.z, _Levels.w, lum);
                    float2 w = (floor(IN.world * WET_PPU) + 0.5) / WET_PPU;

                    // Pierre trempee : sombre et saturee, les joints se remplissent
                    float3 soaked = lerp(lum.xxx, g, 1.30) * 0.60;
                    soaked = lerp(soaked, soaked * float3(1.12, 0.78, 0.86), _WetState.w);

                    // Vernis : par plaques, les aretes accrochent le ciel et de courts tirets glissent sur les dalles
                    float3 sky = lerp(float3(0.34, 0.42, 0.66), float3(0.62, 0.17, 0.24), _WetState.w);
                    float gloss = smoothstep(0.38, 0.70, wetNoise(w * 0.42 + float2(_WetState.z * 0.03, 0.0)));
                    float row = floor(w.y * WET_PPU * 0.5);
                    float cell = floor(w.x * WET_PPU / 9.0 + wetHash(float2(row, 3.0)) * 7.0);
                    float seed = wetHash(float2(cell, row));
                    float blink = 0.5 + 0.5 * sin(_WetState.z * (0.8 + seed * 2.4) + seed * 40.0);
                    float dash = step(0.955 - 0.05 * gloss, seed) * face * (0.35 + 0.65 * blink);

                    // Lumieres : pleines sur la pierre, presque rien dans les joints, plus vives sur les aretes
                    float3 glow;
                    float3 light = WetReflect(w, 0.0, glow) * (0.10 + 0.90 * face) * (1.0 + 0.55 * bevel);
                    soaked += sky * (bevel * (0.16 + 0.34 * gloss) + dash * (0.12 + 0.22 * gloss));
                    float warmDash = step(0.90, seed) * face * (0.4 + 0.6 * blink);
                    float3 lit = lerp(soaked, dot(soaked, float3(0.30, 0.59, 0.11)) * glow / max(max(glow.r, max(glow.g, glow.b)), 0.001), 0.6);
                    soaked = lerp(soaked, lit, saturate(max(glow.r, glow.g) * 1.2) * max(bevel, warmDash));
                    soaked += glow * (bevel * 0.62 + warmDash * 0.40 + face * 0.05);
                    // Chaque dalle, plus ou moins claire dans l'image, renvoie un peu plus ou moins
                    light *= 0.72 + 2.2 * saturate(lum - _Levels.y);
                    // La pierre violette prend la teinte de la lumiere, sinon l'or vire au saumon
                    float power = max(light.r, max(light.g, light.b));
                    float3 hue = light / max(power, 0.001);
                    soaked = lerp(soaked, dot(soaked, float3(0.30, 0.59, 0.11)) * hue, saturate(power * 1.6) * 0.85);
                    soaked += light * (1.0 - soaked * 0.6);

                    g = lerp(g * lerp(1.0, 0.86, wet), lerp(g, soaked, wet), stone);
                }

                g = ApplyRelief(g, IN.texcoord, IN.world); // apres les joints et les aretes, lus dans l'image d'origine
                c.rgb = WetFromGamma(saturate(g));
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}

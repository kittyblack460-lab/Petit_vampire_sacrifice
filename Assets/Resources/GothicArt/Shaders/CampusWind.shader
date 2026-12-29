// Vent de la map v2 : deplace, pixel par pixel, les parties souples d'une image Blender (feuilles, tissu, ampoules).
// _WindTex (<asset>_vent.png) : R = force, debordee autour du feuillage ; V = pixel souple. Le tronc et les mats ne bougent pas.
Shader "Hidden/CrimsonCampus/Wind"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _WindTex ("Wind Map", 2D) = "black" {}
        _Amp ("Amplitude in pixels", Vector) = (3, 1, 0, 0)
        _Clump ("Clump size in pixels", Vector) = (16, 16, 0, 0)
        _Speed ("Flutter speed", Float) = 1.6
        _Lag ("Delay along the branch", Float) = 0
        _Ppu ("Pixels per unit", Float) = 37.5
        _Cell ("Cell width of a plant that bends underfoot, 0 = never", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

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
            float4 _MainTex_TexelSize;
            sampler2D _WindTex;
            float4 _Amp;
            float4 _Clump;
            float _Speed;
            float _Lag;
            float _Ppu;
            float _Cell;
            float4 _CampusWind; // x = temps du vent, y = puissance, z = sens (-1 = vers la gauche)

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.world = mul(unity_ObjectToWorld, IN.vertex).xy;
                OUT.color = IN.color;
                return OUT;
            }

            float hash(float2 p)
            {
                p = frac(p * float2(0.1031, 0.1130));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = p - i;
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x),
                            lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }

            // Meme formule que CampusWind.GustAt : une rafale traverse le campus, puis ca se calme
            float gustAt(float2 w, float t, float dir)
            {
                float a = sin(dir * w.x * 0.13 + w.y * 0.05 - t * 0.85);
                float b = sin(dir * w.x * 0.05 - w.y * 0.03 - t * 0.37 + 1.3);
                return saturate(0.42 + 0.36 * a + 0.30 * b);
            }

            #define FOOT 7.0     // pied de la plante au-dessus du bas de la case, comme EnvArtV2.FootPx
            #define STEM 26.0    // hauteur d'une grande touffe
            #define LEAN 13.0    // recul du bout quand elle est couchee

            // Herbe couchee sous un pas. pose = couleur du renderer : 1 - rouge = a droite, 1 - vert = a gauche, 1 - bleu = ecrasee.
            // Cherche de quel pixel dresse vient ce pixel ; faux s'il vient d'une autre case.
            bool layDown(float3 pose, inout float2 uv, inout float2 world)
            {
                float2 size = _MainTex_TexelSize.zw;
                float2 px = floor(uv * size) + 0.5;
                float2 foot = float2((floor(px.x / _Cell) + 0.5) * _Cell, FOOT);
                float2 p = px - foot;
                float bend = pose.y - pose.x;
                float flatness = 1.0 - pose.z;
                float h = p.y > 0.0 ? p.y / (1.0 - 0.58 * flatness) : p.y;
                float x = (p.x - bend * LEAN * pow(saturate(h / STEM), 1.25)) / (1.0 + 0.22 * flatness);
                float2 src = foot + float2(floor(x) + 0.5, floor(h) + 0.5);
                world += (src - px) / _Ppu;
                uv = src / size;
                return abs(src.x - foot.x) < _Cell * 0.5 && src.y > 0.0 && src.y < size.y;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float calm = 1.0;
                if (_Cell > 0.0)
                {
                    float3 pose = IN.color.rgb;
                    IN.color.rgb = 1.0;
                    if (pose.x + pose.y + pose.z < 2.99)
                    {
                        if (!layDown(pose, IN.texcoord, IN.world)) return 0;
                        calm = saturate(pose.z); // couchee, elle ne prend plus le vent
                    }
                }
                fixed4 here = tex2D(_MainTex, IN.texcoord);
                fixed2 map = tex2D(_WindTex, IN.texcoord).rg;
                if (map.r > 0.004)
                {
                    // Position au centre du pixel dessine : tout le pixel bouge d'un bloc
                    float2 off = frac(IN.texcoord * _MainTex_TexelSize.zw) - 0.5;
                    float2 w = IN.world - off / _Ppu;
                    float t = _CampusWind.x;
                    float gust = gustAt(w, t, _CampusWind.z);
                    float phase = noise(w * _Ppu / _Clump.xy) * 5.0 - _Lag * map.r - _CampusWind.z * w.x * 0.35;
                    float swing = sin(t * _Speed + phase);
                    float flutter = sin(t * _Speed * 2.3 + phase * 1.7);

                    float2 d;
                    d.x = _CampusWind.z * gust * 0.55 + swing * (0.22 + 0.34 * gust) + flutter * 0.16 * gust;
                    d.y = (flutter * 0.6 + swing * 0.4) * (0.25 + 0.75 * gust);
                    d = clamp(d * _Amp.xy * map.r * _CampusWind.y * calm, -10.0, 10.0);
                    d = floor(d + 0.5);

                    float2 from = IN.texcoord - d * _MainTex_TexelSize.xy;
                    // Le pixel vient d'une feuille, ou une feuille vient de quitter cette place
                    if (tex2D(_WindTex, from).g > 0.5 || map.g > 0.5)
                        here = tex2D(_MainTex, from);
                }
                here *= IN.color;
                here.rgb *= here.a;
                return here;
            }
            ENDCG
        }
    }
}

// Spirale de l'Onde Hypnotique : dessinee directement sur une grille de 37,5 pixels par unite,
// donc aussi nette au bord de la portee (16 unites et plus) que sous les pieds du vampire.
Shader "Hidden/CrimsonCampus/HypnoSpiral"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Dark ("Contour", Color) = (0.16, 0.04, 0.37, 1)
        _Inner ("Violet", Color) = (0.49, 0.13, 0.88, 1)
        _Outer ("Magenta", Color) = (0.83, 0.12, 0.84, 1)
        _Edge ("Liseret", Color) = (1, 0.76, 0.98, 1)
        _Center ("Centre", Vector) = (0, 0, 0, 0)
        _Radius ("Portee", Float) = 16
        _Tip ("Avancee des bras 0-1", Float) = 1
        _Rot ("Rotation", Float) = 0
        _Dissolve ("Dissolution 0-1", Float) = 0
        _RingAlpha ("Cercle de portee", Float) = 0
        _Opacity ("Opacite", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }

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

            #define PPU 37.5
            #define ARMS 2.0
            #define TWO_PI 6.2831853
            // Ecart entre deux bras : 1,1 unite au centre, plus large vers le bord
            #define PITCH_A 1.10
            #define PITCH_B 0.09

            struct appdata_t { float4 vertex : POSITION; };
            struct v2f { float4 vertex : SV_POSITION; float2 world : TEXCOORD0; };

            fixed4 _Dark, _Inner, _Outer, _Edge;
            float4 _Center;
            float _Radius, _Tip, _Rot, _Dissolve, _RingAlpha, _Opacity;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.world = mul(unity_ObjectToWorld, IN.vertex).xy;
                return OUT;
            }

            float BandOf(float r)
            {
                return (sqrt(PITCH_A * PITCH_A + 4.0 * PITCH_B * r) - PITCH_A) / (2.0 * PITCH_B);
            }

            float4 frag(v2f IN) : SV_Target
            {
                const float px = 1.0 / PPU;
                float2 cell = floor((IN.world - _Center.xy) * PPU);
                float2 p = (cell + 0.5) * px;
                float r = length(p);
                clip(_Radius - r);

                // Cercle fin a la vraie portee : trait clair borde de violet, avec des crans
                float fromEdge = (_Radius - r) * PPU;
                float ang = atan2(p.y, p.x);
                float4 ring = float4(0, 0, 0, 0);
                if (fromEdge < 5.0)
                    ring = fromEdge < 1.5 || fromEdge > 3.5 ? float4(_Dark.rgb, 0.60) : float4(_Edge.rgb, 0.90);
                else if (fromEdge < 13.0 && frac((ang + _Rot * 0.25) / TWO_PI * 48.0) < 0.10)
                    ring = float4(_Outer.rgb, 0.80);
                ring.a *= _RingAlpha;

                float band = BandOf(r);
                float pitch = PITCH_A + 2.0 * PITCH_B * band;
                float phase = band - ARMS * (ang - _Rot) / TWO_PI;
                float off = phase - round(phase);
                float along = band - off; // position le long du bras : il se deroule en ruban jusqu'a la pointe
                float tip = _Tip * (BandOf(_Radius) + 1.3);
                float taper = pow(saturate((tip - along) / 1.3), 0.7) * saturate(along);

                float gone = saturate(_Dissolve * 2.0 - r / _Radius);
                float halfW = 0.17 * pitch * taper * (1.0 - gone);
                // Bords ronges par petits paquets de 2 pixels pendant la dissolution
                float2 chunk = floor(cell * 0.5);
                float noise = frac(sin(dot(chunk, float2(12.9898, 78.233))) * 43758.5453);
                halfW *= 1.0 - noise * saturate(gone * 2.4);

                float d = off * pitch;
                float ad = abs(d);
                float4 col = float4(0, 0, 0, 0);
                if (halfW > px * 1.2 && ad < halfW + px * 1.6)
                {
                    col = float4(_Dark.rgb, 0.55);
                    if (ad < halfW)
                    {
                        float q = d / halfW;
                        float checker = frac((cell.x + cell.y) * 0.5) < 0.25 ? 1.0 : 0.0;
                        float outer = q > 0.15 || (q > -0.25 && checker > 0.5) ? 1.0 : 0.0;
                        col = lerp(float4(_Inner.rgb, 0.40), float4(_Outer.rgb, 0.46), outer);
                        if (d > halfW - px * 2.4 && halfW > px * 4.0) col = float4(_Edge.rgb, 0.78);
                    }
                    col.a *= 1.0 - gone * 0.35;
                }

                col = ring.a > 0.01 ? ring : col;
                col.a *= _Opacity;
                clip(col.a - 0.004);
                return col;
            }
            ENDCG
        }
    }
}

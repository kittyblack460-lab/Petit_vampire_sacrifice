// Anneau dessine en vrais pixels (37,5 par unite) quelle que soit sa taille : bord net, puis trame qui s'eclaircit vers l'interieur.
Shader "Hidden/CrimsonCampus/PixelRing"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Edge ("Edge", Color) = (0.63, 0.07, 0.25, 1)
        _Main ("Main", Color) = (1, 0.36, 0.52, 1)
        _Core ("Core", Color) = (1, 0.88, 0.92, 1)
        _Trail ("Trail", Color) = (0.96, 0.30, 0.48, 1)
        _Size ("Quad size (texels)", Float) = 64
        _Radius ("Outer radius (texels)", Float) = 24
        _TrailLen ("Trail length (texels)", Float) = 16
        _Dissolve ("Dissolve", Range(0, 1)) = 0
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

            fixed4 _Edge, _Main, _Core, _Trail;
            float _Size, _Radius, _TrailLen, _Dissolve;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.texcoord;
                OUT.color = IN.color;
                return OUT;
            }

            // Trame reguliere 4 x 4, valeurs de 0 a 15/16
            float bayer2(float2 a) { a = floor(a); return frac(a.x * 0.5 + a.y * a.y * 0.75); }
            float bayer4(float2 a) { return bayer2(a * 0.5) * 0.25 + bayer2(a); }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 cell = floor((IN.uv - 0.5) * _Size);
                float inside = _Radius - length(cell + 0.5); // 0 au bord exterieur, augmente vers le centre
                clip(inside);
                float order = bayer4(cell + 4096.0) + 0.03;
                clip(order - _Dissolve);

                fixed4 col;
                if (inside < 1.0) col = _Edge;
                else if (inside < 3.0) col = _Main;
                else if (inside < 4.6) col = _Core;
                else if (inside < 5.6) col = _Main;
                else
                {
                    float fade = saturate(1.0 - (inside - 5.6) / max(1.0, _TrailLen));
                    clip(fade * fade * 0.55 - order);
                    col = _Trail;
                }
                col.a *= IN.color.a;
                return col;
            }
            ENDCG
        }
    }
}

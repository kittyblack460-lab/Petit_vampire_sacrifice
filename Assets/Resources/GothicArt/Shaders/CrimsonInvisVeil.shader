// Invisibilite : la part du vampire qui a encore sa couleur pendant la metamorphose.
// Le reste est dessine par CrimsonInvisGlass ; meme niveau de liquide, dans la meme grille de pixels.
Shader "Hidden/CrimsonCampus/InvisVeil"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _PxMap ("Uv To Source Pixels", Vector) = (64, 64, 0, 0)
        _Fill ("Colour Level, Empty Level, Bottom, Warning", Vector) = (0, -1, 0, 0)
        _Glass ("Pad, Ppu, Side, Time", Vector) = (0, 37.5, 1, 0)
        _Plain ("No Glass Available", Float) = 0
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
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _PxMap, _Fill, _Glass;
            float _Plain;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = IN.texcoord;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 tex = tex2D(_MainTex, IN.texcoord) * IN.color;
                float2 cell = floor(IN.texcoord * _PxMap.xy + _PxMap.zw + 0.001);
                float t = _Glass.w;
                float h = cell.y - _Fill.z - sin(cell.x * 0.23 + t * 9.0) * 1.3 - sin(cell.x * 0.41 - t * 6.0) * 0.7;
                float fill = saturate((h - _Fill.y) / (_Fill.x - _Fill.y));
                float solid = step(0.999, fill);
                // Image illisible (pas de carte de verre) : simple corps tres pale
                half3 pale = lerp(tex.rgb, half3(0.70, 0.95, 1.0), 0.35);
                return half4(lerp(pale, tex.rgb, solid), tex.a * lerp(_Plain * 0.30, 1.0, solid));
            }
            ENDCG
        }
    }
}

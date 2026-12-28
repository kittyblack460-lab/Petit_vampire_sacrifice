Shader "Hidden/CrimsonCampus/TimeGold"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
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
            float4 _MainTex_ST;
            fixed4 _Color;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = TRANSFORM_TEX(IN.texcoord, _MainTex);
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 tex = tex2D(_MainTex, IN.texcoord);
                // Shading kept, hue replaced by a gold ramp : dark sprites still read as gold
                half lum = pow(saturate(max(tex.r, max(tex.g, tex.b))), 0.55);
                half3 dark = half3(0.075, 0.026, 0.006);
                half3 mid = half3(0.72, 0.36, 0.035);
                half3 light = half3(1.0, 0.86, 0.42);
                half3 gold = lum < 0.5 ? lerp(dark, mid, lum * 2.0) : lerp(mid, light, lum * 2.0 - 1.0);
                // Opaque body only : the soft ground shadow keeps its own look
                return half4(gold, step(0.72, tex.a) * IN.color.a);
            }
            ENDCG
        }
    }
}

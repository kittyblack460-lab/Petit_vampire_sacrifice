Shader "Hidden/CrimsonCampus/EnemyRim"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _HdrIntensity ("HDR Intensity", Range(0.5, 2.5)) = 1.05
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
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            float _HdrIntensity;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.texcoord = TRANSFORM_TEX(IN.texcoord, _MainTex);
                OUT.color = IN.color * _Color;
                return OUT;
            }

            half SampleBody(float2 uv)
            {
                half inBounds = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
                half a = tex2D(_MainTex, saturate(uv)).a;
                // Ignore soft ground shadow (alpha <= 0.55) so only the opaque body silhouette is rimmed
                return step(0.72, a) * inBounds;
            }

            half4 frag(v2f IN) : SV_Target
            {
                float2 uv = IN.texcoord;
                half centerBody = SampleBody(uv);
                if (centerBody > 0.5)
                    return half4(0.0, 0.0, 0.0, 0.0);

                float2 t = _MainTex_TexelSize.xy;

                half c1 = max(
                    max(SampleBody(uv + float2( t.x, 0.0)), SampleBody(uv + float2(-t.x, 0.0))),
                    max(SampleBody(uv + float2( 0.0, t.y)), SampleBody(uv + float2( 0.0, -t.y))));

                half d1 = max(
                    max(SampleBody(uv + float2( t.x,  t.y)), SampleBody(uv + float2(-t.x,  t.y))),
                    max(SampleBody(uv + float2( t.x, -t.y)), SampleBody(uv + float2(-t.x, -t.y))));

                half c2 = max(
                    max(SampleBody(uv + float2( 2.0 * t.x, 0.0)), SampleBody(uv + float2(-2.0 * t.x, 0.0))),
                    max(SampleBody(uv + float2( 0.0, 2.0 * t.y)), SampleBody(uv + float2( 0.0, -2.0 * t.y))));

                half rim = max(max(c1, d1 * 0.76), c2 * 0.36);
                if (rim <= 0.001)
                    return half4(0.0, 0.0, 0.0, 0.0);

                half4 outCol;
                outCol.rgb = IN.color.rgb * _HdrIntensity;
                outCol.a = saturate(rim * IN.color.a);
                return outCol;
            }
            ENDCG
        }
    }
}

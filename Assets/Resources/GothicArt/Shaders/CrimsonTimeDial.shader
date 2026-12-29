// Cadran du Temps Ralenti : toutes les pieces s'ouvrent et se referment ensemble le long du meme cercle, en vrais pixels
Shader "Hidden/CrimsonCampus/TimeDial"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Dial ("Center x, y, open radius (px)", Vector) = (0, 0, 999, 0)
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
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 px : TEXCOORD1; };

            sampler2D _MainTex;
            float4 _Dial;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.texcoord;
                OUT.color = IN.color;
                OUT.px = (mul(unity_ObjectToWorld, IN.vertex).xy - _Dial.xy) * 37.5;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 c = tex2D(_MainTex, IN.uv);
                float inside = _Dial.z - length(floor(IN.px) + 0.5);
                clip(min(inside, c.a - 0.004));
                float hot = step(inside, 7.0) * step(0.9, c.a) * step(_Dial.z, 145.0);
                c.rgb = lerp(c.rgb, half3(1.0, 0.86, 0.48), hot * 0.8);
                return c * IN.color;
            }
            ENDCG
        }
    }
}

// Reflet d'un personnage : son image retournee, tremblante et bleutee, dessinee seulement la ou le stencil dit "eau".
Shader "Hidden/CrimsonCampus/WetActor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        ColorMask RGB
        Stencil { Ref 64 Comp Equal }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "CampusWet.cginc"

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
                float shift = floor(WetWobble(IN.world) * 14.0 + 0.5);
                float4 c = tex2D(_MainTex, IN.texcoord + float2(shift * _MainTex_TexelSize.x, 0.0));
                float3 g = WetToGamma(c.rgb);
                float3 water = lerp(float3(0.56, 0.66, 0.95), float3(1.00, 0.42, 0.48), _WetState.w);
                c.rgb = WetFromGamma(saturate(g * water));
                c.a *= IN.color.a;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}

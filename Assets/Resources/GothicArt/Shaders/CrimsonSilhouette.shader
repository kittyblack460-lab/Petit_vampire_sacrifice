// Silhouette d'une seule teinte (couleur du SpriteRenderer) pendant le court noir du sacrifice.
// _Detail : part du dessin d'origine gardee en clair et sombre, 0 = aplat.
Shader "Hidden/CrimsonCampus/Silhouette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Detail ("Detail", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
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

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;
            float _Detail;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(IN.vertex);
                OUT.uv = IN.texcoord;
                OUT.color = IN.color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                fixed4 t = tex2D(_MainTex, IN.uv);
                float light = saturate(max(t.r, max(t.g, t.b)) * 1.9 - 0.15);
                return fixed4(IN.color.rgb * lerp(1.0, light, _Detail), t.a * IN.color.a);
            }
            ENDCG
        }
    }
}

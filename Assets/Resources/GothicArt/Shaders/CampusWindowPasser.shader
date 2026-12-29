Shader "Hidden/CrimsonCampus/CampusWindowPasser"
{
    // Quelqu'un passe derriere les fenetres : silhouette sombre, visible seulement a travers les vitres allumees
    // du calque <batiment>_lumiere. Positions en pixels du calque, comme CampusWindowLight.
    Properties
    {
        _MainTex ("Window Light Layer", 2D) = "black" {}
        _WalkTex ("Silhouettes", 2D) = "black" {}
        _WalkFrame ("Silhouette Frame UV (offset, size)", Vector) = (0, 0, 1, 1)
        _WalkSize ("Silhouette Size In Texels", Vector) = (40, 76, 0, 0)
        _Walker ("Feet X, Floor Y, Side, Visible", Vector) = (0, 0, 1, 0)
        _Strength ("Strength", Float) = 1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;  // position monde
                float2 local  : TEXCOORD0; // pixel du calque
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 local  : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            sampler2D _WalkTex;
            float4 _WalkFrame;
            float4 _WalkSize;
            float4 _Walker;
            half _Strength;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = mul(UNITY_MATRIX_VP, float4(IN.vertex.xy, 0.0, 1.0));
                OUT.local = IN.local;
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                float2 px = floor(IN.local) + 0.5;
                float2 p = px - _Walker.xy;
                p.x = p.x * _Walker.z / _WalkSize.x + 0.5;
                p.y /= _WalkSize.y;
                half inside = step(0.0, p.x) * step(p.x, 1.0) * step(0.0, p.y) * step(p.y, 1.0);
                half body = tex2D(_WalkTex, _WalkFrame.xy + saturate(p) * _WalkFrame.zw).a * inside;
                half pane = step(0.5, tex2D(_MainTex, px * _MainTex_TexelSize.xy).a);
                half3 ink = half3(0.110, 0.047, 0.063); // comme les silhouettes peintes dans la facade
                #ifndef UNITY_COLORSPACE_GAMMA
                ink = GammaToLinearSpace(ink);
                #endif
                return half4(ink, body * pane * _Strength);
            }
            ENDCG
        }
    }
    Fallback Off
}

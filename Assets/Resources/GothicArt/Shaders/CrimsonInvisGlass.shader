// Invisibilite : silhouette de verre qui refracte le decor deja dessine derriere elle.
// GrabPass nomme : une seule capture par image, partagee par le corps et les ondulations de l'air.
Shader "Hidden/CrimsonCampus/InvisGlass"
{
    Properties
    {
        [PerRendererData] _MainTex ("Glass Map", 2D) = "black" {}
        _SrcTex ("Drawing", 2D) = "black" {}
        _Memory ("Memory Of The Drawing", Float) = 0.16
        _Rim ("Rim", Float) = 0.92
        _Lift ("Inner Light", Float) = 0.11
        _Bend ("Refraction", Float) = 1
        _Air ("Is Air Ripple", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        GrabPass { "_CrimsonInvisGrab" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "CrimsonInvisGlass.cginc"
            float _Air;
            float4 frag(v2f IN) : SV_Target
            {
                if (_Air > 0.5) return AirRipple(IN);
                return GlassBody(IN);
            }
            ENDCG
        }
    }
}

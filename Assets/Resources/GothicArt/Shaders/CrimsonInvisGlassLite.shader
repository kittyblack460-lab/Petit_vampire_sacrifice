// Invisibilite, version legere : meme verre, meme lisere, mais sans capture d'ecran ni refraction.
// Pour le web, les effets reduits et les cartes graphiques qui refusent CrimsonInvisGlass.
Shader "Hidden/CrimsonCampus/InvisGlassLite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Glass Map", 2D) = "black" {}
        _SrcTex ("Drawing", 2D) = "black" {}
        _Memory ("Memory Of The Drawing", Float) = 0.16
        _Rim ("Rim", Float) = 0.92
        _Lift ("Inner Light", Float) = 0.11
        _Bend ("Refraction", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #define INVIS_NO_GRAB
            #include "CrimsonInvisGlass.cginc"
            float4 frag(v2f IN) : SV_Target { return GlassBody(IN); }
            ENDCG
        }
    }
}

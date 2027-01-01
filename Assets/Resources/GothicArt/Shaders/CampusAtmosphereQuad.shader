Shader "Hidden/CrimsonCampus/CampusAtmosphereQuad"
{
    // Effets d'ambiance de la map v2 dessines en un seul mesh par image (rayons de lune, pluie, eclaboussures...).
    // _Screen 0 : transparence normale. _Screen 1 : ecran (image + lumiere x (1 - image)), ne brule jamais.
    // Les couleurs des sommets sont en sRGB, comme celles d'un SpriteRenderer.
    Properties
    {
        _MainTex ("Sheet", 2D) = "white" {}
        _Screen ("0 = alpha, 1 = screen", Float) = 0
        _Gamma ("Screen Exponent (1 Gamma, 1.6 Linear)", Float) = 1
        [HideInInspector] _SrcBlend ("Src", Float) = 5
        [HideInInspector] _DstBlend ("Dst", Float) = 10
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend [_SrcBlend] [_DstBlend]
        ColorMask RGB

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION; // position monde
                float2 uv     : TEXCOORD0;
                fixed4 color  : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv     : TEXCOORD0;
                half4 color   : TEXCOORD1;
            };

            sampler2D _MainTex;
            half _Screen;
            half _Gamma;

            v2f vert(appdata_t IN)
            {
                v2f OUT;
                OUT.vertex = mul(UNITY_MATRIX_VP, float4(IN.vertex.xy, 0.0, 1.0));
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                OUT.color.rgb = lerp(GammaToLinearSpace(IN.color.rgb), IN.color.rgb, _Screen);
                #endif
                return OUT;
            }

            half4 frag(v2f IN) : SV_Target
            {
                half4 tex = tex2D(_MainTex, IN.uv);
                half a = tex.a * IN.color.a;

                #if defined(SHADER_API_MOBILE)
                // La pluie et les eclaboussures sont en transparence simple pour tout le lot.
                if (_Screen < 0.5) return half4(tex.rgb * IN.color.rgb, a);
                #endif
                half3 light = IN.color.rgb * a;
                #if defined(SHADER_API_MOBILE) && defined(UNITY_COLORSPACE_GAMMA)
                light = max(light, half3(0.0001, 0.0001, 0.0001)); // en Gamma, l'exposant vaut 1
                #else
                light = pow(max(light, half3(0.0001, 0.0001, 0.0001)), half3(_Gamma, _Gamma, _Gamma));
                #endif
                // Tramage fixe a l'ecran, nul la ou la lumiere est nulle : pas de bandes dans les degrades
                float2 px = floor(IN.vertex.xy);
                float noise = frac(52.9829189 * frac(dot(px, float2(0.06711056, 0.00583715))));
                light += (noise - 0.5) * 0.004 * saturate(a * 60.0);

                half4 screen = half4(saturate(light), 1.0);
                half4 blend = half4(tex.rgb * IN.color.rgb, a);
                return lerp(blend, screen, _Screen);
            }
            ENDCG
        }
    }
    Fallback Off
}

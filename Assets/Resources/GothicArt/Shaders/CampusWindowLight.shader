Shader "Hidden/CrimsonCampus/CampusWindowLight"
{
    // Carreaux de lumiere couches au sol devant les fenetres allumees de la map v2 (CampusLightLayer.Windows) :
    // forme de la fenetre avec son ogive et ses croisillons, etiree, nette au pied du mur puis floue et fondue au bout.
    // Passe 1 : la matiere du sol est eclaircie (l'herbe et les paves restent visibles). Passe 2 : la couleur chaude.
    // Le passant (_Walker, en pixels de la facade) coupe la lumiere au meme endroit que derriere la vitre.
    Properties
    {
        _WalkTex ("Silhouettes", 2D) = "black" {}
        _WalkFrame ("Silhouette Frame UV (offset, size)", Vector) = (0, 0, 1, 1)
        _WalkSize ("Silhouette Size In Texels", Vector) = (40, 76, 0, 0)
        _Walker ("Feet X, Floor Y, Side, Visible", Vector) = (0, 0, 1, 0)
        _Strength ("Strength", Float) = 1
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    struct appdata_t
    {
        float4 vertex : POSITION;  // position monde
        float4 local  : TEXCOORD0; // x depuis l'axe, distance au mur, penchant, nombre d'arches
        float4 window : TEXCOORD1; // rectangle de la fenetre dans la facade, en pixels
        float4 shape  : TEXCOORD2; // demi-largeur pres du mur, au bout, longueur, debut de l'ogive (0 a 1)
        fixed4 color  : COLOR;
    };

    struct v2f
    {
        float4 vertex : SV_POSITION;
        float4 local  : TEXCOORD0;
        float4 window : TEXCOORD1;
        float4 shape  : TEXCOORD2;
        half4 color   : TEXCOORD3;
    };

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
        OUT.window = IN.window;
        OUT.shape = IN.shape;
        OUT.color = IN.color;
        return OUT;
    }

    half Passer(float2 px)
    {
        float2 p = px - _Walker.xy;
        p.x = p.x * _Walker.z / _WalkSize.x + 0.5;
        p.y /= _WalkSize.y;
        half inside = step(0.0, p.x) * step(p.x, 1.0) * step(0.0, p.y) * step(p.y, 1.0);
        return tex2Dlod(_WalkTex, float4(_WalkFrame.xy + saturate(p) * _WalkFrame.zw, 0, 0)).a * inside * _Walker.w;
    }

    // Une barre sombre : distance a son axe et demi-epaisseur, en pixels
    half Bar(float d, float thick, float soft) { return smoothstep(thick - soft, thick + soft, abs(d)); }

    half Window(v2f IN)
    {
        float y = floor(IN.local.y) + 0.5;                     // pixels du jeu, jamais de sous-pixel
        float x = floor(IN.local.x - y * IN.local.z) + 0.5;
        float t = saturate(y / IN.shape.z);
        float halfWidth = lerp(IN.shape.x, IN.shape.y, t);
        float soft = lerp(0.6, 5.0, t * t);                    // net pres du mur, doux au bout

        // Arches cote a cote : la verriere du cafe en a cinq
        float arches = IN.local.w;
        float cell = halfWidth / arches;
        float ax = x;
        if (arches > 1.5) ax = fmod(x + halfWidth + cell * 20.0, cell * 2.0) - cell;
        float edge = cell - (arches > 1.5 ? 1.5 : 0.0);

        // Bas de la fenetre contre le mur, ogive au bout
        float top = saturate((t - IN.shape.w) / (1.0 - IN.shape.w));
        float side = edge * sqrt(saturate(1.0 - top * top));
        half lit = 1.0 - smoothstep(side - soft, side + soft, abs(ax));
        lit *= step(abs(x), halfWidth + soft);

        float thick = lerp(1.1, 1.9, t);
        lit *= lerp(0.18, 1.0, Bar(ax, thick, soft * 0.7));    // montant
        float tall = step(1.6, IN.window.w / IN.window.z * arches);
        float len = IN.shape.z;
        lit *= lerp(0.18, 1.0, Bar(y - len * 0.60, thick * 1.3, soft));
        lit *= lerp(1.0, lerp(0.18, 1.0, Bar(y - len * 0.30, thick * 1.2, soft * 0.8)), tall);

        if (_Walker.w > 0.5)
        {
            float2 px = IN.window.xy + float2(x / halfWidth * 0.5 + 0.5, t) * IN.window.zw;
            float b = lerp(0.4, 2.2, t);
            half shade = Passer(px) * 0.4 + (Passer(px + float2(b, 0)) + Passer(px - float2(b, 0))
                + Passer(px + float2(0, b)) + Passer(px - float2(0, b))) * 0.15;
            lit *= 1.0 - 0.92 * shade;
        }
        return lit * lerp(1.0, 0.55, t) * (1.0 - smoothstep(0.62, 1.0, t)) * _Strength;
    }
    ENDCG

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        ColorMask RGB

        Pass
        {
            Blend DstColor One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f IN) : SV_Target
            {
                half3 light = IN.color.rgb * Window(IN);
                #ifndef UNITY_COLORSPACE_GAMMA
                light = pow(1.0 + light, 2.2) - 1.0;
                #endif
                return half4(saturate(light), 1.0);
            }
            ENDCG
        }

        Pass
        {
            Blend One OneMinusSrcColor
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(v2f IN) : SV_Target
            {
                half3 light = IN.color.rgb * IN.color.rgb * (Window(IN) * IN.color.a);
                #ifndef UNITY_COLORSPACE_GAMMA
                light = pow(max(light, 0.0001), 1.6); // force percue proche du mode Gamma, comme CampusAtmosphereQuad
                #endif
                return half4(saturate(light), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}

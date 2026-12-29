// Invisibilite : corps de verre et ondulation de l'air. Partage par la version avec refraction (CrimsonInvisGlass)
// et la version legere sans capture d'ecran (CrimsonInvisGlassLite, INVIS_NO_GRAB).
// Tout se calcule case par case dans la grille de pixels du dessin : aucun flou, aucun demi-pixel.
#ifndef CRIMSON_INVIS_GLASS
#define CRIMSON_INVIS_GLASS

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
    float4 color    : COLOR;
    float2 texcoord : TEXCOORD0;
#ifndef INVIS_NO_GRAB
    float2 grab     : TEXCOORD1;
    float4 grabStep : TEXCOORD2; // un pixel du dessin vers la droite (xy) et vers le haut (zw), dans l'image capturee
#endif
};

sampler2D _MainTex;          // carte de verre : normale (rg), distance au bord x16 (b), traits du dessin (a)
sampler2D _SrcTex;           // dessin d'origine
float4 _MainTex_TexelSize;
float4 _SrcMap;              // coin de l'image dans sa planche (xy), 1 / taille de la planche (zw)
float4 _Glass;               // marge de la carte, pixels par unite, sens (1 ou -1), temps
float4 _Turn;                // cos, sin de l'inclinaison
float4 _Fill;                // niveau de la couleur, niveau du vide, bas du corps, avertissement
float _Glint, _Memory, _Rim, _Lift, _Bend;

#ifndef INVIS_NO_GRAB
sampler2D _CrimsonInvisGrab;
float4 _CrimsonInvisGrab_TexelSize;
#endif

v2f vert(appdata_t IN)
{
    v2f OUT;
    OUT.vertex = UnityObjectToClipPos(IN.vertex);
    OUT.texcoord = IN.texcoord;
    OUT.color = IN.color;
#ifndef INVIS_NO_GRAB
    #if UNITY_UV_STARTS_AT_TOP
    float flip = -1.0;
    #else
    float flip = 1.0;
    #endif
    OUT.grab = ComputeGrabScreenPos(OUT.vertex).xy; // camera orthographique : w = 1
    float unit = 0.5 / _Glass.y;
    float4 dx = mul(UNITY_MATRIX_VP, float4(unit, 0, 0, 0));
    float4 dy = mul(UNITY_MATRIX_VP, float4(0, unit, 0, 0));
    OUT.grabStep = float4(dx.x, dx.y * flip, dy.x, dy.y * flip);
#endif
    return OUT;
}

#ifndef INVIS_NO_GRAB
float3 Behind(v2f IN, float2 px)
{
    // Arrondi au pixel d'ecran : le decor deplace reste aussi net que le vrai
    float2 off = IN.grabStep.xy * px.x + IN.grabStep.zw * px.y;
    off = round(off * _CrimsonInvisGrab_TexelSize.zw) * _CrimsonInvisGrab_TexelSize.xy;
    return tex2D(_CrimsonInvisGrab, IN.grab + off).rgb;
}
#endif

// Melange exprime en "part du decor gardee" + "lumiere ajoutee" : valable avec ou sans capture
void Mix(inout float3 keep, inout float3 add, float3 c, float w)
{
    keep *= 1.0 - w;
    add = add * (1.0 - w) + c * w;
}

float4 GlassBody(v2f IN)
{
    float2 cell = floor(IN.texcoord * _MainTex_TexelSize.zw) - _Glass.x;
    float4 map = tex2D(_MainTex, IN.texcoord);
    float4 src = tex2Dlod(_SrcTex, float4((_SrcMap.xy + cell + 0.5) * _SrcMap.zw, 0.0, 0.0));
    float d = map.b * 15.9375;
    float t = _Glass.w;

    // Niveau du liquide : la surface ondule
    float h = cell.y - _Fill.z - sin(cell.x * 0.23 + t * 9.0) * 1.3 - sin(cell.x * 0.41 - t * 6.0) * 0.7;
    float fill = saturate((h - _Fill.y) / (_Fill.x - _Fill.y));
    clip(0.999 - fill);

    float3 keep = 1.0, add = 0.0;
    if (d < 0.03) // hors du corps : seule l'ombre au sol du dessin subsiste, tres legere
    {
        float s = src.a * 0.30 * step(cell.y, _Fill.z + 12.0);
        clip(s - 0.004);
        keep = 1.0 - s;
#ifndef INVIS_NO_GRAB
        return float4(Behind(IN, 0.0) * keep, 1.0);
#else
        return float4(0.0, 0.0, 0.0, s);
#endif
    }

    float2 n = map.rg * 2.0 - 1.0;
    n.x *= _Glass.z;
    n = float2(n.x * _Turn.x - n.y * _Turn.y, n.x * _Turn.y + n.y * _Turn.x);
    float len = saturate(length(n));
    float lit = dot(n / max(len, 0.001), float2(0.707, 0.707)); // lune en haut a droite

    float3 ice = float3(0.80, 0.95, 1.0);
    float3 teal = float3(0.36, 0.74, 0.80);

    // Volume : clair du cote de la lune, plus sombre de l'autre
    Mix(keep, add, teal, _Lift);
    float body = len * smoothstep(0.0, 1.0, abs(lit));
    float bright = floor(saturate(lit) * body * 4.0 + 0.35) / 4.0;
    float dark = floor(saturate(-lit) * body * 4.0 + 0.35) / 4.0;
    Mix(keep, add, ice, bright * 0.20);
    keep *= 1.0 - dark * 0.24;
    add *= 1.0 - dark * 0.24;

    // Souvenir du dessin : les traits (yeux, col, plis) restent, les aplats s'effacent
    float warn = _Fill.w;
    float3 mem = lerp(src.rgb, src.rgb * float3(0.80, 1.02, 1.08) + float3(0.02, 0.06, 0.08), 0.6);
    float pale = smoothstep(0.35, 0.85, dot(src.rgb, float3(0.35, 0.5, 0.15))); // le visage reste une lueur
    float w = _Memory * (0.14 + 0.92 * pale + 2.3 * map.a) + warn * 0.12;
    w = lerp(w, 0.92, floor(fill * 4.0 + 0.4) / 4.0);
    Mix(keep, add, mem, saturate(w));

    // Reflet qui glisse : une lame, puis un filet
    float g = cell.x + cell.y * 0.62 + sin(cell.y * 0.21 + t * 1.3) * 2.6 - _Glint;
    float blade = 0.6 + 2.2 * saturate(0.5 + 0.5 * sin(cell.y * 0.17 + 1.0)); // lame inegale, comme sur du verre souffle
    float glint = step(abs(g), blade) + step(abs(g + 6.5), 0.6) * 0.55;
    Mix(keep, add, ice, saturate(glint) * 0.27 * step(2.6, d));

    // Lisere vivant : epais et clair cote lune, il s'eteint cote ombre
    float wave = sin(cell.x * 0.19 + cell.y * 0.31 - t * 2.3) + 0.6 * sin(cell.y * 0.47 - cell.x * 0.12 + t * 1.6);
    float side = smoothstep(-0.55, 0.75, lit + wave * 0.16);
    float width = side * (1.7 + 0.95 * wave) + 0.25;
    float rim = step(d, width);
    float core = step(d, max(1.6, width - 0.9)) * rim * smoothstep(-0.9, 0.5, wave + lit * 0.6);
    float3 line3 = lerp(float3(0.46, 0.80, 0.90), float3(0.93, 1.0, 1.0), saturate(side * core + warn * 0.7));
    float rimA = rim * lerp(0.42, 1.0, core) * lerp(0.35, 1.0, side);
    float trace = step(d, 1.6) * (1.0 - rim);
    keep *= 1.0 - trace * 0.30;
    add = add * (1.0 - trace * 0.30) + teal * trace * (0.15 + warn * 0.45);
    Mix(keep, add, line3, saturate(rimA * (_Rim + warn * 0.3)));

    // Surface du liquide pendant la metamorphose
    float surf = step(abs(h - _Fill.x), 1.0) + step(abs(h - _Fill.y), 0.6) * 0.5;
    Mix(keep, add, float3(0.90, 1.0, 1.0), saturate(surf) * 0.9);

#ifndef INVIS_NO_GRAB
    // Refraction : 1 a 3 pixels, plus forte pres des bords, plus une houle lente
    float2 off = -n * (0.5 + 2.7 * len) * _Bend;
    off.x += sin(cell.y * 0.24 + t * 1.7) * 0.95 + sin(cell.y * 0.11 - t * 1.1) * 0.5;
    off.y += sin(cell.x * 0.21 - t * 1.4) * 0.7;
    off = clamp(round(off), -3.0, 3.0);
    return float4(Behind(IN, off) * keep + add, 1.0) ;
#else
    return float4(add, 1.0 - dot(keep, 0.3333));
#endif
}

#ifndef INVIS_NO_GRAB
// Air qui ondule derriere le vampire : age (r), force (g), graine (b)
float4 AirRipple(v2f IN)
{
    float2 cell = floor(IN.texcoord * _MainTex_TexelSize.zw) + 0.5;
    float2 p = cell - _MainTex_TexelSize.zw * 0.5;
    float age = IN.color.r;
    // Un voile d'air chaud, en hauteur : des vagues horizontales qui glissent vers le haut et s'eteignent par les bords
    float r = length(p * float2(1.0, 0.72)) / (10.0 + age * 5.0);
    float force = saturate(1.35 * (1.0 - r * r)) * IN.color.g * (1.0 - age * age);
    float phase = cell.y * 0.62 - age * 9.0 + IN.color.b * 6.28;
    float swell = sin(phase + sin(cell.x * 0.24 + IN.color.b * 9.0) * 1.2);
    float2 off = round(float2(swell * 3.0, cos(phase * 0.7) * 1.2) * force);
    clip(abs(off.x) + abs(off.y) - 0.5);
    float3 c = Behind(IN, off);
    c += float3(0.035, 0.06, 0.07) * step(0.62, swell * force);
    return float4(c, 1.0);
}
#endif

#endif

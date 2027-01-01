// Pave mouille de la map : fonctions partagees par le sol, les flaques et les reflets des personnages.
// Toutes les couleurs sont manipulees en sRGB, que le projet soit en Gamma ou en Linear.
#ifndef CAMPUS_WET_INCLUDED
#define CAMPUS_WET_INCLUDED

#define WET_SOURCES 16
#define WET_PPU 37.5

float4 _WetState;              // x sol mouille, y force des reflets, z temps, w pluie de sang
float4 _WetRain;               // x pluie qui tombe, y nombre de sources, z remplissage des flaques, w image refletee (0 ou 1)
float4 _WetSrcA[WET_SOURCES];  // x centre, y haut de la trainee, z demi-largeur, w longueur
float4 _WetSrcB[WET_SOURCES];  // rgb couleur x force, w place du coeur de 0 a 1
sampler2D _WetImage;           // image refletee dans tout le sol (lune geante)
float4 _WetImageRect;          // centre xy, demi-taille zw
float4 _WetImageUv;            // u min, v min, largeur, hauteur
float4 _WetImageColor;

float3 WetToGamma(float3 c)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return c;
#else
    return LinearToGammaSpace(c);
#endif
}

float3 WetFromGamma(float3 c)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return c;
#else
    return GammaToLinearSpace(c);
#endif
}

float wetHash(float2 p)
{
    p = frac(p * float2(0.1031, 0.1130));
    p += dot(p, p.yx + 33.33);
    return frac((p.x + p.y) * p.x);
}

float wetNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(wetHash(i), wetHash(i + float2(1, 0)), f.x),
                lerp(wetHash(i + float2(0, 1)), wetHash(i + 1), f.x), f.y);
}

// Decalage horizontal d'une rangee de deux pixels : l'image tremble par bandes, plus fort sous les gouttes
float WetWobble(float2 w)
{
    float row = floor(w.y * WET_PPU * 0.5);
    float n = wetNoise(float2(row * 0.33, _WetState.z * 2.1)) - 0.5;
    return n * lerp(0.10, 0.26, _WetRain.x);
}

// Somme des trainees de lumiere en un point du sol. still = 1 dans une flaque : trainee plus pleine.
// glow : lumiere recue autour du pied des sources, pour teinter les aretes et les tirets proches
float3 WetReflect(float2 w, float still, out float3 glow)
{
    float3 sum = 0;
    glow = 0;
    #if defined(SHADER_API_MOBILE) || defined(CAMPUS_MOBILE_RELIEF)
    // Au debut et a la fin d'une averse, les deux sorties sont nulles.
    UNITY_BRANCH
    if (_WetState.y <= 0.0 || (_WetRain.y < 0.5 && _WetRain.w < 0.5)) return sum;
    #endif
    float row = floor(w.y * WET_PPU * 0.5);
    float time = _WetState.z;
    #if defined(SHADER_API_MOBILE) || defined(CAMPUS_MOBILE_RELIEF)
    // Les aretes recoivent la couleur des lampes meme loin des trainees. Seules
    // les trainees ont besoin des huit hachages de l'ondulation et du decoupage.
    float wob = 0.0;
    float ragged = 0.0;
    bool sampledRow = false;
    #else
    float wob = WetWobble(w);
    float ragged = wetNoise(float2(row * 0.83, time * 1.7 + 40.0));
    #endif
    int count = (int)_WetRain.y;

    [loop]
    for (int i = 0; i < WET_SOURCES; i++)
    {
        if (i >= count) break;
        float4 a = _WetSrcA[i];
        float2 away = (w - float2(a.x, a.y - 0.4)) * float2(1.0, 1.25);
        float warm = saturate(1.0 - dot(away, away) / 15.0);
        glow += _WetSrcB[i].rgb * warm * warm;

        float t = (a.y - w.y) / a.w;
        float reach = a.z * 3.2 + 0.2;
        if (t <= 0.0 || t >= 1.0 || abs(w.x - a.x) > reach) continue;

        #if defined(SHADER_API_MOBILE) || defined(CAMPUS_MOBILE_RELIEF)
        UNITY_BRANCH
        if (!sampledRow)
        {
            wob = WetWobble(w);
            ragged = wetNoise(float2(row * 0.83, time * 1.7 + 40.0));
            sampledRow = true;
        }
        #endif
        float4 b = _WetSrcB[i];
        float dx = abs(w.x - a.x + wob * (0.35 + t));
        float hw = a.z * (0.60 + 0.65 * t) * (0.50 + 0.90 * ragged);
        float shape = dx < hw ? 1.0 : (dx < hw * 1.6 + 0.03 ? 0.46 : (dx < hw * 2.3 + 0.06 ? 0.17 : 0.0));
        #if defined(SHADER_API_MOBILE) || defined(CAMPUS_MOBILE_RELIEF)
        if (shape == 0.0) continue;
        #endif

        float along = t < b.w ? smoothstep(0.0, b.w, t) * 0.55 + 0.45 : 1.0 - smoothstep(b.w, 1.0, t);
        along *= smoothstep(0.0, 0.05, t);
        // Plus loin de la source, des rangees entieres manquent : la trainee se defait en tirets
        float gap = wetNoise(float2(row * 0.61 + i * 17.0, time * 0.8));
        float keep = smoothstep(-0.06, 0.06, gap - (0.10 + 0.52 * t) * (1.0 - 0.35 * still));
        sum += b.rgb * (shape * along * lerp(0.14, 1.0, keep));
    }

    if (_WetRain.w > 0.5)
    {
        #if defined(SHADER_API_MOBILE) || defined(CAMPUS_MOBILE_RELIEF)
        if (!sampledRow) wob = WetWobble(w);
        #endif
        float2 q = (w - _WetImageRect.xy + float2(wob * 1.6, 0.0)) / _WetImageRect.zw;
        if (abs(q.x) < 1.0 && abs(q.y) < 1.0)
        {
            float2 uv = _WetImageUv.xy + float2(q.x, -q.y) * 0.5 * _WetImageUv.zw + 0.5 * _WetImageUv.zw;
            float4 m = tex2Dlod(_WetImage, float4(uv, 0, 0));
            float cut = smoothstep(-0.05, 0.05, wetNoise(float2(row * 0.47, time * 0.6 + 90.0)) - 0.30);
            sum += WetToGamma(m.rgb) * m.a * _WetImageColor.rgb * lerp(0.25, 1.0, cut);
        }
    }

    // Lune de Sang : les lumieres virent au rouge ; quelques paliers francs, pas de degrade lisse
    glow = lerp(glow, max(glow.r, glow.g) * float3(1.0, 0.16, 0.24), 0.40 * _WetState.w) * _WetState.y * lerp(1.0, 0.45, _WetState.w);
    float peak = max(sum.r, max(sum.g, sum.b));
    sum = lerp(sum, peak * float3(1.0, 0.16, 0.24), 0.40 * _WetState.w);
    float level = floor(min(peak, 1.2) * 8.0 + 0.5) / 8.0;
    return sum * (level / max(peak, 0.001)) * _WetState.y * lerp(1.0, 0.55, _WetState.w); // Lune de Sang : assez sourd pour ne pas passer pour un danger
}
#endif

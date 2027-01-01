// Relief du sol : la normal map <asset>_relief repond aux lampes de CampusLightLayer (partage par le sol sec et le sol mouille).
// La direction de la lumiere se lit dans la carte des lampes elle-meme : elle monte vers la source, d'autant plus vite qu'on en est loin.
// Aucune liste de lampes : lampadaires, autel et vampire sont dans _ReliefLight ; dash, charme, gel, sacrifice et orbes
// dans _ReliefPower (couleur emise rgb, force a), lue seulement quand un pouvoir est actif.
#ifndef CAMPUS_RELIEF_INCLUDED
#define CAMPUS_RELIEF_INCLUDED

#define RELIEF_PPU 37.5
#define RELIEF_REACH 0.30   // ecart de lecture de la carte, en unites du monde
#define RELIEF_LEAN 1.9     // hauteur des lampes : plus grand = lumiere plus rasante

sampler2D _ReliefMap;
sampler2D_half _ReliefLight;
float4 _ReliefView;  // centre xy, 1 / demi-taille zw
float4 _ReliefState; // x force generale (0 = image d'origine), y eclat des aretes
sampler2D_half _ReliefPower;
float4 _ReliefPowerState; // x 1 si un pouvoir eclaire, y couleur emise sur les aretes, z hauteur de la source

// Couleurs en sRGB. world et uv : position au sol et place dans l'image
float3 ApplyRelief(float3 g, float2 uv, float2 world)
{
    // Repere de l'image dans le monde : juste meme si le sprite est tourne, retourne ou repete
    float2 px = ddx(world), py = ddy(world), ux = ddx(uv), uy = ddy(uv);
    if (_ReliefState.x < 0.001) return g;
    float side = ux.x * uy.y - uy.x * ux.y;
    float2 right = px * uy.y - py * ux.y, up = py * ux.x - px * uy.x;
    right *= sign(side) / max(length(right), 1e-9);
    up *= sign(side) / max(length(up), 1e-9);

    float2 n = (tex2Dlod(_ReliefMap, float4(uv, 0, 0)).rg * 255.0 - 128.0) / 127.0;
    float flatness = sqrt(saturate(1.0 - dot(n, n)));
    n = n.x * right + n.y * up;

    // Sur mobile, une lecture par carte. Les derivees de l'intensite donnent la pente
    // dans les axes de la camera orthographique. px et py la ramenent dans le monde
    // meme quand l'axe vertical est inverse. Garder les coordonnees continues ici.
#ifdef CAMPUS_MOBILE_RELIEF
    float2 w = world;
    float2 stepX = px / max(dot(px, px), 1e-9);
    float2 stepY = py / max(dot(py, py), 1e-9);
#else
    // Un seul eclairage par pixel de l'image : le dessin reste net
    float2 w = (floor(world * RELIEF_PPU) + 0.5) / RELIEF_PPU;
#endif
    float2 at = (w - _ReliefView.xy) * _ReliefView.zw * 0.5 + 0.5;
    float4 lit = tex2Dlod(_ReliefLight, float4(at, 0, 0));
#ifdef CAMPUS_MOBILE_RELIEF
    float2 rise = ddx(lit.a) * stepX + ddy(lit.a) * stepY;
#else
    float2 e = RELIEF_REACH * _ReliefView.zw * 0.5;
    float2 rise = float2(
        tex2Dlod(_ReliefLight, float4(at + float2(e.x, 0), 0, 0)).a - tex2Dlod(_ReliefLight, float4(at - float2(e.x, 0), 0, 0)).a,
        tex2Dlod(_ReliefLight, float4(at + float2(0, e.y), 0, 0)).a - tex2Dlod(_ReliefLight, float4(at - float2(0, e.y), 0, 0)).a) / (2.0 * RELIEF_REACH);
#endif
    float2 lean = rise / (max(lit.a, 0.0) + 0.04) * RELIEF_LEAN;
    lean *= min(1.0, 1.7 / max(length(lean), 1e-4));

    // 0 sur une face plate : seules les pentes changent, la carte des lampes a deja eclaire le reste
    float facing = clamp(flatness + dot(n, lean) - 1.0, -0.55, 0.9);
    float close = 1.0 - exp(-max(lit.a, 0.0) * 3.2);
    g *= 1.0 + facing * close * _ReliefState.x;
    g += max(lit.rgb, 0.0) * max(facing, 0.0) * _ReliefState.x * _ReliefState.y;

    UNITY_BRANCH
    if (_ReliefPowerState.x > 0.5)
    {
        float4 power = tex2Dlod(_ReliefPower, float4(at, 0, 0));
#ifdef CAMPUS_MOBILE_RELIEF
        float2 climb = ddx(power.a) * stepX + ddy(power.a) * stepY;
#else
        float2 climb = float2(
            tex2Dlod(_ReliefPower, float4(at + float2(e.x, 0), 0, 0)).a - tex2Dlod(_ReliefPower, float4(at - float2(e.x, 0), 0, 0)).a,
            tex2Dlod(_ReliefPower, float4(at + float2(0, e.y), 0, 0)).a - tex2Dlod(_ReliefPower, float4(at - float2(0, e.y), 0, 0)).a) / (2.0 * RELIEF_REACH);
#endif
        float2 tilt = climb / (power.a + 0.04) * _ReliefPowerState.z;
        tilt *= min(1.0, 1.7 / max(length(tilt), 1e-4));
        float face = clamp(flatness + dot(n, tilt) - 1.0, -0.62, 1.1);
        g *= 1.0 + face * (1.0 - exp(-power.a * 1.6)) * _ReliefState.x;
        // Emissif : l'arete prend la couleur du pouvoir, meme sur une pierre sombre
        g += power.rgb * max(face, 0.0) * _ReliefState.x * _ReliefPowerState.y;
    }
    return g;
}
#endif

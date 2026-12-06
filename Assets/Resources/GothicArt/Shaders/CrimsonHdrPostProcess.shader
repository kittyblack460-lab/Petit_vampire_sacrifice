Shader "Hidden/CrimsonCampus/HdrPostProcess"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _BloomTex ("Bloom", 2D) = "black" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;

    float _BloomThreshold;
    float _BloomSoftKnee;
    float _BloomIntensity;
    float _KawaseOffset;

    float _HdrActive;
    float _HdrPeakRatio;
    float _OledMode;
    float _MiniLedAntiHalo;
    float _DitherStrength;

    inline float3 SafeSanitize(float3 c)
    {
        c = max(c, 0.0);
        // Protect Apple Metal / Vulkan FP16 render targets from NaN/Inf propagation
        return min(c, 32.0);
    }

    inline float CalcLuma(float3 c)
    {
        return dot(c, float3(0.2126, 0.7152, 0.0722));
    }

    // Triangular R2 micro-dither to eliminate near-black banding on 8/10-bit OLED panels
    inline float CalcTriangularDither(float2 uv)
    {
        float2 px = floor(uv * _MainTex_TexelSize.zw);
        float n = frac(dot(px, float2(0.7548776662, 0.5698402909)));
        float tri = n * 2.0 - 1.0;
        tri = sign(tri) * (1.0 - sqrt(1.0 - abs(tri)));
        return tri;
    }

    // Hue-preserving highlight roll-off (BT.2390 / AgX-lite) targeting peakRatio (>1 in HDR, 1 in SDR)
    inline float3 HuePreservingRollOff(float3 c, float peakRatio)
    {
        float maxCh = max(c.r, max(c.g, c.b));
        if (maxCh <= 0.0001) return 0.0;

        float knee = peakRatio * 0.68;
        if (maxCh <= knee)
            return c;

        float excess = maxCh - knee;
        float headroom = max(0.05, peakRatio - knee);
        float compressed = knee + headroom * (excess / (excess + headroom));
        float scale = compressed / maxCh;

        // Subtle high-nit luminance desaturation only at extreme peaks so crimson stays rich scarlet
        float3 scaled = c * scale;
        float peakT = saturate((compressed - knee) / headroom);
        float luma = CalcLuma(scaled);
        return lerp(scaled, float3(luma, luma, luma), peakT * peakT * 0.14);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // Pass 0: Bright Prefilter (Soft-Knee + Mini-LED Anti-Halo)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragPrefilter

            half4 fragPrefilter(v2f_img i) : SV_Target
            {
                float2 ts = _MainTex_TexelSize.xy;
                float3 c0 = SafeSanitize(tex2D(_MainTex, i.uv).rgb);

                // Anti-firefly / Mini-LED anti-halo 5-tap neighborhood softening
                float3 cL = SafeSanitize(tex2D(_MainTex, i.uv + float2(-ts.x, 0.0)).rgb);
                float3 cR = SafeSanitize(tex2D(_MainTex, i.uv + float2( ts.x, 0.0)).rgb);
                float3 cD = SafeSanitize(tex2D(_MainTex, i.uv + float2(0.0, -ts.y)).rgb);
                float3 cU = SafeSanitize(tex2D(_MainTex, i.uv + float2(0.0,  ts.y)).rgb);
                float3 avgNeigh = (cL + cR + cD + cU) * 0.25;

                // On Mini-LED / XDR, damp sharp single-pixel spikes surrounded by dark zones to avoid local-dimming halos
                float3 c = lerp(c0, min(c0, avgNeigh * 1.45 + 0.15), _MiniLedAntiHalo * 0.55);

                float br = max(c.r, max(c.g, c.b));
                float knee = max(0.001, _BloomThreshold * _BloomSoftKnee);
                float soft = br - _BloomThreshold + knee;
                soft = clamp(soft, 0.0, 2.0 * knee);
                soft = (soft * soft) / (4.0 * knee + 0.00001);
                float contrib = max(soft, br - _BloomThreshold) / max(br, 0.0001);

                float3 extracted = c * max(0.0, contrib);
                // Keep bloom energy bounded so Mini-LED / HDR never floods dark scenes
                float maxBloom = lerp(3.5, 2.2, _MiniLedAntiHalo);
                extracted = min(extracted, maxBloom);
                return half4(extracted, 1.0);
            }
            ENDCG
        }

        // Pass 1: Dual-Kawase Downsample (5-tap)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragDownsample

            half4 fragDownsample(v2f_img i) : SV_Target
            {
                float2 off = _MainTex_TexelSize.xy * _KawaseOffset;
                float3 sum = SafeSanitize(tex2D(_MainTex, i.uv).rgb) * 4.0;
                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2(-off.x, -off.y)).rgb);
                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2( off.x, -off.y)).rgb);
                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2(-off.x,  off.y)).rgb);
                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2( off.x,  off.y)).rgb);
                return half4(sum * 0.125, 1.0);
            }
            ENDCG
        }

        // Pass 2: Dual-Kawase Upsample (8-tap tent filter)
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragUpsample

            half4 fragUpsample(v2f_img i) : SV_Target
            {
                float2 off = _MainTex_TexelSize.xy * _KawaseOffset;
                float3 sum = 0.0;
                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2(-off.x * 2.0, 0.0)).rgb);
                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2( off.x * 2.0, 0.0)).rgb);
                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2(0.0, -off.y * 2.0)).rgb);
                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2(0.0,  off.y * 2.0)).rgb);

                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2(-off.x, -off.y)).rgb) * 2.0;
                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2( off.x, -off.y)).rgb) * 2.0;
                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2(-off.x,  off.y)).rgb) * 2.0;
                sum += SafeSanitize(tex2D(_MainTex, i.uv + float2( off.x,  off.y)).rgb) * 2.0;

                return half4(sum * (1.0 / 12.0), 1.0);
            }
            ENDCG
        }

        // Pass 3: Final Composite + HDR/XDR Mastering + OLED True Black / Mini-LED Anti-Halo + Dithering
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragComposite

            half4 fragComposite(v2f_img i) : SV_Target
            {
                float4 src = tex2D(_MainTex, i.uv);
                float3 col = SafeSanitize(src.rgb);

                if (_BloomIntensity > 0.001)
                {
                    float3 bloom = SafeSanitize(tex2D(_BloomTex, i.uv).rgb);
                    // On Mini-LED, gently damp wide diffuse bloom over pitch-black pixels to prevent zone haloing
                    float srcLuma = CalcLuma(col);
                    float antiHaloMask = lerp(1.0, smoothstep(0.0, 0.04, srcLuma) * 0.45 + 0.55, _MiniLedAntiHalo);
                    col += bloom * (_BloomIntensity * antiHaloMask);
                }

                // OLED micro-contrast: deepen ultra-near-black shadow noise cleanly to true 0.0 without crushing mid-shadows
                if (_OledMode > 0.5)
                {
                    float luma = CalcLuma(col);
                    float blackAnchor = smoothstep(0.0012, 0.014, luma);
                    col *= lerp(0.86, 1.0, blackAnchor);
                }

                // Hue-preserving HDR/XDR or SDR neutral highlight roll-off
                float targetPeak = _HdrActive > 0.5 ? max(1.5, _HdrPeakRatio) : 1.0;
                col = HuePreservingRollOff(col, targetPeak);

                // Subtle triangular dithering in dark-to-mid gradients to prevent OLED/10-bit shadow banding
                if (_DitherStrength > 0.00001)
                {
                    float dither = CalcTriangularDither(i.uv) * _DitherStrength;
                    // Never lift true black (0.0) on OLED panels
                    float nonZeroMask = step(0.0008, CalcLuma(col));
                    col = max(0.0, col + dither * nonZeroMask);
                }

                return half4(col, src.a);
            }
            ENDCG
        }
    }
    Fallback Off
}

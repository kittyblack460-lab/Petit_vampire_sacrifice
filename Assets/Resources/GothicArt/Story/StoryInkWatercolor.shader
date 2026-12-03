Shader "Hidden/CrimsonCampus/StoryInkWatercolor"
{
    Properties
    {
        _MainTex ("Page Art", 2D) = "white" {}
        _SketchProgress ("Sketch Progress", Range(0, 1)) = 1
        _WashProgress ("Wash Progress", Range(0, 1)) = 1
        _TimeSec ("Time", Float) = 0
        _Brightness ("Brightness", Range(0, 1.2)) = 1
        _Seed ("Page Seed", Float) = 1
        _ParchmentCol ("Parchment Color", Color) = (0.933, 0.863, 0.725, 1)
        _InkCol ("Sketch Ink Color", Color) = (0.14, 0.08, 0.05, 1)
        _SplashTintA ("Primary Watercolor Tint", Color) = (0.62, 0.09, 0.15, 1)
        _SplashTintB ("Secondary Watercolor Tint", Color) = (0.78, 0.60, 0.25, 1)
        _Splash0 ("Splash 0 (cx, cy, delay, scale)", Vector) = (0.35, 0.45, 0.0, 1.0)
        _Splash1 ("Splash 1 (cx, cy, delay, scale)", Vector) = (0.68, 0.40, 0.16, 1.0)
        _Splash2 ("Splash 2 (cx, cy, delay, scale)", Vector) = (0.50, 0.62, 0.30, 1.0)
        _Splash3 ("Splash 3 (cx, cy, delay, scale)", Vector) = (0.22, 0.30, 0.44, 1.0)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float4 _MainTex_TexelSize;

            float _SketchProgress;
            float _WashProgress;
            float _TimeSec;
            float _Brightness;
            float _Seed;

            float4 _ParchmentCol;
            float4 _InkCol;
            float4 _SplashTintA;
            float4 _SplashTintB;

            float4 _Splash0;
            float4 _Splash1;
            float4 _Splash2;
            float4 _Splash3;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);

                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float fbm3(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                float2x2 rot = float2x2(0.80, -0.60, 0.60, 0.80);

                v += amp * noise2(p);
                p = mul(rot, p) * 2.03 + float2(17.1, 31.7);
                amp *= 0.5;

                v += amp * noise2(p);
                p = mul(rot, p) * 2.05 + float2(11.4, 23.9);
                amp *= 0.5;

                v += amp * noise2(p);
                return v;
            }

            float evalSplash(float2 uiUV, float4 splash, float washProg, float seedOffset)
            {
                float denom = max(0.22, 1.0 - splash.z * 0.82);
                float localT = saturate((washProg - splash.z) / denom);
                if (localT <= 0.0005)
                    return 0.0;

                float easeT = 1.0 - pow(max(0.0001, 1.0 - localT), 2.35);

                float2 d = uiUV - splash.xy;
                d.x *= 1.38;
                float dist = length(d);
                float ang = atan2(d.y, d.x + 1e-5);

                float lobe =
                    0.15 * sin(ang * 5.0 + seedOffset) +
                    0.095 * cos(ang * 8.0 - seedOffset * 1.73) +
                    0.055 * sin(ang * 13.0 + seedOffset * 2.61);

                float bleed = (fbm3(uiUV * 6.4 + float2(seedOffset, seedOffset * 0.61)) - 0.5) * 0.34;
                float radialExpand = easeT * 1.18 * max(0.55, splash.w);
                float warpedDist = dist - (lobe + bleed) * (0.28 + 0.72 * easeT);

                return 1.0 - smoothstep(radialExpand - 0.145, radialExpand + 0.055, warpedDist);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Top-down normalized UV so shader splashes align pixel-for-pixel with OnGUI overlays
                float2 uiUV = float2(i.uv.x, 1.0 - i.uv.y);

                // Subtle 8 Hz hand-drawn "ink boil" micro-shimmer + gentle watercolor breath
                float boilTick = floor(_TimeSec * 8.0);
                float2 boilSample = uiUV * 14.0 + float2(boilTick * 0.37 + _Seed * 2.3, boilTick * 0.61);
                float2 boilDir = float2(noise2(boilSample) - 0.5, noise2(boilSample + float2(19.7, 7.3)) - 0.5);
                float boilAmp = 0.00072 * (0.55 + 0.45 * sin(_TimeSec * 1.4 + uiUV.x * 2.8));
                float2 sampleUV = saturate(i.uv + boilDir * boilAmp);

                // Weathered parchment tooth & fine horizontal laid-paper grain
                float paperTooth = fbm3(uiUV * 18.0 + float2(_Seed * 3.7, _Seed * 1.9));
                float paperFiber = noise2(float2(uiUV.x * 11.0, uiUV.y * 92.0) + float2(_Seed * 2.1, 4.7));
                float paperBreath = 1.0 + 0.012 * sin(_TimeSec * 1.25 + uiUV.y * 2.4);
                float edgeAge = smoothstep(0.32, 0.92, length((uiUV - 0.5) * float2(1.15, 1.05)));
                float3 parchment = _ParchmentCol.rgb * (0.93 + 0.10 * paperTooth + 0.04 * paperFiber - 0.055 * edgeAge) * paperBreath;

                // Sample artwork + 4 cardinal Sobel neighbors for crisp dip-pen contour & crosshatch extraction
                float2 texel = _MainTex_TexelSize.x > 0.000001
                    ? _MainTex_TexelSize.xy * 1.5
                    : float2(0.0011, 0.0019);

                float3 artCol = tex2D(_MainTex, sampleUV).rgb;
                float lum = dot(artCol, float3(0.299, 0.587, 0.114));

                float lumL = dot(tex2D(_MainTex, saturate(sampleUV + float2(-texel.x, 0.0))).rgb, float3(0.299, 0.587, 0.114));
                float lumR = dot(tex2D(_MainTex, saturate(sampleUV + float2( texel.x, 0.0))).rgb, float3(0.299, 0.587, 0.114));
                float lumD = dot(tex2D(_MainTex, saturate(sampleUV + float2(0.0, -texel.y))).rgb, float3(0.299, 0.587, 0.114));
                float lumU = dot(tex2D(_MainTex, saturate(sampleUV + float2(0.0,  texel.y))).rgb, float3(0.299, 0.587, 0.114));

                float edgeMag = sqrt((lumR - lumL) * (lumR - lumL) + (lumU - lumD) * (lumU - lumD));
                float inkLine = saturate((0.72 - lum) * 2.25 + edgeMag * 2.8);
                float crossHatch = saturate((0.84 - lum) * 1.35) * (0.62 + 0.38 * paperTooth);

                // Warm sepia dip-pen sketch appearance before watercolor arrives
                float3 inkSketchCol = lerp(parchment, _InkCol.rgb, saturate(inkLine * 0.90 + crossHatch * 0.26));

                // Stage 1: LIVE Dip-Pen Ink Drawing wave sweeping organically from focal subject
                float focalDist = length((uiUV - _Splash0.xy) * float2(1.12, 1.0));
                float diagWave = uiUV.x * 0.30 + uiUV.y * 0.22;
                float nibRipple = 0.075 * sin(uiUV.x * 9.5 - uiUV.y * 6.0 + _Seed * 2.3);
                float grainOrder = fbm3(uiUV * 5.2 + float2(_Seed * 4.1, _Seed * 1.7));
                float sketchOrder = saturate(focalDist * 0.52 + diagWave * 0.52 + grainOrder * 0.24 + nibRipple + 0.02);

                float sketchEdge = _SketchProgress * 1.18;
                float sketchMask = _SketchProgress >= 0.999
                    ? 1.0
                    : smoothstep(sketchOrder - 0.14, sketchOrder + 0.03, sketchEdge);

                float sketchFrontier =
                    smoothstep(sketchOrder - 0.11, sketchOrder - 0.02, sketchEdge) *
                    (1.0 - smoothstep(sketchOrder - 0.01, sketchOrder + 0.08, sketchEdge)) *
                    step(0.005, _SketchProgress) *
                    (1.0 - smoothstep(0.92, 1.0, _SketchProgress));

                float3 drawnCol = lerp(parchment, inkSketchCol, sketchMask);

                // Delicate glossy wet-ink highlight riding the advancing live drawing frontier
                float wetNibGlow = sketchFrontier * saturate(inkLine * 1.35 + 0.16);
                float3 wetInkCol = _InkCol.rgb * 0.48 + float3(0.11, 0.04, 0.02);
                drawnCol = lerp(drawnCol, wetInkCol, wetNibGlow * 0.62);

                // Stage 2: LIVE Choreographed Watercolor Splash Blooms
                float s0 = evalSplash(uiUV, _Splash0, _WashProgress, _Seed * 3.1 + 0.7);
                float s1 = evalSplash(uiUV, _Splash1, _WashProgress, _Seed * 4.7 + 2.3);
                float s2 = evalSplash(uiUV, _Splash2, _WashProgress, _Seed * 5.9 + 4.1);
                float s3 = evalSplash(uiUV, _Splash3, _WashProgress, _Seed * 7.3 + 5.7);

                float washRaw = max(max(s0, s1), max(s2, s3));
                float finishRamp = smoothstep(0.84, 0.995, _WashProgress);
                float washMask = saturate(max(washRaw, finishRamp));

                // Authentic watercolor wet-edge capillary pigment bleed along expanding rims
                float rim = smoothstep(0.02, 0.25, washMask) * (1.0 - smoothstep(0.55, 0.96, washMask)) * (1.0 - finishRamp * 0.92);
                float tintRatio = saturate(((s1 + s3) / max(0.001, s0 + s1 + s2 + s3)) * 0.75 + 0.25 * fbm3(uiUV * 8.5 + _Seed));
                float3 splashTint = lerp(_SplashTintA.rgb, _SplashTintB.rgb, tintRatio);
                float capillaryGranulation = pow(max(0.0001, rim), 1.30) * (0.64 + 0.52 * paperTooth);

                // Preserve crisp ink contours over the wet watercolor wash
                float3 paintedCol = artCol * (0.97 + 0.06 * paperTooth) * paperBreath;
                paintedCol = lerp(paintedCol, min(paintedCol, _InkCol.rgb * 1.18), saturate(inkLine * 0.28));

                float3 finalCol = lerp(drawnCol, paintedCol, washMask);
                float3 rimTinted = lerp(finalCol, finalCol * (0.48 + 0.72 * splashTint) + splashTint * 0.34, saturate(capillaryGranulation * 0.84));
                finalCol = lerp(finalCol, rimTinted, rim);

                finalCol *= float3(_Brightness, _Brightness * 0.99, _Brightness * 0.96);
                return fixed4(saturate(finalCol), 1.0);
            }
            ENDCG
        }
    }
}

Shader "Skybox/AnimatedCloudsSkybox"
{
    Properties
    {
        [Header(Sky Atmosphere Colors)]
        _TopColor ("Zenith Sky Color", Color) = (0.20, 0.48, 0.85, 1.0)
        _HorizonColor ("Horizon Haze Color", Color) = (0.75, 0.84, 0.94, 1.0)
        _GroundColor ("Sea of Clouds / Valley Color", Color) = (0.82, 0.87, 0.94, 1.0)

        [Header(Himalayan Mountain Peaks)]
        _MountainColor ("Mountain Base Slate", Color) = (0.16, 0.22, 0.32, 1.0)
        _SnowColor ("Snow Cap Color", Color) = (0.96, 0.98, 1.0, 1.0)
        _MountainHeight ("Peak Height Scale", Range(0.02, 0.25)) = 0.09
        _SnowLine ("Snow Line Altitude", Range(0.0, 0.15)) = 0.035

        [Header(Animated Drifting Clouds)]
        _CloudColor ("Cloud Highlights (Sun Lit)", Color) = (1.0, 1.0, 1.0, 1.0)
        _CloudShadowColor ("Cloud Underside Shadow", Color) = (0.64, 0.70, 0.78, 1.0)
        _CloudCoverage ("Cloud Coverage (Density)", Range(0.1, 0.85)) = 0.48
        _CloudSoftness ("Cloud Edge Softness", Range(0.01, 0.4)) = 0.16
        _CloudScale ("Cloud Scale", Float) = 0.55
        _WindSpeed ("Wind Speed", Float) = 0.025
        _WindDirection ("Wind Direction (L1.xy, L2.zw)", Vector) = (1.0, 0.25, 0.6, 0.75)

        [Header(Sun Lighting)]
        _SunColor ("Sun Light Tint", Color) = (1.0, 0.96, 0.88, 1.0)
        _SunDirection ("Sun Direction", Vector) = (0.5, 0.65, 0.55, 0.0)
        _SunSize ("Sun Disk Size", Range(0.001, 0.1)) = 0.025
        _SunBloom ("Sun Glow / Halo", Range(0.01, 1.0)) = 0.35
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldDir : TEXCOORD0;
            };

            float4 _TopColor;
            float4 _HorizonColor;
            float4 _GroundColor;
            float4 _MountainColor;
            float4 _SnowColor;
            float _MountainHeight;
            float _SnowLine;

            float4 _CloudColor;
            float4 _CloudShadowColor;
            float _CloudCoverage;
            float _CloudSoftness;
            float _CloudScale;
            float _WindSpeed;
            float4 _WindDirection;
            float4 _SunColor;
            float4 _SunDirection;
            float _SunSize;
            float _SunBloom;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldDir = v.vertex.xyz;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float smoothNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));

                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float val = 0.0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    val += amp * smoothNoise(p);
                    p = p * 2.08 + float2(4.1, 7.3);
                    amp *= 0.5;
                }
                return val;
            }

            // Procedural Himalayan mountain profile across 360 degree azimuth
            float getMountainProfile(float angle)
            {
                float p1 = sin(angle * 2.8) * 0.042 + sin(angle * 6.2 + 1.1) * 0.024;
                float p2 = abs(sin(angle * 12.5 + 2.4)) * 0.018 + cos(angle * 22.0) * 0.009;
                float p3 = sin(angle * 38.0) * 0.004;
                float total = (p1 + p2 + p3) * (_MountainHeight / 0.09) + 0.015;
                return max(0.005, total);
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.worldDir);
                float3 sunDir = normalize(_SunDirection.xyz);

                float y = dir.y;
                float angle = atan2(dir.z, dir.x);

                // 1. Sky & Atmosphere Base Gradient
                float3 sky;
                if (y >= 0.0)
                {
                    float factor = pow(saturate(y), 0.65);
                    sky = lerp(_HorizonColor.rgb, _TopColor.rgb, factor);
                }
                else
                {
                    // Sea of Clouds below the mountain summit
                    float factor = pow(saturate(-y * 2.5), 0.5);
                    sky = lerp(_HorizonColor.rgb, _GroundColor.rgb, factor);
                }

                // 2. Distant Himalayan Snow-Capped Mountain Ranges
                float peakY = getMountainProfile(angle);

                if (y > -0.01 && y <= peakY + 0.002)
                {
                    float mountainSun = saturate(dot(float3(cos(angle), 0.5, sin(angle)), sunDir) * 0.45 + 0.55);
                    float isSnow = smoothstep(peakY - _SnowLine, peakY - _SnowLine + 0.015, y);

                    float3 rockShaded = _MountainColor.rgb * mountainSun;
                    float3 snowShaded = _SnowColor.rgb * (mountainSun * 0.4 + 0.6);
                    float3 mountainFinal = lerp(rockShaded, snowShaded, isSnow);

                    // Atmospheric haze over distant mountains
                    float haze = saturate((1.0 - (y / peakY)) * 0.35 + 0.15);
                    mountainFinal = lerp(mountainFinal, _HorizonColor.rgb, haze);

                    float edgeAlpha = smoothstep(peakY + 0.003, peakY, y);
                    sky = lerp(sky, mountainFinal, edgeAlpha);
                }

                // 3. Sun Disk & Halo
                float sunDot = max(0.0, dot(dir, sunDir));
                float sunDisc = step(1.0 - _SunSize * 0.1, sunDot);
                float sunGlow = pow(sunDot, 120.0 / max(0.01, _SunBloom)) * _SunBloom;
                sky += _SunColor.rgb * (sunDisc * 2.5 + sunGlow);

                // 4. High-Altitude Drifting Clouds Layer (Upper Sky)
                if (y > 0.015)
                {
                    float2 cloudUV = dir.xz / (y + 0.12) * _CloudScale;
                    float time = _Time.y * _WindSpeed;
                    float2 uv1 = cloudUV + _WindDirection.xy * time;
                    float2 uv2 = cloudUV * 1.45 + _WindDirection.zw * (time * 0.73);

                    float n1 = fbm(uv1);
                    float n2 = fbm(uv2);
                    float cloudNoise = (n1 * 0.65 + n2 * 0.35);

                    float cloudDensity = smoothstep(1.0 - _CloudCoverage, 1.0 - _CloudCoverage + _CloudSoftness, cloudNoise);
                    float horizonFade = smoothstep(0.02, 0.22, y);
                    cloudDensity *= horizonFade;

                    if (cloudDensity > 0.001)
                    {
                        float cloudSunLighting = saturate(dot(dir, sunDir) * 0.4 + 0.6);
                        float3 cloudColor = lerp(_CloudShadowColor.rgb, _CloudColor.rgb, cloudSunLighting * (n1 * 0.5 + 0.5));
                        cloudColor += _SunColor.rgb * pow(sunDot, 8.0) * (1.0 - cloudDensity) * 0.4;

                        sky = lerp(sky, cloudColor, cloudDensity);
                    }
                }

                // 5. Low-Altitude Sea of Clouds (Billowing Underneath Horizon)
                if (y < 0.02 && y > -0.35)
                {
                    float2 seaUV = dir.xz / (abs(y) + 0.08) * 0.15 + float2(_Time.y * 0.008, _Time.y * 0.004);
                    float seaNoise = fbm(seaUV);
                    float seaMistAlpha = smoothstep(0.02, -0.05, y) * smoothstep(-0.35, -0.15, y);

                    float3 seaCloudColor = lerp(_GroundColor.rgb * 0.9, float3(1.0, 1.0, 1.0), seaNoise);
                    sky = lerp(sky, seaCloudColor, seaMistAlpha * 0.65);
                }

                return fixed4(sky, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Skybox/Procedural"
}

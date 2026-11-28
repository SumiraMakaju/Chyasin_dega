Shader "Skybox/AnimatedCloudsSkybox"
{
    Properties
    {
        [Header(Sky Atmosphere Colors)]
        _TopColor ("Zenith Sky Color", Color) = (0.24, 0.54, 0.89, 1.0)
        _HorizonColor ("Horizon Color", Color) = (0.78, 0.86, 0.94, 1.0)
        _GroundColor ("Ground Reflection Color", Color) = (0.45, 0.42, 0.40, 1.0)
        
        [Header(Animated Drifting Clouds)]
        _CloudColor ("Cloud Highlights (Sun Lit)", Color) = (1.0, 1.0, 1.0, 1.0)
        _CloudShadowColor ("Cloud Underside Shadow", Color) = (0.65, 0.70, 0.78, 1.0)
        _CloudCoverage ("Cloud Coverage (Density)", Range(0.1, 0.85)) = 0.48
        _CloudSoftness ("Cloud Edge Softness", Range(0.01, 0.4)) = 0.16
        _CloudScale ("Cloud Scale", Float) = 0.55
        _WindSpeed ("Wind Speed", Float) = 0.025
        _WindDirection ("Wind Direction (L1.xy, L2.zw)", Vector) = (1.0, 0.25, 0.6, 0.75)

        [Header(Sun Lighting)]
        _SunColor ("Sun Light Tint", Color) = (1.0, 0.96, 0.88, 1.0)
        _SunDirection ("Sun Direction", Vector) = (0.5, 0.65, 0.55, 0.0)
        _SunSize ("Sun Disk Size", Range(0.001, 0.1)) = 0.025
        _SunBloom ("Sun Glow / Halo", Range(0.01, 1.0)) = 0.3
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

            fixed4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.worldDir);
                float3 sunDir = normalize(_SunDirection.xyz);

                // Sky & Atmosphere Gradient
                float y = dir.y;
                float3 sky;
                if (y >= 0.0)
                {
                    float factor = pow(saturate(y), 0.7);
                    sky = lerp(_HorizonColor.rgb, _TopColor.rgb, factor);
                }
                else
                {
                    float factor = pow(saturate(-y), 0.5);
                    sky = lerp(_HorizonColor.rgb, _GroundColor.rgb, factor);
                }

                // Sun Disc & Halo
                float sunDot = max(0.0, dot(dir, sunDir));
                float sunDisc = step(1.0 - _SunSize * 0.1, sunDot);
                float sunGlow = pow(sunDot, 120.0 / max(0.01, _SunBloom)) * _SunBloom;
                sky += _SunColor.rgb * (sunDisc * 2.0 + sunGlow);

                // Animated Clouds Layer (Upper Hemisphere)
                if (y > 0.01)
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

                return fixed4(sky, 1.0);
            }
            ENDCG
        }
    }
    Fallback "Skybox/Procedural"
}
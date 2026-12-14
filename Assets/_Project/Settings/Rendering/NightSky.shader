Shader "Robot Survivor/Night Sky"
{
    Properties
    {
        _Zenith("Cielo alto", Color) = (.025,.045,.10,1)
        _Horizon("Horizonte", Color) = (.095,.145,.22,1)
        _LowerSky("Color bajo el horizonte", Color) = (.026,.04,.07,1)
        _MoonDirection("Dirección de la luna", Vector) = (.276,.155,.96,0)
        _MoonRadius("Radio angular de la luna", Range(.01,.06)) = .032
        [HDR] _MoonColor("Color de luna", Color) = (.70,.82,1,1)
        _StarIntensity("Brillo de las estrellas", Range(0,2)) = .85
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Zenith, _Horizon, _LowerSky, _MoonDirection, _MoonColor;
                float _MoonRadius, _StarIntensity;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 ray : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.ray = input.positionOS;
                return output;
            }

            float HashCell(float2 cell)
            {
                float3 p = frac(float3(cell.x, cell.y, cell.x) * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float3 StarField(float3 ray)
            {
                float latitude = asin(clamp(ray.y, -1, 1));
                float longitude = atan2(ray.x, ray.z);
                float2 grid = (float2(longitude * .15915494, latitude * .31830989) + .5) * float2(512, 256);
                float2 cell = floor(grid);
                float seed = HashCell(cell);
                float2 center = lerp(.23, .77, float2(HashCell(cell + 17.0), HashCell(cell + 91.0)));
                float2 starOffset = frac(grid) - center;
                starOffset.x *= max(.25, sqrt(saturate(1 - ray.y * ray.y)));
                float size = lerp(.065, .145, HashCell(cell + 63.0));
                float aa = clamp(max(fwidth(grid.x), fwidth(grid.y)) * .52, .02, .17);
                float sparkle = 1 - smoothstep(size - aa, size + aa, length(starOffset));
                float horizonFade = smoothstep(.004, .13, ray.y);
                float brightness = step(.974, seed) * sparkle * horizonFade *
                    lerp(.32, 1.15, HashCell(cell + 41.0)) * _StarIntensity;
                float3 starTint = lerp(float3(.55, .71, 1), float3(1, .84, .67), HashCell(cell + 11.0));
                return brightness * starTint;
            }

            float Crater(float2 lunarCoord, float2 center, float radius)
            {
                float distanceToCenter = length(lunarCoord - center) / radius;
                float bowl = 1 - smoothstep(.52, .92, distanceToCenter);
                float rim = 1 - smoothstep(.06, .22, abs(distanceToCenter - .91));
                float faceLight = saturate(.5 + (lunarCoord.x - center.x) / radius);
                return rim * (.07 + .08 * faceLight) - bowl * (.09 + .11 * faceLight);
            }

            float3 LunarSurface(float2 lunarCoord)
            {
                float2 p = floor(lunarCoord * 54) / 54;
                float relief = sqrt(saturate(1 - dot(p, p)));
                float light = saturate(dot(float3(p, relief), normalize(float3(-.25, .24, .94))));
                float sea = 1 - smoothstep(.17, .56, length((p - float2(-.32, .19)) * float2(.9, 1.15)));
                sea += .7 * (1 - smoothstep(.10, .37, length(p - float2(.21, .33))));
                sea += .45 * (1 - smoothstep(.08, .28, length(p - float2(.40, -.21))));
                float craters = Crater(p, float2(-.32, -.41), .18) + Crater(p, float2(.36, -.28), .14) +
                    Crater(p, float2(.08, .48), .09) + Crater(p, float2(-.51, .26), .11) +
                    Crater(p, float2(.52, .12), .105) + Crater(p, float2(.02, -.64), .085);
                float freckles = (HashCell(floor(lunarCoord * 54)) - .5) * .10;
                float silver = saturate(.92 - sea * .20 + craters + freckles);
                return _MoonColor.rgb * silver * (.33 + .67 * light) * 1.72;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float3 ray = normalize(input.ray);
                float3 sky = lerp(_Horizon.rgb, _Zenith.rgb, pow(saturate(ray.y), .48));
                sky = lerp(sky, _LowerSky.rgb, smoothstep(0, .22, -ray.y));
                sky += StarField(ray);

                float3 moon = normalize(_MoonDirection.xyz);
                float facing = dot(ray, moon);
                float moonDistance = max(0, (1 - facing) * 2 / (_MoonRadius * _MoonRadius));
                float halo = exp2(-moonDistance * .49) * .039;
                sky += _MoonColor.rgb * halo;
                float aa = max(fwidth(moonDistance) * .64, .015);
                UNITY_BRANCH
                if (moonDistance < 1 + aa)
                {
                    float3 right = normalize(cross(float3(0, 1, 0), moon));
                    float3 up = cross(moon, right);
                    float2 lunarCoord = float2(dot(ray, right), dot(ray, up)) / _MoonRadius;
                    float silhouette = 1 - smoothstep(1 - aa, 1 + aa, moonDistance);
                    sky = lerp(sky, LunarSurface(lunarCoord), silhouette);
                }
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}

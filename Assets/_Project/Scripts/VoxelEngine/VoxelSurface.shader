Shader "Robot Survivor/Voxel Simple Lit"
{
    Properties
    {
        [MainColor] _BaseColor("Color multiplier", Color) = (1,1,1,1)
        _PaletteOverride("Armor palette override", Color) = (0,0,0,0)
        _EmissionStrength("Vertex emission", Range(0,8)) = 2.5
        _EmissionTint("Emissive face tint", Color) = (1,1,1,1)
        _FactoryGrid("Industrial floor panels", Range(0,1)) = 0
        [NoScaleOffset] _FloorAtlas("Floor pattern and light mask", 2D) = "black" {}
        [HDR] _FloorLight("Floor strip light", Color) = (0.16,0.91,0.92,1)
        _FloorMetalTint("Floor metal tint", Vector) = (1,1,1,1)
        _IndustrialMetal("Industrial structures (1 metal, 2 panels)", Float) = 0
        _EnvironmentTheme("Environment palette blend", Range(0,1)) = 0
        _EnvironmentHue("Environment palette hue", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Voxel Forward"
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half _EmissionStrength;
                half4 _EmissionTint;
                half _FactoryGrid;
                half4 _FloorLight;
                half4 _FloorMetalTint;
                half _IndustrialMetal;
                half _EnvironmentTheme;
                half4 _EnvironmentHue;
            CBUFFER_END

            TEXTURE2D(_FloorAtlas);
            SAMPLER(sampler_FloorAtlas);

            UNITY_INSTANCING_BUFFER_START(VoxelInstances)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _PaletteOverride)
            UNITY_INSTANCING_BUFFER_END(VoxelInstances)

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
                half4 color : COLOR;
                half heightOS : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(pos.positionCS.z);
                output.color = input.color;
                output.heightOS = input.positionOS.y;
                return output;
            }

            half FrameLine(float distanceToLine, float width, float aa)
            {
                return 1 - smoothstep(width - aa, width + aa, distanceToLine);
            }

            half3 StructurePalette(Varyings input, half3 palette, out half strip)
            {
                strip = 0;
                float3 normal = abs(input.normalWS);
                float along = normal.x > normal.z ? input.positionWS.z : input.positionWS.x;
                float2 plane = normal.y > .7 ? input.positionWS.xz : float2(along, input.positionWS.y);
                half neutral = 1 - saturate((max(palette.r, palette.b) - palette.g) * 2);
                palette = lerp(palette * _FloorMetalTint.rgb, palette, input.color.a);

                float2 pixel = floor(plane * 21);
                float wear = step(.86, frac(dot(pixel, float2(.3719, .6187)) + frac(dot(pixel.yx, float2(.113, .261))) * .53));
                float detail = saturate(1 - max(fwidth(plane.x), fwidth(plane.y)) * 22);
                palette *= 1 - wear * detail * .17 * neutral * (1 - input.color.a);

                if (_IndustrialMetal < 1.5h) return palette;

                bool top = normal.y > .7;
                float bay = along * .38;
                float u = abs(frac(bay) - .5);
                float v = saturate(input.heightOS + .5);
                float aa = max(fwidth(bay), .002);
                float hAA = max(fwidth(v), .001);
                half seam = smoothstep(.445 - aa, .445 + aa, u);
                half edge = FrameLine(abs(u - .413), .012, aa * .75);
                half band = saturate(FrameLine(abs(v - .13), .016, hAA) + FrameLine(abs(v - .89), .019, hAA));
                half frame = max(edge, band);
                half3 steel = half3(.31, .35, .41) * _FloorMetalTint.rgb;
                half3 trim = half3(.61, .65, .70) * _FloorMetalTint.rgb;
                half3 painted = lerp(steel * lerp(.82h, 1.11h, step(.52, frac(floor(bay) * .618 + .17))), steel * .53h, seam);
                painted = lerp(painted, trim, frame * .8h);

                half bolts = FrameLine(abs(u - .36), .025, aa) *
                    max(FrameLine(abs(v - .2), .022, hAA), FrameLine(abs(v - .82), .022, hAA));
                painted = lerp(painted, trim * 1.08h, bolts);

                half service = step(.68, frac(floor(bay) * .618 + .23));
                half vent = service * FrameLine(u, .28, aa) * FrameLine(abs(v - .60), .135, hAA);
                float pitch = input.positionWS.y * 6.5;
                float slats = smoothstep(.16 - fwidth(pitch), .16 + fwidth(pitch), abs(frac(pitch) - .5));
                painted = lerp(painted, lerp(steel * .46h, steel * 1.24h, slats), vent);
                half hazard = service * FrameLine(u, .24, aa) * FrameLine(abs(v - .23), .022, hAA);
                float mark = along * 5 - input.positionWS.y * 5;
                float stripe = smoothstep(.22 - fwidth(mark), .22 + fwidth(mark), abs(frac(mark) - .5));
                painted = lerp(painted, lerp(steel * .38h, half3(.84, .64, .19), stripe), hazard * .82h);

                strip = top ? 0 : service * FrameLine(u, .19, aa) * FrameLine(abs(v - .32), .01, hAA);
                return top ? lerp(palette, trim, .38h) : painted * (1 - wear * detail * .13h);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                InputData data = (InputData)0;
                data.positionWS = input.positionWS;
                data.positionCS = input.positionCS;
                data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                data.normalWS = NormalizeNormalPerPixel(input.normalWS);
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                data.bakedGI = max(SampleSH(data.normalWS), half3(.21, .21, .21));
                data.shadowMask = half4(1,1,1,1);

                SurfaceData surface = (SurfaceData)0;
                // Vertex colors arrive as raw sRGB palette bytes.
                half3 palette = input.color.rgb;
                half3 floorEmission = 0;
                UNITY_BRANCH
                if (_FactoryGrid > .5)
                {
                    // World projection continues across greedy quads and terrain-chunk seams.
                    half4 floorTile = SAMPLE_TEXTURE2D(_FloorAtlas, sampler_FloorAtlas, input.positionWS.xz * .1);
                    bool top = input.normalWS.y > .7;
                    half3 metal = floorTile.rgb;
                    if (!top)
                    {
                        float layer = frac(input.positionWS.y * 4);
                        float width = max(fwidth(input.positionWS.y * 4), .01);
                        float edge = smoothstep(.77 - width, .77 + width, layer);
                        metal = lerp(half3(.19, .19, .19), half3(.37, .37, .37), edge * saturate(1 - width));
                    }
                    // Preserve the yellow safety markings and let the terrain color show subtly on terrace bands.
                    half neutral = 1 - saturate((metal.r - metal.b) * 5);
                    palette = lerp(metal, metal * _FloorMetalTint.rgb, neutral);
                    palette *= .89 + .22 * max(input.color.r, max(input.color.g, input.color.b));
                    floorEmission = _FloorLight.rgb * floorTile.a * (top ? 1.65h : 0);
                }
                else if (_IndustrialMetal > .5h)
                {
                    half strip;
                    palette = StructurePalette(input, palette, strip);
                    floorEmission = _FloorLight.rgb * strip * .85h;
                }
                else
                {
                    half value = max(palette.r,max(palette.g,palette.b));
                    half hueValue = max(.001h,max(_EnvironmentHue.r,max(_EnvironmentHue.g,_EnvironmentHue.b)));
                    half saturation = lerp(.52h,1.0h,input.color.a);
                    half3 themedHue = lerp(half3(1,1,1),_EnvironmentHue.rgb/hueValue,saturation);
                    palette = lerp(palette,value*themedHue,_EnvironmentTheme);
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    palette = SRGBToLinear(palette);
                #endif
                surface.albedo = palette * UNITY_ACCESS_INSTANCED_PROP(VoxelInstances, _BaseColor).rgb;
                surface.specular = half3(.045, .045, .045);
                surface.smoothness = .12;
                surface.albedo *= lerp(half3(1,1,1), _EmissionTint.rgb, input.color.a);
                half4 armorTint = UNITY_ACCESS_INSTANCED_PROP(VoxelInstances, _PaletteOverride);
                half armorValue = max(palette.r, max(palette.g, palette.b));
                surface.albedo = lerp(surface.albedo, armorTint.rgb * lerp(.65h, 1.0h, armorValue), armorTint.a);
                surface.emission = surface.albedo * input.color.a * _EmissionStrength + floorEmission;
                surface.occlusion = 1;
                surface.alpha = 1;
                half4 color = UniversalFragmentBlinnPhong(data, surface);
                color.rgb = MixFog(color.rgb, input.fog);
                return color;
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
    FallBack Off
}


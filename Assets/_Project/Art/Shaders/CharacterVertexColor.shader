

Shader "VoxTerra/Character Vertex Color"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _SkinColor ("Skin Color", Color) = (1, 1, 1, 1)
        _SkinColorShade1 ("Skin Color Shade 1", Color) = (1, 1, 1, 1)
        _SkinColorShade2 ("Skin Color Shade 2", Color) = (1, 1, 1, 1)
        _SkinColorShade3 ("Skin Color Shade 3", Color) = (1, 1, 1, 1)
        _HairColor ("Hair Color", Color) = (1, 1, 1, 1)
        _HairColorShade1 ("Hair Color Shade 1", Color) = (1, 1, 1, 1)
        _HairColorShade2 ("Hair Color Shade 2", Color) = (1, 1, 1, 1)
        _HairColorShade3 ("Hair Color Shade 3", Color) = (1, 1, 1, 1)
        _EyeColor ("Eye Color", Color) = (1, 1, 1, 1)
        _EyeColorShade1 ("Eye Color Shade 1", Color) = (1, 1, 1, 1)
        _EyeColorShade2 ("Eye Color Shade 2", Color) = (1, 1, 1, 1)
        _EyeColorShade3 ("Eye Color Shade 3", Color) = (1, 1, 1, 1)
        _ClothingColor ("Clothing Color", Color) = (1, 1, 1, 1)
        _ClothingColorShade1 ("Clothing Color Shade 1", Color) = (1, 1, 1, 1)
        _ClothingColorShade2 ("Clothing Color Shade 2", Color) = (1, 1, 1, 1)
        _ClothingColorShade3 ("Clothing Color Shade 3", Color) = (1, 1, 1, 1)
        _AmbientBoost ("Ambient Boost", Range(0, 1)) = 0.05
        _DamageFlashColor ("Damage Flash Color", Color) = (1, 0.18, 0.08, 1)
        _DamageFlash ("Damage Flash", Range(0, 1)) = 0
        _StatusColor ("Status Color", Color) = (1, 0.12, 0.06, 1)
        _StatusBlend ("Status Blend", Range(0, 1)) = 0
        _Ghost ("Ghost", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN

            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CharacterGhost.hlsl"

            UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float, _AmbientBoost)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DamageFlashColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _DamageFlash)
                UNITY_DEFINE_INSTANCED_PROP(float4, _StatusColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _StatusBlend)
                UNITY_DEFINE_INSTANCED_PROP(float, _Ghost)
            UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                float2 colorGroup : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                nointerpolation float2 colorGroup : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            // Pale fur values match ColorGroupPainter, which colors death cubes the same way.
            static const half3 PALE_FUR_WHITE = half3(238.0h / 255.0h, 238.0h / 255.0h, 231.0h / 255.0h);
            static const half PALE_FUR_SHARE = 0.83h;
            static const half PALE_FUR_SHADE_SHARE = 0.55h;

            // Groups match CharacterColorGroup and steps match ColorRamp; the vox importer writes both into UV1.
            half3 RampColorOf(float4 base, float4 first, float4 second, float4 third, int step)
            {
                if (step == 1)
                    return first.rgb;

                if (step == 2)
                    return second.rgb;

                if (step == 3)
                    return third.rgb;

                return base.rgb;
            }

            half3 GroupColorOf(float2 groupAndStep)
            {
                int index = (int)round(groupAndStep.x);
                int step = (int)round(groupAndStep.y);

                if (index == 1)
                    return RampColorOf(
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _SkinColor),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _SkinColorShade1),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _SkinColorShade2),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _SkinColorShade3),
                        step
                    );

                if (index == 2)
                    return RampColorOf(
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _HairColor),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _HairColorShade1),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _HairColorShade2),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _HairColorShade3),
                        step
                    );

                if (index == 3)
                    return RampColorOf(
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _EyeColor),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _EyeColorShade1),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _EyeColorShade2),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _EyeColorShade3),
                        step
                    );

                if (index == 4)
                    return RampColorOf(
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _ClothingColor),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _ClothingColorShade1),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _ClothingColorShade2),
                        UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _ClothingColorShade3),
                        step
                    );

                half3 skin = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _SkinColor).rgb;

                // Steps 1 and 2 of the light skin row are pale fur and its shade: the fur mixed toward a warm white.
                if (index == 5 && step == 1)
                    return lerp(skin, PALE_FUR_WHITE, PALE_FUR_SHARE);

                if (index == 5 && step == 2)
                    return lerp(skin, PALE_FUR_WHITE, PALE_FUR_SHADE_SHARE);

                if (index == 5)
                    return saturate(skin * 0.82h + 49.0h / 255.0h) * (255.0h / 254.0h);

                if (index == 6)
                    return skin * 0.85h * (255.0h / 253.0h);

                if (index == 7)
                    return (skin * 0.4h + 10.0h / 255.0h) * (255.0h / 252.0h);

                return half3(1, 1, 1);
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalInputs.normalWS;
                output.color = input.color;
                output.colorGroup = input.colorGroup;

                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half ghost = saturate(UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _Ghost));
                ClipByGhost(input.positionCS.xy, ghost);

                float3 normalWS = normalize(input.normalWS);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);

                Light mainLight = GetMainLight(shadowCoord, input.positionWS, half4(1, 1, 1, 1));

                half diffuse = saturate(dot(normalWS, mainLight.direction));
                half3 direct = mainLight.color * (diffuse * mainLight.shadowAttenuation);
                half3 ambient = SampleSH(normalWS) + UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _AmbientBoost);
                half3 baseColor = input.color.rgb * UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _Tint).rgb * GroupColorOf(input.colorGroup);
                half3 statusColor = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _StatusColor).rgb;
                half statusBlend = saturate(UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _StatusBlend));
                baseColor = lerp(baseColor, statusColor, statusBlend);
                half3 litColor = baseColor * (direct + ambient);
                half3 flashColor = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _DamageFlashColor).rgb;
                half flash = saturate(UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _DamageFlash));

                return half4(GrayedByGhost(lerp(litColor, flashColor, flash), ghost), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment

            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "CharacterGhost.hlsl"

            UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float, _AmbientBoost)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DamageFlashColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _DamageFlash)
                UNITY_DEFINE_INSTANCED_PROP(float4, _StatusColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _StatusBlend)
                UNITY_DEFINE_INSTANCED_PROP(float, _Ghost)
            UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)

            float3 _LightDirection;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ShadowVaryings ShadowVertex(ShadowAttributes input)
            {
                ShadowVaryings output = (ShadowVaryings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                // Normal bias would split the shadow between separate voxel faces.

                float3 biasedPositionWS = positionWS + _LightDirection * _ShadowBias.x;
                float4 positionCS = TransformWorldToHClip(biasedPositionWS);

                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                output.positionCS = positionCS;

                return output;
            }

            half4 ShadowFragment(ShadowVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                ClipByGhost(input.positionCS.xy, saturate(UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _Ghost)));

                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CharacterGhost.hlsl"

            UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _SkinColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _HairColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _EyeColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColorShade1)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColorShade2)
                UNITY_DEFINE_INSTANCED_PROP(float4, _ClothingColorShade3)
                UNITY_DEFINE_INSTANCED_PROP(float, _AmbientBoost)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DamageFlashColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _DamageFlash)
                UNITY_DEFINE_INSTANCED_PROP(float4, _StatusColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _StatusBlend)
                UNITY_DEFINE_INSTANCED_PROP(float, _Ghost)
            UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct DepthVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            DepthVaryings DepthVertex(DepthAttributes input)
            {
                DepthVaryings output = (DepthVaryings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);

                return output;
            }

            half4 DepthFragment(DepthVaryings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                ClipByGhost(input.positionCS.xy, saturate(UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _Ghost)));

                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}

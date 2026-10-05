// Материал частей персонажа: цвет вершины из .vox, умноженный на тонировку части.
//
// Отличий от ChunkVertexColor два. Первое: появилось свойство _Tint, и правило цвета такое —
// белый воксель даёт ровно цвет тонировки, серый даёт затемнённый её вариант. Второе:
// _Tint объявлено instanced-свойством, поэтому шесть частей персонажа с разными цветами
// всё равно уходят одним инстансовым вызовом, а цвет им можно ставить через
// MaterialPropertyBlock, не плодя материалы.
//
// Освещение то же самое, что у чанков: один направленный источник плюс сферические гармоники.
//
// ДВА СОСТОЯНИЯ ПОВЕРХ ОБЫЧНОГО ВИДА, и оба ставятся через MaterialPropertyBlock.
//
// _Ghost — невидимость. Цвет уходит в серый, а прозрачность сделана «сеткой»: пиксели
// выбрасываются по шуму (clip), а не смешиваются альфой. Так сделано потому, что честная
// альфа потребовала бы другой очереди рендера и выключенной записи в глубину — то есть
// второго материала и сортировки персонажа относительно мира. Выбрасывание пикселей даёт
// тот же эффект «сквозь него видно», не трогая ни очередь, ни глубину, и работает во всех
// трёх проходах сразу, так что у призрака слабеет и тень.
//
// Обводка состояния живёт НЕ здесь, а в отдельном шейдере OutlineHull.shader на своих
// объектах: её проход обязан идти после всех непрозрачных, иначе части персонажа затирают
// обводку друг друга в том порядке, в каком их рисуют.
Shader "CubePG/Character Vertex Color"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _AmbientBoost ("Ambient Boost", Range(0, 1)) = 0.05
        _DamageFlashColor ("Damage Flash Color", Color) = (1, 0.18, 0.08, 1)
        _DamageFlash ("Damage Flash", Range(0, 1)) = 0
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
            // Ключевые слова мягких теней перечисляются целиком: с URP 17 качество
            // фильтрации задаётся отдельными вариантами. Если объявить только
            // _SHADOWS_SOFT, при выбранном High пайплайн включит _SHADOWS_SOFT_HIGH,
            // такого варианта у шейдера не окажется, и он соберётся с жёсткой тенью
            // без фильтрации — самозатенение вылезет резкой однопиксельной полосой.
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CharacterGhost.hlsl"

            UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
                UNITY_DEFINE_INSTANCED_PROP(float, _AmbientBoost)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DamageFlashColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _DamageFlash)
                UNITY_DEFINE_INSTANCED_PROP(float, _Ghost)
            UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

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

                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half ghost = saturate(UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _Ghost));
                ClipByGhost(input.positionCS.xy, ghost);

                float3 normalWS = normalize(input.normalWS);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                // World position lets URP fade shadows outside their distance.
                // Without it, the fallback cascade can sample a false shadow near world Z = 0.
                Light mainLight = GetMainLight(shadowCoord, input.positionWS, half4(1, 1, 1, 1));

                half diffuse = saturate(dot(normalWS, mainLight.direction));
                half3 direct = mainLight.color * (diffuse * mainLight.shadowAttenuation);
                half3 ambient = SampleSH(normalWS) + UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _AmbientBoost);
                half3 baseColor = input.color.rgb * UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _Tint).rgb;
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
                UNITY_DEFINE_INSTANCED_PROP(float, _AmbientBoost)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DamageFlashColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _DamageFlash)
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
                // Normal bias pulls separate voxel faces apart and opens gaps in the shadow.
                // Keep depth bias without changing the character's shadow silhouette.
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
                UNITY_DEFINE_INSTANCED_PROP(float, _AmbientBoost)
                UNITY_DEFINE_INSTANCED_PROP(float4, _DamageFlashColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _DamageFlash)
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

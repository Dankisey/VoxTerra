// Материал воды воксельных чанков: тот же вершинный цвет, но прозрачный.
//
// Отдельный шейдер, а не второй материал на том же: у прозрачной геометрии другой режим
// смешивания, другая очередь рендера и выключенная запись в глубину, и всё это задаётся
// в проходе, а не свойством материала.
//
// Грани отсекаются с обеих сторон (Cull Off) намеренно: нижнюю грань воды мешер не выдаёт
// вовсе, и без этого поверхность моря пропадала бы, как только персонаж заходит под воду.
Shader "CubePG/Chunk Water Vertex Color"
{
    Properties
    {
        _Alpha ("Alpha", Range(0, 1)) = 0.65
        _AmbientBoost ("Ambient Boost", Range(0, 1)) = 0.15
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            // Ключевые слова мягких теней перечисляются целиком: с URP 17 качество
            // фильтрации задаётся отдельными вариантами. Если объявить только
            // _SHADOWS_SOFT, при выбранном High пайплайн включит _SHADOWS_SOFT_HIGH,
            // такого варианта у шейдера не окажется, и он соберётся с жёсткой тенью
            // без фильтрации — самозатенение вылезет резкой однопиксельной полосой.
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Alpha;
                float _AmbientBoost;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half4 color : COLOR;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;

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
                float3 normalWS = normalize(input.normalWS);

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                // World position lets URP fade shadows outside their distance.
                // Without it, the fallback cascade can sample a false shadow near world Z = 0.
                Light mainLight = GetMainLight(shadowCoord, input.positionWS, half4(1, 1, 1, 1));

                half diffuse = saturate(dot(normalWS, mainLight.direction));
                half3 direct = mainLight.color * (diffuse * mainLight.shadowAttenuation);
                half3 ambient = SampleSH(normalWS) + _AmbientBoost;

                return half4(input.color.rgb * (direct + ambient), _Alpha);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}

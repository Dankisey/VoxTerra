// Обводка состояния персонажа: белая у неуязвимости, красно-оранжевая у метки, своя у окна
// парирования. Рисуется копией меша, вывернутой наизнанку (Cull Front) и раздутой наружу:
// видно от неё только то, что вылезло за силуэт, потому что всё остальное закрывает сам
// персонаж по глубине.
//
// ОЧЕРЕДЬ — ПРОЗРАЧНАЯ, И ЭТО ГЛАВНОЕ. Персонаж собран из отдельных объектов: голова, торс,
// кисти, стопы. Если оболочку рисовать в непрозрачной очереди, она уходит в кадр сразу после
// своего куска — то есть ДО того, как в глубину попали остальные куски, — и следующий кусок
// затирает её собой. Снаружи это выглядело как «обводка через раз и почему-то не у головы».
// Прозрачная очередь идёт после всей непрозрачной геометрии, поэтому к моменту обводки
// в глубине уже лежит весь персонаж и весь мир.
//
// Раздувается оболочка НЕ по нормали, а от центра меша (_OutlineCenter): у воксельного куба
// нормали разные у каждой грани, и сдвиг по ним разорвал бы копию на шесть отдельных плиток.
// Сдвиг от центра зависит только от позиции вершины, поэтому три вершины в углу куба уезжают
// одинаково и оболочка остаётся цельной.
Shader "CubePG/Outline Hull"
{
    Properties
    {
        _OutlineColor ("Outline Color", Color) = (1, 1, 1, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.5)) = 0.06
        _OutlineCenter ("Outline Center", Vector) = (0, 0, 0, 0)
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
            Name "OutlineHull"
            Tags { "LightMode" = "UniversalForward" }

            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            UNITY_INSTANCING_BUFFER_START(UnityPerMaterial)
                UNITY_DEFINE_INSTANCED_PROP(float4, _OutlineColor)
                UNITY_DEFINE_INSTANCED_PROP(float, _OutlineWidth)
                UNITY_DEFINE_INSTANCED_PROP(float4, _OutlineCenter)
            UNITY_INSTANCING_BUFFER_END(UnityPerMaterial)

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float width = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _OutlineWidth);
                float3 center = UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _OutlineCenter).xyz;
                float3 fromCenter = input.positionOS.xyz - center;
                float distance = length(fromCenter);
                float3 direction = distance > 1e-5 ? fromCenter / distance : float3(0, 1, 0);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz + direction * width);

                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                return UNITY_ACCESS_INSTANCED_PROP(UnityPerMaterial, _OutlineColor);
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}

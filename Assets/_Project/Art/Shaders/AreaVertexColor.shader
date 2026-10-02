// Материал боевых областей: прозрачные воксельные кубики зоны, облака и метки на земле.
//
// Освещение здесь не считается вовсе, и это не экономия. Область — это подсветка поверх мира,
// а не предмет в нём: затенённое облако дыма в тени дома читалось бы как дым потемнее, то есть
// хуже, чем нужно. Ровно поэтому шейдер unlit, а цвет берётся из вершины и множится на оттенок
// материала.
//
// Оттенок вынесен свойством (_Tint) потому, что им же гасят область на исходе срока: альфа
// меняется каждый кадр через MaterialPropertyBlock, а меш при этом не пересобирается.
// Вершинный цвет остаётся вариацией яркости отдельных кубиков — из него и получается объём.
//
// По умолчанию материал двусторонний (Cull Off): внутрь облака камера заходит постоянно.
// Копия материала для замкнутых кубиков включает Cull Back, чтобы видеть только внешние грани.
// В глубину область не пишет (ZWrite Off) — две области, наложенные друг на друга, не должны
// вырезать друг в друге дырки.
Shader "CubePG/Area Vertex Color"
{
    Properties
    {
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 0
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
            Name "Unlit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                output.positionCS = GetVertexPositionInputs(input.positionOS.xyz).positionCS;
                output.color = input.color;

                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                return input.color * _Tint;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Unlit"
}

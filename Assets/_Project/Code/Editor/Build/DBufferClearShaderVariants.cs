using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace _Project.Code.Editor.Build
{
    /// <summary>Сохраняет программы очистки DBuffer, пока URP включает шейдер в ресурсы Player.</summary>
    public sealed class DBufferClearShaderVariants : IShaderVariantStripper
    {
        private const string SHADER_NAME = "Hidden/Universal Render Pipeline/DBufferClear";

        public bool active => UniversalRenderPipeline.asset != null;

        public bool CanRemoveVariant(Shader shader, ShaderSnippetData passData, ShaderCompilerData variantData)
        {
            // Без Decal Renderer Feature URP удаляет все варианты, но сохраняет ссылку на шейдер.
            // На Vulkan пустой шейдер вызывает ошибку при запуске Player.
            return shader.name != SHADER_NAME;
        }
    }
}

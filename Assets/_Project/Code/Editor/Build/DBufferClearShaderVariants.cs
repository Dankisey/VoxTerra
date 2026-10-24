using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace _Project.Code.Editor.Build
{
    public sealed class DBufferClearShaderVariants : IShaderVariantStripper
    {
        private const string SHADER_NAME = "Hidden/Universal Render Pipeline/DBufferClear";

        public bool active => UniversalRenderPipeline.asset != null;

        public bool CanRemoveVariant(Shader shader, ShaderSnippetData passData, ShaderCompilerData variantData)
        {
            // URP retains this shader reference after stripping; an empty shader fails on Vulkan.
            return shader.name != SHADER_NAME;
        }
    }
}

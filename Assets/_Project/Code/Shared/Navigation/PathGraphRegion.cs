using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Связная область внутри куска графа: клетки, между которыми эталонное тело ходит шагом и ступенью.</summary>
    public struct PathGraphRegion
    {
        public int3 Key;

        /// <summary>Середина клеток области — по ней считаются цены переходов и оценка остатка.</summary>
        public float3 Center;

        /// <summary>Чанк, которому принадлежит область: с ним она строится и выгружается.</summary>
        public int3 Chunk;
    }
}

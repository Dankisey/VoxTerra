using Unity.Mathematics;

namespace _Project.Code.Shared.Navigation
{
    /// <summary>Связная область внутри куска 8³: клетки, между которыми эталонное тело ходит шагом и ступенью.</summary>
    /// <remarks>
    /// Ключ области — её первая клетка в порядке обхода куска. Он не зависит от того, какой чанк строил
    /// область, поэтому переходы соседних чанков ссылаются на одни и те же области.
    /// </remarks>
    public struct PathGraphRegion
    {
        public int3 Key;

        /// <summary>Середина клеток области — по ней считаются цены переходов и оценка остатка.</summary>
        public float3 Center;

        /// <summary>Чанк, которому принадлежит область: с ним она строится и выгружается.</summary>
        public int3 Chunk;
    }
}

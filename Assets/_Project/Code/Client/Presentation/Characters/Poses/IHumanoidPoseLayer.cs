using _Project.Code.Shared.Characters;

namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Слой позы гуманоида: на каждую кость отдаёт цель или ничего.</summary>
    /// <remarks>
    /// Своё состояние слой продвигает отдельным шагом до сборки, а здесь только отвечает: сборщик спрашивает слои
    /// сверху вниз и может не дойти до нижних. Родители кости к этому моменту уже стоят на местах.
    /// </remarks>
    public interface IHumanoidPoseLayer
    {
        HumanoidPoseLayerKind Kind { get; }

        bool TryGetTarget(CreatureBone bone, in HumanoidPoseFrame frame, out BoneTarget target);
    }
}

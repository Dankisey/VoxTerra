namespace _Project.Code.Client.Presentation.Characters.Poses
{
    /// <summary>Слой, которому для своих целей нужна уже собранная поза под ним.</summary>
    /// <remarks>
    /// Лазание ставит корпус, меряет досягаемость от настоящих плеч и подбирает наклон — по одной кости этого не
    /// спросить. Сборщик собирает слои ниже, слой считает поверх них на самих костях как на черновике и
    /// запоминает итог, затем кадр собирается заново целиком. Черновик ничего не оставляет: сборка начинает
    /// каждую кость с позы покоя.
    /// </remarks>
    public interface IHumanoidPoseBeneathLayer : IHumanoidPoseLayer
    {
        /// <summary>Есть ли что считать в этом кадре; нет — сборщик не собирает позу под слоем отдельно.</summary>
        bool IsShown { get; }

        void ReadPoseBeneath(in HumanoidPoseFrame frame);
    }
}

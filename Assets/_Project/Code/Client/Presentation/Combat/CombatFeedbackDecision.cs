namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Что делать с пришедшим попаданием.</summary>
    public enum CombatFeedbackDecision
    {
        /// <summary>Показать целиком: цифру, вспышку, hit-stop и отдачу.</summary>
        Present,

        /// <summary>Уже показано ровно с этим числом.</summary>
        Skip,

        /// <summary>Уже показано, но с другим числом: поправить только цифру.</summary>
        CorrectAmount
    }
}

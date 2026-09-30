using System;

namespace _Project.Code.Shared.Combat
{
    /// <summary>Что делает нажатие кнопки действия.</summary>
    /// <remarks>
    /// Список закрытый и расширяется по мере нужды: каждый вид — своя проверка в коде, а не число
    /// в данных. Как и у правил удержания и отпускания, отдельные виды — отдельные классы.
    /// </remarks>
    [Serializable]
    public abstract class ActionPressRuleData
    {
    }

    /// <summary>Нажатие начинает действие.</summary>
    /// <remarks>
    /// Действие без этого правила нажатием не начать вовсе: так живут действия, которые запускает
    /// не кнопка игрока. Новое определение получает правило сразу, поэтому обычное действие
    /// о нём не думает.
    /// </remarks>
    [Serializable]
    public sealed class StartActionPressRuleData : ActionPressRuleData
    {
    }
}

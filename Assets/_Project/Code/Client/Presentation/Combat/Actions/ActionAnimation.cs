using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Actions
{
    /// <summary>Поза боевого действия, посчитанная кодом: удар или выстрел из лука.</summary>
    /// <remarks>
    /// Общий предок нужен ради одного поля в записи каталога отображения: удар, способность
    /// и выстрел — одинаковые боевые действия, а рисуются двумя видами движения.
    /// </remarks>
    public abstract class ActionAnimation : ScriptableObject
    {
        public abstract bool HasMotion { get; }
    }
}

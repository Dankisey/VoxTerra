using UnityEngine;

namespace _Project.Code.Shared.Inspector
{
    /// <summary>
    /// Поле <c>[SerializeReference]</c> рисуется в инспекторе выпадающим списком типов и полями выбранного
    /// типа прямо под ним, без вложенных заголовков.
    /// </summary>
    /// <remarks>Рисует его <c>TypeDropdownDrawer</c> в сборке редактора.</remarks>
    public sealed class TypeDropdownAttribute : PropertyAttribute
    {
    }
}

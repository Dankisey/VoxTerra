using _Project.Code.Shared.Gameplay.Features.Health;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Тот, по кому можно попасть, — игрок или существо — глазами клиентской косметики.</summary>
    /// <remarks>
    /// Предсказание удара, прицел и цифра урона спрашивают у цели одно и то же, кем бы она ни была.
    /// Без общего ответа у них появилась бы вторая копия логики под мобов, и копии разошлись бы молча.
    /// Всё здесь — из полей моста: у зрителя чужой сущности нет.
    /// </remarks>
    public interface ICombatantView
    {
        /// <summary>Жив ли ещё объект на сцене.</summary>
        bool IsAlive { get; }

        uint NetworkId { get; }
        bool IsOwner { get; }

        /// <summary>Умер ли по мнению сервера или предсказания: состояния объекта сцены для этого мало.</summary>
        bool IsDead { get; }

        /// <summary>Логические ступни — сетевой корень, без сглаживания графики.</summary>
        float3 FeetPosition { get; }

        /// <summary>Где тело нарисовано на экране: туда целится перекрестие.</summary>
        float3 VisibleFeetPosition { get; }

        /// <summary>Форма столкновений от сервера.</summary>
        MovementBody Shape { get; }

        bool IsInvulnerable(uint tick);

        /// <summary>Отбит ли удар, сделанный на этом тике; отбитый удар цифры не рисует.</summary>
        bool IsStrikeParriedAt(uint strikeTick);

        /// <summary>Сторона в бою из полей моста; <c>false</c> — ещё не приехала.</summary>
        bool TryGetParty(out CombatParty party);

        /// <summary>Вспышка и короткий наклон жертвы — без игрового прерывания.</summary>
        void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings);
    }
}

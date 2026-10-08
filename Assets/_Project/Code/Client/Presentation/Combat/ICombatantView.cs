using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat
{
    /// <summary>Тот, по кому можно попасть, — игрок или существо — глазами клиентской косметики.</summary>
    /// <remarks>
    /// Вью отвечает только за то, что видно на экране: где тело и как оно вздрагивает от удара.
    /// Боевое состояние — жив ли, неуязвим ли, на чьей стороне, помечен ли — косметика спрашивает
    /// у компонентов сущности по <see cref="NetworkId"/>: у клиента их кладёт в зеркало репликатор,
    /// у хоста это сама серверная сущность. Так на это хватает одной функции на вопрос, кто бы ни стоял.
    /// </remarks>
    public interface ICombatantView
    {
        /// <summary>Жив ли ещё объект на сцене.</summary>
        bool IsAlive { get; }

        uint NetworkId { get; }
        bool IsOwner { get; }

        /// <summary>Логические ступни — сетевой корень, без сглаживания графики.</summary>
        float3 FeetPosition { get; }

        /// <summary>Где тело нарисовано на экране: туда целится перекрестие.</summary>
        float3 VisibleFeetPosition { get; }

        /// <summary>Корень всего, что нарисовано на бойце: частей, оружия, навесного. <c>null</c>, пока тело не собрано.</summary>
        Transform VisibleBody { get; }

        /// <summary>Кость головы: застрявшее в голове поворачивается вместе с ней. <c>null</c> без арматуры.</summary>
        Transform HeadBone { get; }

        /// <summary>Кость груди или спины, с которой двигается торс: застрявшее в торсе поворачивается вместе с ней.</summary>
        Transform TorsoBone { get; }

        /// <summary>Видимая макушка в текущей позе, включая части головы и головной убор.</summary>
        Vector3 VisibleHeadTop { get; }

        /// <summary>Откуда на экране вылетает снаряд этого бойца в текущей позе.</summary>
        Vector3 VisibleLaunchPoint { get; }

        /// <summary>Форма столкновений от сервера.</summary>
        MovementBody Shape { get; }

        /// <summary>Кладёт в список меши видимых частей зоны тела (<c>BodyHitbox.HEAD_ZONE</c> или торс) в текущей позе.</summary>
        /// <remarks>По ним застрявший снаряд садится наконечником в саму модель, а не в коробку зоны.</remarks>
        void AddZoneMeshesTo(byte zone, List<MeshFilter> meshes);

        /// <summary>Вспышка и короткий наклон жертвы — без игрового прерывания.</summary>
        void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings);
    }
}

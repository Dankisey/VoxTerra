using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Shared.Gameplay.Features.Movement;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    /// <summary>Тот, по кому можно попасть, — игрок или существо — глазами клиентской косметики.</summary>
    /// <remarks>Боевое состояние косметика спрашивает у компонентов сущности по <see cref="NetworkId"/>, не у вью.</remarks>
    public interface ICombatantView
    {
        /// <summary>Жив ли ещё объект на сцене; боевую смерть отвечают компоненты.</summary>
        bool ExistsInScene { get; }

        CombatantRenderParts RenderParts { get; }

        uint NetworkId { get; }
        bool IsOwner { get; }

        float3 FeetPosition { get; }

        float3 VisibleFeetPosition { get; }

        /// <summary>Корень всего, что нарисовано на бойце: частей, оружия, навесного. <c>null</c>, пока тело не собрано.</summary>
        Transform VisibleBody { get; }

        /// <summary><c>null</c> без арматуры.</summary>
        Transform HeadBone { get; }

        /// <summary>Кость груди или спины, с которой двигается торс.</summary>
        Transform TorsoBone { get; }

        /// <summary>Включая части головы и головной убор.</summary>
        Vector3 VisibleHeadTop { get; }

        Vector3 VisibleLaunchPoint { get; }

        MovementBody Shape { get; }

        /// <remarks>По ним застрявший снаряд садится наконечником в саму модель, а не в коробку зоны.</remarks>
        void AddZoneMeshesTo(byte zone, List<MeshFilter> meshes);

        /// <summary>Вспышка и короткий наклон жертвы — без игрового прерывания.</summary>
        void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings);
    }
}

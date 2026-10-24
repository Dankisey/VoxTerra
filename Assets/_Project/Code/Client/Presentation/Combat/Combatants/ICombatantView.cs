using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat.Feedback;
using _Project.Code.Shared.Characters;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Net.Bridges;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Combat.Combatants
{
    public interface ICombatantView
    {
        bool ExistsInScene { get; }

        CombatantRenderParts RenderParts { get; }

        uint NetworkId { get; }
        bool IsOwner { get; }

        float3 FeetPosition { get; }

        float3 VisibleFeetPosition { get; }

        Transform VisibleBody { get; }

        Transform HeadBone { get; }

        Transform TorsoBone { get; }

        Vector3 VisibleHeadTop { get; }

        Vector3 VisibleLaunchPoint { get; }

        MovementBody Shape { get; }

        void AddZoneMeshesTo(byte zone, List<MeshFilter> meshes);

        bool TryGetVisibleActionDefinition(out VisibleCombatAction action, out CombatActionDefinition definition);

        bool TryGetPointNearBone(CreatureBone bone, Vector3 offset, out Vector3 position, out Quaternion rotation);

        void ApplyDamageReaction(Vector3 direction, float now, CombatFeedbackSettings settings);
    }
}

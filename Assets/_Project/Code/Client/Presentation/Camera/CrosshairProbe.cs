using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Movement;
using _Project.Code.Shared.Gameplay.Features.Projectile;
using _Project.Code.Shared.World;
using Unity.Mathematics;

namespace _Project.Code.Client.Presentation.Camera
{
    /// <summary>Пускает луч из камеры на экране по взгляду и говорит, что лежит под перекрестием.</summary>
    /// <remarks>
    /// Центр экрана один в боевом и свободном режиме: перекрестие в свободном не рисуется,
    /// но действие из него целится туда же. Направление берётся из курса и наклона команды,
    /// а не из поворота камеры: по ним же сервер проверяет присланную точку, и отдача камеры
    /// не имеет права уводить её с луча.
    /// </remarks>
    public sealed class CrosshairProbe
    {
        private const int INITIAL_CAPACITY = 16;
        private const float MIN_DISTANCE = 0.0001f;

        private readonly List<VisibleCharacter> _characters = new(INITIAL_CAPACITY);
        private readonly Comparison<VisibleCharacter> _byNetworkId = (left, right) => left.NetworkId.CompareTo(right.NetworkId);
        private readonly IWorld _world;
        private readonly CharacterViewRegistry _views;

        public CrosshairProbe(IWorld world, CharacterViewRegistry views)
        {
            _world = world;
            _views = views;
        }

        /// <param name="cameraPosition">Ноль — камеры ещё нет, и точки тогда нет тоже.</param>
        public CrosshairAim Probe(float3 cameraPosition, float yaw, float pitch)
        {
            bool hasCamera = math.lengthsq(cameraPosition) > MIN_DISTANCE;

            if (hasCamera == false)
                return CrosshairAim.None;

            CombatAimRay ray = new CombatAimRay(cameraPosition, BowMath.AimDirection(yaw, pitch));
            CollectVisibleCharacters();

            return CrosshairTargetFinder.Find(_world, ray, ClaimedAimPoint.MAX_DISTANCE, _characters);
        }

        /// <remarks>
        /// Позиция — у арматуры, а не у сетевого корня: сглаживание FishNet двигает именно её,
        /// и игрок видит персонажа там. Отсортированы по номеру, чтобы равные расстояния
        /// разводились одинаково.
        /// </remarks>
        private void CollectVisibleCharacters()
        {
            _characters.Clear();

            foreach (CharacterView view in _views.Views)
            {
                if (IsOtherLivingCharacter(view) == false)
                    continue;

                MovementBody shape = view.Shape;
                float3 feet = view.Rig.transform.position;
                _characters.Add(new VisibleCharacter(view.NetworkId, feet, shape.Radius, shape.Height));
            }

            _characters.Sort(_byNetworkId);
        }

        private static bool IsOtherLivingCharacter(CharacterView view)
        {
            bool isShown = view.IsAlive && view.IsOwner == false && view.IsDead == false;
            bool hasIdentity = view.NetworkId != CrosshairAim.NO_TARGET;
            bool hasShape = view.Shape.Height > MIN_DISTANCE;

            return isShown && hasIdentity && hasShape;
        }
    }
}

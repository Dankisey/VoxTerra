using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.CombatAction;
using _Project.Code.Shared.Gameplay.Features.Health;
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
        private readonly List<ICombatantView> _combatants = new(INITIAL_CAPACITY);
        private readonly Comparison<VisibleCharacter> _byNetworkId = (left, right) => left.NetworkId.CompareTo(right.NetworkId);
        private readonly IWorld _world;
        private readonly CombatantViews _views;
        private readonly GameContext _game;

        public CrosshairProbe(IWorld world, CombatantViews views, GameContext game)
        {
            _world = world;
            _views = views;
            _game = game;
        }

        /// <param name="cameraPosition">Ноль — камеры ещё нет, и точки тогда нет тоже.</param>
        public CrosshairAim Probe(float3 cameraPosition, float yaw, float pitch)
        {
            bool hasCamera = math.lengthsq(cameraPosition) > MIN_DISTANCE;

            if (hasCamera == false)
                return CrosshairAim.None;

            CombatAimRay ray = new CombatAimRay(cameraPosition, LookDirection.Of(yaw, pitch));
            CollectVisibleCharacters();

            return CrosshairTargetFinder.Find(_world, ray, ClaimedAimPoint.MAX_DISTANCE, _characters);
        }

        /// <remarks>
        /// Позиция — там, где тело нарисовано, а не у сетевого корня: у персонажа арматуру двигает
        /// сглаживание FishNet, и игрок видит его там. Существа под перекрестием те же цели, что
        /// и персонажи: по ним стреляют и на них вешают метку. Отсортированы по номеру, чтобы равные
        /// расстояния разводились одинаково.
        /// </remarks>
        private void CollectVisibleCharacters()
        {
            _characters.Clear();
            _views.CollectInto(_combatants);

            foreach (ICombatantView view in _combatants)
            {
                if (IsOtherLivingCharacter(view) == false)
                    continue;

                // Форма попадания — из сущности (у клиента её кладёт репликатор), место — видимое игроку.
                GameEntity entity = _game.GetEntityWithNetworkId(view.NetworkId);
                float3 feet = view.VisibleFeetPosition;
                BodyHitbox hitbox = HitboxOf(entity, view.Shape);
                hitbox.BoundsOf(feet, BodyHitboxFinder.RotationOf(entity), out float3 minimum, out float3 maximum);
                _characters.Add(new VisibleCharacter(view.NetworkId, minimum, maximum));
            }

            _characters.Sort(_byNetworkId);
        }

        private static BodyHitbox HitboxOf(GameEntity entity, MovementBody shape)
        {
            return entity != null && entity.hasBodyHitbox ? entity.bodyHitbox.Value : BodyHitbox.Standing(shape.Radius, shape.Height);
        }

        /// <remarks>Жив ли — по компонентам сущности: у клиента смерть в зеркало кладёт репликатор.</remarks>
        private bool IsOtherLivingCharacter(ICombatantView view)
        {
            bool isShown = view.IsAlive && view.IsOwner == false && LivingEntityFinder.Find(_game, view.NetworkId) != null;
            bool hasIdentity = view.NetworkId != CrosshairAim.NO_TARGET;
            bool hasShape = view.Shape.Height > MIN_DISTANCE;

            return isShown && hasIdentity && hasShape;
        }
    }
}

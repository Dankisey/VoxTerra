using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Gameplay.Features.Mob;
using _Project.Code.Shared.Combat.Definitions;
using UnityEngine;
using UnityEngine.Serialization;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <remarks>
    /// Клиентский: в хэш боевого контента не входит, и выделенный сервер его не тащит. Вид назван
    /// ссылкой на свой ассет, а тело — ассетом вида существа: одно и то же тело могут носить разные виды.
    /// </remarks>
    [CreateAssetMenu(fileName = "MobVisualCatalog", menuName = "CubePG/Mobs/Mob Visual Catalog")]
    public sealed class MobVisualCatalog : ScriptableObject
    {
        [Tooltip("Which body each kind of creature wears.")]
        [SerializeField] private List<MobVisual> _visuals = new List<MobVisual>();

        [Tooltip("Body colour and sparks for lasting statuses, shared by all mob kinds.")]
        [SerializeField] private List<MobStatusVisual> _statuses = new List<MobStatusVisual>();

        [Tooltip("How the body follows the pose of its attack. The pose itself is an asset of the action, listed in the action presentation catalog.")]
        [SerializeField] private MobAttackPoseSettings _attackPose = new MobAttackPoseSettings();

        public MobAttackPoseSettings AttackPose => _attackPose;

        public bool TryGetStatus(ushort statusId, out MobStatusLook look)
        {
            foreach (MobStatusVisual visual in _statuses)
            {
                if (visual == null || visual.StatusId != statusId)
                    continue;

                look = visual.Look;

                return look != null;
            }

            look = null;

            return false;
        }

        public MobPhaseLook PhaseLookOf(ushort speciesId)
        {
            foreach (MobVisual visual in _visuals)
            {
                if (visual != null && MobSpeciesDefinition.IdOf(visual.Species) == speciesId)
                    return visual.PhaseLook;
            }

            return null;
        }

        public void ApplyStatusForAuthoring(StatusDefinition status, MobStatusLook look)
        {
            ushort statusId = CombatDefinition.IdOf(status);
            _statuses.RemoveAll(candidate => candidate == null || candidate.StatusId == statusId);
            _statuses.Add(new MobStatusVisual(status, look));
        }

        public bool TryGetBody(ushort speciesId, out CreatureSpecies body)
        {
            foreach (MobVisual visual in _visuals)
            {
                bool isWanted = visual != null && visual.Body != null && MobSpeciesDefinition.IdOf(visual.Species) == speciesId;

                if (isWanted == false)
                    continue;

                body = visual.Body;

                return true;
            }

            body = null;

            return false;
        }

        /// <summary>Как над видом выглядит полоска здоровья; у видов без записи — обычная.</summary>
        public MobHealthBarLook HealthBarOf(ushort speciesId)
        {
            foreach (MobVisual visual in _visuals)
            {
                bool isWanted = visual != null && MobSpeciesDefinition.IdOf(visual.Species) == speciesId;

                if (isWanted)
                    return visual.HealthBar;
            }

            return MobHealthBarLook.Ordinary;
        }

        public bool TryGetWeapon(ushort speciesId, out MobWeaponVisual weapon)
        {
            foreach (MobVisual visual in _visuals)
            {
                if (visual == null || MobSpeciesDefinition.IdOf(visual.Species) != speciesId)
                    continue;

                weapon = visual.Weapon;

                return weapon != null;
            }

            weapon = null;

            return false;
        }

        /// <summary>Только для авторинга: заменяет прежнее тело.</summary>
        public MobVisual ApplyVisualForAuthoring(MobSpeciesDefinition species, CreatureSpecies body, MobWeaponVisual weapon = null)
        {
            MobVisual visual = new MobVisual(species, body, weapon);
            _visuals.RemoveAll(candidate => candidate == null || candidate.Species == species);
            _visuals.Add(visual);

            return visual;
        }
    }

    [Serializable]
    public sealed class MobVisual
    {
        [Tooltip("Kind of creature from the server settings.")]
        [SerializeField] private MobSpeciesDefinition _species;

        [Tooltip("Body this kind wears: rig, parts and gaits.")]
        [SerializeField] private CreatureSpecies _body;

        [Tooltip("Optional weapon in the hand of a humanoid: the bow of an archer, the club of a troll. Empty for creatures that attack with their body.")]
        [FormerlySerializedAs("_bow")] [SerializeField] private MobWeaponVisual _weapon;

        [Tooltip("How the health bar above this kind looks: a large creature gets a bigger one that stays while it is wounded.")]
        [SerializeField] private MobHealthBarLook _healthBar = MobHealthBarLook.Ordinary;

        [Tooltip("Optional body colour for a later combat phase.")]
        [SerializeField] private MobPhaseLook _phaseLook;

        public MobVisual()
        {
        }

        public MobVisual(MobSpeciesDefinition species, CreatureSpecies body, MobWeaponVisual weapon = null)
        {
            _species = species;
            _body = body;
            _weapon = weapon;
        }

        public MobSpeciesDefinition Species => _species;
        public CreatureSpecies Body => _body;
        public MobWeaponVisual Weapon => _weapon;
        public MobHealthBarLook HealthBar => _healthBar ?? MobHealthBarLook.Ordinary;
        public MobPhaseLook PhaseLook => _phaseLook;

        public void ApplyPhaseLookForAuthoring(MobPhaseLook look)
        {
            _phaseLook = look;
        }

        public void ApplyHealthBarForAuthoring(MobHealthBarLook look)
        {
            _healthBar = look;
        }
    }

    /// <remarks>Обычная полоска гаснет вскоре после удара; у крупного монстра она остаётся, пока он ранен.</remarks>
    [Serializable]
    public sealed class MobHealthBarLook
    {
        private const float ORDINARY_SCALE = 1f;

        [Tooltip("Size of the bar relative to the ordinary one.")]
        [Min(0.1f)] [SerializeField] private float _scale = ORDINARY_SCALE;

        [Tooltip("Keeps the bar while the creature is wounded instead of hiding it soon after a hit. A full heal at home hides it.")]
        [SerializeField] private bool _staysWhileWounded;

        public static MobHealthBarLook Ordinary => new MobHealthBarLook();

        public float Scale => _scale;
        public bool StaysWhileWounded => _staysWhileWounded;

        public static MobHealthBarLook Create(float scale, bool staysWhileWounded)
        {
            return new MobHealthBarLook
            {
                _scale = scale,
                _staysWhileWounded = staysWhileWounded
            };
        }
    }

    /// <remarks>
    /// Поза атаки — функция от тика, и догонять её незачем, пока фаза идёт. Сглаживание нужно на стыках, которых
    /// поза не рисует: прерывание посреди замаха, фаза, увиденная с опозданием. Поэтому оно короткое — иначе съело бы
    /// захлопывание пасти за короткую активную фазу.
    /// </remarks>
    [Serializable]
    public sealed class MobAttackPoseSettings
    {
        [Tooltip("How quickly the body catches up with its attack pose, in seconds. Keep it well under the two ticks of a bite, or the snap of the jaws turns soft.")]
        [Min(0.005f)] [SerializeField] private float _timeConstant = 0.025f;

        public float TimeConstant => _timeConstant;
    }
}

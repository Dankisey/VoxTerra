using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Gameplay.Features.Mob;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Как существа выглядят: какое тело носит вид, поза атаки и смерть.</summary>
    /// <remarks>
    /// Клиентский: в хэш боевого контента не входит, и выделенный сервер его не тащит. Вид назван
    /// ссылкой на свой ассет, а тело — ассетом из вехи M6: одно и то же тело могут носить разные виды.
    /// Полоски здоровья здесь нет: она у любого бойца одна и живёт в настройках отклика на попадание.
    /// </remarks>
    [CreateAssetMenu(fileName = "MobVisualCatalog", menuName = "CubePG/Mobs/Mob Visual Catalog")]
    public sealed class MobVisualCatalog : ScriptableObject
    {
        [Tooltip("Which body each kind of creature wears.")]
        [SerializeField] private List<MobVisual> _visuals = new List<MobVisual>();

        [Tooltip("How the body follows the pose of its attack. The pose itself is an asset of the action, listed in the action presentation catalog.")]
        [SerializeField] private MobAttackPoseSettings _attackPose = new MobAttackPoseSettings();

        [Tooltip("How a dead creature falls on its side before it disappears.")]
        [SerializeField] private MobDeathSettings _death = new MobDeathSettings();

        public MobAttackPoseSettings AttackPose => _attackPose;
        public MobDeathSettings Death => _death;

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

        /// <summary>Надевает виду тело, заменяя прежнее. Только для авторинга.</summary>
        public void ApplyVisualForAuthoring(MobSpeciesDefinition species, CreatureSpecies body)
        {
            _visuals.RemoveAll(visual => visual == null || visual.Species == species);
            _visuals.Add(new MobVisual(species, body));
        }
    }

    [Serializable]
    public sealed class MobVisual
    {
        [Tooltip("Kind of creature from the server settings.")]
        [SerializeField] private MobSpeciesDefinition _species;

        [Tooltip("Body this kind wears: rig, parts and gaits.")]
        [SerializeField] private CreatureSpecies _body;

        public MobVisual()
        {
        }

        public MobVisual(MobSpeciesDefinition species, CreatureSpecies body)
        {
            _species = species;
            _body = body;
        }

        public MobSpeciesDefinition Species => _species;
        public CreatureSpecies Body => _body;
    }

    /// <remarks>
    /// Поза атаки — функция от тика, и догонять её незачем, пока фаза идёт. Сглаживание нужно на
    /// стыках, которых поза не рисует: прерывание посреди замаха, фаза, увиденная с опозданием.
    /// Поэтому оно короткое — иначе съело бы захлопывание пасти за два активных тика.
    /// </remarks>
    [Serializable]
    public sealed class MobAttackPoseSettings
    {
        [Tooltip("How quickly the body catches up with its attack pose, in seconds. Keep it well under the two ticks of a bite, or the snap of the jaws turns soft.")]
        [Min(0.005f)] [SerializeField] private float _timeConstant = 0.025f;

        public float TimeConstant => _timeConstant;
    }

    [Serializable]
    public sealed class MobDeathSettings
    {
        [Tooltip("How far the dead body rolls onto its side, in degrees.")]
        [Range(0f, 180f)] [SerializeField] private float _rollDegrees = 90f;

        [Tooltip("How long the roll takes, in seconds.")]
        [Min(0.01f)] [SerializeField] private float _rollSeconds = 0.35f;

        public float RollDegrees => _rollDegrees;
        public float RollSeconds => _rollSeconds;
    }
}

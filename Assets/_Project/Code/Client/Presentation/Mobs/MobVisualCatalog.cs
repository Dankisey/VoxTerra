using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Gameplay.Features.Mob;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Как существа выглядят: какое тело носит вид и как оно следует позе атаки.</summary>
    /// <remarks>
    /// Клиентский: в хэш боевого контента не входит, и выделенный сервер его не тащит. Вид назван
    /// ссылкой на свой ассет, а тело — ассетом вида существа: одно и то же тело могут носить разные виды.
    /// Полоски здоровья здесь нет: она у любого бойца одна и живёт в настройках отклика на попадание.
    /// </remarks>
    [CreateAssetMenu(fileName = "MobVisualCatalog", menuName = "CubePG/Mobs/Mob Visual Catalog")]
    public sealed class MobVisualCatalog : ScriptableObject
    {
        [Tooltip("Which body each kind of creature wears.")]
        [SerializeField] private List<MobVisual> _visuals = new List<MobVisual>();

        [Tooltip("How the body follows the pose of its attack. The pose itself is an asset of the action, listed in the action presentation catalog.")]
        [SerializeField] private MobAttackPoseSettings _attackPose = new MobAttackPoseSettings();

        public MobAttackPoseSettings AttackPose => _attackPose;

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

        public bool TryGetBow(ushort speciesId, out MobBowVisual bow)
        {
            foreach (MobVisual visual in _visuals)
            {
                if (visual == null || MobSpeciesDefinition.IdOf(visual.Species) != speciesId)
                    continue;

                bow = visual.Bow;

                return bow != null;
            }

            bow = null;

            return false;
        }

        /// <summary>Надевает виду тело, заменяя прежнее. Только для авторинга.</summary>
        public void ApplyVisualForAuthoring(MobSpeciesDefinition species, CreatureSpecies body, MobBowVisual bow = null)
        {
            _visuals.RemoveAll(visual => visual == null || visual.Species == species);
            _visuals.Add(new MobVisual(species, body, bow));
        }
    }

    [Serializable]
    public sealed class MobVisual
    {
        [Tooltip("Kind of creature from the server settings.")]
        [SerializeField] private MobSpeciesDefinition _species;

        [Tooltip("Body this kind wears: rig, parts and gaits.")]
        [SerializeField] private CreatureSpecies _body;

        [Tooltip("Optional bow for a humanoid archer. Empty for creatures that attack with their body.")]
        [SerializeField] private MobBowVisual _bow;

        public MobVisual()
        {
        }

        public MobVisual(MobSpeciesDefinition species, CreatureSpecies body, MobBowVisual bow = null)
        {
            _species = species;
            _body = body;
            _bow = bow;
        }

        public MobSpeciesDefinition Species => _species;
        public CreatureSpecies Body => _body;
        public MobBowVisual Bow => _bow;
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
}

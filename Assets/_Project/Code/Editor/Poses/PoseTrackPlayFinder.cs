using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Combat;
using _Project.Code.Shared.Gameplay.Features.Ability;
using UnityEditor;

namespace _Project.Code.Editor.Poses
{
    /// <summary>Находит, кто в игре играет дорожку: удар, способность, выстрел, атаку гоблина, посадку.</summary>
    public sealed class PoseTrackPlayFinder
    {
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string PLAYER_ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const string GOBLIN_PATH = "Assets/_Project/Settings/Creatures/Goblin/Goblin.asset";
        private const ushort NO_ABILITY = 0;
        private const ushort NO_WEAPON = 0;

        private readonly CombatCatalog _combat = AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH);
        private readonly ActionPresentationCatalog _presentation = AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH);

        public List<PoseTrackPlay> FindPlaysOf(PoseTrack track)
        {
            List<PoseTrackPlay> plays = new List<PoseTrackPlay>();

            if (track == null || _combat == null || _presentation == null)
                return plays;

            AddWeaponPlays(track, plays);
            AddAbilityPlays(track, plays);
            AddCreatureShotPlays(track, plays);
            AddSeatPlays(track, plays);

            return plays;
        }

        private void AddWeaponPlays(PoseTrack track, List<PoseTrackPlay> plays)
        {
            foreach (WeaponDefinition weapon in _combat.Definitions.Weapons)
            {
                if (weapon is MeleeWeaponDefinition melee)
                    AddStrikePlays(track, melee, plays);

                bool isPlayingBow = weapon is BowWeaponDefinition bow
                    && _presentation.TryGetBow(bow, out BowAnimation shot)
                    && shot.Track == track;

                if (isPlayingBow)
                    plays.Add(new PlayerBowPlay($"Player: {weapon.name} shot", _combat, weapon.Id));
            }
        }

        private void AddStrikePlays(PoseTrack track, MeleeWeaponDefinition melee, List<PoseTrackPlay> plays)
        {
            for (int index = 0; index < melee.Strikes.Count; index++)
            {
                bool isPlayingTrack = _presentation.TryGetStrike(melee, index, out StrikeAnimation strike) && strike.Track == track;

                if (isPlayingTrack)
                {
                    string label = $"Player: {melee.name} strike {index + 1}";
                    plays.Add(new PlayerStrikePlay(label, _combat, melee.Id, default(AbilitySlots), CombatActionId.Katana, (byte)index));
                }
            }
        }

        /// <remarks>Способность показывается с первым оружием ближнего боя: часть способностей вынимает клинок.</remarks>
        private void AddAbilityPlays(PoseTrack track, List<PoseTrackPlay> plays)
        {
            ushort weaponId = FirstMeleeWeaponId();

            foreach (AbilityDefinition ability in _combat.Definitions.Abilities)
            {
                bool isPlayingTrack = _presentation.TryGetAbility(ability, out StrikeAnimation strike) && strike.Track == track;

                if (isPlayingTrack == false)
                    continue;

                AbilitySlots abilities = AbilitySlots.FromCatalog(_combat.Definitions, ability.Id, NO_ABILITY, NO_ABILITY);
                string label = $"Player: ability {ability.name}";
                plays.Add(new PlayerStrikePlay(label, _combat, weaponId, abilities, CombatActionId.Ability, AbilityRules.FIRST_SLOT));
            }
        }

        /// <summary>Выстрел лука, который не принадлежит оружию игрока, — атака существа: из стрелков-существ есть гоблин.</summary>
        private void AddCreatureShotPlays(PoseTrack track, List<PoseTrackPlay> plays)
        {
            foreach (ActionPresentation presentation in _presentation.Actions)
            {
                bool isCreatureShot = presentation?.Pose is BowAnimation shot
                    && shot.Track == track
                    && presentation.Action != null
                    && IsWeaponShot(presentation.Action) == false;

                if (isCreatureShot)
                    plays.Add(new GoblinShotPlay($"Goblin: {presentation.Action.name}", _combat, presentation.Action.Id));
            }
        }

        private void AddSeatPlays(PoseTrack track, List<PoseTrackPlay> plays)
        {
            CharacterAnimationSettings player = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(PLAYER_ANIMATION_PATH);
            CreatureSpecies goblin = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(GOBLIN_PATH);

            if (SeatOf(player) == track)
                plays.Add(new PlayerSeatPlay("Player: stagger seat", FirstMeleeWeaponId()));

            if (goblin != null && SeatOf(goblin.Animation) == track)
                plays.Add(new GoblinSeatPlay("Goblin: stagger seat"));
        }

        private static PoseTrack SeatOf(CharacterAnimationSettings animation)
        {
            return animation == null || animation.Body == null ? null : animation.Body.StaggerPose.Seat;
        }

        private bool IsWeaponShot(CombatActionDefinition action)
        {
            foreach (WeaponDefinition weapon in _combat.Definitions.Weapons)
            {
                if (weapon is BowWeaponDefinition bow && bow.Shot == action)
                    return true;
            }

            return false;
        }

        private ushort FirstMeleeWeaponId()
        {
            foreach (WeaponDefinition weapon in _combat.Definitions.Weapons)
            {
                if (weapon is MeleeWeaponDefinition)
                    return weapon.Id;
            }

            return NO_WEAPON;
        }
    }
}

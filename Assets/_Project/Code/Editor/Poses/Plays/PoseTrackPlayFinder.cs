using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Client.Presentation.Characters.Poses;
using _Project.Code.Client.Presentation.Combat.Actions;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Editor.Poses.Stands;
using _Project.Code.Shared.Combat.Actions;
using _Project.Code.Shared.Combat.Content;
using _Project.Code.Shared.Combat.Definitions;
using _Project.Code.Shared.Gameplay.Features.Ability;
using UnityEditor;

namespace _Project.Code.Editor.Poses.Plays
{
    /// <summary>Находит, кто в игре играет дорожку: удар, способность, выстрел, атаку гоблина, посадку.</summary>
    public sealed class PoseTrackPlayFinder
    {
        private const string COMBAT_PATH = "Assets/_Project/Settings/Combat/CombatCatalog.asset";
        private const string PRESENTATION_PATH = "Assets/_Project/Settings/Combat/ActionPresentationCatalog.asset";
        private const string PLAYER_ANIMATION_PATH = "Assets/_Project/Settings/Characters/CharacterAnimationSettings.asset";
        private const ushort NO_ABILITY = 0;
        private const ushort NO_WEAPON = 0;
        private const ushort PREVIEW_ABILITY_ID = 1;

        private readonly CombatCatalog _combat;
        private readonly ActionPresentationCatalog _presentation;

        private PoseMotionPreview _motion = new PoseMotionPreview();

        public PoseTrackPlayFinder() : this(
            AssetDatabase.LoadAssetAtPath<CombatCatalog>(COMBAT_PATH),
            AssetDatabase.LoadAssetAtPath<ActionPresentationCatalog>(PRESENTATION_PATH)
        )
        {
        }

        public PoseTrackPlayFinder(CombatCatalog combat, ActionPresentationCatalog presentation)
        {
            _combat = combat;
            _presentation = presentation;
        }

        public string WeaponNameOf(ushort id)
        {
            foreach (WeaponDefinition weapon in _combat.Definitions.Weapons)
            {
                if (weapon != null && weapon.Id == id)
                    return weapon.name;
            }

            return "Unarmed";
        }

        public PoseTrackPlayFinder WithMotion(PoseMotionPreview motion)
        {
            _motion = motion;

            return this;
        }

        public List<PoseTrackPlay> FindPlaysOf(PoseTrack track)
        {
            List<PoseTrackPlay> plays = new List<PoseTrackPlay>();

            if (track == null || _combat == null || _presentation == null)
                return plays;

            AddWeaponPlays(track, plays);
            AddAbilityPlays(track, plays);
            AddCreatureShotPlays(track, plays);
            AddCreatureStrikePlays(track, plays);
            AddSeatPlays(track, plays);
            AddMotionPlays(track, plays);

            return plays;
        }

        private void AddMotionPlays(PoseTrack track, List<PoseTrackPlay> plays)
        {
            CharacterAnimationSettings player = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(PLAYER_ANIMATION_PATH);
            CreatureSpecies goblin = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(MobStandBody.Goblin.SpeciesPath);

            if (player != null && player.Body != null)
            {
                if (player.Body.SwimPose.Track == track)
                    AddPlayerMotionPlays(plays, player, PosePreviewMotionKind.Swim);

                if (player.Body.GlidePose.Track == track)
                    AddPlayerMotionPlays(plays, player, PosePreviewMotionKind.Glide);

                if (player.Body.ClimbPose.Track == track)
                    AddPlayerClimbPlays(plays);
            }

            bool isGoblinSwimming = goblin != null && goblin.Animation != null && goblin.Animation.Body != null
                && goblin.Animation.Body.SwimPose.Track == track;

            if (isGoblinSwimming)
                plays.Add(new GoblinSwimPlay("Goblin: swimming", _combat, goblin.Animation, _motion));

            bool isGoblinClimbing = goblin != null && goblin.Animation != null && goblin.Animation.Body != null
                && goblin.Animation.Body.ClimbPose.Track == track;

            if (isGoblinClimbing)
                plays.Add(new GoblinClimbPlay("Goblin: climbing and mantle"));

            bool isGoblinCarried = goblin != null && goblin.Animation != null && goblin.Animation.Body != null
                && goblin.Animation.Body.CarriedPose.Track == track;

            if (isGoblinCarried)
                plays.Add(new GoblinCarriedPlay("Goblin: held and thrown"));
        }

        private void AddPlayerClimbPlays(List<PoseTrackPlay> plays)
        {
            foreach (PoseClimbCourseKind kind in System.Enum.GetValues(typeof(PoseClimbCourseKind)))
            {
                string label = "Player: " + kind;
                plays.Add(new PlayerClimbPlay(label, NO_WEAPON, kind));

                foreach (WeaponDefinition weapon in _combat.Definitions.Weapons)
                {
                    if (weapon != null)
                        plays.Add(new PlayerClimbPlay(label, weapon.Id, kind));
                }
            }
        }

        private void AddPlayerMotionPlays(List<PoseTrackPlay> plays, CharacterAnimationSettings animation, PosePreviewMotionKind kind)
        {
            AbilitySlots abilities = AbilitySlots.FromCatalog(_combat.Definitions, PREVIEW_ABILITY_ID, NO_ABILITY, NO_ABILITY);
            string label = kind == PosePreviewMotionKind.Swim ? "Player: swimming" : "Player: gliding";
            plays.Add(PlayerMotionOf(label, NO_WEAPON, kind, animation, abilities));

            foreach (WeaponDefinition weapon in _combat.Definitions.Weapons)
            {
                if (weapon != null)
                    plays.Add(PlayerMotionOf(label, weapon.Id, kind, animation, abilities));
            }
        }

        private PlayerMotionPlay PlayerMotionOf(string label, ushort weaponId, PosePreviewMotionKind kind, CharacterAnimationSettings animation, AbilitySlots abilities)
        {
            PlayerStrikePlay attack = new PlayerStrikePlay("Swimming ability", _combat, weaponId, abilities, CombatActionId.Ability, AbilityRules.FIRST_SLOT);

            return new PlayerMotionPlay(label, weaponId, kind, animation, _motion).WithAttack(attack);
        }

        private void AddWeaponPlays(PoseTrack track, List<PoseTrackPlay> plays)
        {
            foreach (WeaponDefinition weapon in _combat.Definitions.Weapons)
            {
                if (weapon is MeleeWeaponDefinition melee)
                    AddStrikePlays(track, melee, plays);

                BowWeaponDefinition bow = weapon as BowWeaponDefinition;
                bool isPlayingBow = bow != null
                    && _presentation.TryGetBow(bow, out BowAnimation shot)
                    && shot.Track == track;

                if (isPlayingBow)
                    plays.Add(new PlayerBowPlay($"Player: {bow.Shot.name}", _combat, weapon.Id));
            }
        }

        private void AddStrikePlays(PoseTrack track, MeleeWeaponDefinition melee, List<PoseTrackPlay> plays)
        {
            for (int index = 0; index < melee.Strikes.Count; index++)
            {
                bool isPlayingTrack = _presentation.TryGetStrike(melee, index, out StrikeAnimation strike) && strike.Track == track;

                if (isPlayingTrack)
                {
                    string label = $"Player: {melee.StrikeActionAt(index).name}, strike {index + 1}";
                    plays.Add(new PlayerStrikePlay(label, _combat, melee.Id, default(AbilitySlots), CombatActionId.Katana, (byte)index));
                }
            }
        }

        /// <remarks>Телесный жест совместим с любым оружием; вынимающий клинок — с оружием ближнего боя.</remarks>
        private void AddAbilityPlays(PoseTrack track, List<PoseTrackPlay> plays)
        {
            foreach (AbilityDefinition ability in _combat.Definitions.Abilities)
            {
                bool isPlayingTrack = _presentation.TryGetAbility(ability, out StrikeAnimation strike) && strike.Track == track;

                if (isPlayingTrack == false)
                    continue;

                AbilitySlots abilities = AbilitySlots.FromCatalog(_combat.Definitions, ability.Id, NO_ABILITY, NO_ABILITY);
                string label = $"Player: ability {ability.name}";

                if (strike.DrawsFromSheath == false)
                    plays.Add(new PlayerStrikePlay(label, _combat, NO_WEAPON, abilities, CombatActionId.Ability, AbilityRules.FIRST_SLOT));

                foreach (WeaponDefinition weapon in _combat.Definitions.Weapons)
                {
                    bool isCompatible = weapon != null && (strike.DrawsFromSheath == false || weapon is MeleeWeaponDefinition);

                    if (isCompatible)
                    {
                        PoseTrackPlay play = new PlayerStrikePlay(label, _combat, weapon.Id, abilities, CombatActionId.Ability, AbilityRules.FIRST_SLOT);

                        if (strike.DrawsFromSheath)
                            play.WithWeaponPose();

                        plays.Add(play);
                    }
                }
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

        /// <summary>Удар, который не принадлежит ни оружию игрока, ни способности, — атака существа: из бьющих гуманоидов есть тролль.</summary>
        private void AddCreatureStrikePlays(PoseTrack track, List<PoseTrackPlay> plays)
        {
            foreach (ActionPresentation presentation in _presentation.Actions)
            {
                bool isCreatureStrike = presentation?.Pose is StrikeAnimation strike
                    && strike.Track == track
                    && presentation.Action != null
                    && presentation.Action is AbilityDefinition == false
                    && IsWeaponStrike(presentation.Action) == false;

                if (isCreatureStrike)
                    plays.Add(new TrollStrikePlay($"Troll: {presentation.Action.name}", _combat, presentation.Action.Id));
            }
        }

        private void AddSeatPlays(PoseTrack track, List<PoseTrackPlay> plays)
        {
            CharacterAnimationSettings player = AssetDatabase.LoadAssetAtPath<CharacterAnimationSettings>(PLAYER_ANIMATION_PATH);

            if (SeatOf(player) == track)
            {
                plays.Add(new PlayerSeatPlay("Player: stagger seat", NO_WEAPON));

                foreach (WeaponDefinition weapon in _combat.Definitions.Weapons)
                {
                    if (weapon != null)
                        plays.Add(new PlayerSeatPlay("Player: stagger seat", weapon.Id));
                }
            }

            AddMobSeatPlay(track, MobStandBody.Goblin, "Goblin: stagger seat", plays);
            AddMobSeatPlay(track, MobStandBody.Troll, "Troll: stagger seat", plays);
        }

        private static void AddMobSeatPlay(PoseTrack track, MobStandBody body, string label, List<PoseTrackPlay> plays)
        {
            CreatureSpecies species = AssetDatabase.LoadAssetAtPath<CreatureSpecies>(body.SpeciesPath);

            if (species != null && SeatOf(species.Animation) == track)
                plays.Add(new MobSeatPlay(label, body));
        }

        private static PoseTrack SeatOf(CharacterAnimationSettings animation)
        {
            return animation == null || animation.Body == null ? null : animation.Body.StaggerPose.Seat;
        }

        private bool IsWeaponStrike(CombatActionDefinition action)
        {
            foreach (WeaponDefinition weapon in _combat.Definitions.Weapons)
            {
                if (weapon is MeleeWeaponDefinition melee == false)
                    continue;

                for (int index = 0; index < melee.Strikes.Count; index++)
                {
                    if (melee.StrikeActionAt(index) == action)
                        return true;
                }
            }

            return false;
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

    }
}

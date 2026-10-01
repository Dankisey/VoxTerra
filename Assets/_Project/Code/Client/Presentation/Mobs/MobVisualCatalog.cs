using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Creatures;
using _Project.Code.Shared.Gameplay.Features.Mob;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Mobs
{
    /// <summary>Как существа выглядят: какое тело носит вид, полоска здоровья, выпад атаки и смерть.</summary>
    /// <remarks>
    /// Клиентский: в хэш боевого контента не входит, и выделенный сервер его не тащит. Вид назван
    /// ссылкой на свой ассет, а тело — ассетом из вехи M6: одно и то же тело могут носить разные виды.
    /// </remarks>
    [CreateAssetMenu(fileName = "MobVisualCatalog", menuName = "CubePG/Mobs/Mob Visual Catalog")]
    public sealed class MobVisualCatalog : ScriptableObject
    {
        [Tooltip("Which body each kind of creature wears.")]
        [SerializeField] private List<MobVisual> _visuals = new List<MobVisual>();

        [Tooltip("Health bar over a creature that was hit a moment ago.")]
        [SerializeField] private MobHealthBarSettings _healthBar = new MobHealthBarSettings();

        [Tooltip("How the body shows an attack: a short pull back on the wind up and a lunge on the strike.")]
        [SerializeField] private MobLungeSettings _lunge = new MobLungeSettings();

        [Tooltip("How a dead creature falls on its side before it disappears.")]
        [SerializeField] private MobDeathSettings _death = new MobDeathSettings();

        public MobHealthBarSettings HealthBar => _healthBar;
        public MobLungeSettings Lunge => _lunge;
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

    [Serializable]
    public sealed class MobHealthBarSettings
    {
        [Tooltip("How long the bar stays after the last hit, in ticks. 30 ticks are one second.")]
        [Min(1)] [SerializeField] private int _shownTicks = 90;

        [Tooltip("Width of a full bar, in meters.")]
        [Min(0.05f)] [SerializeField] private float _width = 0.9f;

        [Tooltip("Height of the bar, in meters.")]
        [Min(0.01f)] [SerializeField] private float _height = 0.1f;

        [Tooltip("Gap between the top of the body and the bar, in meters.")]
        [Min(0f)] [SerializeField] private float _gapAboveBody = 0.35f;

        [Tooltip("Colour of the empty part of the bar.")]
        [SerializeField] private Color _backgroundColor = new Color(0.05f, 0.05f, 0.05f, 0.8f);

        [Tooltip("Colour of the health left.")]
        [SerializeField] private Color _fillColor = new Color(0.85f, 0.12f, 0.08f, 1f);

        public int ShownTicks => _shownTicks;
        public float Width => _width;
        public float Height => _height;
        public float GapAboveBody => _gapAboveBody;
        public Color BackgroundColor => _backgroundColor;
        public Color FillColor => _fillColor;
    }

    [Serializable]
    public sealed class MobLungeSettings
    {
        [Tooltip("How far the body pulls back during the wind up, in meters.")]
        [Min(0f)] [SerializeField] private float _windupPullBack = 0.15f;

        [Tooltip("How far the body lunges forward on the strike, in meters.")]
        [Min(0f)] [SerializeField] private float _strikeLunge = 0.45f;

        [Tooltip("How quickly the body follows to its pose, in seconds. Smaller is snappier.")]
        [Min(0.01f)] [SerializeField] private float _timeConstant = 0.06f;

        public float WindupPullBack => _windupPullBack;
        public float StrikeLunge => _strikeLunge;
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

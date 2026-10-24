using System;
using System.Collections.Generic;
using _Project.Code.Shared.Gameplay.Features.Mob;
using UnityEngine;

namespace _Project.Code.Shared.Gameplay.Features.Spawn
{
    [Serializable]
    public sealed class MobSpeciesChance
    {
        private const int DEFAULT_WEIGHT = 1;
        private const int NO_WEIGHT = 0;

        [Tooltip("Kind of creature this line puts in the world.")]
        [SerializeField] private MobSpeciesDefinition _species;

        [Tooltip("How often this kind comes up compared to the other lines of the same list. Zero turns the line off.")]
        [Min(0)] [SerializeField] private int _weight = DEFAULT_WEIGHT;

        public MobSpeciesChance()
        {
        }

        public MobSpeciesChance(MobSpeciesDefinition species)
        {
            _species = species;
        }

        public MobSpeciesDefinition Species => _species;
        public int Weight => _weight;
        public bool CanComeUp => _species != null && _weight > NO_WEIGHT;

        public MobSpeciesChance WithWeight(int weight)
        {
            _weight = weight;

            return this;
        }
    }
    }

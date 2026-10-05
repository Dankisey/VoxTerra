using System;
using _Project.Code.Shared.Inspector;
using _Project.Code.Shared.Randomness;
using Unity.Mathematics;
using UnityEngine;

namespace _Project.Code.Shared.AI.Conditions
{
    /// <summary>Существо пробыло в состоянии случайное число тиков из диапазона.</summary>
    /// <remarks>
    /// Число бросается потоком <see cref="RandomStream.DecisionJitter"/> от тика входа: за одно пребывание
    /// в состоянии оно одно и то же, а соседи по стае не встают с места в один тик.
    /// </remarks>
    [Serializable]
    [InspectorNameForType("Time In State", "Has been in this state for a random time between the two numbers.")]
    public sealed class TimeInStateConditionData : MobConditionData
    {
        [Tooltip("Shortest time, in ticks. 30 ticks are one second.")]
        [Min(0)] [SerializeField] private int _minTicks;

        [Tooltip("Longest time, in ticks. Equal to the shortest for a fixed time.")]
        [Min(0)] [SerializeField] private int _maxTicks;

        public static TimeInStateConditionData Create(int minTicks, int maxTicks)
        {
            return new TimeInStateConditionData
            {
                _minTicks = minTicks,
                _maxTicks = maxTicks
            };
        }

        protected override bool Check(in MobSituation situation)
        {
            RandomKey key = RandomKey.Of(RandomStream.DecisionJitter, situation.WorldSeed)
                .WithSubject(situation.NetworkId)
                .WithTick(situation.StateEnteredAtTick);
            int longest = math.max(_minTicks, _maxTicks);
            int wantedTicks = DeterministicRandom.Range(key, _minTicks, longest + 1);

            return situation.TicksInState >= wantedTicks;
        }
    }
}

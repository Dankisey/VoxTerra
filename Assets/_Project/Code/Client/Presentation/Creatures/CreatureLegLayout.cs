using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Creatures
{
    /// <summary>
    /// Раскладывает ноги арматуры по поясам шагателя: где стоит каждый пояс и какие у его
    /// ног размеры.
    /// </summary>
    /// <remarks>
    /// Всё снимается с позы покоя, а не задаётся числами: у каждой арматуры свои пояса,
    /// и число в настройках разъехалось бы со скриптом сборки при первой правке пропорций.
    /// Порядок ног — порядок конечностей в описании арматуры, парами «левая, правая»;
    /// его стережёт <see cref="CreatureRigValidation"/>.
    ///
    /// Пояс стоит посередине между суставами своей пары, а высоты берутся у левой ноги:
    /// арматура симметрична, и двух разных ответов у пары не бывает.
    /// </remarks>
    public static class CreatureLegLayout
    {
        /// <summary>Пояса ног и кости стоп по порядку ног.</summary>
        /// <remarks>
        /// Тело делится между поясами пополам между их суставами: передний несёт всё впереди
        /// середины до кончика морды, задний — всё позади до конца торса.
        /// </remarks>
        public static LegPairLayout[] PairsOf(
            CharacterRigView rig,
            float scale,
            CharacterAnimationSettings settings,
            float bodyFront,
            float bodyBack,
            float bodyHalfWidth,
            out CreatureBone[] feet)
        {
            List<CreatureLimb> legs = LegsOf(rig.Definition);
            LegPairLayout[] pairs = new LegPairLayout[legs.Count / 2];

            feet = new CreatureBone[legs.Count];

            for (int leg = 0; leg < legs.Count; leg++)
                feet[leg] = legs[leg].Tip;

            for (int pair = 0; pair < pairs.Length; pair++)
            {
                CreatureLimb left = legs[pair * 2];
                Vector3 joint = JointRestOf(rig, pair);
                float ankleHeight = rig.RestPositionOf(left.Tip).y * scale;
                CharacterProportions body = CharacterProportions.ForLegs(scale, ankleHeight, joint.y * scale, settings);

                pairs[pair] = new LegPairLayout(joint.z * scale, body);
            }

            for (int pair = 0; pair < pairs.Length; pair++)
            {
                float groundTo = pair == 0
                    ? bodyFront * scale
                    : (pairs[pair - 1].ForwardOffset + pairs[pair].ForwardOffset) * 0.5f;
                float groundFrom = pair == pairs.Length - 1
                    ? bodyBack * scale
                    : (pairs[pair].ForwardOffset + pairs[pair + 1].ForwardOffset) * 0.5f;

                pairs[pair] = new LegPairLayout(pairs[pair].ForwardOffset, pairs[pair].Body, groundFrom, groundTo, bodyHalfWidth * scale);
            }

            return pairs;
        }

        /// <summary>Сустав пояса в позе покоя, в осях корня: середина между суставами пары.</summary>
        public static Vector3 JointRestOf(CharacterRigView rig, int pair)
        {
            List<CreatureLimb> legs = LegsOf(rig.Definition);
            Vector3 left = rig.RestPositionOf(legs[pair * 2].Root);
            Vector3 right = rig.RestPositionOf(legs[pair * 2 + 1].Root);

            return (left + right) * 0.5f;
        }

        private static List<CreatureLimb> LegsOf(CreatureRigDefinition rig)
        {
            List<CreatureLimb> legs = new List<CreatureLimb>();

            for (int i = 0; i < rig.Limbs.Count; i++)
            {
                if (rig.Limbs[i].Kind == CreatureLimbKind.Leg)
                    legs.Add(rig.Limbs[i]);
            }

            return legs;
        }
    }
}

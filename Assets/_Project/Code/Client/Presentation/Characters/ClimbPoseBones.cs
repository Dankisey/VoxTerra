using System.Collections.Generic;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters
{
    /// <summary>Кости позы лазания: поза под ней на этот кадр и запись поверх неё с весом лазания.</summary>
    internal sealed class ClimbPoseBones
    {
        public const int HIPS = 0;
        public const int SPINE = 1;
        public const int CHEST = 2;
        public const int LEFT_HAND = 3;
        public const int RIGHT_HAND = 4;
        public const int LEFT_FOOT = 5;
        public const int RIGHT_FOOT = 6;
        public const int HEAD = 7;

        private static readonly CreatureBone[] _bones =
        {
            CreatureBone.Hips,
            CreatureBone.Spine,
            CreatureBone.Chest,
            CreatureBone.LeftHand,
            CreatureBone.RightHand,
            CreatureBone.LeftFoot,
            CreatureBone.RightFoot,
            CreatureBone.Head
        };

        private readonly Vector3[] _localPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _localRotations = new Quaternion[_bones.Length];
        private readonly Vector3[] _worldPositions = new Vector3[_bones.Length];
        private readonly Quaternion[] _worldRotations = new Quaternion[_bones.Length];

        public static IReadOnlyList<CreatureBone> All => _bones;

        public float Weight { get; private set; }

        public static CreatureBone BoneAt(int index)
        {
            return _bones[index];
        }

        /// <summary>Запоминает позу под лазанием: смешивать с весом надо с ней, а не с прошлым кадром.</summary>
        public void Capture(CreatureRigView rig, float weight)
        {
            Weight = weight;

            for (int index = 0; index < _bones.Length; index++)
            {
                Transform bone = rig.BoneOf(_bones[index]);

                if (bone == null)
                    continue;

                _localPositions[index] = bone.localPosition;
                _localRotations[index] = bone.localRotation;
                _worldPositions[index] = bone.position;
                _worldRotations[index] = bone.rotation;
            }
        }

        /// <summary>Возвращает кости в позу под лазанием — для того, кто не собирает кадр заново.</summary>
        public void Restore(CreatureRigView rig)
        {
            for (int index = 0; index < _bones.Length; index++)
            {
                Transform bone = rig.BoneOf(_bones[index]);

                if (bone != null)
                    bone.SetLocalPositionAndRotation(_localPositions[index], _localRotations[index]);
            }
        }

        /// <summary>Где кость стояла под лазанием: конечность без опоры остаётся там.</summary>
        public Vector3 BeneathPositionOf(int index)
        {
            return _worldPositions[index];
        }

        public void Place(CreatureRigView rig, int index, Vector3 position, Quaternion rotation)
        {
            Transform bone = rig.BoneOf(_bones[index]);

            if (bone == null)
                return;

            bone.SetPositionAndRotation(
                Vector3.Lerp(_worldPositions[index], position, Weight),
                Quaternion.Slerp(_worldRotations[index], rotation, Weight)
            );
        }

        public void Turn(CreatureRigView rig, int index, Quaternion rotation)
        {
            Transform bone = rig.BoneOf(_bones[index]);

            if (bone != null)
                bone.rotation = Quaternion.Slerp(_worldRotations[index], rotation, Weight);
        }

        /// <param name="leanDegrees">Плюс — к стене, минус — от неё.</param>
        /// <param name="surge">Отставание или рывок тела относительно ровного хода по стене, в метрах.</param>
        public void PlaceTorso(in ClimbPoseFrame frame, float leanDegrees, Vector3 surge)
        {
            CreatureRigView rig = frame.Rig;
            Quaternion leaning = frame.Rotation * Quaternion.AngleAxis(leanDegrees, Vector3.right);
            Vector3 hips = frame.HipsAt() + surge;

            Place(rig, HIPS, hips, leaning * rig.RestRotationOf(CreatureBone.Hips));
            Turn(rig, SPINE, leaning * rig.RestRotationOf(CreatureBone.Spine));
            Turn(rig, CHEST, leaning * rig.RestRotationOf(CreatureBone.Chest));
        }

        public void TiltHead(in ClimbPoseFrame frame, float upDegrees)
        {
            Quaternion lookingUp = frame.Rotation * Quaternion.AngleAxis(-upDegrees, Vector3.right);

            Turn(frame.Rig, HEAD, lookingUp * frame.Rig.RestRotationOf(CreatureBone.Head));
        }
    }
}

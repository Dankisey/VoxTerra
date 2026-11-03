using System;
using _Project.Code.Shared.Characters;
using UnityEngine;

namespace _Project.Code.Client.Presentation.Characters.Hands
{
    [Serializable]
    public sealed class HandShapeSettings
    {
        [Tooltip("Time for a hand to change from one shape to another, in seconds. Short, so fingers never lag behind a strike.")]
        [SerializeField, Min(0.01f)] private float _blendSeconds = 0.08f;

        [Tooltip("Hanging hand while standing, walking, and running. The little finger curls a bit more than the index finger.")]
        [SerializeField] private HandShapeAngles _relaxed = new HandShapeAngles(
            new Vector3(10f, 15f, 8f),
            new Vector3(15f, 20f, 10f),
            new Vector3(20f, 25f, 15f),
            new Vector3(10f, 10f, 10f)
        );

        [Tooltip("Hand around a blade handle, a climbing hold, or a glider bar. Lower fingers close tighter.")]
        [SerializeField] private HandShapeAngles _bladeGrip = new HandShapeAngles(
            new Vector3(70f, 80f, 40f),
            new Vector3(75f, 85f, 45f),
            new Vector3(85f, 90f, 50f),
            new Vector3(0f, 80f, 30f)
        );

        [Tooltip("Hand holding the bow: fingers wrap loosely, the bow rests between thumb and index finger.")]
        [SerializeField] private HandShapeAngles _bowGrip = new HandShapeAngles(
            new Vector3(55f, 60f, 30f),
            new Vector3(60f, 60f, 30f),
            new Vector3(65f, 65f, 35f),
            new Vector3(0f, 60f, 20f)
        );

        [Tooltip("Hand drawing the bowstring or holding a thrown item: three fingers hooked at the middle joint.")]
        [SerializeField] private HandShapeAngles _pinch = new HandShapeAngles(
            new Vector3(10f, 85f, 25f),
            new Vector3(10f, 85f, 25f),
            new Vector3(10f, 85f, 25f),
            new Vector3(0f, 40f, 20f)
        );

        [Tooltip("Closed fist for empty-hand strikes.")]
        [SerializeField] private HandShapeAngles _fist = new HandShapeAngles(
            new Vector3(90f, 95f, 70f),
            new Vector3(90f, 95f, 70f),
            new Vector3(90f, 95f, 70f),
            new Vector3(-30f, 90f, 40f)
        );

        [Tooltip("Open hand for swimming, jumping, and leaning on the ground. Fingers bend slightly back.")]
        [SerializeField] private HandShapeAngles _open = new HandShapeAngles(
            new Vector3(-5f, 0f, 0f),
            new Vector3(-5f, 0f, 0f),
            new Vector3(-5f, 0f, 0f),
            new Vector3(30f, -15f, 0f)
        );

        [Tooltip("Point inside the hooked fingers of the pinch shape where the bowstring sits. Right-hand rest axes, meters at normal height; the left hand mirrors it.")]
        [SerializeField] private Vector3 _stringHookPoint = new Vector3(0f, -0.115f, 0.04f);

        public float BlendSeconds => _blendSeconds;

        public Vector3 StringHookPointOf(CreatureBone hand)
        {
            bool isLeft = hand == CreatureBone.LeftHand;

            return isLeft ? new Vector3(-_stringHookPoint.x, _stringHookPoint.y, _stringHookPoint.z) : _stringHookPoint;
        }

        public HandShapeAngles AnglesOf(HandShape shape)
        {
            return shape switch
            {
                HandShape.Relaxed => _relaxed,
                HandShape.BladeGrip => _bladeGrip,
                HandShape.BowGrip => _bowGrip,
                HandShape.Pinch => _pinch,
                HandShape.Fist => _fist,
                HandShape.Open => _open,
                _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, "hand shape has no angles")
            };
        }
    }
}

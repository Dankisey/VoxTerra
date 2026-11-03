using System;
using System.Collections.Generic;
using _Project.Code.Client.Presentation.Characters.Rig;
using _Project.Code.Editor.Content;
using _Project.Code.Editor.Poses.Preview;
using _Project.Code.Shared.Characters;
using NUnit.Framework;
using UnityEngine;

namespace _Project.Code.Tests.Characters
{
    [TestFixture]
    public sealed class HandGripTests
    {
        private const string KATANA_COMBO = "KatanaCombo";
        private const string BOW_AIMED_UP = "BowAimedUp";
        private const string CLIMB_UNDER_OVERHANG = "ClimbUnderOverhang";
        private const string GLIDE_WITH_BANK = "GlideWithBank";
        private const string HEAD_PART = "Head";
        private const float HEAD_TOUCH_TOLERANCE = 0.01f;
        private const string SWIM_IN_PLACE_AND_FORWARD = "SwimInPlaceAndForward";
        private const string BLADE_PIECE = "Blade";
        private const string BOW_PIECE = "Bow";
        private const float MIN_ALIGNMENT = 0.9f;
        private const float MAX_HANDLE_TO_FINGERS = 0.07f;
        private const float MIN_PALM_DOWN = 0.75f;
        private const float MIN_STROKE_STEP = 0.004f;
        private const float MIN_ALONG_BODY = 0.8f;
        private const float MIN_PULL_PUSH = 0.5f;
        private const float MAX_RETURN_PUSH = 0.5f;

        private static readonly int[] KatanaFrames = { 40, 80, 120 };
        private static readonly int[] BowHoldFrames = { 80, 100, 120 };
        private static readonly int[] WallFrames = { 40, 70, 90 };
        private static readonly int[] GlideFrames = { 30, 60, 90 };
        private static readonly int[] TreadFrames = FramesBetween(20, 60);
        private static readonly int[] StrokeFrames = FramesBetween(70, 149);

        private readonly AuthoringComposition _composition = new AuthoringComposition();

        [Test]
        public void HeldBlade_RunsAlongTheKnucklesInsideTheCurledFingers()
        {
            List<string> errors = new List<string>();

            Play(KATANA_COMBO, KatanaFrames, (frame, root) =>
            {
                HandAxes hand = HandAxesOf(root, CreatureBone.RightHand);
                Transform blade = PieceOn(hand.Bone, BLADE_PIECE);
                Transform middle = root.GetComponentInChildren<CreatureRigView>().BoneOf(CreatureBone.RightMiddleIntermediate);
                float alignment = Vector3.Dot(blade.up, hand.Index);
                float handleToFingers = Vector3.Distance(blade.position, middle.position);

                if (alignment < MIN_ALIGNMENT)
                    errors.Add($"frame {frame}: blade crosses the knuckle line, alignment {alignment:F2}");

                if (handleToFingers > MAX_HANDLE_TO_FINGERS)
                    errors.Add($"frame {frame}: handle is {handleToFingers:F3} m from the curled fingers");
            });

            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void StringHand_HooksTheStringWithTheKnucklesAlongTheBow()
        {
            List<string> errors = new List<string>();

            Play(BOW_AIMED_UP, BowHoldFrames, (frame, root) =>
            {
                HandAxes stringHand = HandAxesOf(root, CreatureBone.RightHand);
                Transform bow = PieceOn(HandAxesOf(root, CreatureBone.LeftHand).Bone, BOW_PIECE);
                Vector3 towardBow = (bow.position - stringHand.Bone.position).normalized;
                float knucklesAlongBow = Mathf.Abs(Vector3.Dot(stringHand.Index, bow.up));
                float fingersTowardBow = Vector3.Dot(stringHand.Fingers, towardBow);

                if (knucklesAlongBow < MIN_ALIGNMENT)
                    errors.Add($"frame {frame}: knuckles cross the string, alignment {knucklesAlongBow:F2}");

                if (fingersTowardBow < MIN_ALIGNMENT)
                    errors.Add($"frame {frame}: fingers do not point at the bow, alignment {fingersTowardBow:F2}");
            });

            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void OnTheWall_FingersPointUpAndPalmsFaceTheWall()
        {
            List<string> errors = new List<string>();

            Play(CLIMB_UNDER_OVERHANG, WallFrames, (frame, root) =>
            {
                foreach (CreatureBone bone in new[] { CreatureBone.LeftHand, CreatureBone.RightHand })
                {
                    HandAxes hand = HandAxesOf(root, bone);
                    Transform body = root.GetComponentInChildren<CreatureRigView>().transform;
                    float fingersUp = Vector3.Dot(hand.Fingers, body.up);
                    float palmToWall = Vector3.Dot(hand.Palm, body.forward);

                    if (fingersUp < MIN_ALIGNMENT)
                        errors.Add($"frame {frame} {bone}: fingers do not point up, alignment {fingersUp:F2}");

                    if (palmToWall < MIN_ALIGNMENT)
                        errors.Add($"frame {frame} {bone}: palm does not face the wall, alignment {palmToWall:F2}");
                }
            });

            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void OnTheGlider_HandsHoldTheBarWithFingersUp_OutsideTheHead()
        {
            List<string> errors = new List<string>();

            Play(GLIDE_WITH_BANK, GlideFrames, (frame, root) =>
            {
                CreatureRigView rig = root.GetComponentInChildren<CreatureRigView>();
                Renderer head = HeadPartOf(rig);

                foreach (CreatureBone bone in new[] { CreatureBone.LeftHand, CreatureBone.RightHand })
                {
                    HandAxes hand = HandAxesOf(root, bone);
                    float fingersUp = Vector3.Dot(hand.Fingers, rig.transform.up);
                    float depth = DeepestPointOf(hand.Bone, head);

                    if (fingersUp < MIN_ALIGNMENT)
                        errors.Add($"frame {frame} {bone}: fingers do not run up along the arm, alignment {fingersUp:F2}");

                    if (depth > HEAD_TOUCH_TOLERANCE)
                        errors.Add($"frame {frame} {bone}: hand is {depth:F3} m inside the head");
                }
            });

            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void Treading_PalmsFaceDownOutsideTheHead()
        {
            List<string> errors = new List<string>();

            Play(SWIM_IN_PLACE_AND_FORWARD, TreadFrames, (frame, root) =>
            {
                Quaternion body = BodyAxesOf(root);
                Renderer head = HeadPartOf(root.GetComponentInChildren<CreatureRigView>());

                foreach (CreatureBone bone in new[] { CreatureBone.LeftHand, CreatureBone.RightHand })
                {
                    HandAxes hand = HandAxesOf(root, bone);
                    float palmDown = Vector3.Dot(hand.Palm, body * Vector3.down);
                    float depth = DeepestPointOf(hand.Bone, head);

                    if (palmDown < MIN_PALM_DOWN)
                        errors.Add($"frame {frame} {bone}: palm does not face down, alignment {palmDown:F2}");

                    if (depth > HEAD_TOUCH_TOLERANCE)
                        errors.Add($"frame {frame} {bone}: hand is {depth:F3} m inside the head");
                }
            });

            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void Stroke_KeepsHandsOutsideTheHead_PalmsPushBackOnThePull_AndLeadWithTheBackOnTheReturn()
        {
            List<string> errors = new List<string>();
            Dictionary<CreatureBone, Vector3> lastWrists = new Dictionary<CreatureBone, Vector3>();
            int pulls = 0;
            int returns = 0;

            Play(SWIM_IN_PLACE_AND_FORWARD, StrokeFrames, (frame, root) =>
            {
                CreatureRigView rig = root.GetComponentInChildren<CreatureRigView>();
                Quaternion toBody = Quaternion.Inverse(BodyAxesOf(root));
                Vector3 hips = rig.BoneOf(CreatureBone.Hips).position;
                Renderer head = HeadPartOf(rig);

                foreach (CreatureBone bone in new[] { CreatureBone.LeftHand, CreatureBone.RightHand })
                {
                    HandAxes hand = HandAxesOf(root, bone);
                    Vector3 wrist = toBody * (hand.Bone.position - hips);
                    bool hasLast = lastWrists.TryGetValue(bone, out Vector3 lastWrist);
                    lastWrists[bone] = wrist;
                    Vector3 step = wrist - lastWrist;

                    if (hasLast == false || step.magnitude < MIN_STROKE_STEP)
                        continue;

                    Vector3 motion = step.normalized;
                    float towardHead = Vector3.Dot(motion, Vector3.up);
                    float palmAlongMotion = Vector3.Dot(toBody * hand.Palm, motion);

                    if (towardHead < -MIN_ALONG_BODY)
                    {
                        pulls++;
                        float depth = DeepestPointOf(hand.Bone, head);

                        if (depth > HEAD_TOUCH_TOLERANCE)
                            errors.Add($"frame {frame} {bone}: pulling hand is {depth:F3} m inside the head");

                        if (palmAlongMotion < MIN_PULL_PUSH)
                            errors.Add($"frame {frame} {bone}: pulling palm does not push the water back, alignment {palmAlongMotion:F2}");
                    }
                    else if (towardHead > MIN_ALONG_BODY)
                    {
                        returns++;
                        float depth = DeepestPointOf(hand.Bone, head);

                        if (depth > HEAD_TOUCH_TOLERANCE)
                            errors.Add($"frame {frame} {bone}: returning hand is {depth:F3} m inside the head");

                        float palmForward = Vector3.Dot(toBody * hand.Palm, Vector3.up);

                        if (palmForward > MAX_RETURN_PUSH)
                            errors.Add($"frame {frame} {bone}: returning palm pushes the water forward, alignment {palmForward:F2}");
                    }
                }
            });

            Assert.Greater(pulls, 0, "stroke has no pull");
            Assert.Greater(returns, 0, "stroke has no return");
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        private Quaternion BodyAxesOf(Transform root)
        {
            CreatureRigView rig = root.GetComponentInChildren<CreatureRigView>();

            return rig.BoneOf(CreatureBone.Hips).rotation * Quaternion.Inverse(rig.RestRotationOf(CreatureBone.Hips));
        }

        private Renderer HeadPartOf(CreatureRigView rig)
        {
            Transform head = rig.BoneOf(CreatureBone.Head);

            foreach (MeshFilter part in head.GetComponentsInChildren<MeshFilter>(true))
            {
                if (part.name.EndsWith(HEAD_PART, StringComparison.Ordinal))
                    return part.GetComponent<Renderer>();
            }

            Assert.Fail("Head bone holds no head part");

            return null;
        }

        // Depth of the hand vertex farthest inside the head part box, in meters; zero or less means outside.
        private float DeepestPointOf(Transform hand, Renderer head)
        {
            Bounds headBox = head.GetComponent<MeshFilter>().sharedMesh.bounds;
            float deepest = float.MinValue;

            foreach (MeshFilter part in hand.GetComponentsInChildren<MeshFilter>(true))
            {
                foreach (Vector3 vertex in part.sharedMesh.vertices)
                {
                    Vector3 local = head.transform.InverseTransformPoint(part.transform.TransformPoint(vertex));
                    Vector3 fromCenter = local - headBox.center;
                    float insideX = headBox.extents.x - Mathf.Abs(fromCenter.x);
                    float insideY = headBox.extents.y - Mathf.Abs(fromCenter.y);
                    float insideZ = headBox.extents.z - Mathf.Abs(fromCenter.z);
                    float depth = Mathf.Min(insideX, Mathf.Min(insideY, insideZ)) * head.transform.lossyScale.y;

                    deepest = Mathf.Max(deepest, depth);
                }
            }

            return deepest;
        }

        private static int[] FramesBetween(int first, int last)
        {
            int[] frames = new int[last - first + 1];

            for (int index = 0; index < frames.Length; index++)
                frames[index] = first + index;

            return frames;
        }

        private void Play(string scenario, int[] frames, Action<int, Transform> check)
        {
            FrameWatcher watcher = new FrameWatcher(frames, check);

            _composition.Get<HumanoidPoseScenarios>().PlayWithBody(scenario, watcher);

            Assert.AreEqual(frames.Length, watcher.CheckedFrames, $"{scenario} did not reach every checked frame");
        }

        private Transform PieceOn(Transform hand, string pieceName)
        {
            foreach (Transform child in hand.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.StartsWith(pieceName, StringComparison.Ordinal))
                    return child;
            }

            Assert.Fail($"{hand.name} holds no {pieceName}");

            return null;
        }

        private HandAxes HandAxesOf(Transform root, CreatureBone hand)
        {
            CreatureRigView rig = root.GetComponentInChildren<CreatureRigView>();
            Transform bone = rig.BoneOf(hand);
            Quaternion axes = bone.rotation * Quaternion.Inverse(rig.RestRotationOf(hand));
            float palmSide = hand == CreatureBone.LeftHand ? 1f : -1f;

            return new HandAxes(bone, axes, palmSide);
        }

        private readonly struct HandAxes
        {
            public HandAxes(Transform bone, Quaternion axes, float palmSide)
            {
                Bone = bone;
                Fingers = axes * Vector3.down;
                Index = axes * Vector3.forward;
                Palm = axes * new Vector3(palmSide, 0f, 0f);
            }

            public Transform Bone { get; }

            public Vector3 Fingers { get; }

            public Vector3 Index { get; }

            public Vector3 Palm { get; }
        }

        private sealed class FrameWatcher : IPoseFrameWatcher
        {
            private readonly int[] _frames;
            private readonly Action<int, Transform> _check;

            public FrameWatcher(int[] frames, Action<int, Transform> check)
            {
                _frames = frames;
                _check = check;
            }

            public int CheckedFrames { get; private set; }

            public void CaptureIfDue(int frame, Transform root)
            {
                if (Array.IndexOf(_frames, frame) < 0)
                    return;

                _check(frame, root);
                CheckedFrames++;
            }
        }
    }
}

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
    public sealed class PoseLegLengthTests
    {
        private const float STRETCH_TOLERANCE = 0.01f;
        private const int MAX_ERRORS = 10;

        private readonly AuthoringComposition _composition = new AuthoringComposition();

        [TestCase("GlideWithBank")]
        [TestCase("GlideIntoStaggerSeat")]
        [TestCase("SwimInPlaceAndForward")]
        public void GlideSwimAndAirPoses_KeepTheFeetWithinTheStandingLegLength(string scenario)
        {
            LegWatcher watcher = new LegWatcher();

            _composition.Get<HumanoidPoseScenarios>().Play(scenario, watcher);

            Assert.IsEmpty(watcher.Errors, string.Join("\n", watcher.Errors));
        }

        private sealed class LegWatcher : IPoseFrameWatcher
        {
            public readonly List<string> Errors = new List<string>();

            public void CaptureIfDue(int frame, Transform root)
            {
                CreatureRigView rig = root.GetComponentInChildren<CreatureRigView>();

                CheckLeg(frame, rig, CreatureBone.LeftUpperLeg, CreatureBone.LeftFoot);
                CheckLeg(frame, rig, CreatureBone.RightUpperLeg, CreatureBone.RightFoot);
            }

            private void CheckLeg(int frame, CreatureRigView rig, CreatureBone hip, CreatureBone foot)
            {
                float scale = rig.transform.lossyScale.y;
                float standing = Vector3.Distance(rig.RestPositionOf(hip), rig.RestPositionOf(foot)) * scale;
                float posed = Vector3.Distance(rig.BoneOf(hip).position, rig.BoneOf(foot).position);
                bool isStretched = posed > standing + STRETCH_TOLERANCE;

                if (isStretched && Errors.Count < MAX_ERRORS)
                    Errors.Add($"frame {frame} {foot}: {posed:F3} m from the hip, standing leg is {standing:F3} m");
            }
        }
    }
}

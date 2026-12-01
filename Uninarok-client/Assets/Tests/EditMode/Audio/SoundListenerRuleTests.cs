using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-7, FR-10, plan 4.8 (SoundListenerRule).
    public class SoundListenerRuleTests
    {
        const string Pending = "pending T3.5";

        sealed class FakeSource : ISoundListenerSource
        {
            public bool HasOwn;
            public Vector3 Own;
            public Vector3 Focus;
            public float Yaw;
            // Camera tilt exists only on the fake; the rule has no way to read it.
            public float TiltDegrees;

            public bool TryGetOwnGround(out Vector3 position)
            {
                position = Own;
                return HasOwn;
            }

            public Vector3 CameraFocus => Focus;
            public float CameraYaw => Yaw;
            public Transform OwnCharacter => null;
        }

        [Test, Ignore(Pending)]
        public void Pose_WithOwnCharacter_IsOwnGroundWithYZero()
        {
            var s = new FakeSource { HasOwn = true, Own = new Vector3(12f, 7.5f, -3f), Focus = new Vector3(99f, 99f, 99f) };

            Pose pose = SoundListenerRule.Pose(s);

            Assert.AreEqual(new Vector3(12f, 0f, -3f), pose.position);
        }

        [Test, Ignore(Pending)]
        public void Pose_AnyCameraTilt_UpIsWorldUp()
        {
            foreach (float tilt in new[] { 0f, 30f, 60f, 89f })
            {
                var s = new FakeSource { HasOwn = true, Own = new Vector3(1f, 2f, 3f), Yaw = 37f, TiltDegrees = tilt };

                Pose pose = SoundListenerRule.Pose(s);

                Assert.AreEqual(0f, (pose.rotation * Vector3.up - Vector3.up).magnitude, 1e-5f, "tilt " + tilt);
            }
        }

        [Test, Ignore(Pending)]
        public void Pose_NoOwnCharacter_IsCameraFocusGround()
        {
            var s = new FakeSource { HasOwn = false, Focus = new Vector3(5f, 4f, 9f) };

            Pose pose = SoundListenerRule.Pose(s);

            Assert.AreEqual(new Vector3(5f, 0f, 9f), pose.position);
        }

        [Test, Ignore(Pending)]
        public void Pose_NoOwnCharacter_FollowsFocusAsItMoves()
        {
            var s = new FakeSource { HasOwn = false, Focus = new Vector3(5f, 0f, 9f) };
            Assert.AreEqual(new Vector3(5f, 0f, 9f), SoundListenerRule.Pose(s).position);

            s.Focus = new Vector3(-20f, 3f, 14f);

            Assert.AreEqual(new Vector3(-20f, 0f, 14f), SoundListenerRule.Pose(s).position);
        }

        [Test, Ignore(Pending)]
        public void Pose_Yaw180_IsEuler0_180_0()
        {
            var s = new FakeSource { HasOwn = true, Own = Vector3.zero, Yaw = 180f };

            Pose pose = SoundListenerRule.Pose(s);

            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.Euler(0f, 180f, 0f), pose.rotation), 1e-3f);
        }

        [Test, Ignore(Pending)]
        public void Pose_Yaw0_IsIdentityRotation()
        {
            var s = new FakeSource { HasOwn = true, Own = Vector3.zero, Yaw = 0f };

            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, SoundListenerRule.Pose(s).rotation), 1e-3f);
        }
    }
}

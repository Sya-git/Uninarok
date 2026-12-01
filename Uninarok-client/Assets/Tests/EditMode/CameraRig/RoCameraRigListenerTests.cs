using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Uninarok.CameraRig.Tests
{
    // SPEC-0013 T6.1 (FR-7; SPEC-0009 FR-12 revision of 2026-11-30): the camera rig carries no AudioListener.
    // The audio centre owns the one listener (PLAN-0013 D7).
    public class RoCameraRigListenerTests
    {
        const string PrefabPath = "Assets/Scripts/CameraRig/RoCameraRig.prefab";

        [Test]
        [Ignore("pending T6.2")]
        public void CreateBuildsNoAudioListener()
        {
            var settings = ScriptableObject.CreateInstance<RoCameraSettings>();
            var camera = RoCameraRig.Create(settings);
            try
            {
                Assert.That(camera.GetComponentsInChildren<AudioListener>(true), Is.Empty);
            }
            finally
            {
                Object.DestroyImmediate(camera.gameObject);
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        [Ignore("pending T6.2")]
        public void PrefabHasNoAudioListener()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null, PrefabPath);
            Assert.That(prefab.GetComponentsInChildren<AudioListener>(true), Is.Empty);
        }
    }
}

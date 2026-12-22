using System;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Map;

namespace Uninarok.MapLife.Tests
{
    // TASKS-0006 T14.7 (FR-28, PLAN-0006 4.14): a chave de dev liga e desliga os Light do grupo Lights e o global _RoLampsOn.
    public class MapLampSwitchTests
    {
        GameObject _root;
        MapRoot _map;
        Light[] _lights;
        MapLampSwitch _switch;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("izlude");
            _map = _root.AddComponent<MapRoot>();
            var models = new GameObject("Models (1)");
            models.transform.SetParent(_root.transform);
            var stray = new GameObject("stray").AddComponent<Light>();   // fora do grupo: a chave não mexe
            stray.transform.SetParent(models.transform);
            var group = new GameObject("Lights (3)");
            group.transform.SetParent(_root.transform);
            _lights = new Light[3];
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("lamp" + i);
                go.transform.SetParent(group.transform);
                _lights[i] = go.AddComponent<Light>();
            }
            _switch = new MapLampSwitch();
            MapLamps.SetOn(true);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_root);
            MapLamps.SetOn(true);
        }

        static float Global() => Shader.GetGlobalFloat(MapLamps.OnId);

        [Test]
        public void Bind_CachesTheLightsOfTheGroupOnly_FR28()
        {
            _switch.Bind(_map);

            Assert.AreEqual(3, _switch.Count);
            Assert.IsTrue(_switch.IsOn);
        }

        [Test]
        public void Off_DisablesTheGroupLights_AndTheGlobal_FR28()
        {
            _switch.Bind(_map);

            _switch.Set(false);

            foreach (var l in _lights) Assert.IsFalse(l.enabled);
            Assert.AreEqual(0f, Global());
            Assert.IsFalse(_switch.IsOn);
        }

        [Test]
        public void On_EnablesThemAgain_AndTheGlobal_FR28()
        {
            _switch.Bind(_map);
            _switch.Set(false);

            _switch.Set(true);

            foreach (var l in _lights) Assert.IsTrue(l.enabled);
            Assert.AreEqual(1f, Global());
        }

        [Test]
        public void Toggle_Flips_AndReturnsTheNewState_FR28()
        {
            _switch.Bind(_map);

            Assert.IsFalse(_switch.Toggle());
            Assert.IsFalse(_lights[0].enabled);
            Assert.IsTrue(_switch.Toggle());
            Assert.IsTrue(_lights[0].enabled);
        }

        [Test]
        public void BindingAfterOff_KeepsTheNewMapOff_FR28()
        {
            _switch.Set(false);

            _switch.Bind(_map);

            foreach (var l in _lights) Assert.IsFalse(l.enabled);
        }

        [Test]
        public void Clear_DropsTheList_AndALaterSwitchOnlyWritesTheGlobal_FR28()
        {
            _switch.Bind(_map);
            _switch.Clear();

            _switch.Set(false);

            Assert.AreEqual(0, _switch.Count);
            foreach (var l in _lights) Assert.IsTrue(l.enabled);
            Assert.AreEqual(0f, Global());
        }

        [Test]
        public void ADestroyedLight_IsSkipped_FR28()
        {
            _switch.Bind(_map);
            UnityEngine.Object.DestroyImmediate(_lights[1]);

            Assert.DoesNotThrow(() => _switch.Set(false));
            Assert.IsFalse(_lights[0].enabled);
        }

        [Test]
        public void Toggling_AllocatesNothing_FR28()
        {
            _switch.Bind(_map);
            _switch.Toggle();   // esquenta
            _switch.Toggle();

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 10; i++) _switch.Toggle();
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.AreEqual(0L, after - before);
        }
    }
}

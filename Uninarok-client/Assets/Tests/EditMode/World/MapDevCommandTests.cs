using NUnit.Framework;
using UnityEngine;
using Uninarok.Map;
using Uninarok.MapLife;
using Uninarok.World.Dev;

namespace Uninarok.World.Tests
{
    // SPEC-0006 FR-28 (plano 4.14): mensagens e efeitos de /lamps [on|off], sobre um mapa montado à mão.
    public class MapDevCommandTests
    {
        GameObject _root;
        Light _lamp;
        MapDevCommands _commands;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("izlude");
            var map = _root.AddComponent<MapRoot>();
            var group = new GameObject("Lights (1)");
            group.transform.SetParent(_root.transform);
            _lamp = new GameObject("lamp").AddComponent<Light>();
            _lamp.transform.SetParent(group.transform);
            var lampSwitch = new MapLampSwitch();
            lampSwitch.Bind(map);
            _commands = new MapDevCommands(lampSwitch);
            MapLamps.SetOn(true);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            MapLamps.SetOn(true);
        }

        [Test]
        public void Off_TurnsTheLampsOff()
        {
            Assert.AreEqual("lamps off", _commands.Run("off"));
            Assert.IsFalse(_lamp.enabled);
            Assert.AreEqual(0f, Shader.GetGlobalFloat(MapLamps.OnId));
        }

        [Test]
        public void On_TurnsTheLampsOn_CaseInsensitive()
        {
            _commands.Run("off");

            Assert.AreEqual("lamps on", _commands.Run(" ON "));
            Assert.IsTrue(_lamp.enabled);
            Assert.AreEqual(1f, Shader.GetGlobalFloat(MapLamps.OnId));
        }

        [Test]
        public void NoArgument_Toggles()
        {
            Assert.AreEqual("lamps off", _commands.Run(""));
            Assert.AreEqual("lamps on", _commands.Run(null));
            Assert.IsTrue(_lamp.enabled);
        }

        [Test]
        public void AnotherArgument_PrintsTheUsage_AndChangesNothing()
        {
            Assert.AreEqual("usage: /lamps [on|off]", _commands.Run("dim"));
            Assert.IsTrue(_lamp.enabled);
        }
    }
}

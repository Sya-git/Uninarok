using NUnit.Framework;
using UnityEngine;
using Uninarok.Networking.Dev;
using Uninarok.World.Dev;

namespace Uninarok.World.Tests
{
    // SPEC-0043 FR-2, FR-6 (PLAN-0043 4.2): o portão de dev do mundo depende do DevAutoLogin na cena.
    public class WorldDevToolsGateTests
    {
        GameObject _go;

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
        }

        [Test]
        [Ignore("pending T1.2")]
        public void WithoutDevAutoLogin_DoesNotAttachDevCommandLine()
        {
            Assert.IsFalse(WorldDevTools.ShouldAttach());
        }

        [Test]
        [Ignore("pending T1.2")]
        public void WithDevAutoLogin_AttachesDevCommandLine()
        {
            _go = new GameObject("DevAutoLogin");
            _go.AddComponent<DevAutoLogin>();
            Assert.IsTrue(WorldDevTools.ShouldAttach());
        }
    }
}

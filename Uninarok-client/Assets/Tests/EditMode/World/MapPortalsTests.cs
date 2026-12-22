using NUnit.Framework;
using Uninarok.World.View;

namespace Uninarok.World.Tests
{
    // SPEC-0006 FR-16 (PLAN-0006 4.17). 
    [TestFixture]
    public sealed class MapPortalsTests
    {

        MomentsRig _rig;
        MapPortals _portals;

        [SetUp]
        public void SetUp()
        {
            // O efeito 321 com uma parte em laço (sem duração): o modo de unidade a deixa tocando até o EndGroup.
            var db = new EffectDbBuilder().Effect(MapPortals.PortalEffect, EffectDbBuilder.Part("portal.str")).Build();
            _rig = new MomentsRig(db);
            _portals = new MapPortals(_rig.Moments);
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        [Test]
        public void Job45StartsLoopingEffect321AtTheCell()
        {
            _portals.Observe(10, 45, 150, 180, _rig.Now);
            _rig.Step(32);

            var started = _rig.Fx.Of("portal.str");
            Assert.AreEqual(1, started.Count);
            Assert.AreEqual(SkillPlaceKind.Cell, started[0].Place.Kind);
            Assert.AreEqual(150, started[0].Place.X);
            Assert.AreEqual(180, started[0].Place.Y);
            Assert.IsTrue(started[0].Loop);
        }

        [Test]
        public void ObservingTheSameEntityTwiceKeepsOneEffect()
        {
            _portals.Observe(10, 45, 150, 180, _rig.Now);
            _portals.Observe(10, 45, 150, 180, _rig.Now);
            _rig.Step(32);

            Assert.AreEqual(1, _rig.Fx.Started.Count);
            Assert.AreEqual(1, _portals.Count);
        }

        [Test]
        public void ThePortalIsBornWithItsCopiesAlreadyAged()
        {
            _rig.Dispose();
            var db = new EffectDbBuilder()
                .Effect(MapPortals.PortalEffect, EffectDbBuilder.Part("ring", duration: 4000, duplicates: 4, interval: 1000)).Build();
            _rig = new MomentsRig(db);
            _portals = new MapPortals(_rig.Moments);

            _portals.Observe(10, 45, 150, 180, _rig.Now);
            _rig.Step(32);

            Assert.AreEqual(4, _rig.Fx.Of("ring").Count, "as quatro cópias no primeiro quadro");
            Assert.AreEqual(4, _rig.Fx.Sought.Count);
            Assert.AreEqual(3.03f, _rig.Fx.Sought[0].Seconds, 0.05f);
            Assert.AreEqual(1.03f, _rig.Fx.Sought[2].Seconds, 0.05f);
            Assert.AreEqual(0.03f, _rig.Fx.Sought[3].Seconds, 0.05f, "a última nasce nova");
        }

        [Test]
        public void Job139DoesNothing()
        {
            _portals.Observe(11, 139, 150, 180, _rig.Now);
            _rig.Step(32);

            Assert.AreEqual(0, _rig.Fx.Started.Count);
            Assert.AreEqual(0, _portals.Count);
        }

        [Test]
        public void AnEntityThatDisappearsEndsItsGroup()
        {
            _portals.Observe(10, 45, 150, 180, _rig.Now);
            _portals.Observe(12, 45, 20, 30, _rig.Now);
            _rig.Step(32);
            Assert.AreEqual(2, _rig.Fx.Started.Count);

            _portals.Remove(10);

            Assert.AreEqual(1, _rig.Fx.Stopped.Count);
            Assert.AreEqual(_rig.Fx.Started[0].Token, _rig.Fx.Stopped[0]);
            Assert.AreEqual(1, _portals.Count);
        }

        [Test]
        public void ClearOnMapChangeEndsEveryGroup()
        {
            _portals.Observe(10, 45, 150, 180, _rig.Now);
            _portals.Observe(12, 45, 20, 30, _rig.Now);
            _rig.Step(32);

            _portals.Clear();

            Assert.AreEqual(2, _rig.Fx.Stopped.Count);
            Assert.AreEqual(0, _portals.Count);
        }
    }
}

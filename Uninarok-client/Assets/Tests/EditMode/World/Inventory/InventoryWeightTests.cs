using NUnit.Framework;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0026 FR-17 (PLAN-0026 4.3, 6): a cor do peso, pelo peso do OwnStatus e o limite de "pesado" do servidor.
    // Escritos antes do código (T2.1).
    public class InventoryWeightTests
    {
        const int MaxWeight = 10_000;

        Rig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame();
            _rig.Client.Deliver(Parameter(OwnStatus.VarMaxWeight, MaxWeight));
        }

        [TearDown]
        public void TearDown() => _rig.Dispose();

        OwnStatus.WeightColour ColourAt(int weight)
        {
            _rig.Client.Deliver(Parameter(OwnStatus.VarWeight, weight));
            return _rig.Session.Status.WeightColourFor(_rig.Session.Inventory.OverweightPercent);
        }

        void Overweight(uint percent) => _rig.Client.Deliver(new OVERWEIGHT_PERCENT_INFO(Hex(Le(percent))));

        [Ignore("pending T2.7")]
        [TestCase(4900, 0)]
        [TestCase(4999, 0)]
        [TestCase(5000, 1)]
        [TestCase(8900, 1)]
        [TestCase(8999, 1)]
        [TestCase(9000, 2)]
        [TestCase(12000, 2)]
        public void Colour_IsOrangeFromTheServerLimit_AndRedFrom90Percent(int weight, int colour)
        {
            Overweight(50);

            Assert.AreEqual((OwnStatus.WeightColour)colour, ColourAt(weight));
        }

        [Test]
        [Ignore("pending T2.7")]
        public void Colour_FollowsTheServerLimit()
        {
            Overweight(70);

            Assert.AreEqual(OwnStatus.WeightColour.None, ColourAt(6999));
            Assert.AreEqual(OwnStatus.WeightColour.Orange, ColourAt(7000));
        }

        [Test]
        [Ignore("pending T2.7")]
        public void Colour_WithoutTheServerLimit_HasNoOrange()
        {
            Assert.AreEqual(OwnStatus.WeightColour.None, ColourAt(5000));
            Assert.AreEqual(OwnStatus.WeightColour.None, ColourAt(8900));
            Assert.AreEqual(OwnStatus.WeightColour.Red, ColourAt(9000));
        }

        [Test]
        [Ignore("pending T2.7")]
        public void Colour_WithoutAMaximum_IsNone()
        {
            Overweight(50);
            _rig.Client.Deliver(Parameter(OwnStatus.VarMaxWeight, 0));

            Assert.AreEqual(OwnStatus.WeightColour.None, ColourAt(0));
            Assert.AreEqual(OwnStatus.WeightColour.None, ColourAt(100));
        }
    }
}

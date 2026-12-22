using System;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0006 FR-18 (PLAN-0006 4.18, D34): o clima chega no ZC_NOTIFY_EFFECT 0x01F3 e a noite no STATUS_CHANGE 0x0983 com o
    // ícone SI_SKE (160); os dois só valem para o próprio personagem (UnitId == AccountId). Bytes montados em código.
    public class WorldAtmospherePacketTests
    {
        const int SiSke = 160;
        const int SnowEffect = 162;

        Rig _rig;
        readonly List<(uint unit, int effect)> _effects = new List<(uint, int)>();
        readonly List<bool> _night = new List<bool>();

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame();
            _rig.Session.MapEffectRequested += (u, e) => _effects.Add((u, e));
            _rig.Session.NightChanged += n => _night.Add(n);
        }

        [TearDown]
        public void TearDown()
        {
            _rig.Dispose();
            _effects.Clear();
            _night.Clear();
        }

        uint Own => _rig.Flow.Context.AccountId;

        // O payload do 0x01F3 sem o id: aid e effectId.
        static NOTIFY_EFFECT Notify(uint aid, int effect) => new NOTIFY_EFFECT(Hex(Le(aid) + Le((uint)effect)));

        static STATUS_CHANGE Icon(int index, uint unit, byte state) =>
            new STATUS_CHANGE(Hex(Le16(index) + Le(unit) + $"{state:X2}" + Le(0u) + Le(0u) + Le(0u) + Le(0u) + Le(0u)));

        // 0x0196: sem display_status_timers o início (1) e o fim (0) do ícone vêm sem duração (o @day do servidor)
        static STATUS_CHANGE_END IconEnd(int index, uint unit, byte state) =>
            new STATUS_CHANGE_END(Hex(Le16(index) + Le(unit) + $"{state:X2}"));

        void Deliver<T>(in T packet) where T : struct => _rig.Client.Deliver(packet);

        [Test]
        public void NotifyEffect_OfTheOwnCharacter_RaisesMapEffectRequested()
        {
            Deliver(Notify(Own, SnowEffect));

            CollectionAssert.AreEqual(new[] { (Own, SnowEffect) }, _effects);
        }

        [Test]
        public void NotifyEffect_OfAnotherUnit_RaisesNothing()
        {
            Deliver(Notify(Own + 1, SnowEffect));

            CollectionAssert.IsEmpty(_effects);
        }

        [Test]
        public void StatusChange_SiSkeOn_RaisesNightChangedTrue()
        {
            Deliver(Icon(SiSke, Own, 1));

            CollectionAssert.AreEqual(new[] { true }, _night);
        }

        [Test]
        public void StatusChange_SiSkeOff_RaisesNightChangedFalse()
        {
            Deliver(Icon(SiSke, Own, 0));

            CollectionAssert.AreEqual(new[] { false }, _night);
        }

        [Test]
        public void StatusChangeEnd_SiSke_RaisesNightChanged_ForOwnCharacterOnly()
        {
            Deliver(IconEnd(SiSke, Own, 1));
            Deliver(IconEnd(SiSke, Own, 0));
            Deliver(IconEnd(SiSke, Own + 1, 0));
            CollectionAssert.AreEqual(new[] { true, false }, _night);
        }

        [Test]
        public void StatusChange_OfAnotherUnit_RaisesNothing()
        {
            Deliver(Icon(SiSke, Own + 1, 1));

            CollectionAssert.IsEmpty(_night);
        }

        [Test]
        public void StatusChange_OfAnotherIcon_RaisesNothing()
        {
            Deliver(Icon(SiSke + 1, Own, 1));

            CollectionAssert.IsEmpty(_night);
        }
    }
}

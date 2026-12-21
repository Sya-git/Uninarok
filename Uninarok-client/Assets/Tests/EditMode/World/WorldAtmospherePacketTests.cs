using System;
using System.Collections.Generic;
using NUnit.Framework;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0006 FR-18 (PLAN-0006 4.18, D34): o clima chega no ZC_NOTIFY_EFFECT 0x01F3 e a noite no STATUS_CHANGE 0x0983 com o
    // ícone SI_SKE (160); os dois só valem para o próprio personagem (UnitId == AccountId). Bytes montados em código.
    // Todos ignorados até a T17.5, que tira o Ignore e troca NotifyEffectStub pelo struct de produção do 0x01F3.
    public class WorldAtmospherePacketTests
    {
        const int SiSke = 160;
        const int SnowEffect = 162;

        /// <summary>
        /// Substituto do struct do 0x01F3 (10 bytes: WORD id, DWORD aid no offset 2, DWORD effectId no offset 6), que ainda não
        /// existe em produção. A T17.5 cria o struct, o ID e o catálogo e troca este tipo por ele.
        /// </summary>
        readonly struct NotifyEffectStub
        {
            public readonly uint UnitId;
            public readonly int EffectId;

            public NotifyEffectStub(ReadOnlySpan<byte> payload)
            {
                UnitId = BitConverter.ToUInt32(payload.Slice(0, 4));
                EffectId = BitConverter.ToInt32(payload.Slice(4, 4));
            }
        }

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
        static NotifyEffectStub Notify(uint aid, int effect) => new NotifyEffectStub(Hex(Le(aid) + Le((uint)effect)));

        static STATUS_CHANGE Icon(int index, uint unit, byte state) =>
            new STATUS_CHANGE(Hex(Le16(index) + Le(unit) + $"{state:X2}" + Le(0u) + Le(0u) + Le(0u) + Le(0u) + Le(0u)));

        void Deliver<T>(in T packet) where T : struct => _rig.Client.Deliver(packet);

        [Test, Ignore("pending T17.5")]
        public void NotifyEffect_OfTheOwnCharacter_RaisesMapEffectRequested()
        {
            Deliver(Notify(Own, SnowEffect));

            CollectionAssert.AreEqual(new[] { (Own, SnowEffect) }, _effects);
        }

        [Test, Ignore("pending T17.5")]
        public void NotifyEffect_OfAnotherUnit_RaisesNothing()
        {
            Deliver(Notify(Own + 1, SnowEffect));

            CollectionAssert.IsEmpty(_effects);
        }

        [Test, Ignore("pending T17.5")]
        public void StatusChange_SiSkeOn_RaisesNightChangedTrue()
        {
            Deliver(Icon(SiSke, Own, 1));

            CollectionAssert.AreEqual(new[] { true }, _night);
        }

        [Test, Ignore("pending T17.5")]
        public void StatusChange_SiSkeOff_RaisesNightChangedFalse()
        {
            Deliver(Icon(SiSke, Own, 0));

            CollectionAssert.AreEqual(new[] { false }, _night);
        }

        [Test, Ignore("pending T17.5")]
        public void StatusChange_OfAnotherUnit_RaisesNothing()
        {
            Deliver(Icon(SiSke, Own + 1, 1));

            CollectionAssert.IsEmpty(_night);
        }

        [Test, Ignore("pending T17.5")]
        public void StatusChange_OfAnotherIcon_RaisesNothing()
        {
            Deliver(Icon(SiSke + 1, Own, 1));

            CollectionAssert.IsEmpty(_night);
        }
    }
}

using NUnit.Framework;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0019 FR-2 (PLAN-0019 4.2, 6): os pontos de skill do OwnStatus vêm do servidor, nunca são calculados.
    // Escritos antes do código (T2.1); o [Ignore] sai na T2.2.
    public class OwnStatusSkillPointTests
    {
        const string Pending = "T2.2: OwnStatus.SkillPoints ainda não tem comportamento";

        static byte[] CharacterWithSkillPoints(short skillPoints)
        {
            var c = new CharInfo
            {
                CharId = 140593, Name = new Unity.Collections.FixedString32Bytes("One"), MapName = new Unity.Collections.FixedString32Bytes("prontera"),
                Slot = 0, Sex = AccountSex.SEX_MALE, Hp = 40, MaxHp = 50, Sp = 10, MaxSp = 12, BaseLevel = 5, JobLevel = 3, SkillPoint = skillPoints,
            };
            var buf = new byte[CharInfo.WireSize];
            var w = new PacketWriter(buf);
            c.Write(ref w);
            return buf;
        }

        [Test, Ignore(Pending)]
        public void SkillPoints_FromCharInfo()
        {
            using var rig = new Rig().ToInGame(CharacterWithSkillPoints(9));
            Assert.AreEqual(9, rig.Session.Status.SkillPoints);
        }

        [Test, Ignore(Pending)]
        public void SkillPoints_FromParameterChange_Var12()
        {
            using var rig = new Rig().ToInGame(CharacterWithSkillPoints(9));
            var s = rig.Session.Status;
            int version = s.Version;
            rig.Client.Deliver(Parameter(OwnStatus.VarSkillPoint, 4));
            Assert.AreEqual(4, s.SkillPoints);
            Assert.Greater(s.Version, version, "mudar os pontos muda a versão");

            version = s.Version;
            rig.Client.Deliver(Parameter(OwnStatus.VarSkillPoint, 4));
            Assert.AreEqual(version, s.Version, "o mesmo valor não muda nada");
        }

        [Test, Ignore(Pending)]
        public void SkillPoints_KeptAcrossMaps()
        {
            using var rig = new Rig().ToInGame(CharacterWithSkillPoints(9));
            rig.Client.Deliver(Parameter(OwnStatus.VarSkillPoint, 7));
            rig.Session.BeginMap(rig.Grid); // outro mapa
            Assert.AreEqual(7, rig.Session.Status.SkillPoints);
        }

        [Test, Ignore(Pending)]
        public void SkillPoints_ZeroedByReset()
        {
            using var rig = new Rig().ToInGame(CharacterWithSkillPoints(9));
            var s = rig.Session.Status;
            s.Reset();
            Assert.AreEqual(0, s.SkillPoints);
        }
    }
}

using System;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0015 FR-1, FR-3, FR-15 (plan 4.1 e 6.1, T1.1): tamanho e decodificação de cada pacote de skills, com bytes montados à mão
    // a partir do layout de packets_struct.h do Hercules (payload sem o ID de pacote; os de tamanho variável também sem o campo de
    // comprimento). Os pacotes quentes não alocam em 1000 decodificações. Escritos antes do código (T1.1).
    public partial class PacketDecodeTests
    {
        // Registro S2: id 0x0059 (89), inf 0x01, level 5, sp 12, range 9, nome "Bash", upFlag 1.
        static string SkillRecord(bool withName) =>
            "5900" + "01000000" + "0500" + "0C00" + "0900" + (withName ? "42617368" + new string('0', 40) : "") + "01";

        // ---- lista e atualizações de skills (S2, S15) ----

        [Test]
        public void SKILL_LIST_Decodes_AndRejectsPartialRecords()
        {
            var two = new SKILL_LIST(Hex(SkillRecord(true) + SkillRecord(true)));
            Assert.AreEqual(2, two.Skills.Length);
            var s = two.Skills[1];
            Assert.AreEqual((89, 1, 5, 12, 9, "Bash", 1), ((int)s.Id, s.Inf, (int)s.Level, (int)s.Sp, (int)s.Range, s.Name, (int)s.UpFlag));
            Assert.AreEqual(0, new SKILL_LIST(Array.Empty<byte>()).Skills.Length);
            Assert.Throws<PacketFormatException>(() => new SKILL_LIST(new byte[SKILL_LIST.RecordSize + 1]));
            Assert.AreEqual(-1, SKILL_LIST.Size);
            Assert.AreEqual((0x010F, 37), ((int)PacketIds.SKILL_LIST, SKILL_LIST.RecordSize));
        }

        [Test]
        public void SKILL_ADD_Decodes_AndRejectsWrongLengths()
        {
            var p = new SKILL_ADD(Hex(SkillRecord(true)));
            Assert.AreEqual((89, 1, 5, 12, 9, "Bash", 1), ((int)p.Id, p.Inf, (int)p.Level, (int)p.Sp, (int)p.Range, p.Name, (int)p.UpFlag));
            Assert.Throws<PacketFormatException>(() => new SKILL_ADD(new byte[36]));
            Assert.Throws<PacketFormatException>(() => new SKILL_ADD(new byte[38]));
        }

        [Test]
        public void SKILL_UPDATE_Decodes_AndRejectsWrongLengths()
        {
            var p = new SKILL_UPDATE(Hex(SkillRecord(false)));
            Assert.AreEqual((89, 1, 5, 12, 9, 1), ((int)p.Id, p.Inf, (int)p.Level, (int)p.Sp, (int)p.Range, (int)p.UpFlag));
            Assert.Throws<PacketFormatException>(() => new SKILL_UPDATE(new byte[12]));
            Assert.Throws<PacketFormatException>(() => new SKILL_UPDATE(new byte[14]));
        }

        [Test]
        public void SKILL_LEVEL_UP_Decodes_AndRejectsWrongLengths()
        {
            // FR-3: resposta de 0x0112 (S15): id 89, nível 6, sp 14, alcance 9, ainda upgradável
            var p = new SKILL_LEVEL_UP(Hex("5900" + "0600" + "0E00" + "0900" + "01"));
            Assert.AreEqual((89, 6, 14, 9, 1), ((int)p.Id, (int)p.Level, (int)p.Sp, (int)p.Range, (int)p.UpFlag));
            Assert.Throws<PacketFormatException>(() => new SKILL_LEVEL_UP(new byte[8]));
            Assert.Throws<PacketFormatException>(() => new SKILL_LEVEL_UP(new byte[10]));
        }

        [Test]
        public void SKILL_REMOVE_Decodes_AndRejectsWrongLengths()
        {
            Assert.AreEqual(89, new SKILL_REMOVE(Hex("5900")).Id);
            Assert.Throws<PacketFormatException>(() => new SKILL_REMOVE(new byte[1]));
            Assert.Throws<PacketFormatException>(() => new SKILL_REMOVE(new byte[3]));
        }

        // ---- conjuração e dano (S5 a S9) ----

        [Test]
        public void SKILL_CAST_Decodes_AndRejectsWrongLengths()
        {
            // origem 2000000, alvo 110019945, célula 150,200, skill 28 (Heal), elemento 6, 1500 ms, disposable 1, attackMT 912
            var p = new SKILL_CAST(Hex("80841E00" + "69C58E06" + "9600" + "C800" + "1C00" + "06000000" + "DC050000" + "01" + "90030000"));
            Assert.AreEqual((2000000u, 110019945u), (p.SourceId, p.TargetId));
            Assert.AreEqual((150, 200, 28), ((int)p.X, (int)p.Y, (int)p.SkillId));
            Assert.AreEqual((6u, 1500u, 1, 912u), (p.Element, p.DelayMs, (int)p.Disposable, p.AttackMt));
            Assert.Throws<PacketFormatException>(() => new SKILL_CAST(new byte[26]));
            Assert.Throws<PacketFormatException>(() => new SKILL_CAST(new byte[28]));
        }

        [Test]
        public void SKILL_CAST_CANCEL_Decodes_AndRejectsWrongLengths()
        {
            Assert.AreEqual(2000000u, new SKILL_CAST_CANCEL(Hex("80841E00")).UnitId);
            Assert.Throws<PacketFormatException>(() => new SKILL_CAST_CANCEL(new byte[3]));
            Assert.Throws<PacketFormatException>(() => new SKILL_CAST_CANCEL(new byte[5]));
        }

        [Test]
        public void SKILL_DAMAGE_Decodes_AndRejectsWrongLengths()
        {
            // Bash (5) de 2000000 em 110019945: tick 0x3439C34D, 480 ms, 300 ms, dano 1234, nível 3, 1 golpe, ação 8
            var p = new SKILL_DAMAGE(Hex("0500" + "80841E00" + "69C58E06" + "4DC33934" + "E0010000" + "2C010000" + "D2040000" + "0300" + "0100" + "08"));
            Assert.AreEqual((5, 2000000u, 110019945u, 0x3439C34Du), ((int)p.SkillId, p.SourceId, p.TargetId, p.Tick));
            Assert.AreEqual((480, 300, 1234), (p.AttackMt, p.AttackedMt, p.Damage));
            Assert.AreEqual((3, 1, 8), ((int)p.Level, (int)p.Count, (int)p.Action));
            Assert.Throws<PacketFormatException>(() => new SKILL_DAMAGE(new byte[30]));
            Assert.Throws<PacketFormatException>(() => new SKILL_DAMAGE(new byte[32]));
        }

        [Test]
        public void SKILL_NO_DAMAGE_Decodes_AndRejectsWrongLengths()
        {
            // Heal (28) que cura 250 (level carrega a quantidade, S8), alvo 2000000, origem 2000000, resultado 1
            var p = new SKILL_NO_DAMAGE(Hex("1C00" + "FA000000" + "80841E00" + "80841E00" + "01"));
            Assert.AreEqual((28, 250, 2000000u, 2000000u, 1), ((int)p.SkillId, p.Level, p.TargetId, p.SourceId, (int)p.Result));
            Assert.Throws<PacketFormatException>(() => new SKILL_NO_DAMAGE(new byte[14]));
            Assert.Throws<PacketFormatException>(() => new SKILL_NO_DAMAGE(new byte[16]));
        }

        [Test]
        public void SKILL_GROUND_Decodes_AndRejectsWrongLengths()
        {
            // Storm Gust (89) nível 10 na célula 150,200, tick 0x3439C34D
            var p = new SKILL_GROUND(Hex("5900" + "80841E00" + "0A00" + "9600" + "C800" + "4DC33934"));
            Assert.AreEqual((89, 2000000u, 10, 150, 200, 0x3439C34Du), ((int)p.SkillId, p.SourceId, (int)p.Level, (int)p.X, (int)p.Y, p.Tick));
            Assert.Throws<PacketFormatException>(() => new SKILL_GROUND(new byte[15]));
            Assert.Throws<PacketFormatException>(() => new SKILL_GROUND(new byte[17]));
        }

        // ---- unidades de skill no chão (S10) ----

        [Test]
        public void SKILL_UNIT_ENTRY_Decodes_AndWarnsForAnyOtherLength()
        {
            // Safety Wall: unidade 110019999 criada por 2000000 em 150,200, job 0x81 (129), raio 1, visível, nível 5
            string unit = "9FC58E06" + "80841E00" + "9600" + "C800" + "81000000" + "01" + "01" + "05";
            var p = new SKILL_UNIT_ENTRY(Hex(unit));
            Assert.AreEqual((110019999u, 2000000u, 150, 200, 129), (p.UnitId, p.CreatorId, (int)p.X, (int)p.Y, p.Job));
            Assert.AreEqual((1, 1, 5), ((int)p.Radius, (int)p.IsVisible, (int)p.Level));

            // o servidor pode mandar mais bytes: decodifica o começo e avisa (nunca LogError)
            LogAssert.Expect(UnityEngine.LogType.Warning, new Regex("SKILL_UNIT_ENTRY"));
            var longer = new SKILL_UNIT_ENTRY(Hex(unit + "00000000"));
            Assert.AreEqual(110019999u, longer.UnitId);
            // menos bytes que o layout: não há o que decodificar
            LogAssert.Expect(UnityEngine.LogType.Warning, new Regex("SKILL_UNIT_ENTRY"));
            Assert.Throws<PacketFormatException>(() => new SKILL_UNIT_ENTRY(new byte[18]));
        }

        [Test]
        public void SKILL_UNIT_REMOVE_Decodes_AndRejectsWrongLengths()
        {
            Assert.AreEqual(110019999u, new SKILL_UNIT_REMOVE(Hex("9FC58E06")).UnitId);
            Assert.Throws<PacketFormatException>(() => new SKILL_UNIT_REMOVE(new byte[3]));
            Assert.Throws<PacketFormatException>(() => new SKILL_UNIT_REMOVE(new byte[5]));
        }

        // ---- recusa, recarga, estado, deslocamento (S11 a S13) ----

        [Test]
        public void SKILL_REFUSED_Decodes_AndRejectsWrongLengths()
        {
            // skill 28, btype 0, item 7139, flag 0, causa 1 (SP insuficiente)
            var p = new SKILL_REFUSED(Hex("1C00" + "00000000" + "E31B0000" + "00" + "01"));
            Assert.AreEqual((28, 0, 7139, 0, 1), ((int)p.SkillId, p.BType, p.ItemId, (int)p.Flag, (int)p.Cause));
            Assert.Throws<PacketFormatException>(() => new SKILL_REFUSED(new byte[11]));
            Assert.Throws<PacketFormatException>(() => new SKILL_REFUSED(new byte[13]));
        }

        [Test]
        public void SKILL_COOLDOWN_Decodes_AndRejectsWrongLengths()
        {
            var p = new SKILL_COOLDOWN(Hex("1C00" + "B80B0000"));
            Assert.AreEqual((28, 3000u), ((int)p.SkillId, p.DelayMs));
            Assert.Throws<PacketFormatException>(() => new SKILL_COOLDOWN(new byte[5]));
            Assert.Throws<PacketFormatException>(() => new SKILL_COOLDOWN(new byte[7]));
        }

        [Test]
        public void STATUS_CHANGE_Decodes_AndRejectsWrongLengths()
        {
            // ícone 46 (delay pós-cast, S12) começa em 2000000: total 2000 ms, restam 1500, val1..3 = 1, 2, -3
            var p = new STATUS_CHANGE(Hex("2E00" + "80841E00" + "01" + "D0070000" + "DC050000" + "01000000" + "02000000" + "FDFFFFFF"));
            Assert.AreEqual((46, 2000000u, 1), ((int)p.Index, p.UnitId, (int)p.State));
            Assert.AreEqual((2000u, 1500u), (p.Total, p.Left));
            Assert.AreEqual((1, 2, -3), (p.Val1, p.Val2, p.Val3));
            Assert.Throws<PacketFormatException>(() => new STATUS_CHANGE(new byte[26]));
            Assert.Throws<PacketFormatException>(() => new STATUS_CHANGE(new byte[28]));
        }

        [Test]
        public void STATUS_CHANGE_END_Decodes_AndRejectsWrongLengths()
        {
            // FR-4, D28: ícone 29 (Fingir de Morto) termina em 2000000
            var p = new STATUS_CHANGE_END(Hex("1D00" + "80841E00" + "00"));
            Assert.AreEqual((29, 2000000u, 0), ((int)p.Index, p.UnitId, (int)p.State));
            Assert.AreEqual(1, new STATUS_CHANGE_END(Hex("1D00" + "80841E00" + "01")).State);
            Assert.Throws<PacketFormatException>(() => new STATUS_CHANGE_END(new byte[6]));
            Assert.Throws<PacketFormatException>(() => new STATUS_CHANGE_END(new byte[8]));
        }

        [Test]
        public void UNIT_SNAP_Decodes_AndRejectsWrongLengths()
        {
            var p = new UNIT_SNAP(Hex("80841E00" + "9600" + "C800"));
            Assert.AreEqual((2000000u, 150, 200), (p.UnitId, (int)p.X, (int)p.Y));
            Assert.Throws<PacketFormatException>(() => new UNIT_SNAP(new byte[7]));
            Assert.Throws<PacketFormatException>(() => new UNIT_SNAP(new byte[9]));
        }

        // ---- saída (FR-3): pedidos de uso e de aumento de nível ----

        [Test]
        public void UPGRADE_SKILL_Is4Bytes_AndWritesGoldenBytes()
        {
            Assert.AreEqual((0x0112, 4), ((int)PacketIds.UPGRADE_SKILL, UPGRADE_SKILL.Size));
            Assert.AreEqual(4, new UPGRADE_SKILL(89).WireSize);
            Assert.AreEqual(Hex("1201" + "5900"), Serialized(new UPGRADE_SKILL(89)));
        }

        [Test]
        public void USE_SKILL_WriteGoldenBytes()
        {
            Assert.AreEqual(Hex("3804" + "0500" + "1C00" + "80841E00"), Serialized(new USE_SKILL_TO_ID(5, 28, 2000000)));
            Assert.AreEqual(Hex("6603" + "0A00" + "5900" + "9600" + "C800"), Serialized(new USE_SKILL_TO_POS(10, 89, 150, 200)));
            Assert.AreEqual((10, 10), (USE_SKILL_TO_ID.Size, USE_SKILL_TO_POS.Size));
        }

        // ---- ids e tamanhos (plan 4.1) ----

        [Test]
        public void SkillPackets_SizesAndIds()
        {
            Assert.AreEqual((0x0111, 39), ((int)PacketIds.SKILL_ADD, SKILL_ADD.Size));
            Assert.AreEqual((0x07E1, 15), ((int)PacketIds.SKILL_UPDATE, SKILL_UPDATE.Size));
            Assert.AreEqual((0x010E, 11), ((int)PacketIds.SKILL_LEVEL_UP, SKILL_LEVEL_UP.Size));
            Assert.AreEqual((0x0441, 4), ((int)PacketIds.SKILL_REMOVE, SKILL_REMOVE.Size));
            Assert.AreEqual((0x0B1A, 29), ((int)PacketIds.SKILL_CAST, SKILL_CAST.Size));
            Assert.AreEqual((0x01B9, 6), ((int)PacketIds.SKILL_CAST_CANCEL, SKILL_CAST_CANCEL.Size));
            Assert.AreEqual((0x01DE, 33), ((int)PacketIds.SKILL_DAMAGE, SKILL_DAMAGE.Size));
            Assert.AreEqual((0x09CB, 17), ((int)PacketIds.SKILL_NO_DAMAGE, SKILL_NO_DAMAGE.Size));
            Assert.AreEqual((0x0117, 18), ((int)PacketIds.SKILL_GROUND, SKILL_GROUND.Size));
            Assert.AreEqual((0x09CA, -1, 19), ((int)PacketIds.SKILL_UNIT_ENTRY, SKILL_UNIT_ENTRY.Size, SKILL_UNIT_ENTRY.PayloadSize));
            Assert.AreEqual((0x0120, 6), ((int)PacketIds.SKILL_UNIT_REMOVE, SKILL_UNIT_REMOVE.Size));
            Assert.AreEqual((0x0110, 14), ((int)PacketIds.SKILL_REFUSED, SKILL_REFUSED.Size));
            Assert.AreEqual((0x043D, 8), ((int)PacketIds.SKILL_COOLDOWN, SKILL_COOLDOWN.Size));
            Assert.AreEqual((0x0983, 29), ((int)PacketIds.STATUS_CHANGE, STATUS_CHANGE.Size));
            Assert.AreEqual((0x0196, 9), ((int)PacketIds.STATUS_CHANGE_END, STATUS_CHANGE_END.Size));
            Assert.AreEqual((0x08D2, 10), ((int)PacketIds.UNIT_SNAP, UNIT_SNAP.Size));
            Assert.AreEqual((0x0438, 0x0366), ((int)PacketIds.USE_SKILL_TO_ID, (int)PacketIds.USE_SKILL_TO_POS));
        }

        // ---- FR-15: os cinco pacotes quentes não alocam ----

        [Test]
        public void SkillHotPackets_ZeroAllocation1000Decodes()
        {
            var cast = Hex("80841E00" + "69C58E06" + "9600" + "C800" + "1C00" + "06000000" + "DC050000" + "01" + "90030000");
            var damage = Hex("0500" + "80841E00" + "69C58E06" + "4DC33934" + "E0010000" + "2C010000" + "D2040000" + "0300" + "0100" + "08");
            var noDamage = Hex("1C00" + "FA000000" + "80841E00" + "80841E00" + "01");
            var unit = Hex("9FC58E06" + "80841E00" + "9600" + "C800" + "81000000" + "01" + "01" + "05");
            var remove = Hex("9FC58E06");
            long sum = 0;
            Action run = () =>
            {
                for (int i = 0; i < Decodes; i++)
                    sum += new SKILL_CAST(cast).AttackMt + new SKILL_DAMAGE(damage).Damage + new SKILL_NO_DAMAGE(noDamage).Level
                         + new SKILL_UNIT_ENTRY(unit).Job + new SKILL_UNIT_REMOVE(remove).UnitId;
            };
            run();
            Assert.That(() => run(), UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
            Assert.AreNotEqual(0L, sum);
        }
    }
}

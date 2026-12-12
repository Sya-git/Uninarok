using NUnit.Framework;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.Networking.Tests
{
    // SPEC-0020 FR-6 (plan 4.1 e 6, T1.1): 0x0B20 (ZC_SHORTCUT_KEY_LIST), 271 bytes, payload sem o ID.
    public partial class PacketDecodeTests
    {
        // Rotação 0, aba 1; slot 0 skill (id 5, nível 10); slot 1 item (id 501, quantidade 3); 36 slots vazios de 7 bytes.
        [Test]
        public void HOTKEY_LIST_Decodes_SkillItemAndEmptySlots()
        {
            var payload = Hex("00" + "0100" + "01" + "05000000" + "0A00" + "00" + "F5010000" + "0300" + new string('0', 36 * 14));
            var p = new HOTKEY_LIST(payload);

            Assert.AreEqual(1, (int)p.Tab);
            Assert.AreEqual(HOTKEY_LIST.Entries, p.Hotkeys.Length);

            var skill = p.Hotkeys[0];
            Assert.AreEqual((HotkeyEntry.TypeSkill, 5u, (short)10), (skill.Type, skill.Id, skill.Count));
            Assert.IsTrue(skill.IsSkill);

            var item = p.Hotkeys[1];
            Assert.AreEqual((HotkeyEntry.TypeItem, 501u, (short)3), (item.Type, item.Id, item.Count));
            Assert.IsFalse(item.IsSkill);

            Assert.IsTrue(p.Hotkeys[2].IsEmpty);
            Assert.IsTrue(p.Hotkeys[HOTKEY_LIST.Entries - 1].IsEmpty);
        }

        // Payload de 269 bytes (rotação, aba e 38 entradas): um byte a menos ou a mais é recusado, sem struct pela metade.
        [TestCase(0)]
        [TestCase(268)]
        [TestCase(270)]
        public void HOTKEY_LIST_WrongLength_Throws(int length)
        {
            Assert.Throws<PacketFormatException>(() => new HOTKEY_LIST(new byte[length]));
        }

        // Valores fora da faixa são guardados como vieram: aba 0xFFFF, tipo 2 (não skill, não vazio) e nível negativo.
        [Test]
        public void HOTKEY_LIST_KeepsOutOfRangeValues()
        {
            var payload = Hex("FF" + "FFFF" + "02" + "FFFFFFFF" + "FFFF" + new string('0', 37 * 14));
            var p = new HOTKEY_LIST(payload);

            Assert.AreEqual(0xFFFF, (int)p.Tab);
            var e = p.Hotkeys[0];
            Assert.AreEqual(((byte)2, uint.MaxValue, (short)-1), (e.Type, e.Id, e.Count));
            Assert.IsFalse(e.IsSkill);
            Assert.IsFalse(e.IsEmpty);
        }
    }
}

using NUnit.Framework;

namespace Uninarok.World.Tests
{
    // SPEC-0021 FR-7, FR-8, FR-9 (PLAN-0021 4.7): o texto dos nomes, sem assets nem tabelas do cliente.
    public class TargetNameFormatTests
    {
        const string ItemTemplate = "%s : %d un"; // mensagem 183

        [Test]
        [Ignore("pending T4.9")]
        public void TargetNameFormat_PlayerGuildPartyTitle()
        {
            var full = Name("Alice", party: "Grupo A", guild: "Guilda B", position: "Cargo C");
            Assert.AreEqual("[Heroína] Alice (Grupo A)\nGuilda B [Cargo C]", TargetNameFormat.Unit(TargetKind.Player, full, "Heroína"));
            Assert.AreEqual("[Heroína] Alice (Grupo A)\nGuilda B [Cargo C]", TargetNameFormat.Unit(TargetKind.Own, full, "Heroína"));
            Assert.AreEqual("Alice (Grupo A)\nGuilda B [Cargo C]", TargetNameFormat.Unit(TargetKind.Player, full, null));

            Assert.AreEqual("Novato", TargetNameFormat.Unit(TargetKind.Player, Name("Novato"), null));
            Assert.AreEqual("Novato", TargetNameFormat.Unit(TargetKind.Player, Name("Novato"), ""));
            Assert.AreEqual("[Heroína] Alice", TargetNameFormat.Unit(TargetKind.Player, Name("Alice"), "Heroína"));
            Assert.AreEqual("Alice (Grupo A)", TargetNameFormat.Unit(TargetKind.Player, Name("Alice", party: "Grupo A"), null));
            Assert.AreEqual("Alice\nGuilda B [Cargo C]",
                TargetNameFormat.Unit(TargetKind.Player, Name("Alice", guild: "Guilda B", position: "Cargo C"), null));
        }

        [Test]
        [Ignore("pending T4.9")]
        public void TargetNameFormat_HashSuffix()
        {
            Assert.AreEqual("Kafra", TargetNameFormat.Unit(TargetKind.Npc, Name("Kafra#prt"), null));
            Assert.AreEqual("Poring", TargetNameFormat.Unit(TargetKind.Monster, Name("Poring#1#2"), null));
            // O corte é só de NPC e monstro
            Assert.AreEqual("Alice#1", TargetNameFormat.Unit(TargetKind.Player, Name("Alice#1"), null));

            // Sem texto: nome oculto por inteiro, vazio ou ainda desconhecido
            Assert.IsNull(TargetNameFormat.Unit(TargetKind.Npc, Name("#oculto"), null));
            Assert.IsNull(TargetNameFormat.Unit(TargetKind.Npc, Name(""), null));
            Assert.IsNull(TargetNameFormat.Unit(TargetKind.Player, Name("", party: "Grupo A", guild: "Guilda B"), "Heroína"));
            Assert.IsNull(TargetNameFormat.Unit(TargetKind.Monster, null, null));

            // Tipos sem nome
            Assert.IsNull(TargetNameFormat.Unit(TargetKind.Portal, Name("prt_fild"), null));
            Assert.IsNull(TargetNameFormat.Unit(TargetKind.Pet, Name("Poring"), null));
            Assert.IsNull(TargetNameFormat.Unit(TargetKind.Companion, Name("Lif"), null));
            Assert.IsNull(TargetNameFormat.Unit(TargetKind.None, Name("Alice"), null));
        }

        [Test]
        [Ignore("pending T4.9")]
        public void TargetNameFormat_MobHp()
        {
            Assert.AreEqual("Poring", TargetNameFormat.Unit(TargetKind.Monster, Name("Poring"), null));
            // Com show_mob_info, o servidor manda nível e HP no campo do grupo: sem parênteses
            Assert.AreEqual("Poring\nLv. 1 | HP: 50/60",
                TargetNameFormat.Unit(TargetKind.Monster, Name("Poring", party: "Lv. 1 | HP: 50/60"), null));
            Assert.AreEqual("Poring\nHP: 100%",
                TargetNameFormat.Unit(TargetKind.Monster, Name("Poring#a", party: "HP: 100%"), null));
            // Guardião: o castelo vem no campo do cargo
            Assert.AreEqual("Guardião\nGuilda B [Castelo C]",
                TargetNameFormat.Unit(TargetKind.Monster, Name("Guardião", guild: "Guilda B", position: "Castelo C"), null));
        }

        [Test]
        [Ignore("pending T4.9")]
        public void TargetNameFormat_Item()
        {
            Assert.AreEqual("Poção Vermelha : 3 un", TargetNameFormat.Item(ItemTemplate, "Poção Vermelha", 3));
            Assert.AreEqual("Faca não identificada : 1 un", TargetNameFormat.Item(ItemTemplate, "Faca não identificada", 1));
            // O '#' do item desconhecido do ItemDatabase não é cortado
            Assert.AreEqual("#909 : 2 un", TargetNameFormat.Item(ItemTemplate, "#909", 2));

            // Sem a mensagem (tabela não carregada) ou sem nome: nada
            Assert.IsNull(TargetNameFormat.Item(null, "Poção Vermelha", 3));
            Assert.IsNull(TargetNameFormat.Item(ItemTemplate, null, 3));
            Assert.IsNull(TargetNameFormat.Item(ItemTemplate, "", 3));
        }

        static UnitName Name(string name, string party = "", string guild = "", string position = "") =>
            new UnitName { Name = name, Party = party, Guild = guild, Position = position };
    }
}

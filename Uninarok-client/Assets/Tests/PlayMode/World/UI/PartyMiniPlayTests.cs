using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Units;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0031 FR-24 a FR-26 (plano §4.9, §6; T15.3): as mini-janelas de grupo. A API (Add, Remove) é a do PartyMiniWindows,
    // achado no PartyBinder por reflexão; T15.4: arrasto, clique, skill armada, cadeado e menu.
    public sealed class PartyMiniPlayTests : PartyPlayFixture
    {
        const int Heal = 28, HealLevel = 5;
        const string LeaveGroup = "Deixar grupo", OpenChat = "Abrir Chat particular", Expel = "Excluir do grupo",
            Pass = "Transferir a liderança", AddMiniOption = "Adicionar mini-janela de grupo",
            RemoveMiniOption = "Remover mini-janela de grupo";

        // ---- as mini-janelas na tela ----

        VisualElement[] Minis => _partyRoot.HudLayer.Query(className: "party-mini").ToList().ToArray();

        string[] MiniTexts => Minis.Select(m => m.Q<Label>("party-mini-text").text).ToArray();

        object MiniWindows => _party.GetType().GetField("_mini", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_party);

        PartyMember MemberNamed(string name) => _rig.World.Session.Party.Members.First(m => m.Name == name);

        void AddMini(string name) => MiniWindows.GetType().GetMethod("Add").Invoke(MiniWindows, new object[] { MemberNamed(name) });

        void RemoveMini(uint charId) => MiniWindows.GetType().GetMethod("Remove").Invoke(MiniWindows, new object[] { charId });

        void BobLeaves() => _rig.Client.Deliver(new PARTY_MEMBER_LEFT(Hex(Le(BobId) + Name(BobName) + "00")));

        void OwnLeaves() => _rig.Client.Deliver(new PARTY_MEMBER_LEFT(Hex(Le(_rig.OwnId) + Name("One") + "00")));

        IEnumerator InParty()
        {
            yield return InGameWithParty();
            TwoMembers();
            Hp(BobId, 50, 100);
            yield return Frames(5);
        }

        // ---- adicionar (FR-24) ----

        [UnityTest]
        public IEnumerator Add_ShowsTheMemberMini_WithLevelNameAndHpBar()
        {
            yield return InParty();
            Assert.AreEqual(0, Minis.Length, "sem registro, sem mini-janelas");

            AddMini(BobName);
            yield return Frames(3);

            Assert.AreEqual(1, Minis.Length);
            Assert.AreEqual("Lv.50 Bob", MiniTexts[0]);
            VisualElement mini = Minis[0];
            Assert.IsTrue(mini.ClassListContains("ui-blocks-world"));
            // T18.6: a barra tem contorno de 1 px; a razão do fill é sobre o interior (largura menos as bordas).
            VisualElement hpBar = mini.Q("party-mini-hp");
            float interior = hpBar.resolvedStyle.width - hpBar.resolvedStyle.borderLeftWidth - hpBar.resolvedStyle.borderRightWidth;
            Assert.AreEqual(50f, mini.Q("party-mini-hp-fill").resolvedStyle.width / interior * 100f, 1f);
            Assert.AreEqual(PickingMode.Ignore, mini.Q("party-mini-text").pickingMode, "os filhos não pegam ponteiro");
        }

        // FR-24 (T17.4): com a imagem de fundo a mini-janela é translúcida (o background-color do USS sai).
        [UnityTest]
        public IEnumerator Add_WithTheSkinImage_HasATransparentBackgroundColor()
        {
            yield return InParty();
            AddMini(BobName);
            yield return Frames(3);

            VisualElement mini = Minis[0];
            Assert.IsNotNull(mini.resolvedStyle.backgroundImage.sprite, "a imagem MiniBackground");
            Assert.IsTrue(mini.ClassListContains("party-mini--skinned"));
            Assert.AreEqual(0f, mini.resolvedStyle.backgroundColor.a, 0.001f, "sem cor de fundo");
        }

        [UnityTest]
        public IEnumerator Add_OwnMember_Works()
        {
            yield return InParty();

            AddMini("One");
            yield return Frames(3);

            CollectionAssert.AreEqual(new[] { "Lv.50 One" }, MiniTexts);
        }

        [UnityTest]
        public IEnumerator Add_Twice_DoesNotDuplicate()
        {
            yield return InParty();

            AddMini(BobName);
            AddMini(BobName);
            yield return Frames(3);

            Assert.AreEqual(1, Minis.Length);
        }

        [UnityTest]
        public IEnumerator Add_TwoMembers_PlacesThemWithoutOverlap()
        {
            yield return InParty();

            AddMini(BobName);
            AddMini("One");
            yield return Frames(3);

            Assert.AreEqual(2, Minis.Length);
            Rect a = new Rect(Minis[0].resolvedStyle.left, Minis[0].resolvedStyle.top, 151f, 37f);
            Rect b = new Rect(Minis[1].resolvedStyle.left, Minis[1].resolvedStyle.top, 151f, 37f);
            Assert.IsFalse(a.Overlaps(b), $"{a} x {b}");
        }

        // ---- remover (FR-24) ----

        [UnityTest]
        public IEnumerator Remove_DeletesTheMini_AndTheRecord()
        {
            yield return InParty();
            AddMini(BobName);
            yield return Frames(3);

            RemoveMini(BobCharId);
            yield return Frames(3);

            Assert.AreEqual(0, Minis.Length);
            // Sem registro: ela não volta nem quando o grupo muda.
            TwoMembers();
            yield return Frames(3);
            Assert.AreEqual(0, Minis.Length);
            StringAssert.DoesNotContain(BobCharId.ToString(), PlayerPrefs.GetString(MiniKey));
        }

        // ---- sair do grupo (FR-26) ----

        [UnityTest]
        public IEnumerator MemberLeaves_LosesItsMini_AndKeepsTheOthers()
        {
            yield return InParty();
            AddMini(BobName);
            AddMini("One");
            yield return Frames(3);

            BobLeaves();
            yield return Frames(3);

            CollectionAssert.AreEqual(new[] { "Lv.50 One" }, MiniTexts);
        }

        [UnityTest]
        public IEnumerator MemberWhoLeavesAndReturns_GetsItsMiniBack()
        {
            yield return InParty();
            AddMini(BobName);
            yield return Frames(3);
            BobLeaves();
            yield return Frames(3);
            Assert.AreEqual(0, Minis.Length);

            TwoMembers();
            yield return Frames(3);

            CollectionAssert.AreEqual(new[] { "Lv.50 Bob" }, MiniTexts);
        }

        [UnityTest]
        public IEnumerator LeavingTheParty_RemovesAllMinis_ButNotTheRecord()
        {
            yield return InParty();
            AddMini(BobName);
            AddMini("One");
            yield return Frames(3);

            OwnLeaves();
            yield return Frames(3);
            Assert.AreEqual(0, Minis.Length, "FR-26: o jogador saiu, somem todas");
            StringAssert.Contains(BobCharId.ToString(), PlayerPrefs.GetString(MiniKey), "o registro fica");

            TwoMembers();
            yield return Frames(3);
            Assert.AreEqual(2, Minis.Length, "ao voltar ao grupo, voltam");
        }

        [UnityTest]
        public IEnumerator ClosedPartyWindow_DoesNotHideTheMinis()
        {
            yield return InParty();
            yield return Open();
            AddMini(BobName);
            yield return Frames(3);

            Call(_party, "Toggle");
            yield return Frames(5);

            Assert.IsFalse(IsOpen);
            Assert.AreEqual(1, Minis.Length);
            Assert.IsTrue(Shown(Minis[0]));
        }

        // ---- persistência (FR-25) ----

        [UnityTest]
        public IEnumerator Persistence_ReopeningTheGame_BringsTheSameMinisBack()
        {
            yield return InParty();
            AddMini(BobName);
            yield return Frames(3);
            Vector2 where = new Vector2(Minis[0].resolvedStyle.left, Minis[0].resolvedStyle.top);

            // "Reabrir o jogo": o binder novo lê o registro do mesmo personagem.
            Object.Destroy(_partyObject);
            yield return Frames(3);
            Assert.AreEqual(0, Minis.Length, "o binder antigo tirou as dele");
            yield return AddParty();
            yield return Frames(5);

            CollectionAssert.AreEqual(new[] { "Lv.50 Bob" }, MiniTexts);
            Assert.AreEqual(where, new Vector2(Minis[0].resolvedStyle.left, Minis[0].resolvedStyle.top));
        }

        // ---- offline (FR-24) ----

        [UnityTest]
        public IEnumerator Offline_StaysOnScreen_InGray()
        {
            yield return InParty();
            AddMini(BobName);
            yield return Frames(3);
            Assert.IsFalse(Minis[0].ClassListContains("party-mini--offline"));

            TwoMembers(bobOnline: false);
            yield return Frames(3);

            Assert.AreEqual(1, Minis.Length);
            Assert.IsTrue(Shown(Minis[0]));
            Assert.IsTrue(Minis[0].ClassListContains("party-mini--offline"));
            Assert.IsTrue(Minis[0].Q("party-icon").ClassListContains("party-icon--offline"));
        }

        // ---- arrasto x clique (FR-16, FR-25) ----

        [UnityTest]
        public IEnumerator Drag_MovesTheMini_AndSavesWhereItWasDropped()
        {
            yield return InParty();
            AddMini(BobName);
            yield return Frames(3);
            VisualElement mini = Minis[0];
            Vector2 before = new Vector2(mini.resolvedStyle.left, mini.resolvedStyle.top);

            yield return Drag(mini, new Vector2(80f, 60f));

            Vector2 after = new Vector2(mini.resolvedStyle.left, mini.resolvedStyle.top);
            Assert.AreEqual(before.x + 80f, after.x, 1f);
            Assert.AreEqual(before.y + 60f, after.y, 1f);

            // Reabrir o jogo: a posição solta é a que volta.
            Object.Destroy(_partyObject);
            yield return Frames(3);
            yield return AddParty();
            yield return Frames(5);
            Assert.AreEqual(after, new Vector2(Minis[0].resolvedStyle.left, Minis[0].resolvedStyle.top));
        }

        [UnityTest]
        public IEnumerator NewMini_TakesTheFirstFreePlace_AfterADrag()
        {
            yield return InParty();
            AddMini(BobName);
            yield return Frames(3);
            Vector2 first = new Vector2(Minis[0].resolvedStyle.left, Minis[0].resolvedStyle.top);

            yield return Drag(Minis[0], new Vector2(300f, 100f));
            AddMini("One");
            yield return Frames(3);

            VisualElement added = Minis.First(m => m.Q<Label>("party-mini-text").text.EndsWith("One"));
            Assert.AreEqual(first, new Vector2(added.resolvedStyle.left, added.resolvedStyle.top), "o lugar vago de antes");
        }

        // ---- skill armada (FR-16) ----

        [UnityTest]
        public IEnumerator ArmedSkill_Click_UsesItOnTheMember_EachTimeItIsArmed([Values(false, true)] bool locked)
        {
            yield return ArmedParty();
            AddMini(BobName);
            yield return Frames(3);
            if (locked) PlayerPrefsLock(true);

            for (int use = 1; use <= 2; use++)
            {
                ArmHeal();
                _rig.Client.ClearRecords();
                yield return Click(Minis[0]);

                Assert.AreEqual(1, Sent(PacketIds.USE_SKILL_TO_ID), "uso " + use);
                byte[] sent = _rig.Client.Sent.Last().Bytes;
                Assert.AreEqual(BobId, BitConverter.ToUInt32(sent, sent.Length - 4));
                Assert.AreNotEqual(SkillUseState.Armed, Use.State, "desarma após o uso");
                Use.Cancel();
            }
        }

        [UnityTest]
        public IEnumerator ArmedSkill_Drag_DoesNotUseIt()
        {
            yield return ArmedParty();
            AddMini(BobName);
            yield return Frames(3);
            ArmHeal();
            _rig.Client.ClearRecords();

            yield return Drag(Minis[0], new Vector2(40f, 0f));

            Assert.AreEqual(0, Sent(PacketIds.USE_SKILL_TO_ID));
            Assert.AreEqual(SkillUseState.Armed, Use.State);
        }

        [UnityTest]
        public IEnumerator ArmedSkill_ClickWithASmallSlip_StillUsesIt()
        {
            yield return ArmedParty();
            AddMini(BobName);
            yield return Frames(3);
            ArmHeal();
            _rig.Client.ClearRecords();

            yield return Drag(Minis[0], new Vector2(3f, 0f));

            Assert.AreEqual(1, Sent(PacketIds.USE_SKILL_TO_ID), "até 4 px é clique");
        }

        [UnityTest]
        public IEnumerator ArmedSkill_OfflineMember_SendsNothing_AndStaysArmed()
        {
            yield return ArmedParty();
            AddMini(BobName);
            TwoMembers(bobOnline: false);
            yield return Frames(3);
            ArmHeal();
            _rig.Client.ClearRecords();

            yield return Click(Minis[0]);

            Assert.AreEqual(0, Sent(PacketIds.USE_SKILL_TO_ID));
            Assert.AreEqual(SkillUseState.Armed, Use.State);
        }

        // ---- menu (FR-15, FR-28) ----

        [UnityTest]
        public IEnumerator Menu_OnTheOwnMini_LeavesOrRemoves()
        {
            yield return InParty();
            AddMini("One");
            yield return Frames(3);

            yield return Click(Minis[0], 1);
            yield return Frames(3);

            CollectionAssert.AreEqual(new[] { LeaveGroup, RemoveMiniOption }, MenuTexts);
        }

        [UnityTest]
        public IEnumerator Menu_OnAnotherMembersMini_IsTheRowMenu()
        {
            yield return InParty();
            AddMini(BobName);
            yield return Frames(3);

            yield return Click(Minis[0], 1);
            yield return Frames(3);

            CollectionAssert.AreEqual(new[] { OpenChat, Expel, Pass, AddMiniOption, RemoveMiniOption }, MenuTexts);
        }

        [UnityTest]
        public IEnumerator Menu_Remove_DeletesTheMiniAndTheRecord()
        {
            yield return InParty();
            AddMini(BobName);
            yield return Frames(3);
            yield return Click(Minis[0], 1);
            yield return Frames(3);

            yield return Choose(RemoveMiniOption);
            yield return Frames(3);

            Assert.AreEqual(0, Minis.Length);
            StringAssert.DoesNotContain(BobCharId.ToString(), PlayerPrefs.GetString(MiniKey));
        }

        [UnityTest]
        public IEnumerator Menu_Add_OnTheMemberMenu_CreatesTheMiniOnce()
        {
            yield return InParty();
            AddMini(BobName);
            yield return Frames(3);
            yield return Click(Minis[0], 1);
            yield return Frames(3);

            yield return Choose(AddMiniOption);
            yield return Frames(3);

            Assert.AreEqual(1, Minis.Length);
        }

        [UnityTest]
        public IEnumerator Menu_LockClosed_DoesNotOpen_ButOpenAgainDoes()
        {
            yield return InParty();
            AddMini(BobName);
            yield return Frames(3);
            PlayerPrefsLock(true);

            yield return Click(Minis[0], 1);
            yield return Frames(3);
            Assert.IsNull(Menu, "FR-15: o cadeado tranca o menu da mini-janela");

            PlayerPrefsLock(false);
            yield return Click(Minis[0], 1);
            yield return Frames(3);
            Assert.IsNotNull(Menu);
        }

        // ---- ordenar (FR-21, FR-27) ----

        VisualElement MiniOf(string name) => Minis.First(m => m.Q<Label>("party-mini-text").text.EndsWith(name));

        Vector2 PositionOf(VisualElement mini) => new Vector2(mini.resolvedStyle.left, mini.resolvedStyle.top);

        // O estilo resolvido arredonda ao pixel do painel (4 vira 3,75).
        static void AssertNear(Vector2 expected, Vector2 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 0.5f);
            Assert.AreEqual(expected.y, actual.y, 0.5f);
        }

        Button SortButton => PartyWindow.Q<Button>("party-btn-sort");

        [UnityTest]
        public IEnumerator Sort_PutsTheMinisBackInTheCorner_InMemberOrder_WithoutOverlap_AndSaves()
        {
            yield return InParty();
            AddMini(BobName);
            AddMini("One");
            yield return Frames(3);
            yield return Drag(MiniOf(BobName), new Vector2(300f, 120f));
            yield return Drag(MiniOf("One"), new Vector2(200f, 200f));
            yield return Open();

            yield return Click(SortButton);
            yield return Frames(3);

            // A ordem do grupo: o próprio (One) primeiro, depois o Bob; x 4 e passo de 39 (sem bloco de menus na cena de teste).
            Vector2 one = PositionOf(MiniOf("One")), bob = PositionOf(MiniOf(BobName));
            AssertNear(new Vector2(4f, 4f), one);
            AssertNear(new Vector2(4f, 43f), bob);
            Assert.IsFalse(new Rect(one, new Vector2(151f, 37f)).Overlaps(new Rect(bob, new Vector2(151f, 37f))));

            // Gravado: reabrir o jogo traz as mesmas posições.
            Object.Destroy(_partyObject);
            yield return Frames(3);
            yield return AddParty();
            yield return Frames(5);
            Assert.AreEqual(one, PositionOf(MiniOf("One")));
            Assert.AreEqual(bob, PositionOf(MiniOf(BobName)));
        }

        [UnityTest]
        public IEnumerator Sort_ThenANewMini_TakesTheNextPlace()
        {
            yield return InParty();
            AddMini("One");
            yield return Frames(3);
            yield return Drag(MiniOf("One"), new Vector2(250f, 90f));
            yield return Open();
            yield return Click(SortButton);
            yield return Frames(3);

            AddMini(BobName);
            yield return Frames(3);

            AssertNear(new Vector2(4f, 4f), PositionOf(MiniOf("One")));
            AssertNear(new Vector2(4f, 43f), PositionOf(MiniOf(BobName)));
        }

        // ---- montagem ----

        static void PlayerPrefsLock(bool locked) => PlayerPrefs.SetInt("Uninarok.party.locked", locked ? 1 : 0);

        OwnSkillUse Use => _rig.World.Session.SkillUse;

        IEnumerator ArmedParty()
        {
            yield return InParty();
            _rig.World.Session.Model.Upsert(BobId, EntityKind.Player, new EntityLook(), 150, 151, 200,
                UninarokDirection.West, HeadDirection.Straight, EntityState.Standing);
            _rig.Client.Deliver(new SKILL_LIST(Hex(
                Le16(Heal) + Le(0x10) + Le16(HealLevel) + Le16(15) + Le16(9) + new string('0', 48) + "00")));
            yield return Frames(5);
        }

        void ArmHeal() => Assert.AreEqual(SkillUseResult.Armed, Use.Choose(Heal));
    }
}

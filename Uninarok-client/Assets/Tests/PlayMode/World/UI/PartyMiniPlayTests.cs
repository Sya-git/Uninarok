using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.World.PlayTests
{
    // SPEC-0031 FR-24 a FR-26 (plano §4.9, §6; T15.3): as mini-janelas de grupo. A API (Add, Remove) é a do PartyMiniWindows,
    // achado no PartyBinder por reflexão; o menu da linha e o arrasto são da T15.4.
    public sealed class PartyMiniPlayTests : PartyPlayFixture
    {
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
            Assert.AreEqual(50f, mini.Q("party-mini-hp-fill").resolvedStyle.width / mini.Q("party-mini-hp").resolvedStyle.width * 100f, 1f);
            Assert.AreEqual(PickingMode.Ignore, mini.Q("party-mini-text").pickingMode, "os filhos não pegam ponteiro");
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
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.UI;
using Uninarok.Units;
using Uninarok.World.UI;
using Uninarok.World.UI.Social;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0031 FR-1, FR-4, FR-8, FR-11, FR-14 a FR-17 (plano §4.5, §4.6, §4.8, §6; T5.2): a janela de grupo e amigos com o
    // mundo, a interface e o ChatBinder de verdade. Escritos antes do código: o PartyBinder é achado por nome, por reflexão.
    // Contrato que os testes esperam dele: os membros World, Ui, Root, Input, Chat, WindowTree e RowTree (Style e Skin, se
    // existirem) ligados antes do Start, e Toggle() sem argumento, que abre a janela na aba lembrada ou a fecha.
    public sealed class PartyWindowPlayTests : PartyPlayFixture
    {
        const int Heal = 28, HealLevel = 5;

        // ---- título (FR-1, FR-8) ----

        [UnityTest]
        public IEnumerator Title_PartyTab_HasTheGroupNameOnlyInAGroup()
        {
            yield return InGameWithParty();
            yield return Open();
            Assert.AreEqual("Grupo", Title);

            TwoMembers();
            yield return Frames(5);
            Assert.AreEqual($"Grupo ({PartyName})", Title);
        }

        [UnityTest]
        public IEnumerator Title_FriendsTab_CountsOutOfForty()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            yield return ShowTab("party-tab-friends");
            Assert.AreEqual("Amigos (2/40)", Title);

            _rig.Client.Deliver(new FRIEND_REMOVED(Hex(Le(CarolId) + Le(CarolCharId))));
            yield return Frames(5);
            Assert.AreEqual("Amigos (1/40)", Title);
        }

        // FR-1, FR-17, FR-23 (T17.1): título com as peças azuis (17 px) e fechar em texto, sem imagem.
        [UnityTest]
        public IEnumerator Title_PartyWindow_HasTheBluePieces_AndTextButtons()
        {
            yield return InGameWithParty();
            yield return Open();
            var skin = Load<PartySkin>("Assets/Data/UI/PartySkin.asset");
            Assert.IsNotNull(skin.TitleLeft, "PartySkin.TitleLeft atribuída");

            VisualElement bar = PartyWindow.Q("window-title-bar");
            Assert.AreEqual(skin.TitleMid.rect.height, bar.resolvedStyle.height, 0.5f);
            Assert.AreEqual(17f, bar.resolvedStyle.height, 0.5f);
            Assert.AreSame(skin.TitleLeft, bar.Q("piece-left").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(skin.TitleMid, bar.Q("piece-mid").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(skin.TitleRight, bar.Q("piece-right").resolvedStyle.backgroundImage.sprite);

            foreach (string name in new[] { "window-close", "window-minimize" })
            {
                Button button = PartyWindow.Q<Button>(name);
                Background image = button.resolvedStyle.backgroundImage;
                Assert.IsTrue(image.sprite == null && image.texture == null && image.vectorImage == null, $"{name} sem imagem");
                Assert.IsTrue(button.ClassListContains("ui-window__button--text"), name);
                Assert.IsFalse(button.ClassListContains("ui-window__button--skinned"), name);
            }
            Assert.AreEqual("X", PartyWindow.Q<Button>("window-close").text);
            Assert.AreEqual("-", PartyWindow.Q<Button>("window-minimize").text);
        }

        // FR-1 (T17.3): o círculo das abas é branco, e o ponto, centrado nele, só aparece na aba escolhida.
        [UnityTest]
        public IEnumerator Tabs_TheMarkIsCenteredInTheCircle_AndShownOnlyOnTheSelectedTab()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            foreach (string selected in new[] { "party-tab-party", "party-tab-friends" })
            {
                yield return ShowTab(selected);
                foreach (string name in new[] { "party-tab-party", "party-tab-friends" })
                {
                    VisualElement circle = PartyWindow.Q(name).Q(className: "party-tab__dot");
                    VisualElement mark = circle.Q(className: "party-tab__mark");
                    Assert.AreEqual(13f, circle.worldBound.width, 0.5f, name + " círculo");
                    Assert.AreEqual(255f, circle.resolvedStyle.backgroundColor.r * 255f, 0.5f, name + " círculo branco");
                    Assert.AreEqual(name == selected, Shown(mark), $"{name} ponto visível com {selected} escolhida");
                    if (name != selected) continue;

                    Assert.AreEqual(7f, mark.worldBound.width, 0.5f, "ponto de 7 px");
                    Assert.AreEqual(circle.worldBound.center.x, mark.worldBound.center.x, 0.5f, name + " centro x");
                    Assert.AreEqual(circle.worldBound.center.y, mark.worldBound.center.y, 0.5f, name + " centro y");
                }
            }
        }

        // ---- moldura (FR-1, FR-11) ----

        [UnityTest]
        public IEnumerator Frame_PartyTab_ShowsTheCounterOutOfTwelve_AndHasNoRulesOrButtons()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            Assert.IsTrue(Shown(PartyWindow.Q("party-count")));
            Assert.AreEqual("2/12", PartyWindow.Q<Label>("party-count").text);
            Assert.IsTrue(Shown(PartyWindow.Q("party-count-label")));
            Assert.IsNull(PartyWindow.Q("party-rules"), "sem linha de regras");
            Assert.IsNull(PartyWindow.Q("party-whisper"), "sem marca de sussurro");
            Assert.IsNull(PartyWindow.Q("party-actions"), "sem botões de texto");
            Assert.AreEqual(280f, PartyWindow.Q("party-body").layout.width, 1f);

            yield return ShowTab("party-tab-friends");
            Assert.IsFalse(Shown(PartyWindow.Q("party-count")), "o contador só existe em grupo");
            Assert.IsFalse(Shown(PartyWindow.Q("party-count-label")));
        }

        [UnityTest]
        public IEnumerator Frame_DefaultSize_IsFourteenColumnsBySevenRows()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();   // sem grupo a lista dá lugar ao formulário de criação (FR-2)
            yield return Frames(5);

            Assert.AreEqual(7 * 33f, ListHeight, 1f);
            Assert.AreEqual(14 * 20f, PartyWindow.Q("party-body").layout.width, 1f);
        }

        // ---- barras de botões (FR-21, FR-22) ----

        static string[] ButtonNames(VisualElement bar) => bar.Query<Button>().ToList().Select(b => b.name).ToArray();

        Button Btn(string name) => PartyWindow.Q<Button>(name);

        // Desabilitado: sem clique (enabledSelf) e com a marca de aparência.
        void AssertDisabled(string name, bool disabled)
        {
            Assert.AreEqual(!disabled, Btn(name).enabledSelf, $"{name} habilitado");
            Assert.AreEqual(disabled, Btn(name).ClassListContains("party-bar__button--disabled"), $"{name} marcado desabilitado");
        }

        [UnityTest]
        public IEnumerator Bars_PartyTab_HasTheButtonsInTheOriginalOrder_WithTheSkinArt()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            VisualElement bar = PartyWindow.Q("party-bar-party");
            Assert.IsTrue(Shown(bar));
            Assert.IsFalse(Shown(PartyWindow.Q("party-bar-friends")));
            CollectionAssert.AreEqual(new[] { "party-btn-agency", "party-btn-config", "party-lock", "party-btn-invite",
                "party-btn-leave", "party-btn-sort" }, ButtonNames(bar));
            Assert.AreSame(Skin.Agency.Normal, Btn("party-btn-agency").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(Skin.Config.Normal, Btn("party-btn-config").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(Skin.LockOpen.Normal, Btn("party-lock").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(Skin.Invite.Normal, Btn("party-btn-invite").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(Skin.Leave.Normal, Btn("party-btn-leave").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(Skin.Sort.Normal, Btn("party-btn-sort").resolvedStyle.backgroundImage.sprite);

            // Lado a lado, da esquerda para a direita, a partir de x 6.
            float previous = -1f;
            foreach (string name in ButtonNames(bar))
            {
                Assert.Greater(Btn(name).layout.x, previous, name);
                previous = Btn(name).layout.x;
            }
            Assert.AreEqual(6f, Btn("party-btn-agency").layout.x, 1f);
        }

        // FR-21, FR-22 (T17.2): cada barra tem as três peças btnbar_* e ocupa a largura inteira da janela.
        [UnityTest]
        public IEnumerator Bars_BothTabs_HaveTheThreePieces_AndTheWindowWidth()
        {
            yield return InGameWithParty();
            yield return Open();
            Assert.IsNotNull(Skin.BarLeft, "PartySkin.BarLeft atribuída");
            TwoFriends();
            TwoMembers();
            yield return Frames(5);

            foreach (string tab in new[] { "party-tab-party", "party-tab-friends" })
            {
                yield return ShowTab(tab);
                VisualElement bar = PartyWindow.Q(tab == "party-tab-party" ? "party-bar-party" : "party-bar-friends");
                Assert.AreSame(Skin.BarLeft, bar.Q("piece-left").resolvedStyle.backgroundImage.sprite, tab);
                Assert.AreSame(Skin.BarMid, bar.Q("piece-mid").resolvedStyle.backgroundImage.sprite, tab);
                Assert.AreSame(Skin.BarRight, bar.Q("piece-right").resolvedStyle.backgroundImage.sprite, tab);
                Assert.AreEqual(21f, bar.layout.height, 0.5f, tab);
                Assert.AreEqual(PartyWindow.layout.width, bar.layout.width, 1f, tab + ": largura da janela");
                Assert.AreEqual(bar.worldBound.xMin, bar.Q("piece-left").worldBound.xMin, 0.5f, tab);
                Assert.AreEqual(bar.worldBound.xMax, bar.Q("piece-right").worldBound.xMax, 0.5f, tab);
            }
        }

        [UnityTest]
        public IEnumerator Bars_PartyTab_DisabledStateFollowsTheGroupAndLeadership()
        {
            yield return InGameWithParty();
            yield return Open();

            // Sem grupo: só o cadeado serve; a agência está sempre desabilitada.
            AssertDisabled("party-btn-agency", true);
            AssertDisabled("party-btn-config", true);
            AssertDisabled("party-btn-invite", true);
            AssertDisabled("party-btn-leave", true);
            AssertDisabled("party-btn-sort", true);
            Assert.IsTrue(Btn("party-lock").enabledSelf, "o cadeado nunca desabilita");

            TwoMembers();
            yield return Frames(5);
            AssertDisabled("party-btn-agency", true);
            AssertDisabled("party-btn-config", false);
            AssertDisabled("party-btn-invite", false);
            AssertDisabled("party-btn-leave", false);
            AssertDisabled("party-btn-sort", false);

            // Sem liderança, convidar sai.
            TwoMembers(ownLeader: false);
            yield return Frames(5);
            AssertDisabled("party-btn-invite", true);
            AssertDisabled("party-btn-config", false);
            AssertDisabled("party-btn-leave", false);
            AssertDisabled("party-btn-sort", false);
        }

        [UnityTest]
        public IEnumerator Bars_FriendsTab_HasTheButtonsInTheOriginalOrder_AndTheLockIsTheSame()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            yield return ShowTab("party-tab-friends");

            VisualElement bar = PartyWindow.Q("party-bar-friends");
            Assert.IsTrue(Shown(bar));
            Assert.IsFalse(Shown(PartyWindow.Q("party-bar-party")));
            CollectionAssert.AreEqual(new[] { "party-btn-leaf", "party-btn-chat", "party-btn-help", "party-btn-contacts",
                "party-btn-delete", "party-lock-friends" }, ButtonNames(bar));
            Assert.AreSame(Skin.Leaf.Normal, Btn("party-btn-leaf").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(Skin.PrivateChat.Normal, Btn("party-btn-chat").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(Skin.Help.Normal, Btn("party-btn-help").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(Skin.Config.Normal, Btn("party-btn-contacts").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(Skin.Delete.Normal, Btn("party-btn-delete").resolvedStyle.backgroundImage.sprite);
            Assert.AreEqual(6f, Btn("party-btn-leaf").layout.x, 1f);

            // O cadeado é um só: o clique na barra de amigos vale para a de grupo.
            yield return Click(Btn("party-lock-friends"));
            Assert.IsTrue(Btn("party-lock").ClassListContains("party-lock--on"));
            Assert.AreSame(Skin.LockClosed.Normal, Btn("party-lock-friends").resolvedStyle.backgroundImage.sprite);
            Assert.AreSame(Skin.LockClosed.Normal, Btn("party-lock").resolvedStyle.backgroundImage.sprite);
        }

        [UnityTest]
        public IEnumerator Bars_FriendsTab_DisabledStateFollowsTheSelection()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            yield return ShowTab("party-tab-friends");

            AssertDisabled("party-btn-leaf", true);
            AssertDisabled("party-btn-help", true);
            AssertDisabled("party-btn-chat", true);
            AssertDisabled("party-btn-contacts", false);
            AssertDisabled("party-btn-delete", false);
            Assert.IsTrue(Btn("party-lock-friends").enabledSelf);

            yield return ClickRow(BobName, 1);
            AssertDisabled("party-btn-chat", false);
            AssertDisabled("party-btn-leaf", true);
            AssertDisabled("party-btn-help", true);

            // O amigo selecionado que sai da lista leva a seleção.
            _rig.Client.Deliver(new FRIEND_REMOVED(Hex(Le(BobId) + Le(BobCharId))));
            yield return Frames(5);
            AssertDisabled("party-btn-chat", true);
        }

        // ---- ajustes visuais de 2026-12-18 (plano §4.13; T18.1) ----
        // Escritos antes do código: cada caso fica com [Ignore] até a tarefa do seu bloco, que só tira o atributo.
        // Medem o layout resolvido com o PanelSettings real (GamePanelSettings), não valores do USS.

        // A cor da bolinha das abas (.party-tab__mark), que o ponto dos rádios e das marcas repete.
        static readonly Color32 DotBlue = new Color32(40, 70, 150, 255);

        // FR-1, FR-21: sob a barra sobram 21 px até a base da janela; abaixo da lista são 42 (21 da barra + 21 do rodapé).
        [UnityTest]
        public IEnumerator Footer_StripBelowBar_Is21px()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            TwoMembers();
            yield return Frames(5);

            foreach (string tab in new[] { "party-tab-party", "party-tab-friends" })
            {
                yield return ShowTab(tab);
                VisualElement bar = PartyWindow.Q(tab == "party-tab-party" ? "party-bar-party" : "party-bar-friends");
                float windowBottom = PartyWindow.worldBound.yMax;
                Assert.AreEqual(21f, windowBottom - bar.worldBound.yMax, 0.5f, tab + ": da base da barra à base da janela");
                Assert.AreEqual(21f, bar.worldBound.height, 0.5f, tab + ": barra de 21");
                Assert.AreEqual(42f, windowBottom - PartyWindow.Q("party-list").worldBound.yMax, 0.5f,
                    tab + ": altura total abaixo da lista");
            }

            // Recolher esconde a barra e o rodapé junto.
            yield return ShowTab("party-tab-party");
            PartyWindow.Collapsed = true;
            yield return Frames(3);
            Assert.IsFalse(Shown(PartyWindow.Q("party-bar-party")), "Collapsed esconde a barra");
            Assert.IsFalse(Shown(PartyWindow.Q("party-footer")), "Collapsed esconde o rodapé");
            PartyWindow.Collapsed = false;
            yield return Frames(3);
            Assert.IsTrue(Shown(PartyWindow.Q("party-bar-party")));
            Assert.IsTrue(Shown(PartyWindow.Q("party-footer")));
        }

        // FR-21, FR-22: botões de 26x20 sem escala, em x inteiro, y 0 e colados (a divisória está na arte).
        [UnityTest]
        public IEnumerator Bar_Buttons_AreNativeSizeAndAdjacent()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            TwoMembers();
            yield return Frames(5);

            foreach (string tab in new[] { "party-tab-party", "party-tab-friends" })
            {
                yield return ShowTab(tab);
                VisualElement bar = PartyWindow.Q(tab == "party-tab-party" ? "party-bar-party" : "party-bar-friends");
                List<Button> buttons = bar.Query<Button>().ToList();
                Assert.AreEqual(6, buttons.Count, tab);
                for (int i = 0; i < buttons.Count; i++)
                {
                    Button b = buttons[i];
                    string what = $"{tab} {b.name}";
                    Assert.AreEqual(26f, b.layout.width, 0.01f, what + " largura");
                    Assert.AreEqual(20f, b.layout.height, 0.01f, what + " altura");
                    Assert.AreEqual(Mathf.Round(b.layout.x), b.layout.x, 0.01f, what + " x inteiro");
                    Assert.AreEqual(0f, b.layout.y, 0.01f, what + " y");
                    Assert.AreEqual(Mathf.Round(b.worldBound.x), b.worldBound.x, 0.01f, what + " x do painel inteiro");
                    Assert.AreEqual(Mathf.Round(b.worldBound.y), b.worldBound.y, 0.01f, what + " y do painel inteiro");
                    Assert.AreEqual(26f, b.worldBound.width, 0.01f, what + " largura no painel");
                    if (i > 0) Assert.AreEqual(buttons[i - 1].layout.x + 26f, b.layout.x, 0.01f, what + " colado ao anterior");
                }
                Assert.AreEqual(6f, buttons[0].layout.x, 0.01f, tab + ": primeiro botão em x 6");
            }
        }

        // FR-21: à direita do último botão, até a peça BarRight, há o fundo do botão (party-bar__fill), sem a listra.
        [UnityTest]
        public IEnumerator Bar_Fill_CoversRightOfLastButton()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            TwoMembers();
            yield return Frames(5);

            foreach (string tab in new[] { "party-tab-party", "party-tab-friends" })
            {
                yield return ShowTab(tab);
                VisualElement bar = PartyWindow.Q(tab == "party-tab-party" ? "party-bar-party" : "party-bar-friends");
                VisualElement fill = bar.Q(className: "party-bar__fill");
                Assert.IsNotNull(fill, tab + ": sem party-bar__fill");
                Button last = bar.Query<Button>().ToList().Last();
                VisualElement right = bar.Q("piece-right");

                Assert.LessOrEqual(fill.worldBound.xMin, last.worldBound.xMax + 0.5f, tab + ": o fundo começa sob o último botão");
                Assert.AreEqual(right.worldBound.xMin, fill.worldBound.xMax, 0.5f, tab + ": termina onde começa BarRight");
                Assert.AreEqual(20f, fill.worldBound.height, 0.5f, tab + ": 20 de altura, sem a listra de 21");
                Assert.AreEqual(bar.worldBound.y, fill.worldBound.y, 0.5f, tab + ": no topo da barra");

                Background image = fill.resolvedStyle.backgroundImage;
                bool hasImage = image.sprite != null || image.texture != null;
                Assert.IsTrue(hasImage || fill.resolvedStyle.backgroundColor.a > 0f, tab + ": o fundo tem imagem ou cor");
            }
        }

        // FR-4, FR-24: contorno de 1 px, escuro, nas barras de HP da linha e da mini-janela.
        [UnityTest]
        public IEnumerator HpBars_HaveOneRoundBorder()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            Hp(BobId, 30, 100);
            yield return Frames(5);

            object mini = _party.GetType().GetField("_mini", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(_party);
            PartyMember bob = _rig.World.Session.Party.Members.First(m => m.Name == BobName);
            mini.GetType().GetMethod("Add").Invoke(mini, new object[] { bob });
            yield return Frames(3);

            VisualElement rowBar = Row(BobName).Q("party-row-hp-bar");
            VisualElement miniBar = _partyRoot.HudLayer.Query(className: "party-mini").ToList().Single().Q("party-mini-hp");
            foreach ((string what, VisualElement bar) in new[] { ("linha", rowBar), ("mini-janela", miniBar) })
            {
                IResolvedStyle s = bar.resolvedStyle;
                Assert.AreEqual(1f, s.borderTopWidth, 0.01f, what + " topo");
                Assert.AreEqual(1f, s.borderBottomWidth, 0.01f, what + " base");
                Assert.AreEqual(1f, s.borderLeftWidth, 0.01f, what + " esquerda");
                Assert.AreEqual(1f, s.borderRightWidth, 0.01f, what + " direita");
                foreach (Color c in new[] { s.borderTopColor, s.borderBottomColor, s.borderLeftColor, s.borderRightColor })
                {
                    Assert.Greater(c.a, 0.99f, what + " contorno opaco");
                    Assert.AreEqual(16f, c.r * 255f, 1f, what + " contorno azul (R)");
                    Assert.AreEqual(24f, c.g * 255f, 1f, what + " contorno azul (G)");
                    Assert.AreEqual(156f, c.b * 255f, 1f, what + " contorno azul (B)");
                }
            }
            Assert.AreEqual(60f, rowBar.layout.width, 0.5f, "linha: medida externa 60x5");
            Assert.AreEqual(5f, rowBar.layout.height, 0.5f);
            Assert.AreEqual(64f, miniBar.layout.width, 0.5f, "mini-janela: medida externa 64x5");
            Assert.AreEqual(5f, miniBar.layout.height, 0.5f);
        }

        // FR-17, FR-23: a bolinha dos rádios de Configurar Grupo e das marcas de Contatos tem a cor da bolinha das abas.
        [UnityTest]
        public IEnumerator RadioCheckmark_UsesDotBlue()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            VisualElement tabMark = PartyWindow.Q("party-tab-party").Q(className: "party-tab__mark");
            Assert.AreEqual(DotBlue, (Color32)tabMark.resolvedStyle.backgroundColor, "a azul de referência é a da aba");

            Call(_party, "ToggleConfig");
            Call(_party, "ToggleContacts");
            yield return Frames(5);
            UiWindow config = _partyRoot.HudLayer.parent.Q<UiWindow>("party.config");
            UiWindow contacts = _partyRoot.HudLayer.parent.Q<UiWindow>("party.contacts");
            Assert.IsTrue(config != null && config.IsOpen, "Configurar Grupo aberta");
            Assert.IsTrue(contacts != null && contacts.IsOpen, "Configurar Contatos aberta");
            foreach (Toggle toggle in contacts.Query<Toggle>().ToList()) toggle.value = true;
            yield return Frames(3);

            int radios = 0, toggles = 0;
            foreach (RadioButton radio in config.Query<RadioButton>().ToList())
            {
                if (!radio.value) continue;
                AssertDotBlue(radio.Q(className: "unity-radio-button__checkmark"), "rádio " + radio.text, true);
                radios++;
            }
            foreach (Toggle toggle in contacts.Query<Toggle>().ToList())
            {
                // Marcas de Contatos: só a tinta do ✓ é azul; a caixa não pode ser pintada de azul.
                VisualElement mark = toggle.Q(className: "unity-toggle__checkmark");
                AssertDotBlue(mark, "marca " + toggle.name, false);
                Assert.AreNotEqual(DotBlue, (Color32)mark.resolvedStyle.backgroundColor, "marca " + toggle.name + ": a caixa não é azul");
                toggles++;
            }
            Assert.AreEqual(3, radios, "um rádio marcado em cada bloco");
            Assert.AreEqual(3, toggles, "as três marcas de Contatos");
        }

        static void AssertDotBlue(VisualElement mark, string what, bool backgroundToo)
        {
            Assert.IsNotNull(mark, what + ": sem checkmark");
            if (backgroundToo) Assert.AreEqual(DotBlue, (Color32)mark.resolvedStyle.backgroundColor, what + ": cor de fundo");
            Assert.AreEqual(DotBlue, (Color32)mark.resolvedStyle.unityBackgroundImageTintColor, what + ": tinta da imagem");
        }

        // FR-1, FR-17, FR-23: X e "-" em círculo de 9 px (medido no original) com borda azul-escura; as outras janelas ficam como estão.
        [UnityTest]
        public IEnumerator TitleButtons_AreCircles()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            Call(_party, "ToggleConfig");
            Call(_party, "ToggleContacts");
            yield return Frames(5);

            UiWindow config = _partyRoot.HudLayer.parent.Q<UiWindow>("party.config");
            UiWindow contacts = _partyRoot.HudLayer.parent.Q<UiWindow>("party.contacts");
            yield return Frames(3);
            AssertCircle(PartyWindow.Q<Button>("window-close"), "X de grupo");
            AssertCircle(PartyWindow.Q<Button>("window-minimize"), "- de grupo");
            AssertCircle(config.Q<Button>("window-close"), "X de Configurar Grupo");
            AssertCircle(contacts.Q<Button>("window-close"), "X de Configurar Contatos");

            // As janelas de fora (o chat, por exemplo) não ganham borda nem raio.
            int others = 0;
            foreach (UiWindow window in _partyRoot.HudLayer.parent.Query<UiWindow>().ToList())
            {
                if (window.Id.StartsWith("party")) continue;
                foreach (string name in new[] { "window-close", "window-minimize" })
                {
                    Button b = window.Q<Button>(name);
                    Assert.AreEqual(0f, b.resolvedStyle.borderTopWidth, 0.01f, $"{window.Id}/{name} sem borda");
                    Assert.AreEqual(0f, b.resolvedStyle.borderTopLeftRadius, 0.01f, $"{window.Id}/{name} sem raio");
                }
                others++;
            }
            Assert.Greater(others, 0, "pelo menos uma outra janela para comparar");
        }

        static void AssertCircle(Button button, string what)
        {
            Assert.IsNotNull(button, what);
            IResolvedStyle s = button.resolvedStyle;
            Assert.AreEqual(1f, s.borderTopWidth, 0.01f, what + " borda 1 px");
            Assert.AreEqual(1f, s.borderLeftWidth, 0.01f, what + " borda 1 px");
            Assert.GreaterOrEqual(s.borderTopLeftRadius, 4f, what + " raio");
            Assert.GreaterOrEqual(s.borderBottomRightRadius, 4f, what + " raio");
            Assert.AreEqual(9f, button.layout.width, 0.6f, what + " largura 9 px");
            Assert.AreEqual(9f, button.layout.height, 0.6f, what + " altura 9 px");
            Color32 c = (Color32)s.borderTopColor;
            Assert.Less(c.r, 80, what + " cor da borda");
            Assert.Greater(c.b, 100, what + " cor da borda");
            Assert.Greater(c.b, c.r, what + " azul-escura");
        }

        // FR-1: o "-" só existe na janela de grupo; o clique deixa só o título e o seguinte restaura; não é gravado.
        [UnityTest]
        public IEnumerator Minimize_CollapsesToTitleAndRestores()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            Call(_party, "ToggleConfig");
            Call(_party, "ToggleContacts");
            yield return Frames(5);

            Assert.IsTrue(Shown(PartyWindow.Q<Button>("window-minimize")), "visível na janela de grupo");
            Assert.IsFalse(Shown(_partyRoot.HudLayer.parent.Q<UiWindow>("party.config").Q<Button>("window-minimize")),
                "Configurar Grupo sem minimizar");
            Assert.IsFalse(Shown(_partyRoot.HudLayer.parent.Q<UiWindow>("party.contacts").Q<Button>("window-minimize")),
                "Configurar Contatos sem minimizar");

            float full = PartyWindow.layout.height;
            VisualElement title = PartyWindow.Q("window-title-bar");
            yield return Click(PartyWindow.Q<Button>("window-minimize"));
            yield return Frames(3);
            Assert.IsTrue(PartyWindow.Collapsed, "recolhida");
            Assert.IsFalse(Shown(PartyWindow.Content), "sem conteúdo");
            Assert.IsFalse(Shown(PartyWindow.Footer), "sem rodapé");
            Assert.IsFalse(Shown(PartyWindow.Q("party-bar-party")), "sem barra");
            Assert.IsTrue(Shown(title), "o título fica");
            Assert.AreEqual(title.layout.height, PartyWindow.layout.height, 1f, "só o título");

            yield return Click(PartyWindow.Q<Button>("window-minimize"));
            yield return Frames(3);
            Assert.IsFalse(PartyWindow.Collapsed, "restaurada");
            Assert.AreEqual(full, PartyWindow.layout.height, 1f, "a altura volta");
            Assert.IsTrue(Shown(PartyWindow.Content));

            // Recolhida e reaberta o jogo, a janela volta inteira: o estado não é gravado.
            yield return Click(PartyWindow.Q<Button>("window-minimize"));
            yield return Frames(3);
            Assert.IsTrue(PartyWindow.Collapsed);
            yield return Reopen();
            Assert.IsFalse(PartyWindow.Collapsed, "reabrir a cena não grava o recolhido");
        }

        // ---- linhas (FR-4, FR-8) ----

        [UnityTest]
        public IEnumerator PartyRows_ShowNameMapAndLeader()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            CollectionAssert.AreEqual(new[] { "One", BobName }, RowNames);
            Assert.AreEqual("(geffen)", Text(Row(BobName), "party-row-map"));
            Assert.AreEqual("Lv.50", Text(Row(BobName), "party-row-level"));
            Assert.IsTrue(Shown(Row("One").Q("party-icon-crown")));
            Assert.IsFalse(Shown(Row(BobName).Q("party-icon-crown")));
        }

        // ---- ícone, coroa, cinza e caveira (FR-18, FR-19) ----

        static PartySkin Skin => Load<PartySkin>("Assets/Data/UI/PartySkin.asset");

        static Sprite ArtOf(VisualElement row) => row.Q("party-icon-art").resolvedStyle.backgroundImage.sprite;

        [UnityTest]
        public IEnumerator Icon_EachRowShowsTheArtOfTheClass_AndTheLeaderHasTheCrown()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            Assert.IsTrue(Skin.TryGetJob(7, out PartyJobArt art));
            Assert.IsNotNull(art.Alive);
            Assert.AreSame(art.Alive, ArtOf(Row(BobName)));
            Assert.AreSame(Skin.Crown, Row("One").Q("party-icon-crown").resolvedStyle.backgroundImage.sprite);

            // FR-4 (T17.4): a coroa fica 8 px acima do topo do ícone.
            VisualElement crown = Row("One").Q("party-icon-crown");
            Assert.AreEqual(-8f, crown.layout.y, 0.5f, "posição da coroa");
            Assert.AreEqual(-8f, crown.resolvedStyle.top, 0.5f);

            TwoMembers(ownLeader: false);
            yield return Frames(5);
            Assert.IsFalse(Shown(Row("One").Q("party-icon-crown")), "a coroa muda de linha");
            Assert.IsTrue(Shown(Row(BobName).Q("party-icon-crown")));
        }

        [UnityTest]
        public IEnumerator Icon_Offline_IsGreyOnlyOnTheArt_NotOnTheCrown()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers(bobOnline: false, ownLeader: false);
            yield return Frames(5);

            VisualElement bob = Row(BobName), own = Row("One");
            Assert.IsTrue(bob.Q("party-icon").ClassListContains("party-icon--offline"));
            Assert.IsFalse(own.Q("party-icon").ClassListContains("party-icon--offline"));
            Assert.Greater(bob.Q("party-icon-art").resolvedStyle.filter.Count(), 0, "filter: grayscale no ícone offline");
            Assert.AreEqual(0, own.Q("party-icon-art").resolvedStyle.filter.Count());
            Assert.AreEqual(0, bob.Q("party-icon-crown").resolvedStyle.filter.Count(), "a coroa não fica cinza");
        }

        [UnityTest]
        public IEnumerator Icon_Dead_ShowsTheSkull_AndReviveBringsTheClassBack()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            Assert.IsTrue(Skin.TryGetJob(7, out PartyJobArt art));
            Assert.IsNotNull(art.Dead);

            _rig.Client.Deliver(new PARTY_MEMBER_DEAD(Hex(Le(BobId) + "01")));
            yield return Frames(5);
            Assert.AreSame(art.Dead, ArtOf(Row(BobName)));

            _rig.Client.Deliver(new PARTY_MEMBER_DEAD(Hex(Le(BobId) + "00")));
            yield return Frames(5);
            Assert.AreSame(art.Alive, ArtOf(Row(BobName)));
        }

        [UnityTest]
        public IEnumerator Icon_ChangeOfClass_UpdatesTheRowWithoutReopening()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            Assert.IsTrue(Skin.TryGetJob(8, out PartyJobArt other));

            _rig.Client.Deliver(new PARTY_MEMBER_JOB_LEVEL(Hex(Le(BobId) + Le16(8) + Le16(99))));
            yield return Frames(5);
            Assert.AreSame(other.Alive, ArtOf(Row(BobName)));
        }

        [UnityTest]
        public IEnumerator Icon_ClassWithoutArt_IsAPlainSquare_WithOneWarning()
        {
            PartyJobIcon.ResetWarnings();
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("classe 9999"));
            _rig.Client.Deliver(new PARTY_MEMBER_JOB_LEVEL(Hex(Le(BobId) + Le16(9999) + Le16(50))));
            yield return Frames(5);
            _rig.Client.Deliver(new PARTY_MEMBER_JOB_LEVEL(Hex(Le(BobId) + Le16(9999) + Le16(51))));
            yield return Frames(5);

            Assert.IsTrue(Row(BobName).Q("party-icon-art").ClassListContains("party-icon--plain"));
            Assert.IsNull(ArtOf(Row(BobName)));
        }

        [UnityTest]
        public IEnumerator PartyRows_HpBarAndNumbers_OnlyWithKnownMaxHp()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            _rig.World.Session.Status.MaxHp = 0;
            yield return Frames(5);
            Assert.IsFalse(Shown(Row(BobName).Q("party-row-hp")), "sem HP recebido, a barra fica escondida");
            Assert.IsFalse(Shown(Row("One").Q("party-row-hp")), "o próprio sem MaxHp no Status também");

            Hp(BobId, 30, 100);
            yield return Frames(5);

            VisualElement row = Row(BobName);
            Assert.IsTrue(Shown(row.Q("party-row-hp")));
            Assert.AreEqual(60f, row.Q("party-row-hp-bar").layout.width, 1f);
            Assert.AreEqual(5f, row.Q("party-row-hp-bar").layout.height, 1f);
            Assert.AreEqual(0.3f, row.Q("party-row-hp-fill").layout.width / InteriorWidth(row.Q("party-row-hp-bar")), 0.05f);
            Assert.AreEqual("30/100", Text(row, "party-row-hp-text"));
        }

        [UnityTest]
        public IEnumerator PartyRows_OwnHpComesFromTheStatus_AndFollowsIt()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            OwnStatus status = _rig.World.Session.Status;
            status.Hp = 40;
            status.MaxHp = 80;
            yield return Frames(5);

            VisualElement own = Row("One");
            Assert.IsTrue(Shown(own.Q("party-row-hp")));
            Assert.AreEqual("40/80", Text(own, "party-row-hp-text"));
            Assert.AreEqual(0.5f, own.Q("party-row-hp-fill").layout.width / InteriorWidth(own.Q("party-row-hp-bar")), 0.05f);

            status.Hp = 20;
            yield return Frames(5);
            Assert.AreEqual("20/80", Text(Row("One"), "party-row-hp-text"));
        }

        [UnityTest]
        public IEnumerator PartyRows_Badge_IsMeOnOrOff()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            Assert.IsNotNull(Skin.BadgeMe);
            AssertBadge("One", "party-row__badge--me", Skin.BadgeMe);
            AssertBadge(BobName, "party-row__badge--on", Skin.BadgeOn);

            TwoMembers(bobOnline: false);
            yield return Frames(5);
            AssertBadge(BobName, "party-row__badge--off", Skin.BadgeOff);
            Assert.IsFalse(Row(BobName).Q("party-row-badge").ClassListContains("party-row__badge--on"));
        }

        [UnityTest]
        public IEnumerator PartyRows_OfflineIsGrey_AndWhoLeavesIsRemoved()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            Assert.IsFalse(Row(BobName).ClassListContains("party-row--offline"));

            TwoMembers(bobOnline: false);
            yield return Frames(5);
            Assert.IsTrue(Row(BobName).ClassListContains("party-row--offline"));

            _rig.Client.Deliver(new PARTY_MEMBER_LEFT(Hex(Le(BobId) + Name(BobName) + "00")));
            yield return Frames(5);
            CollectionAssert.AreEqual(new[] { "One" }, RowNames);
        }

        [UnityTest]
        public IEnumerator FriendRows_HighlightWhoIsOnline_WithoutMapAndHp()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            FriendState(BobId, BobCharId, BobName, true);
            yield return ShowTab("party-tab-friends");

            CollectionAssert.AreEqual(new[] { BobName, CarolName }, RowNames);
            AssertFriend(BobName, online: true);
            AssertFriend(CarolName, online: false);
            foreach (string hidden in new[] { "party-icon", "party-row-level", "party-row-map", "party-row-hp", "party-row-badge" })
                Assert.IsFalse(Shown(Row(BobName).Q(hidden)), hidden);
            Assert.AreEqual(23f, Row(BobName).layout.height, 1f);
            Assert.AreEqual(28f, Row(BobName).Q("party-row-name").worldBound.x - Row(BobName).worldBound.x, 1f);

            FriendState(BobId, BobCharId, BobName, false);
            yield return Frames(5);
            AssertFriend(BobName, online: false);
        }

        // ---- dica, cores e seleção (FR-8, FR-20) ----

        // Em batch mode o mouse do Input System não chega ao UI Toolkit: o evento vai direto à linha.
        static void PointerOn(VisualElement row, EventType type)
        {
            var mouse = new Event { type = type, mousePosition = row.worldBound.center };
            if (type == EventType.MouseMove)
            {
                using PointerMoveEvent move = PointerMoveEvent.GetPooled(mouse);
                move.target = row;
                row.SendEvent(move);
            }
            else
            {
                using PointerLeaveEvent leave = PointerLeaveEvent.GetPooled(mouse);
                leave.target = row;
                row.SendEvent(leave);
            }
        }

        // T18.6: largura do interior de uma barra com contorno (a largura externa menos as duas bordas).
        static float InteriorWidth(VisualElement bar) =>
            bar.layout.width - bar.resolvedStyle.borderLeftWidth - bar.resolvedStyle.borderRightWidth;

        string TipShown()
        {
            foreach (Label label in _partyRoot.Overlay.Query<Label>("hotbar-tooltip").ToList())
                if (label.resolvedStyle.display == DisplayStyle.Flex) return label.text;
            return null;
        }

        static Color32 NameColor(VisualElement row) => (Color32)row.Q("party-row-name").resolvedStyle.color;

        static readonly Color32 DarkBlue = new Color32(8, 49, 123, 255), Teal = new Color32(0, 123, 123, 255),
            Black = new Color32(0, 0, 0, 255), Grey = new Color32(140, 140, 140, 255);

        [UnityTest]
        public IEnumerator Tooltip_OverAMemberRow_ShowsTheFullNameAndMap_AndHidesOnLeave()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            Assert.IsNull(TipShown());

            VisualElement bob = Row(BobName);
            PointerOn(bob, EventType.MouseMove);
            yield return Frames(2);
            Assert.AreEqual("Bob(geffen)", TipShown());

            PointerOn(bob, EventType.MouseUp);   // PointerLeave
            yield return Frames(2);
            Assert.IsNull(TipShown());
        }

        [UnityTest]
        public IEnumerator Colors_OwnNameIsDarkBlue_OthersTeal_OfflineGrey()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            Assert.AreEqual(DarkBlue, NameColor(Row("One")));
            Assert.AreEqual(Teal, NameColor(Row(BobName)));

            TwoMembers(bobOnline: false);
            yield return Frames(5);
            Assert.AreEqual(Grey, NameColor(Row(BobName)));
            Assert.AreEqual(DarkBlue, NameColor(Row("One")));
        }

        [UnityTest]
        public IEnumerator Colors_OnlineFriendsAlternate_OfflineFriendIsBlack()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            FriendState(BobId, BobCharId, BobName, true);
            FriendState(CarolId, CarolCharId, CarolName, true);
            yield return ShowTab("party-tab-friends");
            Assert.AreEqual(DarkBlue, NameColor(Row(BobName)));
            Assert.AreEqual(Teal, NameColor(Row(CarolName)));

            FriendState(CarolId, CarolCharId, CarolName, false);
            yield return Frames(5);
            Assert.AreEqual(Black, NameColor(Row(CarolName)));
        }

        [UnityTest]
        public IEnumerator Selection_OfAFriend_IsKeptByAidAndCid()
        {
            yield return InGameWithParty();
            yield return Open();
            // Dois amigos com o mesmo AID e CIDs diferentes: só o CID os separa.
            _rig.Client.Deliver(new FRIEND_LIST(Hex(
                Le(BobId) + Le(BobCharId) + Name(BobName) + Le(BobId) + Le(BobCharId + 1) + Name(CarolName))));
            yield return ShowTab("party-tab-friends");
            Assert.IsFalse(Row(BobName).ClassListContains("party-row--selected"));

            yield return ClickRow(CarolName, 1);
            Assert.IsTrue(Row(CarolName).ClassListContains("party-row--selected"));
            Assert.IsFalse(Row(BobName).ClassListContains("party-row--selected"), "mesmo AID, outro CID");

            FriendState(BobId, BobCharId + 1, CarolName, true);
            yield return Frames(5);
            Assert.IsTrue(Row(CarolName).ClassListContains("party-row--selected"), "a seleção sobrevive à mudança de estado");

            yield return ClickRow(BobName, 1);
            Assert.IsTrue(Row(BobName).ClassListContains("party-row--selected"));
            Assert.IsFalse(Row(CarolName).ClassListContains("party-row--selected"));
        }

        [UnityTest]
        public IEnumerator Selection_OfAMemberRow_HighlightsTheClick()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            yield return ClickRow(BobName, 1);
            Assert.IsTrue(Row(BobName).ClassListContains("party-row--selected"));
            Assert.IsFalse(Row("One").ClassListContains("party-row--selected"));
        }

        // ---- preferências (FR-11) ----

        [UnityTest]
        public IEnumerator Prefs_TheTabIsRemembered()
        {
            yield return InGameWithParty();
            yield return Open();
            Assert.IsTrue(PartyWindow.Q("party-tab-party").ClassListContains("party-tab--selected"));
            yield return ShowTab("party-tab-friends");
            Assert.IsTrue(PlayerPrefs.HasKey("Uninarok.party.tab"));

            yield return Reopen();
            StringAssert.StartsWith("Amigos (", Title);
            Assert.IsTrue(PartyWindow.Q("party-tab-friends").ClassListContains("party-tab--selected"));
            Assert.IsFalse(PartyWindow.Q("party-tab-party").ClassListContains("party-tab--selected"));
        }

        [UnityTest]
        public IEnumerator Prefs_TheSizeChangesByRows_HasLimits_AndIsRemembered()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();   // sem grupo a lista dá lugar ao formulário de criação (FR-2)
            yield return Frames(5);

            yield return Drag(PartyWindow.Q("party-resize"), new Vector2(-2000f, -2000f));
            float smallest = ListHeight;
            yield return Drag(PartyWindow.Q("party-resize"), new Vector2(0f, 33f));
            Assert.AreEqual(smallest + 33f, ListHeight, 1f, "um passo é uma linha de 33");
            yield return Drag(PartyWindow.Q("party-resize"), new Vector2(2000f, 2000f));
            float largest = ListHeight, width = PartyWindow.layout.width;
            Assert.Greater(largest, smallest + 33f);
            yield return Drag(PartyWindow.Q("party-resize"), new Vector2(2000f, 2000f));
            Assert.AreEqual(largest, ListHeight, 1f, "preso no máximo");
            Assert.IsTrue(PlayerPrefs.HasKey("Uninarok.party.columns"));
            Assert.IsTrue(PlayerPrefs.HasKey("Uninarok.party.rows"));

            yield return Reopen();
            Assert.AreEqual(largest, ListHeight, 1f);
            Assert.AreEqual(width, PartyWindow.layout.width, 1f);
        }

        [UnityTest]
        public IEnumerator Prefs_ThePositionIsRemembered()
        {
            yield return InGameWithParty();
            yield return Open();
            yield return Drag(PartyWindow.Q("window-title-bar"), new Vector2(-4000f, -4000f));
            Vector2 corner = PartyWindow.layout.position;
            yield return Drag(PartyWindow.Q("window-title-bar"), new Vector2(60f, 40f));
            Vector2 moved = PartyWindow.layout.position;
            Assert.AreNotEqual(corner, moved);

            yield return Reopen();
            Assert.AreEqual(moved.x, PartyWindow.layout.x, 1f);
            Assert.AreEqual(moved.y, PartyWindow.layout.y, 1f);
        }

        // ---- cadeado e duplo clique (FR-14, FR-15) ----

        [UnityTest]
        public IEnumerator Lock_TheButtonToggles_AndIsRemembered()
        {
            yield return InGameWithParty();
            yield return Open();
            Assert.IsFalse(PartyWindow.Q("party-lock").ClassListContains("party-lock--on"));

            yield return Click(PartyWindow.Q<Button>("party-lock"));
            Assert.IsTrue(PartyWindow.Q("party-lock").ClassListContains("party-lock--on"));
            Assert.IsTrue(PlayerPrefs.HasKey("Uninarok.party.locked"));

            yield return Reopen();
            Assert.IsTrue(PartyWindow.Q("party-lock").ClassListContains("party-lock--on"));
            yield return Click(PartyWindow.Q<Button>("party-lock"));
            Assert.IsFalse(PartyWindow.Q("party-lock").ClassListContains("party-lock--on"));
        }

        [UnityTest]
        public IEnumerator DoubleClick_OnAPartyMember_OpensTheConversation_AndASingleClickDoesNot()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);

            yield return ClickRow(BobName, 1);
            Assert.IsFalse(IsTalking, "um clique só não abre");
            yield return ClickRow(BobName, 2);
            AssertTalkingWith(BobName);
        }

        [UnityTest]
        public IEnumerator DoubleClick_OnAFriend_OpensOnlyWhenOnline()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            FriendState(BobId, BobCharId, BobName, true);
            yield return ShowTab("party-tab-friends");

            yield return DoubleClickRow(CarolName);
            Assert.IsFalse(IsTalking, "offline");
            yield return DoubleClickRow(BobName);
            AssertTalkingWith(BobName);
        }

        [UnityTest]
        public IEnumerator Lock_Closed_RepeatedDoubleClickOnAMember_OpensNothing()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Click(PartyWindow.Q<Button>("party-lock"));

            for (int i = 0; i < 3; i++) yield return DoubleClickRow(BobName);
            Assert.IsFalse(IsTalking);
        }

        [UnityTest]
        public IEnumerator Lock_Closed_DoubleClickOnAnOnlineFriend_OpensNothing_AndOpenLockOpensIt()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoFriends();
            FriendState(BobId, BobCharId, BobName, true);
            yield return ShowTab("party-tab-friends");
            yield return Click(Btn("party-lock-friends"));

            yield return ClickRow(BobName, 1);
            yield return ClickRow(BobName, 2);
            Assert.IsFalse(IsTalking, "FR-15: cadeado fechado");
            yield return Frames(30);   // o detector de cliques do UI Toolkit junta duplos cliques seguidos na mesma linha

            yield return Click(Btn("party-lock-friends"));
            yield return Frames(3);
            Assert.IsFalse(IsTalking);
            yield return DoubleClickRow(BobName);
            AssertTalkingWith(BobName);
        }

        // ---- skill armada (FR-16) ----

        [UnityTest]
        public IEnumerator ArmedSkill_ClickOnAnOnlineMember_UsesItOnHim_EachTimeItIsArmed([Values(false, true)] bool locked)
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            SpawnBob();
            LearnHeal();
            yield return Frames(5);
            if (locked) yield return Click(PartyWindow.Q<Button>("party-lock"));

            for (int use = 1; use <= 2; use++)
            {
                ArmHeal();
                _rig.Client.ClearRecords();
                yield return ClickRow(BobName, 1);

                Assert.AreEqual(1, Sent(PacketIds.USE_SKILL_TO_ID), "uso " + use);
                byte[] sent = _rig.Client.Sent.Last().Bytes;
                Assert.AreEqual(BobId, BitConverter.ToUInt32(sent, sent.Length - 4), "o alvo é o membro da linha");
                Assert.AreNotEqual(SkillUseState.Armed, Use.State, "desarma após o uso");
                Use.Cancel();
            }
        }

        [UnityTest]
        public IEnumerator ArmedSkill_TheClickDoesNotCountForTheDoubleClick()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            SpawnBob();
            LearnHeal();
            yield return Frames(5);
            ArmHeal();

            yield return ClickRow(BobName, 1);
            yield return ClickRow(BobName, 2);
            Assert.IsFalse(IsTalking);
        }

        [UnityTest]
        public IEnumerator ArmedSkill_OfflineOrOutOfViewMember_SendsNothing_AndStaysArmed([Values(false, true)] bool online)
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers(bobOnline: online);
            LearnHeal();
            yield return Frames(5);
            ArmHeal();
            _rig.Client.ClearRecords();

            // Sem SpawnBob: a unidade dele não está no mundo.
            yield return ClickRow(BobName, 1);
            Assert.AreEqual(0, Sent(PacketIds.USE_SKILL_TO_ID));
            Assert.AreEqual(SkillUseState.Armed, Use.State);
        }

        // ---- atalhos (FR-1) ----

        [UnityTest]
        public IEnumerator AltZ_OpensOnThePartyTab_AndClosesOnIt()
        {
            yield return InGameWithParty();
            yield return Tap(_keyboard.zKey);
            Assert.IsFalse(IsOpen, "sem o Alt nada abre");

            yield return Tap(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsTrue(IsOpen);
            StringAssert.StartsWith("Grupo", Title);

            yield return Tap(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsFalse(IsOpen);
        }

        [UnityTest]
        public IEnumerator AltHAndAltZ_SwitchTheTab_AndCloseOnTheSameTab()
        {
            yield return InGameWithParty();
            yield return Tap(_keyboard.hKey, _keyboard.leftAltKey);
            Assert.IsTrue(IsOpen);
            StringAssert.StartsWith("Amigos (", Title);

            yield return Tap(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsTrue(IsOpen, "na outra aba troca, não fecha");
            StringAssert.StartsWith("Grupo", Title);

            yield return Tap(_keyboard.hKey, _keyboard.leftAltKey);
            Assert.IsTrue(IsOpen);
            StringAssert.StartsWith("Amigos (", Title);

            yield return Tap(_keyboard.hKey, _keyboard.leftAltKey);
            Assert.IsFalse(IsOpen);
        }

        // ---- montagem ----

        // Como reabrir o jogo: outro binder num UiRoot novo (o gerenciador de janelas não aceita o mesmo id duas vezes).
        IEnumerator Reopen()
        {
            Object.Destroy(_partyObject);
            yield return Frames();

            var go = Track(new GameObject("UI Root 2"));
            go.SetActive(false);
            go.AddComponent<UIDocument>().panelSettings = Load<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _partyRoot = go.AddComponent<UiRoot>();
            _partyRoot.settings = _root.settings;
            _partyRoot.skin = _root.skin;
            _partyRoot.windowStyles = _root.windowStyles;
            _partyRoot.dialogTree = _root.dialogTree;
            _partyRoot.contextMenuTree = _root.contextMenuTree;
            go.SetActive(true);

            yield return AddParty();
            yield return Open();
        }

        void AssertFriend(string name, bool online)
        {
            VisualElement row = Row(name);
            Assert.IsTrue(row.ClassListContains("party-row--friend"), name);
            Assert.AreEqual(online, row.ClassListContains("party-row--online"), name);
        }

        void AssertBadge(string name, string stateClass, Sprite sprite)
        {
            VisualElement badge = Row(name).Q("party-row-badge");
            Assert.IsTrue(badge.ClassListContains(stateClass), name);
            Assert.AreSame(sprite, badge.resolvedStyle.backgroundImage.sprite, name);
            Assert.AreEqual(26f, badge.layout.width, 1f);
            Assert.AreEqual(11f, badge.layout.height, 1f);
        }

        // ---- skill ----

        OwnSkillUse Use => _rig.World.Session.SkillUse;

        // Um SKILL_LIST com Heal: inf de suporte, 15 SP, alcance 9, nome vazio.
        void LearnHeal() => _rig.Client.Deliver(new SKILL_LIST(Hex(
            Le16(Heal) + Le(0x10) + Le16(HealLevel) + Le16(15) + Le16(9) + new string('0', 48) + "00")));

        void ArmHeal() => Assert.AreEqual(SkillUseResult.Armed, Use.Choose(Heal));

        // O Bob ao lado do próprio (150,200): ao alcance, o uso sai no clique.
        void SpawnBob() => _rig.World.Session.Model.Upsert(BobId, EntityKind.Player, new EntityLook(), 150, 151, 200,
            UninarokDirection.West, HeadDirection.Straight, EntityState.Standing);
    }
}

using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0031 FR-7, FR-23 (plano §4.10, §6; T13.1): a janela "Configurar Grupo". O PartyBinder.ToggleConfig é o ponto de
    // entrada (a lupa e o Alt+P o chamam, T13.2). O líder muda as três regras e o OK as envia; cancel e X só fecham; quem
    // não é líder vê tudo desabilitado.
    public sealed class PartyConfigPlayTests : PartyPlayFixture
    {
        // ---- o líder (FR-7) ----

        [UnityTest]
        public IEnumerator Leader_SeesTheCurrentRules_AndOkSendsTheThree_AndCloses()
        {
            yield return InGameWithParty();
            TwoMembers();
            _rig.Client.Deliver(new PARTY_OPTIONS(Hex(Le(1) + "01" + "01")));
            yield return Frames(5);
            yield return OpenConfig();

            Assert.AreEqual(1, Radio("party-config-exp").value, "Dividido igualmente");
            Assert.AreEqual(1, Radio("party-config-pickup").value, "Qualquer um");
            Assert.AreEqual(1, Radio("party-config-share").value, "Coletivo");
            Assert.IsTrue(Radio("party-config-exp").enabledInHierarchy, "o líder muda as regras");
            Assert.IsTrue(Btn("party-config-ok").enabledInHierarchy);
            Assert.AreEqual("Configurar Grupo", Config.Q<Label>("window-title").text);

            Radio("party-config-exp").value = 0;
            Radio("party-config-pickup").value = 0;
            Radio("party-config-share").value = 0;
            yield return Click(Btn("party-config-ok"));
            yield return Frames(3);

            AssertSent(PacketIds.PARTY_CHANGE_OPTIONS, Le(0) + "00" + "00");
            Assert.IsFalse(Config.IsOpen);
        }

        [UnityTest]
        public IEnumerator Leader_ChangesOnlyThePickup_KeepingTheOthers()
        {
            yield return InGameWithParty();
            TwoMembers();
            _rig.Client.Deliver(new PARTY_OPTIONS(Hex(Le(1) + "00" + "01")));
            yield return Frames(5);
            yield return OpenConfig();

            Radio("party-config-pickup").value = 1;
            yield return Click(Btn("party-config-ok"));

            AssertSent(PacketIds.PARTY_CHANGE_OPTIONS, Le(1) + "01" + "01");
        }

        // ---- quem não lidera (FR-7) ----

        [UnityTest]
        public IEnumerator NonLeader_SeesTheRules_EverythingDisabled_AndNothingIsSent()
        {
            yield return InGameWithParty();
            TwoMembers(ownLeader: false);
            _rig.Client.Deliver(new PARTY_OPTIONS(Hex(Le(1) + "01" + "00")));
            yield return Frames(5);
            yield return OpenConfig();

            Assert.AreEqual(1, Radio("party-config-exp").value);
            Assert.AreEqual(1, Radio("party-config-pickup").value);
            Assert.AreEqual(0, Radio("party-config-share").value);
            Assert.IsFalse(Radio("party-config-exp").enabledInHierarchy);
            Assert.IsFalse(Radio("party-config-pickup").enabledInHierarchy);
            Assert.IsFalse(Radio("party-config-share").enabledInHierarchy);
            Assert.IsFalse(Btn("party-config-ok").enabledInHierarchy, "o OK também");
            Assert.IsTrue(Btn("party-config-cancel").enabledInHierarchy);

            yield return Click(Btn("party-config-cancel"));
            Assert.IsFalse(Config.IsOpen);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // ---- cancel e X (FR-7) ----

        [UnityTest]
        public IEnumerator CancelAndX_OnlyClose_AndNothingChanges([Values(false, true)] bool useX)
        {
            yield return InGameWithParty();
            TwoMembers();
            _rig.Client.Deliver(new PARTY_OPTIONS(Hex(Le(1) + "01" + "01")));
            yield return Frames(5);
            yield return OpenConfig();

            Radio("party-config-exp").value = 0;
            Radio("party-config-pickup").value = 0;
            Radio("party-config-share").value = 0;
            yield return Click(useX ? Config.Q<Button>("window-close") : Btn("party-config-cancel"));
            yield return Frames(3);

            Assert.IsFalse(Config.IsOpen);
            Assert.AreEqual(0, _rig.Client.Sent.Count, "nada enviado");

            // Reabrir mostra as regras do grupo, não o que foi mexido antes.
            yield return OpenConfig();
            Assert.AreEqual(1, Radio("party-config-exp").value);
            Assert.AreEqual(1, Radio("party-config-pickup").value);
            Assert.AreEqual(1, Radio("party-config-share").value);
        }

        // ---- entrada, posição e vida (FR-23) ----

        [UnityTest]
        public IEnumerator Toggle_OpensThenCloses_AndDoesNothingWithoutAParty()
        {
            yield return InGameWithParty();
            Call(_party, "ToggleConfig");
            yield return Frames(5);
            Assert.IsNull(Config, "sem grupo a janela nem é criada");

            TwoMembers();
            yield return Frames(3);
            yield return OpenConfig();
            Call(_party, "ToggleConfig");
            yield return Frames(3);
            Assert.IsFalse(Config.IsOpen, "o segundo pedido fecha");
        }

        [UnityTest]
        public IEnumerator AltP_OpensAndClosesWithThePartyWindowClosed_AndDoesNothingWithoutAParty()
        {
            yield return InGameWithParty();
            yield return Tap(_keyboard.pKey, _keyboard.leftAltKey);
            Assert.IsNull(Config, "sem grupo, Alt+P não faz nada");

            TwoMembers();
            yield return Frames(3);
            yield return Tap(_keyboard.pKey);
            Assert.IsNull(Config, "sem o Alt nada abre");

            yield return Tap(_keyboard.pKey, _keyboard.leftAltKey);
            Assert.IsNotNull(Config);
            Assert.IsTrue(Config.IsOpen, "Alt+P abre");
            Assert.IsFalse(IsOpen, "a janela de grupo continua fechada");

            yield return Tap(_keyboard.pKey, _keyboard.leftAltKey);
            Assert.IsFalse(Config.IsOpen, "Alt+P de novo fecha");
        }

        [UnityTest]
        public IEnumerator Magnifier_OpensAndClosesTheConfigWindow_AndLeavingThePartyClosesIt()
        {
            yield return InGameWithParty();
            TwoMembers();
            yield return Frames(3);
            yield return Open();

            yield return Click(PartyWindow.Q<Button>("party-btn-config"));
            yield return Frames(3);
            Assert.IsTrue(Config.IsOpen, "a lupa abre");
            yield return Click(PartyWindow.Q<Button>("party-btn-config"));
            yield return Frames(3);
            Assert.IsFalse(Config.IsOpen, "a lupa de novo fecha");

            yield return Click(PartyWindow.Q<Button>("party-btn-config"));
            yield return Frames(3);
            _rig.Client.Deliver(new PARTY_MEMBER_LEFT(Hex(Le(_rig.OwnId) + Name("One") + "00")));
            yield return Frames(5);
            Assert.IsFalse(Config.IsOpen, "sair do grupo fecha");
        }

        [UnityTest]
        public IEnumerator Opens_NextToThePartyWindow_OnTheSameTop()
        {
            yield return InGameWithParty();
            yield return Open();
            TwoMembers();
            yield return Frames(5);
            yield return OpenConfig();
            yield return Frames(3);

            Rect party = PartyWindow.layout, config = Config.layout;
            Assert.AreEqual(party.xMax, config.x, 1f, "encostada à direita");
            Assert.AreEqual(party.y, config.y, 1f, "no mesmo topo");
        }

        [UnityTest]
        public IEnumerator OpenWindow_FollowsTheRulesAnotherClientChanged()
        {
            yield return InGameWithParty();
            TwoMembers();
            yield return Frames(5);
            yield return OpenConfig();
            Assert.AreEqual(0, Radio("party-config-exp").value);

            _rig.Client.Deliver(new PARTY_OPTIONS(Hex(Le(1) + "01" + "01")));
            yield return Frames(5);

            Assert.AreEqual(1, Radio("party-config-exp").value);
            Assert.AreEqual(1, Radio("party-config-pickup").value);
            Assert.AreEqual(1, Radio("party-config-share").value);
        }

        [UnityTest]
        public IEnumerator LosingTheLeadership_DisablesTheOpenWindow()
        {
            yield return InGameWithParty();
            TwoMembers();
            yield return Frames(5);
            yield return OpenConfig();
            Assert.IsTrue(Btn("party-config-ok").enabledInHierarchy);

            TwoMembers(ownLeader: false);
            yield return Frames(5);

            Assert.IsFalse(Radio("party-config-exp").enabledInHierarchy);
            Assert.IsFalse(Btn("party-config-ok").enabledInHierarchy);
        }

        // ---- as configurações acompanham a janela de grupo e amigos (FR-17, FR-23; T17.5) ----

        [UnityTest]
        public IEnumerator ClosingThePartyWindow_ClosesTheConfig_AndTheContacts([Values(false, true)] bool byToggle)
        {
            yield return InGameWithParty();
            TwoMembers();
            yield return Frames(3);
            yield return Open();
            yield return OpenConfig();
            yield return OpenContacts();

            if (byToggle) Call(_party, "Toggle");
            else yield return Click(PartyWindow.Q<Button>("window-close"));
            yield return Frames(3);

            Assert.IsFalse(IsOpen, "a janela de grupo fechou");
            Assert.IsFalse(Config.IsOpen, "Configurar Grupo fecha junto");
            Assert.IsFalse(Contacts.IsOpen, "Configurar Contatos fecha junto");
        }

        [UnityTest]
        public IEnumerator SwitchingTab_ClosesOnlyTheConfigOfTheOtherTab()
        {
            yield return InGameWithParty();
            TwoMembers();
            yield return Frames(3);
            yield return Open();
            yield return OpenConfig();
            yield return OpenContacts();

            // Grupo -> amigos: fecha só "Configurar Grupo".
            yield return ShowTab("party-tab-friends");
            Assert.IsFalse(Config.IsOpen, "ir para amigos fecha Configurar Grupo");
            Assert.IsTrue(Contacts.IsOpen, "Configurar Contatos fica");

            // Amigos -> grupo: fecha só "Configurar Contatos".
            yield return OpenConfig();
            yield return ShowTab("party-tab-party");
            Assert.IsFalse(Contacts.IsOpen, "ir para grupo fecha Configurar Contatos");
            Assert.IsTrue(Config.IsOpen, "Configurar Grupo fica");

            // Clicar na aba já escolhida não muda nada.
            yield return ShowTab("party-tab-party");
            Assert.IsTrue(Config.IsOpen, "a mesma aba não fecha nada");
        }

        [UnityTest]
        public IEnumerator Shortcuts_AltZ_CloseTheWindowAndItsConfigs_AndAltHSwitchesTabs()
        {
            yield return InGameWithParty();
            TwoMembers();
            yield return Frames(3);
            yield return Tap(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsTrue(IsOpen, "Alt+Z abre na aba de grupo");
            yield return OpenConfig();
            yield return OpenContacts();

            // Alt+H com a janela na aba de grupo troca para amigos: só a configuração do grupo sai.
            yield return Tap(_keyboard.hKey, _keyboard.leftAltKey);
            Assert.IsFalse(Config.IsOpen, "Alt+H fecha Configurar Grupo");
            Assert.IsTrue(Contacts.IsOpen);

            // Alt+Z volta ao grupo: Configurar Contatos sai.
            yield return Tap(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsTrue(IsOpen);
            Assert.IsFalse(Contacts.IsOpen, "Alt+Z de volta ao grupo fecha Configurar Contatos");

            // Alt+Z na aba de grupo fecha a janela e Configurar Grupo.
            yield return OpenConfig();
            yield return Tap(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsFalse(IsOpen, "Alt+Z fecha a janela");
            Assert.IsFalse(Config.IsOpen, "e Configurar Grupo com ela");
        }

        [UnityTest]
        public IEnumerator AltP_AloneStillOpensOnlyTheConfig_AndClosingThePartyWindowLater_IsHarmless()
        {
            yield return InGameWithParty();
            TwoMembers();
            yield return Frames(3);
            yield return Tap(_keyboard.pKey, _keyboard.leftAltKey);
            Assert.IsTrue(Config.IsOpen, "Alt+P abre a configuração");
            Assert.IsFalse(IsOpen, "sem abrir a janela de grupo");

            yield return Open();
            yield return Tap(_keyboard.zKey, _keyboard.leftAltKey);
            Assert.IsFalse(IsOpen);
            Assert.IsFalse(Config.IsOpen, "fechar a janela de grupo leva a configuração");

            yield return Tap(_keyboard.pKey, _keyboard.leftAltKey);
            Assert.IsTrue(Config.IsOpen, "Alt+P de novo abre");
        }

        // FR-23 (T17.3): o ponto do rádio fica no centro do círculo (até 0,5 px), nos três blocos.
        [UnityTest]
        public IEnumerator Radios_TheDotIsCenteredInTheCircle()
        {
            yield return InGameWithParty();
            TwoMembers();
            yield return Frames(5);
            yield return OpenConfig();
            yield return Frames(3);

            // O ponto só existe (tem tamanho) no rádio marcado: um por bloco.
            int checked_ = 0;
            foreach (RadioButton radio in Config.Query<RadioButton>().ToList())
            {
                if (!radio.value) continue;

                VisualElement mark = radio.Q(className: "unity-radio-button__checkmark");
                VisualElement circle = mark.parent;
                Assert.IsTrue(circle.ClassListContains("unity-radio-button__checkmark-background"));
                Assert.AreEqual(13f, circle.worldBound.width, 0.5f, "círculo de 13 px");
                Assert.AreEqual(7f, mark.worldBound.width, 0.5f, "ponto de 7 px");
                Assert.AreEqual(circle.worldBound.center.x, mark.worldBound.center.x, 0.5f, "centro x");
                Assert.AreEqual(circle.worldBound.center.y, mark.worldBound.center.y, 0.5f, "centro y");
                checked_++;
            }
            Assert.AreEqual(3, checked_, "um rádio marcado em cada um dos três blocos");
        }

        // ---- Configurar Contatos (FR-17, FR-22) ----

        [UnityTest]
        public IEnumerator Contacts_Magnifier_OpensAndClosesTheWindow_EvenWithoutAParty()
        {
            yield return InGameWithParty();
            yield return Open();
            yield return ShowTab("party-tab-friends");
            Assert.IsNull(Contacts, "sob demanda");

            yield return Click(PartyWindow.Q<Button>("party-btn-contacts"));
            yield return Frames(3);
            Assert.IsNotNull(Contacts);
            Assert.IsTrue(Contacts.IsOpen, "a lupa abre");
            Assert.AreEqual("Configurar Contatos", Contacts.Q<Label>("window-title").text);
            Assert.AreEqual(PartyWindow.layout.xMax, Contacts.layout.x, 1f, "encostada à direita");

            yield return Click(PartyWindow.Q<Button>("party-btn-contacts"));
            yield return Frames(3);
            Assert.IsFalse(Contacts.IsOpen, "a lupa de novo fecha");
        }

        [UnityTest]
        public IEnumerator Contacts_ChecksSaveAtOnce_AndSurviveClosingAndReopening()
        {
            yield return InGameWithParty();
            bool stranger = Flag("OpenOnStrangerWhisper"), contact = Flag("OpenOnContactWhisper"), notify = Flag("NotifyOnWhisper");
            try
            {
                SetMember(_chat, "OpenOnStrangerWhisper", false);
                SetMember(_chat, "OpenOnContactWhisper", false);
                SetMember(_chat, "NotifyOnWhisper", false);
                yield return OpenContacts();
                Assert.IsFalse(Check("party-contacts-stranger").value);
                Assert.IsFalse(Check("party-contacts-contact").value);
                Assert.IsFalse(Check("party-contacts-notify").value);

                Check("party-contacts-stranger").value = true;
                Check("party-contacts-notify").value = true;
                Assert.IsTrue(Flag("OpenOnStrangerWhisper"), "grava na hora");
                Assert.IsFalse(Flag("OpenOnContactWhisper"));
                Assert.IsTrue(Flag("NotifyOnWhisper"));

                yield return Click(Contacts.Q<Button>("window-close"));
                yield return Frames(3);
                Assert.IsFalse(Contacts.IsOpen);

                yield return OpenContacts();
                Assert.IsTrue(Check("party-contacts-stranger").value);
                Assert.IsFalse(Check("party-contacts-contact").value);
                Assert.IsTrue(Check("party-contacts-notify").value);

                Check("party-contacts-stranger").value = false;
                Assert.IsFalse(Flag("OpenOnStrangerWhisper"));
            }
            finally
            {
                SetMember(_chat, "OpenOnStrangerWhisper", stranger);
                SetMember(_chat, "OpenOnContactWhisper", contact);
                SetMember(_chat, "NotifyOnWhisper", notify);
            }
        }

        // ---- apoio ----

        UiWindow Contacts => _partyRoot.HudLayer.parent.Q<UiWindow>("party.contacts");

        IEnumerator OpenContacts()
        {
            if (!(Contacts?.IsOpen ?? false)) Call(_party, "ToggleContacts");
            yield return Frames(5);
            Assert.IsTrue(Contacts != null && Contacts.IsOpen, "a janela Configurar Contatos aberta");
        }

        bool Flag(string name) => (bool)GetMember(_chat, name);

        Toggle Check(string name)
        {
            Toggle toggle = Contacts.Q<Toggle>(name);
            Assert.IsNotNull(toggle, "sem a marca " + name);
            return toggle;
        }

        UiWindow Config => _partyRoot.HudLayer.parent.Q<UiWindow>("party.config");

        IEnumerator OpenConfig()
        {
            if (!(Config?.IsOpen ?? false)) Call(_party, "ToggleConfig");
            yield return Frames(5);
            Assert.IsNotNull(Config, "a janela 'party.config'");
            Assert.IsTrue(Config.IsOpen, "a janela Configurar Grupo aberta");
        }

        RadioButtonGroup Radio(string name) => Element<RadioButtonGroup>(name);

        Button Btn(string name) => Element<Button>(name);

        T Element<T>(string name) where T : VisualElement
        {
            T element = Config.Q<T>(name);
            Assert.IsNotNull(element, "sem o elemento " + name);
            return element;
        }

        void AssertSent(ushort id, string payload)
        {
            Assert.AreEqual(1, _rig.Client.Sent.Count, "um só pacote");
            CollectionAssert.AreEqual(Hex(Le16(id) + payload), _rig.Client.Sent[0].Bytes);
        }
    }
}

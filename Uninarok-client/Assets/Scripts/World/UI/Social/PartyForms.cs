using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.UI;
using Uninarok.World.UI.Chat;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-2, FR-3, FR-7, FR-23; PLAN-0031 4.5 e 4.10. Os formulários do grupo: "Configurar Grupo"
    // (PartyConfigWindow.uxml, criada na primeira vez que é pedida), na sua UiWindow, e convidar pelo nome, na caixa do
    // UiDialogs. A criação do grupo é inline na janela (PartyView). Um pedido que não sai mantém o formulário aberto.
    // A recusa do servidor vira linha no chat (OwnParty). Thread principal.
    internal sealed class PartyForms
    {
        const int InviteNameMaxLength = PARTY_INVITE_BY_NAME.NameBytes - 1;
        static readonly Vector2 DefaultPosition = new Vector2(360f, 140f);

        readonly UiRoot _root;
        readonly Func<OwnParty> _party;
        readonly VisualTreeAsset _configTree;
        readonly StyleSheet _style;
        readonly UiWindow _partyWindow;
        readonly VisualTreeAsset _contactsTree;
        readonly ChatBinder _chat;
        readonly UiTitleStyle _titleStyle;

        UiWindow _contacts;
        Toggle _contactsStranger, _contactsContact, _contactsNotify;
        bool _contactsDocked;
        UiWindow _config;
        RadioButtonGroup _configExp, _configPickup, _configShare;
        Button _configOk;
        // A janela foi encostada na de grupo (posição não gravada) e deve voltar à lembrada.
        bool _configDocked;
        // Grupo e versão que a janela de configuração mostra.
        OwnParty _configShown;
        int _configVersion = -1;
        bool _configLeader;

        // party: o grupo da sessão atual, ou null sem sessão. partyWindow: a janela de grupo, onde "Configurar Grupo" encosta.
        public PartyForms(UiRoot root, VisualTreeAsset configTree, StyleSheet style,
            Func<OwnParty> party, UiWindow partyWindow, VisualTreeAsset contactsTree = null, ChatBinder chat = null, UiTitleStyle titleStyle = null)
        {
            _titleStyle = titleStyle;
            _contactsTree = contactsTree;
            _chat = chat;
            _root = root;
            _party = party;
            _configTree = configTree;
            _style = style;
            _partyWindow = partyWindow;
        }

        /// <summary>FR-23: a janela "Configurar Grupo" está aberta.</summary>
        public bool IsConfigOpen => _config != null && _config.IsOpen;

        /// <summary>
        /// FR-7, FR-23: abre "Configurar Grupo" com as regras atuais, ou fecha se já está aberta. Sem grupo, nada.
        /// </summary>
        public void ToggleConfig()
        {
            if (IsConfigOpen)
            {
                _root.Windows.Close(_config);
                return;
            }

            OwnParty party = _party();
            if (party == null || !party.InParty) return;

            if (_config == null) CreateConfig();
            Dock(_config, ref _configDocked);
            ShowRules(party);
            _root.Windows.Open(_config);
        }

        /// <summary>FR-17: a janela "Configurar Contatos" está aberta.</summary>
        public bool IsContactsOpen => _contacts != null && _contacts.IsOpen;

        /// <summary>
        /// FR-17, FR-22: abre "Configurar Contatos" com as marcas atuais do chat, ou fecha se já está aberta. Vale com ou sem grupo.
        /// </summary>
        public void ToggleContacts()
        {
            if (IsContactsOpen)
            {
                _root.Windows.Close(_contacts);
                return;
            }

            if (_chat == null || _contactsTree == null) return;
            if (_contacts == null) CreateContacts();
            Dock(_contacts, ref _contactsDocked);
            _contactsStranger.SetValueWithoutNotify(_chat.OpenOnStrangerWhisper);
            _contactsContact.SetValueWithoutNotify(_chat.OpenOnContactWhisper);
            _contactsNotify.SetValueWithoutNotify(_chat.NotifyOnWhisper);
            _root.Windows.Open(_contacts);
        }

        /// <summary>
        /// FR-7, FR-23: com a janela aberta, mostra as regras que o grupo tem agora (outro cliente pode tê-las mudado) e fecha
        /// ao sair do grupo. Só trabalha quando a versão do grupo muda.
        /// </summary>
        public void Refresh()
        {
            if (!IsConfigOpen) return;

            OwnParty party = _party();
            if (party == null || !party.InParty)
            {
                _root.Windows.Close(_config);
                return;
            }

            if (party != _configShown || party.Version != _configVersion || party.IsLeader != _configLeader) ShowRules(party);
        }

        /// <summary>FR-3: pede o nome e convida no OK.</summary>
        public void AskInvite() =>
            _root.Dialogs.Input("Nome do jogador", false, InviteNameMaxLength, name => _party()?.Invite(name));

        /// <summary>FR-23: fecha só "Configurar Grupo" (ao ir para a aba de amigos).</summary>
        public void CloseConfig() => _root.Windows.Close(_config);

        /// <summary>FR-17: fecha só "Configurar Contatos" (ao ir para a aba de grupo).</summary>
        public void CloseContacts() => _root.Windows.Close(_contacts);

        /// <summary>Fecha as duas configurações; a caixa de convite é do <see cref="UiDialogs"/>.</summary>
        public void Close()
        {
            _root.Windows.Close(_config);
            _root.Windows.Close(_contacts);
        }

        // OK pede a mudança e fecha; se o pedido não sai, a janela fica aberta. Cancel e o X só fecham.
        void ChangeOptions()
        {
            OwnParty party = _party();
            if (party != null && party.ChangeOptions((PartyExp)_configExp.value, _configPickup.value == 1, _configShare.value == 1))
                _root.Windows.Close(_config);
        }

        void CreateConfig()
        {
            _config = new UiWindow("party.config", "Configurar Grupo", _root.Skin, _titleStyle);
            _config.AddToClassList("party-form-window");
            _config.AddToClassList("party-config-window");
            if (_style != null) _config.styleSheets.Add(_style);

            TemplateContainer template = _configTree.CloneTree();
            _config.Content.Add(template.Q("party-config-form"));
            _configOk = template.Q<Button>("party-config-ok");
            _configOk.clicked += ChangeOptions;
            Button cancel = template.Q<Button>("party-config-cancel");
            cancel.clicked += () => _root.Windows.Close(_config);
            _config.Footer.Add(_configOk);
            _config.Footer.Add(cancel);

            _configExp = _config.Q<RadioButtonGroup>("party-config-exp");
            _configPickup = _config.Q<RadioButtonGroup>("party-config-pickup");
            _configShare = _config.Q<RadioButtonGroup>("party-config-share");
            _root.Windows.Add(_config, DefaultPosition);
        }

        // Cada marca vale na hora, pelas propriedades do chat (plan 4.11).
        void CreateContacts()
        {
            _contacts = new UiWindow("party.contacts", "Configurar Contatos", _root.Skin, _titleStyle);
            _contacts.AddToClassList("party-form-window");
            if (_style != null) _contacts.styleSheets.Add(_style);

            TemplateContainer template = _contactsTree.CloneTree();
            _contacts.Content.Add(template.Q("party-contacts-form"));
            _contacts.Footer.style.display = DisplayStyle.None;

            _contactsStranger = _contacts.Q<Toggle>("party-contacts-stranger");
            _contactsContact = _contacts.Q<Toggle>("party-contacts-contact");
            _contactsNotify = _contacts.Q<Toggle>("party-contacts-notify");
            _contactsStranger.RegisterValueChangedCallback(e => _chat.OpenOnStrangerWhisper = e.newValue);
            _contactsContact.RegisterValueChangedCallback(e => _chat.OpenOnContactWhisper = e.newValue);
            _contactsNotify.RegisterValueChangedCallback(e => _chat.NotifyOnWhisper = e.newValue);
            _root.Windows.Add(_contacts, DefaultPosition);
        }

        // As regras atuais nos rádios; quem não lidera vê tudo desabilitado, o OK inclusive.
        void ShowRules(OwnParty party)
        {
            _configShown = party;
            _configVersion = party.Version;
            _configLeader = party.IsLeader;
            _configExp.SetValueWithoutNotify((int)party.Exp);
            _configPickup.SetValueWithoutNotify(party.ItemPickupShared ? 1 : 0);
            _configShare.SetValueWithoutNotify(party.ItemShareShared ? 1 : 0);
            _configExp.SetEnabled(_configLeader);
            _configPickup.SetEnabled(_configLeader);
            _configShare.SetEnabled(_configLeader);
            _configOk.SetEnabled(_configLeader);
        }

        // Encostada à direita da janela de grupo, no mesmo topo; sem ela aberta, onde o jogador a deixou.
        void Dock(UiWindow window, ref bool docked)
        {
            if (_partyWindow != null && _partyWindow.IsOpen)
            {
                Rect party = _partyWindow.layout;
                window.MoveTo(new Vector2(party.xMax, party.y));
                docked = true;
            }
            else if (docked)
            {
                window.MoveTo(_root.Positions.TryLoad(window.Id, out Vector2 saved) ? saved : DefaultPosition);
                docked = false;
            }
        }
    }
}

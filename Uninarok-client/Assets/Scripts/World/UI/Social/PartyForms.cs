using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.UI;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-2, FR-3, FR-7; PLAN-0031 4.5. Os formulários do grupo: criar (PartyCreateWindow.uxml) e opções
    // (PartyOptionsWindow.uxml), cada um na sua UiWindow, e convidar pelo nome, na caixa do UiDialogs. Um pedido que não
    // sai mantém o formulário aberto. A recusa do servidor vira linha no chat (OwnParty). Thread principal.
    internal sealed class PartyForms
    {
        const int InviteNameMaxLength = PARTY_INVITE_BY_NAME.NameBytes - 1;
        static readonly Vector2 DefaultPosition = new Vector2(360f, 140f);

        readonly UiRoot _root;
        readonly Func<OwnParty> _party;
        readonly UiWindow _create, _options;
        readonly TextField _name;
        readonly RadioButtonGroup _pickup, _createShare, _exp, _optionsShare;

        // party: o grupo da sessão atual, ou null sem sessão.
        public PartyForms(UiRoot root, VisualTreeAsset createTree, VisualTreeAsset optionsTree, StyleSheet style,
            Func<OwnParty> party)
        {
            _root = root;
            _party = party;

            _create = Form("party.create", "Criar grupo", createTree, style, "party-create-form", "party-create-confirm",
                Create);
            _name = _create.Q<TextField>("party-create-name");
            // Como os campos do formulário de sala: o Esc continua fechando a janela com o campo focado.
            _name.AddToClassList(UiWorldBinder.ChatFieldClass);
            _name.AddToClassList(UiWorldBinder.AuxChatFieldClass);
            _pickup = _create.Q<RadioButtonGroup>("party-create-pickup");
            _createShare = _create.Q<RadioButtonGroup>("party-create-share");

            _options = Form("party.options", "Opções do grupo", optionsTree, style, "party-options-form",
                "party-options-confirm", ChangeOptions);
            _exp = _options.Q<RadioButtonGroup>("party-options-exp");
            _optionsShare = _options.Q<RadioButtonGroup>("party-options-share");

            // Uma janela escondida não perde o foco sozinha.
            root.Windows.Closed += window =>
            {
                if (window == _create) _name.Blur();
            };
        }

        /// <summary>FR-2: o formulário de criação, em branco.</summary>
        public void OpenCreate()
        {
            _name.SetValueWithoutNotify(string.Empty);
            _pickup.SetValueWithoutNotify(0);
            _createShare.SetValueWithoutNotify(0);
            _root.Windows.Open(_create);
            _name.Focus();
        }

        /// <summary>FR-7: o formulário de opções, com as regras atuais do grupo.</summary>
        public void OpenOptions()
        {
            OwnParty party = _party();
            if (party == null) return;

            _exp.SetValueWithoutNotify((int)party.Exp);
            _optionsShare.SetValueWithoutNotify(party.ItemShareShared ? 1 : 0);
            _root.Windows.Open(_options);
        }

        /// <summary>FR-3: pede o nome e convida no OK.</summary>
        public void AskInvite() =>
            _root.Dialogs.Input("Nome do jogador", false, InviteNameMaxLength, name => _party()?.Invite(name));

        /// <summary>Fecha os dois formulários; a caixa de convite é do <see cref="UiDialogs"/>.</summary>
        public void Close()
        {
            _root.Windows.Close(_create);
            _root.Windows.Close(_options);
        }

        void Create()
        {
            OwnParty party = _party();
            if (party != null && party.Create(_name.value, _pickup.value == 1, _createShare.value == 1))
                _root.Windows.Close(_create);
        }

        void ChangeOptions()
        {
            OwnParty party = _party();
            if (party != null && party.ChangeOptions((PartyExp)_exp.value, party.ItemPickupShared, _optionsShare.value == 1))
                _root.Windows.Close(_options);
        }

        // O corpo do UXML vai para o conteúdo e o botão para o rodapé. A folha vai na janela: o <Style> do UXML se perde
        // quando os elementos saem da raiz clonada.
        UiWindow Form(string id, string title, VisualTreeAsset tree, StyleSheet style, string body, string confirm,
            Action submit)
        {
            var window = new UiWindow(id, title, _root.Skin);
            window.AddToClassList("party-form-window");
            if (style != null) window.styleSheets.Add(style);

            TemplateContainer template = tree.CloneTree();
            window.Content.Add(template.Q(body));
            Button button = template.Q<Button>(confirm);
            button.clicked += submit;
            window.Footer.Add(button);

            _root.Windows.Add(window, DefaultPosition);
            return window;
        }
    }
}

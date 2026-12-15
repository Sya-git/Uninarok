using System.Collections.Generic;
using Uninarok.Networking.Flow;
using Uninarok.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.Front
{
    // SPEC-0023 FR-6; PLAN-0023 4.8. Lista de servidores sobre a win_service. A ListView do UI Toolkit cuida da seleção,
    // das setas e do duplo clique. Peça nula: estilo simples, com o título em texto.
    internal sealed class ServerListView
    {
        const ushort MaintenanceProperty = 1;

        // UserCount no PACKETVER alvo: classe de lotação, e não contagem. 4 (ou mais): sem indicação.
        static readonly string[] PopulationNames = { "Tranquilo", "Normal", "Cheio", "Lotado" };

        readonly NetworkFlow _flow;
        readonly UiDialogs _dialogs;
        readonly List<ServerEndpoint> _servers = new List<ServerEndpoint>();
        readonly ListView _list;
        readonly Button _ok;
        readonly Button _cancel;
        readonly Label _waiting;
        bool _visible;

        internal VisualElement Root { get; }

        // O template é o TemplateContainer de ServerList.uxml; a linha da lista é o item-template dele (ServerRow.uxml).
        internal ServerListView(NetworkFlow flow, UiDialogs dialogs, FrontSkin skin, VisualElement template)
        {
            _flow = flow;
            _dialogs = dialogs;

            Root = template.Q("front-servers");
            Root.RemoveFromHierarchy();
            Root.style.display = DisplayStyle.None;

            bool hasSkin = skin != null;
            LoginView.FillBackground(Root.Q("background"), skin);

            VisualElement window = Root.Q("window");
            Sprite windowSprite = hasSkin ? skin.ServerWindow : null;
            if (windowSprite != null)
            {
                // Com a imagem, o título já vem desenhado nela.
                window.style.backgroundImage = new StyleBackground(windowSprite);
                window.RemoveFromClassList("front-servers__window--plain");
                window.Q("title").RemoveFromHierarchy();
            }

            _list = window.Q<ListView>("servers");
            _list.itemsSource = _servers;
            _list.bindItem = BindRow;
            // Duplo clique, ou Enter com a lista focada.
            _list.itemsChosen += _ => Submit();

            _ok = window.Q<Button>("ok");
            _ok.clicked += Submit;
            LoginView.SkinButton(_ok, hasSkin ? skin.ServerOk : null, null, null);

            _cancel = window.Q<Button>("cancel");
            _cancel.clicked += Cancel;
            LoginView.SkinButton(_cancel, hasSkin ? skin.ServerCancel : null, null, null);

            _waiting = window.Q<Label>("waiting");
        }

        // Ao aparecer, relê a lista da sessão e seleciona o primeiro servidor.
        internal void SetVisible(bool visible)
        {
            if (visible == _visible) return;
            _visible = visible;

            if (!visible)
            {
                (Root.focusController?.focusedElement as VisualElement)?.Blur();
                Root.style.display = DisplayStyle.None;
                return;
            }

            _servers.Clear();
            _servers.AddRange(_flow.Context.Servers);
            _list.Rebuild();
            _list.SetSelection(_servers.Count > 0 ? 0 : -1);
            Root.style.display = DisplayStyle.Flex;
            // Só no próximo update do painel a lista recém-mostrada aceita o foco (para as setas).
            Root.schedule.Execute(FocusList);
        }

        // Conectando ao servidor escolhido: não há outra escolha nem volta.
        internal void SetBusy(bool busy)
        {
            _list.SetEnabled(!busy);
            _ok.SetEnabled(!busy);
            _cancel.SetEnabled(!busy);
            _waiting.style.visibility = busy ? Visibility.Visible : Visibility.Hidden;
        }

        // Enter, duplo clique ou OK. O Enter pode chegar pela tela e pela lista: a segunda vez já não está em seleção.
        internal void Submit()
        {
            if (_flow.State != FlowState.ServerSelection || _dialogs.BlocksInput) return;

            int index = _list.selectedIndex;
            if (index < 0 || index >= _servers.Count) return;

            _flow.SelectServer(index);
        }

        // Esc ou o botão cancelar.
        internal void Cancel()
        {
            if (_flow.State != FlowState.ServerSelection || _dialogs.BlocksInput) return;
            _flow.ReturnToLogin();
        }

        void FocusList()
        {
            if (!_visible || _dialogs.IsOpen) return;
            _list.Q<ScrollView>().contentContainer.Focus();
        }

        // A linha é reaproveitada pela ListView: todo valor e toda classe são reescritos.
        void BindRow(VisualElement row, int index)
        {
            ServerEndpoint server = _servers[index];
            row.Q<Label>("name").text = server.Name.ToString();
            row.Q<Label>("new").text = server.State != 0 ? "Novo" : string.Empty;

            Label status = row.Q<Label>("status");
            bool maintenance = server.Property == MaintenanceProperty;
            bool known = server.UserCount < PopulationNames.Length;
            status.text = maintenance ? "Manutenção" : known ? PopulationNames[server.UserCount] : string.Empty;
            status.EnableInClassList("front-servers__status--maintenance", maintenance);
            for (int i = 0; i < PopulationNames.Length; i++)
                status.EnableInClassList("front-servers__status--" + i, !maintenance && server.UserCount == i);
        }
    }
}

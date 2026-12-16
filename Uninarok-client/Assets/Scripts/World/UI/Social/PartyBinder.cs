using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.UI;
using Uninarok.World.UI.Chat;
using Uninarok.World.View;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-1, FR-4, FR-8, FR-11; PLAN-0031 4.5 e 5. Liga a janela de grupo e amigos ao jogo (objeto da cena
    // Bootstrap): o estado vem do OwnParty e do OwnFriends da sessão e o LateUpdate mantém a vista em dia. X, Esc e saída do
    // mundo são os da base. A janela só nasce na primeira abertura: Root.Windows e Root.Skin só valem depois do Awake do
    // UiRoot. Thread principal.
    [DisallowMultipleComponent]
    public sealed class PartyBinder : MonoBehaviour
    {
        const float DefaultXRatio = 0.6f, DefaultYRatio = 0.2f;   // em fração da tela; a posição lembrada vale mais

        public WorldBootstrap World;
        public UiWorldBinder Ui;
        public UiRoot Root;
        public OwnInput Input;
        public ChatBinder Chat;
        public StyleSheet Style;             // UI/Social/Party.uss
        public PartySkin Skin;               // Data/UI/PartySkin.asset
        public VisualTreeAsset WindowTree;   // UI/Social/PartyWindow.uxml
        public VisualTreeAsset RowTree;      // UI/Social/PartyRow.uxml
        public VisualTreeAsset CreateTree;   // UI/Social/PartyCreateWindow.uxml
        public VisualTreeAsset OptionsTree;  // UI/Social/PartyOptionsWindow.uxml

        PartyView _view;

        /// <summary>A janela de grupo e amigos está aberta.</summary>
        public bool IsOpen => _view != null && _view.Window.IsOpen;

        void Start()
        {
            if (World == null || Root == null || WindowTree == null || RowTree == null || CreateTree == null ||
                OptionsTree == null)
            {
                Debug.LogWarning("[World] party binder without world, UI root or a window UXML: the party window is not shown");
                enabled = false;
            }
        }

        // Só redesenha se a sessão ou uma das versões mudou (PartyView.Refresh).
        void LateUpdate()
        {
            if (IsOpen) _view.Refresh(World.Session);
        }

        /// <summary>FR-1: abre a janela na aba lembrada, ou fecha se já está aberta. Sem sessão, não abre.</summary>
        public void Toggle()
        {
            UiWindowManager windows = Root != null ? Root.Windows : null;
            if (!enabled || windows == null) return;
            if (IsOpen)
            {
                windows.Close(_view.Window);
                return;
            }

            WorldSession session = World.Session;
            if (session == null) return;
            if (_view == null) CreateWindow(windows);

            _view.Refresh(session);
            windows.Open(_view.Window);
        }

        void OpenWhisper(string name)
        {
            if (Chat != null) Chat.OpenWhisper(name);
        }

        void CreateWindow(UiWindowManager windows)
        {
            _view = new PartyView(Root, new PartyPrefs(), Skin, Style, WindowTree, RowTree, OpenWhisper);
            if (Chat != null) _view.BindWhisperMark(Chat.OpenOnWhisper, on => Chat.OpenOnWhisper = on);
            var forms = new PartyForms(Root, CreateTree, OptionsTree, Style, () => World.Session?.Party);
            _view.BindForms(forms);

            // O tamanho do painel em pixels de painel; antes do primeiro layout, o da tela.
            var panel = Root.HudLayer.panel;
            Vector2 size = panel != null ? panel.visualTree.layout.size : Vector2.zero;
            if (!(size.x > 0f && size.y > 0f)) size = new Vector2(Screen.width, Screen.height);
            windows.Add(_view.Window, new Vector2(DefaultXRatio * size.x, DefaultYRatio * size.y));
        }
    }
}

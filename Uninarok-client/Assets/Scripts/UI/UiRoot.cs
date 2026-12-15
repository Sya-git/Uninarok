using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Uninarok.UI
{
    // SPEC-0018 FR-1, FR-2, FR-5, FR-6; PLAN-0018 4.1, 4.3, 4.4 e 5. Raiz da interface: escala, camadas e janelas.
    // A ordem de execução fica depois do UIDocument (-100), para o rootVisualElement existir no Awake, e antes das telas
    // (0 em diante), para elas já montarem a árvore no painel da cópia.
    [DefaultExecutionOrder(-90)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class UiRoot : MonoBehaviour
    {
        const string BlocksWorldClass = "ui-blocks-world";

        [SerializeField] internal UiSettings settings;
        [SerializeField] internal UiSkin skin;
        // Assets/UI/Window.uss: o UiWindow não o carrega sozinho.
        [SerializeField] internal StyleSheet windowStyles;
        // Assets/UI/Window/Dialog.uxml: a moldura dos diálogos.
        [SerializeField] internal VisualTreeAsset dialogTree;
        // Assets/UI/Window/ContextMenu.uxml: a moldura do menu de contexto.
        [SerializeField] internal VisualTreeAsset contextMenuTree;

        PanelSettings _panelSettings;
        int _screenHeight;
        int _referenceHeight;
        float _multiplier;

        public UiWindowManager Windows { get; private set; }
        public UiSkin Skin => skin;
        public UiIconDrag Drag { get; private set; }

        // SPEC-0023 FR-11, FR-16: teclado capturado e pilha do Enter.
        public UiKeyboard Keyboard { get; private set; }

        // SPEC-0023 FR-16, FR-18: diálogos modais, na ModalLayer.
        public UiDialogs Dialogs { get; private set; }

        // Abaixo da HudLayer: nomes, balões e placas.
        public VisualElement WorldLayer { get; private set; }

        // Blocos sem título: abaixo das janelas, acima dos rótulos de skill.
        public VisualElement HudLayer { get; private set; }

        // Acima das janelas, abaixo do Overlay.
        public VisualElement ModalLayer { get; private set; }

        // Acima das janelas: fantasma do arrasto e tooltips.
        public VisualElement Overlay { get; private set; }

        public IWindowPositionStore Positions { get; private set; }

        // screen: pixels de tela com a origem embaixo à esquerda, como no Input System.
        public bool IsOverUi(Vector2 screen)
        {
            // SPEC-0022 FR-6, FR-36: o aperto que fechou o menu de contexto não chega ao mundo.
            if (UiContextMenu.ClosedThisFrame) return true;

            IPanel panel = HudLayer?.panel;
            if (panel == null) return false;

            Vector2 at = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            for (VisualElement element = panel.Pick(at); element != null; element = element.parent)
            {
                if (element.ClassListContains(BlocksWorldClass)) return true;
            }

            return false;
        }

        void Awake()
        {
            var document = GetComponent<UIDocument>();
            _panelSettings = MoveDocumentsToRuntimeCopy(document.panelSettings);
            ApplyScale();

            // A raiz não pode pegar o ponteiro: ela cobre a tela por cima dos outros documentos.
            VisualElement root = document.rootVisualElement;
            Stretch(root);
            if (windowStyles != null) root.styleSheets.Add(windowStyles);

            // Ordem final: world, hud, janelas, modal, overlay.
            WorldLayer = AddLayer(root, "world-layer");
            HudLayer = AddLayer(root, "hud-layer");
            VisualElement windowLayer = AddLayer(root, "window-layer");
            ModalLayer = AddLayer(root, "modal-layer");
            Overlay = AddLayer(root, "overlay");

            Positions = new WindowPositionStore();
            Windows = new UiWindowManager(windowLayer, Positions);
            Drag = new UiIconDrag(Overlay);
            UiContextMenu.Attach(Overlay, contextMenuTree);
            Keyboard = new UiKeyboard(() => Time.frameCount, IsTextFieldFocused);
            Dialogs = new UiDialogs(ModalLayer, Keyboard, () => Time.frameCount, dialogTree);

            // FR-4: aqui, e não em cada janela, para o aviso sair uma vez por peça.
            UiSkin.WarnMissing(skin);
        }

        void Update()
        {
            ApplyScale();
            DispatchSubmit();
        }

        void OnDestroy()
        {
            UiContextMenu.Detach(Overlay);
            if (_panelSettings != null) Destroy(_panelSettings);
        }

        // SPEC-0023 FR-11, FR-16; PLAN-0023 4.6. Único leitor do Enter. Nome completo: Keyboard aqui é a propriedade.
        void DispatchSubmit()
        {
            UnityEngine.InputSystem.Keyboard device = UnityEngine.InputSystem.Keyboard.current;
            if (device == null) return;

            if (device.enterKey.wasPressedThisFrame || device.numpadEnterKey.wasPressedThisFrame) Keyboard.Submit.Dispatch();
        }

        // O foco pode estar num filho do campo; a classe é a de todo campo de texto ou numérico.
        bool IsTextFieldFocused()
        {
            IPanel panel = HudLayer?.panel;
            for (var element = panel?.focusController?.focusedElement as VisualElement; element != null; element = element.parent)
            {
                if (element.ClassListContains(TextInputBaseField<string>.ussClassName)) return true;
            }

            return false;
        }

        // Os documentos do mesmo PanelSettings passam juntos para a cópia, para ficarem num painel só; o asset não muda.
        static PanelSettings MoveDocumentsToRuntimeCopy(PanelSettings source)
        {
            PanelSettings copy = Instantiate(source);
            copy.name = source.name + " (runtime)";
            UIDocument[] documents = FindObjectsByType<UIDocument>(FindObjectsInactive.Include);
            // A engine usa a posição do documento na lista do painel como posição dele na árvore. Um documento sem raiz
            // (desligado) entra na lista e não na árvore: movido antes dos outros, ele os deslocaria e a ordem de
            // ordenação sairia errada. Por isso vão primeiro os que têm raiz.
            MoveDocuments(documents, source, copy, true);
            MoveDocuments(documents, source, copy, false);
            return copy;
        }

        static void MoveDocuments(UIDocument[] documents, PanelSettings source, PanelSettings copy, bool withRoot)
        {
            foreach (UIDocument document in documents)
            {
                // Um documento filho segue o painel do pai.
                if (document.parentUI != null || document.panelSettings != source) continue;
                if ((document.rootVisualElement != null) == withRoot) document.panelSettings = copy;
            }
        }

        // Só grava quando a altura da tela ou a configuração muda.
        void ApplyScale()
        {
            int screenHeight = Screen.height;
            if (screenHeight == _screenHeight && settings.ReferenceHeight == _referenceHeight &&
                settings.Multiplier == _multiplier)
            {
                return;
            }

            _screenHeight = screenHeight;
            _referenceHeight = settings.ReferenceHeight;
            _multiplier = settings.Multiplier;
            _panelSettings.scale = UiScale.For(_screenHeight, _referenceHeight, _multiplier);
        }

        static VisualElement AddLayer(VisualElement root, string layerName)
        {
            var layer = new VisualElement { name = layerName };
            Stretch(layer);
            root.Add(layer);
            return layer;
        }

        // Cobre o pai inteiro sem pegar o ponteiro.
        static void Stretch(VisualElement element)
        {
            element.pickingMode = PickingMode.Ignore;
            element.style.position = Position.Absolute;
            element.style.left = 0f;
            element.style.top = 0f;
            element.style.right = 0f;
            element.style.bottom = 0f;
        }
    }
}

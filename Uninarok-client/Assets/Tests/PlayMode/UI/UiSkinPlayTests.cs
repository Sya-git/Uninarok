using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Uninarok.UI.PlayTests
{
    // SPEC-0018 FR-4; PLAN-0018 4.5. Skin vazia (janela simples e um aviso por peça) e skin com imagens sintéticas.
    public class UiSkinPlayTests : InputTestFixture
    {
        const string WindowId = "test.uiskin.window";
        const string OtherId = "test.uiskin.other";
        const string KeyPrefix = "Uninarok.UI.Window.";
        const float Tolerance = 1.5f; // o layout arredonda para o pixel

        static readonly string[] Pieces =
        {
            "skill_upbar_left", "skill_upbar_mid", "skill_upbar_right", "skill_botbar_left", "skill_botbar_mid",
            "skill_botbar_right", "sys_base_off", "sys_base_on",
            "sys_close_off", "sys_close_on", "sys_mini_off", "sys_mini_on", "itemwin_mid", "btn_close", "btn_close_a",
            "btn_close_b"
        };

        readonly List<Object> _created = new List<Object>();
        readonly List<string> _warnings = new List<string>();
        UiRoot _root;
        UiSkin _skin;
        Mouse _mouse;

        public override void Setup()
        {
            base.Setup();
            PlayerPrefs.DeleteKey(KeyPrefix + WindowId);
            PlayerPrefs.DeleteKey(KeyPrefix + OtherId);
            _mouse = InputSystem.AddDevice<Mouse>();
            _warnings.Clear();
            Application.logMessageReceived += OnLog;
        }

        [UnityTearDown]
        public IEnumerator TearDownSkin()
        {
            Application.logMessageReceived -= OnLog;
            // O objeto da raiz sai primeiro; a skin e os sprites, depois.
            Object.Destroy(_created[0]);
            yield return null;
            for (int i = 1; i < _created.Count; i++) Object.Destroy(_created[i]);
            _created.Clear();
            PlayerPrefs.DeleteKey(KeyPrefix + WindowId);
            PlayerPrefs.DeleteKey(KeyPrefix + OtherId);
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Warning && message.StartsWith("[UiSkin]")) _warnings.Add(message);
        }

        void NewRoot(System.Action<UiSkin> fill)
        {
            var go = new GameObject("UI Root");
            go.SetActive(false);
            _created.Add(go);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            var settings = ScriptableObject.CreateInstance<UiSettings>();
            _created.Add(settings);
            _skin = ScriptableObject.CreateInstance<UiSkin>();
            _created.Add(_skin);
            fill?.Invoke(_skin);
            _root = go.AddComponent<UiRoot>();
            _root.settings = settings;
            _root.skin = _skin;
            _root.windowStyles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Window.uss");
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            go.SetActive(true);
        }

        Sprite NewSprite(int width, int height)
        {
            var texture = new Texture2D(width, height);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), Vector2.zero);
            _created.Add(texture);
            _created.Add(sprite);
            return sprite;
        }

        UiWindow NewWindow(string id, Vector2 position)
        {
            var window = new UiWindow(id, id, _root.Skin) { ShowMinimize = true };
            var body = new VisualElement();
            body.style.width = 160f;
            body.style.height = 80f;
            window.Content.Add(body);
            _root.Windows.Add(window, position);
            _root.Windows.Open(window);
            return window;
        }

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Posição de painel (y para baixo) em pixels de tela (y para cima).
        Vector2 ToScreen(Vector2 panel)
        {
            Vector2 size = _root.HudLayer.panel.visualTree.layout.size;
            return new Vector2(panel.x * Screen.width / size.x, Screen.height - panel.y * Screen.height / size.y);
        }

        IEnumerator MoveTo(Vector2 panel)
        {
            Move(_mouse.position, ToScreen(panel));
            yield return Frames();
        }

        static Sprite Image(VisualElement element) => element.resolvedStyle.backgroundImage.sprite;

        [UnityTest]
        public IEnumerator UiSkin_Empty_WindowIsUsableAndWarnsOncePerPiece()
        {
            NewRoot(null);
            UiWindow window = NewWindow(WindowId, new Vector2(40f, 40f));
            NewWindow(OtherId, new Vector2(300f, 40f)); // outra janela não repete o aviso
            var slot = new VisualElement();
            var button = new Button { text = "Fechar" };
            UiSkin.ApplySlot(slot, _root.Skin);
            UiSkin.ApplyButton(button, _root.Skin);
            window.Content.Add(slot);
            window.Content.Add(button);
            yield return Frames();

            Assert.AreEqual(Pieces.Length, _warnings.Count);
            foreach (string piece in Pieces)
            {
                Assert.AreEqual(1, _warnings.FindAll(w => w.Contains(piece + ".")).Count, piece);
            }

            VisualElement title = window.Q("window-title-bar");
            VisualElement close = window.Q("window-close");
            Assert.AreEqual(20f, title.layout.height, Tolerance);
            Assert.Greater(title.resolvedStyle.backgroundColor.a, 0f, "título simples");
            Assert.Greater(window.resolvedStyle.backgroundColor.a, 0f, "sem a skin, a raiz mantém o branco (T7.1)");
            Assert.Greater(window.Q("window-footer").layout.height, 0f);
            Assert.Greater(close.layout.width, 0f);
            Assert.Greater(close.resolvedStyle.color.a, 0f, "o X aparece");
            Assert.Greater(window.Q("window-minimize").layout.width, 0f);
            Assert.AreEqual(32f, slot.layout.width, Tolerance);
            Assert.Greater(slot.resolvedStyle.borderTopWidth, 0f, "quadro simples");
            Assert.Greater(button.resolvedStyle.color.a, 0f, "o texto do botão aparece");

            // O arrasto pelo título e o X continuam funcionando.
            Vector2 from = new Vector2(title.worldBound.x + 20f, title.worldBound.center.y);
            yield return MoveTo(from);
            Press(_mouse.leftButton);
            yield return null;
            yield return MoveTo(from + new Vector2(30f, 20f));
            Release(_mouse.leftButton);
            yield return Frames();
            Assert.AreEqual(70f, window.layout.x, Tolerance);
            Assert.AreEqual(60f, window.layout.y, Tolerance);

            yield return MoveTo(close.worldBound.center);
            Press(_mouse.leftButton);
            yield return null;
            Release(_mouse.leftButton);
            yield return Frames();
            Assert.IsFalse(window.IsOpen);
        }

        [UnityTest]
        public IEnumerator UiSkin_WithImages_AppliesPiecesAndPointerStates()
        {
            NewRoot(skin =>
            {
                skin.TitleLeft = NewSprite(12, 20);
                skin.TitleMid = NewSprite(5, 20);
                skin.TitleRight = NewSprite(12, 20);
                skin.FooterLeft = NewSprite(12, 32);
                skin.FooterMid = NewSprite(5, 32);
                skin.FooterRight = NewSprite(12, 32);
                skin.TitleIconNormal = NewSprite(11, 11);
                skin.TitleIconHover = NewSprite(11, 11);
                skin.CloseNormal = NewSprite(11, 11);
                skin.CloseHover = NewSprite(11, 11);
                skin.MinimizeNormal = NewSprite(11, 11);
                skin.MinimizeHover = NewSprite(11, 11);
                skin.Slot = NewSprite(34, 34);
                skin.ButtonNormal = NewSprite(42, 20);
                skin.ButtonHover = NewSprite(42, 20);
                skin.ButtonPressed = NewSprite(42, 20);
            });
            UiWindow window = NewWindow(WindowId, new Vector2(40f, 40f));
            Assert.IsTrue(window.ClassListContains("ui-window--skinned"), "T7.1: com título e rodapé em imagens, a raiz fica transparente");
            var slot = new VisualElement();
            var button = new Button { text = "Fechar" };
            UiSkin.ApplySlot(slot, _root.Skin);
            UiSkin.ApplyButton(button, _root.Skin);
            window.Content.Add(slot);
            window.Content.Add(button);
            yield return Frames();

            Assert.IsEmpty(_warnings);

            VisualElement title = window.Q("window-title-bar");
            Assert.AreSame(_skin.TitleLeft, Image(title.Q("piece-left")));
            Assert.AreSame(_skin.TitleMid, Image(title.Q("piece-mid")));
            Assert.AreSame(_skin.TitleRight, Image(title.Q("piece-right")));
            Assert.AreEqual(title.layout.width - 24f, title.Q("piece-mid").layout.width, Tolerance, "o meio estica");
            VisualElement footer = window.Q("window-footer");
            Assert.AreEqual(32f, footer.layout.height, Tolerance);
            Assert.AreSame(_skin.FooterMid, Image(footer.Q("piece-mid")));
            Assert.AreEqual(footer.layout.width - 24f, footer.Q("piece-mid").layout.width, Tolerance);
            Assert.AreSame(_skin.Slot, Image(slot));
            Assert.AreEqual(34f, slot.layout.width, Tolerance);

            VisualElement close = window.Q("window-close");
            VisualElement minimize = window.Q("window-minimize");
            Assert.AreSame(_skin.CloseNormal, Image(close));
            Assert.AreSame(_skin.MinimizeNormal, Image(minimize));
            // O primeiro movimento do mouse recém-criado não gera PointerEnter: um movimento antes, fora do botão.
            yield return MoveTo(close.worldBound.center + new Vector2(-30f, 0f));
            yield return MoveTo(close.worldBound.center);
            Assert.AreSame(_skin.CloseHover, Image(close));
            yield return MoveTo(minimize.worldBound.center);
            Assert.AreSame(_skin.CloseNormal, Image(close));
            Assert.AreSame(_skin.MinimizeHover, Image(minimize));

            Assert.AreSame(_skin.ButtonNormal, Image(button));
            Assert.AreEqual(0f, button.resolvedStyle.color.a, "o texto vem na imagem");
            yield return MoveTo(button.worldBound.center);
            Assert.AreSame(_skin.ButtonHover, Image(button));
            Press(_mouse.leftButton);
            yield return Frames();
            Assert.AreSame(_skin.ButtonPressed, Image(button));
            Release(_mouse.leftButton);
            yield return Frames();
            Assert.AreSame(_skin.ButtonHover, Image(button));

            // As peças da barra de título não roubam o arrasto.
            Vector2 from = new Vector2(title.worldBound.x + 5f, title.worldBound.center.y);
            yield return MoveTo(from);
            Press(_mouse.leftButton);
            yield return null;
            yield return MoveTo(from + new Vector2(30f, 20f));
            Release(_mouse.leftButton);
            yield return Frames();
            Assert.AreEqual(70f, window.layout.x, Tolerance);
        }
    }
}

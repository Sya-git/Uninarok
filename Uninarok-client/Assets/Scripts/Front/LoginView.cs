using Uninarok.Networking.Flow;
using Uninarok.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.Front
{
    // SPEC-0023 FR-1, FR-2, FR-3; PLAN-0023 4.8. Tela de login. O layout vem de Assets/UI/Front/Front.uss; as imagens,
    // da FrontSkin. Peça nula: estilo simples, com os rótulos em texto.
    internal sealed class LoginView
    {
        const string InvalidMessage = "Usuário e senha precisam ter de 4 a 23 caracteres.";

        readonly NetworkFlow _flow;
        readonly UiDialogs _dialogs;
        readonly Sprite _saveOff;
        readonly Sprite _saveOn;
        readonly TextField _user;
        readonly TextField _password;
        readonly Button _save;
        readonly Button _connect;
        readonly Label _waiting;
        bool _saveId;
        bool _visible;

        internal VisualElement Root { get; }

        internal LoginView(NetworkFlow flow, UiDialogs dialogs, FrontSkin skin)
        {
            _flow = flow;
            _dialogs = dialogs;

            Root = new VisualElement { name = "front-login" };
            Root.AddToClassList("front-login");
            Root.style.display = DisplayStyle.None;
            // O Tab é da tela (FocusNext): sem isto a navegação do UI Toolkit moveria o foco outra vez.
            Root.RegisterCallback<NavigationMoveEvent>(evt =>
            {
                evt.StopPropagation();
                Root.focusController?.IgnoreEvent(evt);
            }, TrickleDown.TrickleDown);

            bool hasSkin = skin != null;
            Root.Add(CreateBackground(skin));

            var window = new VisualElement { name = "window" };
            window.AddToClassList("front-login__window");
            Root.Add(window);

            Sprite windowSprite = hasSkin ? skin.LoginWindow : null;
            if (windowSprite != null)
            {
                window.style.backgroundImage = new StyleBackground(windowSprite);
            }
            else
            {
                // Com a imagem, os rótulos já vêm desenhados nela.
                window.AddToClassList("front-login__window--plain");
                window.Add(CreateLabel("Usuário", "front-login__label--user"));
                window.Add(CreateLabel("Senha", "front-login__label--password"));
            }

            _user = CreateField("user", "front-login__field--user");
            _user.SetValueWithoutNotify(FrontPrefs.User);
            window.Add(_user);

            _password = CreateField("password", "front-login__field--password");
            _password.isPasswordField = true;
            window.Add(_password);

            // A imagem de chk_save* traz a caixa e o próprio texto.
            _saveOff = hasSkin ? skin.SaveIdOff : null;
            _saveOn = hasSkin ? skin.SaveIdOn : null;
            _saveId = FrontPrefs.SaveId;
            _save = new Button(ToggleSaveId) { name = "save-id", focusable = false };
            _save.AddToClassList("front-login__save");
            if (_saveOff == null || _saveOn == null) _save.AddToClassList("front-login__save--plain");
            RefreshSaveId();
            window.Add(_save);

            _connect = CreateButton("connect", "front-login__connect", "Conectar", Submit,
                hasSkin ? skin.ConnectNormal : null, hasSkin ? skin.ConnectHover : null, hasSkin ? skin.ConnectPressed : null);
            window.Add(_connect);

            window.Add(CreateButton("exit", "front-login__exit", "Sair", Application.Quit,
                hasSkin ? skin.ExitNormal : null, hasSkin ? skin.ExitHover : null, hasSkin ? skin.ExitPressed : null));

            _waiting = new Label("Conectando...") { name = "waiting" };
            _waiting.AddToClassList("front-login__waiting");
            _waiting.style.visibility = Visibility.Hidden;
            Root.Add(_waiting);
        }

        internal void SetVisible(bool visible)
        {
            if (visible == _visible) return;
            _visible = visible;

            if (!visible)
            {
                // Um campo escondido que continuasse focado seguraria o teclado do jogo.
                (Root.focusController?.focusedElement as VisualElement)?.Blur();
                Root.style.display = DisplayStyle.None;
                return;
            }

            Root.style.display = DisplayStyle.Flex;
            // Só no próximo update do painel o campo recém-mostrado aceita o foco.
            Root.schedule.Execute(FocusEmptyField);
        }

        // Aviso de espera em LoggingIn: nada é editado nem reenviado. O Sair continua valendo.
        internal void SetBusy(bool busy)
        {
            _user.SetEnabled(!busy);
            _password.SetEnabled(!busy);
            _save.SetEnabled(!busy);
            _connect.SetEnabled(!busy);
            _waiting.style.visibility = busy ? Visibility.Visible : Visibility.Hidden;
        }

        // Tab: alterna entre usuário e senha.
        internal void FocusNext()
        {
            if (_dialogs.BlocksInput) return;

            var focused = Root.focusController?.focusedElement as VisualElement;
            bool onUser = focused != null && (focused == _user || _user.Contains(focused));
            (onUser ? _password : _user).Focus();
        }

        // Enter ou o botão de conectar.
        internal void Submit()
        {
            if (_flow.State != FlowState.Idle || _dialogs.BlocksInput) return;

            string user = _user.value;
            if (!LoginValidation.IsValid(user, _password.value))
            {
                // O foco sai do campo para o diálogo e volta quando ele fecha.
                _dialogs.Message(InvalidMessage, FocusEmptyField);
                return;
            }

            FrontPrefs.SaveLogin(_saveId, user);
            _flow.StartLogin(user, _password.value);
            // FR-3: a senha não fica no campo depois da tentativa.
            _password.SetValueWithoutNotify(string.Empty);
        }

        // Fundo em mosaico do cliente original, esticado na tela. Peça nula: fica o preto de trás.
        internal static VisualElement CreateBackground(FrontSkin skin)
        {
            var background = new VisualElement { name = "background", pickingMode = PickingMode.Ignore };
            background.AddToClassList("front-background");
            if (skin == null || skin.Background == null) return background;

            for (int i = 0; i < skin.Background.Length; i++)
            {
                if (skin.Background[i] == null) continue;

                var tile = new VisualElement { pickingMode = PickingMode.Ignore };
                tile.AddToClassList("front-background__tile");
                tile.style.left = Length.Percent(100f * (i % FrontSkin.BackgroundColumns) / FrontSkin.BackgroundColumns);
                tile.style.top = Length.Percent(100f * (i / FrontSkin.BackgroundColumns) / FrontSkin.BackgroundRows);
                tile.style.backgroundImage = new StyleBackground(skin.Background[i]);
                background.Add(tile);
            }

            return background;
        }

        internal void FocusEmptyField()
        {
            if (!_visible || _dialogs.IsOpen) return;
            (string.IsNullOrEmpty(_user.value) ? _user : _password).Focus();
        }

        void ToggleSaveId()
        {
            _saveId = !_saveId;
            RefreshSaveId();
        }

        void RefreshSaveId()
        {
            if (_saveOff != null && _saveOn != null)
                _save.style.backgroundImage = new StyleBackground(_saveId ? _saveOn : _saveOff);
            else
                _save.text = _saveId ? "[x] Salvar ID" : "[ ] Salvar ID";
        }

        static Label CreateLabel(string text, string modifier)
        {
            var label = new Label(text);
            label.AddToClassList("front-login__label");
            label.AddToClassList(modifier);
            return label;
        }

        static TextField CreateField(string name, string modifier)
        {
            var field = new TextField { name = name, maxLength = LoginValidation.MaxLength };
            field.AddToClassList("front-login__field");
            field.AddToClassList(modifier);
            return field;
        }

        // Sem foco: o Enter chega só pelo SubmitPressed, e não também como clique do botão focado. Com imagem, o texto
        // vem nela; sem imagem, o botão simples do UiSkin.
        internal static Button CreateButton(string name, string className, string text, System.Action clicked,
            Sprite normal, Sprite hover, Sprite pressed)
        {
            var button = new Button(clicked) { name = name, text = text, focusable = false };
            button.AddToClassList(className);
            UiSkin.ApplyButton(button, null);
            if (normal == null) return button;

            if (hover == null) hover = normal;
            if (pressed == null) pressed = hover;
            button.AddToClassList("ui-button--skinned");
            button.style.width = normal.rect.width;
            button.style.height = normal.rect.height;

            bool over = false;
            bool down = false;
            void Refresh() => button.style.backgroundImage = new StyleBackground(down ? pressed : over ? hover : normal);
            Refresh();

            button.RegisterCallback<PointerEnterEvent>(_ => { over = true; Refresh(); });
            button.RegisterCallback<PointerLeaveEvent>(_ => { over = false; Refresh(); });
            // Trickle down: o Clickable do botão interrompe a propagação no próprio elemento.
            button.RegisterCallback<PointerDownEvent>(evt => { down = evt.button == 0; Refresh(); }, TrickleDown.TrickleDown);
            button.RegisterCallback<PointerUpEvent>(_ => { down = false; Refresh(); }, TrickleDown.TrickleDown);
            button.RegisterCallback<PointerCaptureOutEvent>(_ => { down = false; Refresh(); });
            return button;
        }

        internal static class LoginValidation
        {
            internal const int MinLength = 4;
            internal const int MaxLength = 23;

            // Usuário e senha com 4 a 23 caracteres; fora disso a tela avisa e não envia.
            internal static bool IsValid(string user, string password) => InRange(user) && InRange(password);

            static bool InRange(string text) => text != null && text.Length >= MinLength && text.Length <= MaxLength;
        }
    }
}

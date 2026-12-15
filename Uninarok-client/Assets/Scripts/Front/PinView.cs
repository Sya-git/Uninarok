using System;
using Uninarok.ClientData;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;
using Uninarok.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace Uninarok.Front
{
    // SPEC-0023 FR-3, FR-7, FR-8; PLAN-0023 4.4 e 4.10. Janela do PIN sobre a seleção, para digitar, criar ou trocar, com o
    // desenho do cliente original (Pin.uxml). O botão j mostra o dígito embaralhado pelo servidor, mas o que se guarda e
    // envia é o próprio j: o cliente nunca tem o PIN, e os campos só mostram asteriscos.
    internal sealed class PinView
    {
        const int Length = 4;
        const int Keys = 10;
        const string MismatchMessage = "Os PINs não são iguais. Digite novamente.";
        const string FieldOffClass = "front-pin__field--off";
        const string FieldActiveClass = "front-pin__field--active";

        // Campos, na ordem da janela.
        const int Current = 0, New = 1, Repeat = 2, Fields = 3;
        static readonly string[] FieldNames = { "password", "new", "repeat" };

        // Campos preenchidos em cada passo do servidor (a troca voluntária usa os da troca).
        static readonly int[] EnterFields = { Current };
        static readonly int[] CreateFields = { New, Repeat };
        static readonly int[] ChangeFields = { Current, New, Repeat };

        static readonly string[] Masks = { "", "*", "**", "***", "****" };

        readonly NetworkFlow _flow;
        readonly UiDialogs _dialogs;
        readonly Func<ClientMessageTable> _messages;
        readonly FrontSkin _skin;

        readonly Label _prompt;
        readonly Label _message;
        readonly Label[] _fields = new Label[Fields];
        readonly Label[] _fieldNames = new Label[Fields];
        readonly Button[] _keys = new Button[Keys];
        readonly Button _reset;
        readonly Button _confirm;
        readonly Button _change;

        // Imagem de cada tecla: o dígito muda com o seed, e o estado com o ponteiro.
        readonly byte[] _digits = new byte[Keys];
        readonly bool[] _over = new bool[Keys];
        readonly bool[] _down = new bool[Keys];
        readonly bool _skinnedKeys;

        // Posições dos botões digitadas em cada campo. Zeradas no envio.
        readonly char[][] _typed = { new char[Length], new char[Length], new char[Length] };
        int _step;              // índice no vetor de campos do passo
        int _count;             // dígitos do campo em curso

        // O jogador pediu a troca no passo de digitar (botão Trocar).
        bool _changing;

        // Enviado e sem resposta: nada é reenviado, porque cada envio pode contar como tentativa.
        bool _awaiting;
        PinGate _sentGate;

        // Passo e ordem dos botões em uso; Waiting enquanto a janela está fechada.
        PinGate _gate = PinGate.Waiting;
        uint _seed;
        bool _visible;

        internal VisualElement Root { get; }

        // O template é o TemplateContainer de Pin.uxml. As imagens vêm do FrontSkin; a barra de título e o rodapé, do UiSkin.
        internal PinView(NetworkFlow flow, UiDialogs dialogs, Func<ClientMessageTable> messages, FrontSkin skin,
            UiSkin windowSkin, VisualElement template)
        {
            _flow = flow;
            _dialogs = dialogs;
            _messages = messages;
            _skin = skin;

            // Cobre a seleção inteira: nenhum clique chega à grade.
            Root = template.Q("front-pin");
            Root.RemoveFromHierarchy();
            Root.style.display = DisplayStyle.None;

            ApplyWindowSkin(skin, windowSkin);

            _prompt = Root.Q<Label>("prompt");
            _message = Root.Q<Label>("message");
            for (int i = 0; i < Fields; i++)
            {
                _fields[i] = Root.Q<Label>(FieldNames[i]);
                _fieldNames[i] = Root.Q<Label>("label-" + FieldNames[i]);
            }

            _skinnedKeys = HasDigits(skin);
            for (int i = 0; i < Keys; i++) BindKey(i);

            _reset = Root.Q<Button>("reset");
            _reset.clicked += Reset;
            if (skin != null) SkinStretched(_reset, skin.PinReset, skin.PinResetHover, skin.PinResetPressed);

            _confirm = BindAction("confirm", Confirm);
            _change = BindAction("change", ToggleChange);
            BindAction("cancel", Cancel);
        }

        // Abre sobre a seleção enquanto o portão pede digitação; ao fechar, esquece o que foi digitado.
        internal void SetVisible(bool onSelection)
        {
            bool visible = onSelection && NeedsInput(_flow.Character.PinGate);
            if (visible != _visible)
            {
                _visible = visible;
                Root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (!visible)
                {
                    ClearEntry();
                    _changing = false;
                    _awaiting = false;
                    _message.text = string.Empty;
                    _gate = PinGate.Waiting;
                    return;
                }
            }

            if (visible) Sync();
        }

        // Todo pacote de PIN do servidor passa por aqui.
        internal void OnGateChanged(PinGate gate, PinError error)
        {
            // Sem erro, o aviso anterior fica: depois de uma troca recusada o servidor só repete o pedido.
            if (error != PinError.None) _message.text = FrontMessages.ForPin(error, _messages());

            // Na troca pedida pelo servidor, o sucesso (0x08BF) chega antes do pedido seguinte e mantém o passo: não libera.
            if (_sentGate != PinGate.Change || gate != PinGate.Change || error != PinError.None) _awaiting = false;

            if (!_visible || !NeedsInput(gate)) return;
            Sync();
            Draw();
        }

        // Enter ou o botão de confirmar: passa ao campo seguinte e, no último, envia.
        internal void Confirm()
        {
            if (!AcceptsInput() || _count < Length) return;

            PinGate mode = Mode;
            int[] fields = FieldsOf(mode);
            if (_step < fields.Length - 1)
            {
                _step++;
                _count = 0;
                _message.text = string.Empty;
                Draw();
                return;
            }

            if (mode != PinGate.Enter && !_typed[New].AsSpan().SequenceEqual(_typed[Repeat]))
            {
                ClearEntry();
                _message.text = MismatchMessage;
                Draw();
                return;
            }

            bool sent;
            switch (mode)
            {
                case PinGate.Create: sent = _flow.CreatePin(_typed[New]); break;
                case PinGate.Change: sent = _flow.ChangePin(_typed[Current], _typed[New]); break;
                default: sent = _flow.SubmitPin(_typed[Current]); break;
            }

            ClearEntry();
            _changing = false;
            _message.text = string.Empty;
            if (sent)
            {
                _awaiting = true;
                _sentGate = _gate;      // o passo do servidor: a troca voluntária é respondida dentro de Enter
            }

            Draw();
        }

        // Esc ou o botão Sair: sem o PIN a seleção não tem uso, então volta ao login (FR-7). Vale também à espera.
        internal void Cancel()
        {
            if (!_visible || _dialogs.BlocksInput || _flow.State != FlowState.CharSelection) return;
            ClearEntry();
            _changing = false;
            _flow.ReturnToLogin();
        }

        static bool NeedsInput(PinGate gate) => gate == PinGate.Enter || gate == PinGate.Create || gate == PinGate.Change;

        PinGate Mode => _changing && _gate == PinGate.Enter ? PinGate.Change : _gate;

        static int[] FieldsOf(PinGate mode) =>
            mode == PinGate.Create ? CreateFields : mode == PinGate.Change ? ChangeFields : EnterFields;

        bool AcceptsInput() => _visible && !_awaiting && !_dialogs.BlocksInput && _flow.State == FlowState.CharSelection;

        void Type(int position)
        {
            if (!AcceptsInput() || _count == Length) return;
            _typed[FieldsOf(Mode)[_step]][_count++] = (char)('0' + position);
            _message.text = string.Empty;
            Draw();
        }

        // "Resetar": apaga todos os campos e volta ao primeiro.
        void Reset()
        {
            if (!AcceptsInput()) return;
            ClearEntry();
            _message.text = string.Empty;
            Draw();
        }

        // "Trocar": entra e sai da troca do PIN, só quando o servidor está pedindo o PIN.
        void ToggleChange()
        {
            if (!AcceptsInput() || _gate != PinGate.Enter) return;
            _changing = !_changing;
            ClearEntry();
            _message.text = string.Empty;
            Draw();
        }

        // Passo ou seed novos: os botões mudam de dígito, e o que foi digitado na ordem antiga é descartado.
        void Sync()
        {
            PinGate gate = _flow.Character.PinGate;
            uint seed = _flow.Character.PinSeed;
            if (gate == _gate && seed == _seed) return;

            if (gate != _gate) _changing = false;
            _gate = gate;
            _seed = seed;
            ClearEntry();

            Span<byte> table = stackalloc byte[Keys];
            PinScramble.Permutation(seed, table);
            for (int i = 0; i < Keys; i++)
            {
                _digits[i] = table[i];
                _keys[i].text = table[i].ToString();   // invisível com a imagem, que traz o dígito
                RefreshKey(i);
            }

            Draw();
        }

        void ClearEntry()
        {
            for (int i = 0; i < Fields; i++) Array.Clear(_typed[i], 0, Length);
            _count = 0;
            _step = 0;
        }

        void Draw()
        {
            PinGate mode = Mode;
            int[] fields = FieldsOf(mode);
            int active = fields[_step];

            if (active == Repeat) _prompt.text = "Repita o novo PIN.";
            else if (mode == PinGate.Create) _prompt.text = "Crie um PIN de 4 dígitos.";
            else if (mode == PinGate.Change) _prompt.text = active == Current ? "Digite o PIN atual." : "Digite o novo PIN.";
            else _prompt.text = "Digite o PIN para liberar a conta.";

            for (int i = 0; i < Fields; i++)
            {
                int at = Array.IndexOf(fields, i);
                bool used = at >= 0;
                _fields[i].text = !used || at > _step ? Masks[0] : at < _step ? Masks[Length] : Masks[_count];
                _fields[i].EnableInClassList(FieldOffClass, !used);
                _fields[i].EnableInClassList(FieldActiveClass, i == active);
                _fieldNames[i].EnableInClassList(FieldOffClass, !used);
            }

            for (int i = 0; i < Keys; i++) _keys[i].SetEnabled(!_awaiting);
            _reset.SetEnabled(!_awaiting);
            _confirm.SetEnabled(!_awaiting && _count == Length);
            _change.SetEnabled(!_awaiting && _gate == PinGate.Enter);
        }

        void ApplyWindowSkin(FrontSkin skin, UiSkin windowSkin)
        {
            if (skin != null && skin.PinWindow != null)
            {
                Root.Q("body").style.backgroundImage = new StyleBackground(skin.PinWindow);
                Root.Q("window").RemoveFromClassList("front-pin__window--plain");
            }

            if (windowSkin == null) return;
            UiSkin.ApplyStrip(Root.Q("title"), "front-pin__bar--skinned", windowSkin.TitleLeft, windowSkin.TitleMid,
                windowSkin.TitleRight);
            UiSkin.ApplyStrip(Root.Q("footer"), "front-pin__bar--skinned", windowSkin.FooterLeft, windowSkin.FooterMid,
                windowSkin.FooterRight);
            if (windowSkin.TitleIconNormal != null)
                Root.Q("icon").style.backgroundImage = new StyleBackground(windowSkin.TitleIconNormal);
        }

        static bool HasDigits(FrontSkin skin)
        {
            if (skin == null || skin.PinDigits == null || skin.PinDigits.Length < Keys) return false;
            foreach (Sprite sprite in skin.PinDigits)
                if (sprite == null) return false;
            return true;
        }

        void BindKey(int index)
        {
            Button key = Root.Q<Button>("key-" + index);
            _keys[index] = key;
            key.clicked += () => Type(index);
            if (!_skinnedKeys) return;

            key.AddToClassList("ui-button--skinned");
            key.RegisterCallback<PointerEnterEvent>(_ => { _over[index] = true; RefreshKey(index); });
            key.RegisterCallback<PointerLeaveEvent>(_ => { _over[index] = false; RefreshKey(index); });
            // Trickle down: o Clickable do botão interrompe a propagação no próprio elemento.
            key.RegisterCallback<PointerDownEvent>(evt => { _down[index] = evt.button == 0; RefreshKey(index); },
                TrickleDown.TrickleDown);
            key.RegisterCallback<PointerUpEvent>(_ => { _down[index] = false; RefreshKey(index); }, TrickleDown.TrickleDown);
            key.RegisterCallback<PointerCaptureOutEvent>(_ => { _down[index] = false; RefreshKey(index); });
        }

        void RefreshKey(int index)
        {
            if (!_skinnedKeys) return;

            int digit = _digits[index];
            Sprite sprite = _down[index] ? Piece(_skin.PinDigitsPressed, digit) : null;
            if (sprite == null && (_over[index] || _down[index])) sprite = Piece(_skin.PinDigitsHover, digit);
            if (sprite == null) sprite = _skin.PinDigits[digit];
            _keys[index].style.backgroundImage = new StyleBackground(sprite);
        }

        static Sprite Piece(Sprite[] pieces, int index) => pieces != null && index < pieces.Length ? pieces[index] : null;

        // Botão com imagem no tamanho que o USS dá, e não no da imagem (o cliente original a estica).
        static void SkinStretched(Button button, Sprite normal, Sprite hover, Sprite pressed)
        {
            LoginView.SkinButton(button, normal, hover, pressed);
            button.style.width = StyleKeyword.Null;
            button.style.height = StyleKeyword.Null;
        }

        Button BindAction(string name, Action clicked)
        {
            Button button = Root.Q<Button>(name);
            button.clicked += clicked;
            if (_skin != null)
                SkinStretched(button, _skin.PanelButtonNormal, _skin.PanelButtonHover, _skin.PanelButtonPressed);
            return button;
        }
    }
}

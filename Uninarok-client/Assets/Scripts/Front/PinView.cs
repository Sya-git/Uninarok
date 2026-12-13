using System;
using Uninarok.ClientData;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Managers;
using Uninarok.UI;
using UnityEngine.UIElements;

namespace Uninarok.Front
{
    // SPEC-0023 FR-3, FR-7, FR-8; PLAN-0023 4.4 e 4.10. Janela do PIN sobre a seleção, para digitar, criar ou trocar. O botão j
    // mostra o dígito embaralhado pelo servidor, mas o que se guarda e envia é o próprio j: o cliente nunca tem o PIN. Não há
    // imagens de teclado na FrontSkin: os botões são os do UI Toolkit.
    internal sealed class PinView
    {
        const int Length = 4;
        const int Keys = 10;
        const string FilledClass = "front-pin__marker--filled";
        const string MismatchMessage = "Os PINs não são iguais. Digite novamente.";

        readonly NetworkFlow _flow;
        readonly UiDialogs _dialogs;
        readonly Func<ClientMessageTable> _messages;

        readonly Label _prompt;
        readonly Label _message;
        readonly VisualElement[] _markers = new VisualElement[Length];
        readonly Button[] _keys = new Button[Keys];
        readonly Button _erase;
        readonly Button _confirm;

        // Posições dos botões: a entrada em curso e, na criação e na troca, a primeira (PIN novo ou antigo). Zeradas no envio.
        readonly char[] _typed = new char[Length];
        readonly char[] _first = new char[Length];
        int _count;
        bool _hasFirst;

        // Enviado e sem resposta: nada é reenviado, porque cada envio pode contar como tentativa.
        bool _awaiting;
        PinGate _sentGate;

        // Passo e ordem dos botões em uso; Waiting enquanto a janela está fechada.
        PinGate _gate = PinGate.Waiting;
        uint _seed;
        bool _visible;

        internal VisualElement Root { get; }

        internal PinView(NetworkFlow flow, UiDialogs dialogs, Func<ClientMessageTable> messages)
        {
            _flow = flow;
            _dialogs = dialogs;
            _messages = messages;

            // Cobre a seleção inteira: nenhum clique chega à grade.
            Root = new VisualElement { name = "front-pin" };
            Root.AddToClassList("front-pin");
            Root.style.display = DisplayStyle.None;

            var window = new VisualElement { name = "window" };
            window.AddToClassList("front-pin__window");
            Root.Add(window);

            _prompt = new Label { name = "prompt" };
            _prompt.AddToClassList("front-pin__prompt");
            window.Add(_prompt);

            var markers = new VisualElement { name = "markers" };
            markers.AddToClassList("front-pin__line");
            window.Add(markers);
            for (int i = 0; i < Length; i++)
            {
                _markers[i] = new VisualElement { name = "marker-" + i };
                _markers[i].AddToClassList("front-pin__marker");
                markers.Add(_markers[i]);
            }

            _message = new Label { name = "message" };
            _message.AddToClassList("front-pin__message");
            window.Add(_message);

            var keypad = new VisualElement { name = "keypad" };
            keypad.AddToClassList("front-pin__keypad");
            window.Add(keypad);
            for (int i = 0; i < Keys; i++)
            {
                int position = i;
                _keys[i] = CreateButton("key-" + i, "front-pin__key", string.Empty, () => Type(position));
                keypad.Add(_keys[i]);
            }

            var actions = new VisualElement { name = "actions" };
            actions.AddToClassList("front-pin__line");
            window.Add(actions);
            _erase = CreateButton("erase", "front-pin__action", "Apagar", Erase);
            actions.Add(_erase);
            _confirm = CreateButton("confirm", "front-pin__action", "Confirmar", Confirm);
            actions.Add(_confirm);
            actions.Add(CreateButton("cancel", "front-pin__action", "Cancelar", Cancel));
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

            // Na troca, o sucesso (0x08BF) chega antes do pedido seguinte e mantém o passo: ainda não libera.
            if (_sentGate != PinGate.Change || gate != PinGate.Change || error != PinError.None) _awaiting = false;

            if (!_visible || !NeedsInput(gate)) return;
            Sync();
            Draw();
        }

        // Enter ou o botão de confirmar.
        internal void Confirm()
        {
            if (!AcceptsInput() || _count < Length) return;

            if (_gate != PinGate.Enter && !_hasFirst)
            {
                Array.Copy(_typed, _first, Length);
                _hasFirst = true;
                ClearTyped();
                _message.text = string.Empty;
                Draw();
                return;
            }

            if (_gate == PinGate.Create && !_typed.AsSpan().SequenceEqual(_first))
            {
                ClearEntry();
                _message.text = MismatchMessage;
                Draw();
                return;
            }

            bool sent;
            switch (_gate)
            {
                case PinGate.Create: sent = _flow.CreatePin(_typed); break;
                case PinGate.Change: sent = _flow.ChangePin(_first, _typed); break;
                default: sent = _flow.SubmitPin(_typed); break;
            }

            ClearEntry();
            _message.text = string.Empty;
            if (sent)
            {
                _awaiting = true;
                _sentGate = _gate;
            }

            Draw();
        }

        // Esc ou o botão de cancelar: sem o PIN a seleção não tem uso, então volta ao login (FR-7). Vale também à espera.
        internal void Cancel()
        {
            if (!_visible || _dialogs.BlocksInput || _flow.State != FlowState.CharSelection) return;
            ClearEntry();
            _flow.ReturnToLogin();
        }

        static bool NeedsInput(PinGate gate) => gate == PinGate.Enter || gate == PinGate.Create || gate == PinGate.Change;

        bool AcceptsInput() => _visible && !_awaiting && !_dialogs.BlocksInput && _flow.State == FlowState.CharSelection;

        void Type(int position)
        {
            if (!AcceptsInput() || _count == Length) return;
            _typed[_count++] = (char)('0' + position);
            _message.text = string.Empty;
            Draw();
        }

        void Erase()
        {
            if (!AcceptsInput() || _count == 0) return;
            _typed[--_count] = '\0';
            Draw();
        }

        // Passo ou seed novos: os botões mudam de dígito, e o que foi digitado na ordem antiga é descartado.
        void Sync()
        {
            PinGate gate = _flow.Character.PinGate;
            uint seed = _flow.Character.PinSeed;
            if (gate == _gate && seed == _seed) return;

            _gate = gate;
            _seed = seed;
            ClearEntry();

            Span<byte> table = stackalloc byte[Keys];
            PinScramble.Permutation(seed, table);
            for (int i = 0; i < Keys; i++) _keys[i].text = table[i].ToString();
            Draw();
        }

        void ClearTyped()
        {
            Array.Clear(_typed, 0, Length);
            _count = 0;
        }

        void ClearEntry()
        {
            ClearTyped();
            Array.Clear(_first, 0, Length);
            _hasFirst = false;
        }

        void Draw()
        {
            switch (_gate)
            {
                case PinGate.Create: _prompt.text = _hasFirst ? "Repita o novo PIN" : "Crie um PIN de 4 dígitos"; break;
                case PinGate.Change: _prompt.text = _hasFirst ? "Digite o novo PIN" : "Digite o PIN atual"; break;
                default: _prompt.text = "Digite o PIN"; break;
            }

            for (int i = 0; i < Length; i++) _markers[i].EnableInClassList(FilledClass, i < _count);
            for (int i = 0; i < Keys; i++) _keys[i].SetEnabled(!_awaiting);
            _erase.SetEnabled(!_awaiting && _count > 0);
            _confirm.SetEnabled(!_awaiting && _count == Length);
        }

        static Button CreateButton(string name, string className, string text, Action clicked) =>
            LoginView.CreateButton(name, className, text, clicked, null, null, null);
    }
}

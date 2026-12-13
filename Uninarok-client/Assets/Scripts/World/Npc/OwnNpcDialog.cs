using System;
using System.Collections.Generic;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;

namespace Uninarok.World
{
    /// <summary>O que a conversa espera do jogador (PLAN-0028 4.2).</summary>
    public enum NpcPrompt : byte { None, Next, Close, Menu, Number, Text }

    /// <summary>
    /// A conversa com um NPC (<c>WorldSession.NpcDialog</c>; SPEC-0028; PLAN-0028 4.2): guarda o texto cru e o que o servidor
    /// espera, envia as respostas e trava o personagem enquanto está aberta. O <c>NpcID</c> ecoado é o do último pacote da
    /// conversa. As ações só enviam em jogo: antes do <c>MAP_LOADED</c> o servidor ignora os pacotes (H4) e o pedido fica na
    /// tela. Número, texto, ilustração, loja e armazém entram na T3.7; a barra de progresso, na T3.8. Thread principal.
    /// </summary>
    public sealed class OwnNpcDialog
    {
        // A escolha vai em um byte, de 1 a 254 (255 cancela): o que passar disso o jogador não pode escolher.
        const int MaxOptions = NPC_MENU_CHOICE.Cancel - 1;

        readonly WorldSession _session;
        readonly INetworkClient _client;
        readonly NetworkFlow _flow;
        readonly PacketHandler<NPC_DIALOG_TEXT> _onText;
        readonly PacketHandler<NPC_DIALOG_NEXT> _onNext;
        readonly PacketHandler<NPC_DIALOG_CLEAR> _onClear;
        readonly PacketHandler<NPC_DIALOG_CLOSE> _onClose;
        readonly PacketHandler<NPC_DIALOG_MENU> _onMenu;

        string[] _options = Array.Empty<string>();
        uint _npcId;
        // Há fala na caixa: uma fala vazia também ocupa uma linha.
        bool _hasText;
        // 0x00B6 sem caixa recebido fora do jogo (D2): o NPC a responder ao entrar em InGame.
        uint? _pendingClose;

        internal OwnNpcDialog(WorldSession session, INetworkClient client, NetworkFlow flow)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _onText = OnText;
            _onNext = OnNext;
            _onClear = OnClear;
            _onClose = OnClose;
            _onMenu = OnMenu;
        }

        public bool BoxOpen { get; private set; }
        public string Text { get; private set; } = "";
        public NpcPrompt Prompt { get; private set; }
        public IReadOnlyList<string> Options => _options;
        public string Illustration { get; private set; }
        public byte IllustrationPosition { get; private set; }
        public bool IsOpen => BoxOpen || Prompt != NpcPrompt.None;
        public event Action Changed;

        /// <summary>Clica no NPC (FR-1). Nada é enviado com a conversa aberta, sem poder agir ou travado (FR-8, H6).</summary>
        public bool Talk(uint npcId)
        {
            var own = _session.Own;
            return !IsOpen && own.CanAct && !own.Locked && _client.Send(new NPC_CLICK(npcId));
        }

        /// <summary>Pede a continuação e limpa o texto (FR-4, D4).</summary>
        public bool Next()
        {
            if (Prompt != NpcPrompt.Next || !Send(new NPC_NEXT_REQUEST(_npcId))) return false;
            ClearText();
            Answered();
            return true;
        }

        /// <summary>O botão Fechar (FR-4).</summary>
        public bool PressClose()
        {
            if (Prompt != NpcPrompt.Close || !Send(new NPC_CLOSE_REQUEST(_npcId))) return false;
            Close();
            return true;
        }

        /// <summary>Escolhe uma opção de <see cref="Options"/>, base 0 (FR-5, H5: fora da faixa o servidor desconecta).</summary>
        public bool Choose(int index)
        {
            if (Prompt != NpcPrompt.Menu || (uint)index >= (uint)_options.Length) return false;
            if (!Send(new NPC_MENU_CHOICE(_npcId, (byte)(index + 1)))) return false;
            Answered();
            return true;
        }

        /// <summary>Desiste do menu e fecha a conversa: o servidor não responde ao cancelamento (FR-5, H3, D3).</summary>
        public bool CancelMenu()
        {
            if (Prompt != NpcPrompt.Menu || !Send(new NPC_MENU_CHOICE(_npcId, NPC_MENU_CHOICE.Cancel))) return false;
            Close();
            return true;
        }

        public bool AnswerNumber(int value) => false; // T3.7
        public bool AnswerText(string value) => false; // T3.7
        public void Tick(double now) { } // T3.8

        internal void Register(Subscriptions subscriptions)
        {
            subscriptions.Add(_onText);
            subscriptions.Add(_onNext);
            subscriptions.Add(_onClear);
            subscriptions.Add(_onClose);
            subscriptions.Add(_onMenu);
        }

        /// <summary>Fim da conversa: solta a trava e limpa a caixa, o pedido e a ilustração. Não envia nada.</summary>
        internal void Close()
        {
            bool changed = IsOpen || Illustration != null;
            BoxOpen = false;
            ClearText();
            SetPrompt(NpcPrompt.None);
            Illustration = null;
            IllustrationPosition = 0;
            _session.Own.SetLock(ActionLock.NpcDialog, false);
            if (changed) Changed?.Invoke();
        }

        /// <summary><see cref="Close"/> e esquece o fechamento adiado: o script ficou no servidor de mapa deixado (D7).</summary>
        internal void Reset()
        {
            _pendingClose = null;
            Close();
        }

        /// <summary>Envia o <c>0x0146</c> adiado, se houver e já em jogo (H4).</summary>
        internal void FlushPendingClose()
        {
            if (_pendingClose is uint npc && Send(new NPC_CLOSE_REQUEST(npc))) _pendingClose = null;
        }

        // ---- pacotes ----

        void OnText(in NPC_DIALOG_TEXT p)
        {
            _npcId = p.NpcId;
            string line = p.Text.Replace("\r\n", "\n").Replace('\r', '\n');
            Text = _hasText ? Text + "\n" + line : line;
            _hasText = true;
            BoxOpen = true;
            Opened();
        }

        void OnNext(in NPC_DIALOG_NEXT p)
        {
            _npcId = p.NpcId;
            SetPrompt(NpcPrompt.Next);
            Opened();
        }

        void OnClear(in NPC_DIALOG_CLEAR p)
        {
            _npcId = p.NpcId;
            if (!BoxOpen) return;
            ClearText();
            Changed?.Invoke();
        }

        void OnClose(in NPC_DIALOG_CLOSE p)
        {
            _npcId = p.NpcId;
            if (BoxOpen)
            {
                SetPrompt(NpcPrompt.Close);
                Opened();
                return;
            }
            // Sem caixa, o script espera o 0x0146 mesmo assim (H4, D2). Fora do jogo, fica para o FlushPendingClose.
            Close();
            _pendingClose = p.NpcId;
            FlushPendingClose();
        }

        void OnMenu(in NPC_DIALOG_MENU p)
        {
            _npcId = p.NpcId;
            // As vazias não contam no número que o servidor espera (H5).
            var options = p.Options.Split(new[] { ':' }, StringSplitOptions.RemoveEmptyEntries);
            if (options.Length > MaxOptions) Array.Resize(ref options, MaxOptions);
            SetPrompt(NpcPrompt.Menu);
            _options = options;
            // Menu sem nenhuma opção é cancelado na hora; se o envio não sai, fica o pedido para o jogador cancelar.
            if (options.Length == 0 && CancelMenu()) return;
            Opened();
        }

        // ---- estado ----

        // A conversa está (ou continua) aberta: trava o personagem, na primeira vez, e avisa a vista.
        void Opened()
        {
            _session.Own.SetLock(ActionLock.NpcDialog, true);
            Changed?.Invoke();
        }

        // Um pedido foi respondido. Sem caixa nem pedido não há o que esperar na tela: a conversa acaba, e o próximo pacote a
        // reabre (D18). As respostas de número e de texto (T3.7) também passam por aqui.
        void Answered()
        {
            if (!BoxOpen)
            {
                Close();
                return;
            }
            SetPrompt(NpcPrompt.None);
            Changed?.Invoke();
        }

        void SetPrompt(NpcPrompt prompt)
        {
            Prompt = prompt;
            _options = Array.Empty<string>();
        }

        void ClearText()
        {
            Text = "";
            _hasText = false;
        }

        bool Send<T>(in T packet) where T : struct, Uninarok.Networking.Core.Transport.IOutgoingPacket =>
            _flow.State == FlowState.InGame && _client.Send(packet);
    }
}

using UnityEngine;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-1; PLAN-0022 4.6. Peças de imagem do chat, vindas de texture/유저인터페이스/basic_interface/ do cliente
    // original. Gerado por RoChatSkinImporter (Data/UI/ChatSkin.asset), nunca editado à mão. Peça nula: vale o estilo do
    // Chat.uss.
    public sealed class ChatSkin : ScriptableObject
    {
        // Moldura da janela de chat (chatwin1_*): laterais, miolo e divisória.
        public Sprite WindowLeft;
        public Sprite WindowMid;
        public Sprite WindowRight;
        public Sprite WindowLine;

        // Fundo da janela de criação de sala (chatwin0_bg), com os rótulos Título, Limite, Tipo e Senha já desenhados.
        public Sprite RoomCreateBackground;

        // Tira com as duas abas e o texto embutido (chat_tab_0 e chat_tab_1): primeira ou segunda aba selecionada.
        public Sprite TabsFirstActive;
        public Sprite TabsSecondActive;

        // Barra dos campos de destinatário e mensagem (dialog_bg, dialog_bg2 é a variante azul).
        public Sprite InputBar;
        public Sprite InputBarBlue;
        public Sprite InputLeft;
        public Sprite InputMid;
        public Sprite InputRight;
        public Sprite InputResize;

        // Botão estreito da barra (dialog_btn0 a 2): normal, hover e pressionado.
        public Sprite BarButtonNormal;
        public Sprite BarButtonOver;
        public Sprite BarButtonPressed;

        // Marca do histórico de mensagens (dialog_his).
        public Sprite HistoryMark;

        // Ícone do modo de campo sempre focado (chatmode_on e chatmode_off).
        public Sprite ChatModeOn;
        public Sprite ChatModeOff;
    }
}

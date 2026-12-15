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

        // Três pontos entre o destinatário e a mensagem, o botão dos destinatários (dialog_btn0 a 2): normal, hover e
        // pressionado.
        public Sprite RecipientButtonNormal;
        public Sprite RecipientButtonOver;
        public Sprite RecipientButtonPressed;

        // Marca do histórico de mensagens (dialog_his).
        public Sprite HistoryMark;

        // SPEC-0022 FR-38. Ícone do modo de digitação (chatmode_on e chatmode_off).
        public Sprite ChatModeOn;
        public Sprite ChatModeOff;

        // FR-5 e FR-35. Botões redondos à direita da mensagem (dialbtn_his/his0 e dialbtn_opt/opt0): normal e realçado.
        public Sprite HistoryButtonNormal;
        public Sprite HistoryButtonOver;
        public Sprite OptionsButtonNormal;
        public Sprite OptionsButtonOver;

        // FR-38. Engrenagem (battle_option2_a e _b): normal e realçada.
        public Sprite GearNormal;
        public Sprite GearOver;

        // FR-38. Cadeado fechado (lock_dragwnd) e aberto (unlock_dragwnd).
        public Sprite LockClosed;
        public Sprite LockOpen;
    }
}

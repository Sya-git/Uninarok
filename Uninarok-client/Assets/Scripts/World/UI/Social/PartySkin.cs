using System;
using UnityEngine;

namespace Uninarok.World.UI.Social
{
    // Ícones de uma classe: vivo e morto (PLAN-0031 4.8).
    [Serializable]
    public struct PartyJobArt
    {
        public int Id;
        public Sprite Alive;
        public Sprite Dead;
    }

    // SPEC-0031 FR-1; PLAN-0031 4.8. Peças de imagem da janela de grupo e amigos, vindas de
    // texture/유저인터페이스/basic_interface/ do cliente original. Gerado por RoPartySkinImporter
    // (Data/UI/PartySkin.asset), nunca editado à mão. Peça nula: vale o estilo do Party.uss. Título, fechar e minimizar
    // vêm do UiSkin.
    public sealed class PartySkin : ScriptableObject
    {
        // Marcas das linhas: líder do grupo, online e offline (grp_*).
        public Sprite LeaderMark;
        public Sprite OnlineMark;
        public Sprite OfflineMark;

        // Cadeado fechado (lock_dragwnd) e aberto (unlock_dragwnd).
        public Sprite LockClosed;
        public Sprite LockOpen;

        // Abas do rodapé, com o texto embutido: não selecionada e selecionada.
        public Sprite PartyTabOff;
        public Sprite PartyTabOn;
        public Sprite FriendTabOff;
        public Sprite FriendTabOn;

        // Botões de ação (mesbtn_*): normal, hover e pressionado.
        public Sprite CreateNormal;
        public Sprite CreateOver;
        public Sprite CreatePressed;
        public Sprite InviteNormal;
        public Sprite InviteOver;
        public Sprite InvitePressed;
        public Sprite OptionsNormal;
        public Sprite OptionsOver;
        public Sprite OptionsPressed;
        public Sprite LeaveNormal;
        public Sprite LeaveOver;
        public Sprite LeavePressed;

        // Esqueleto da tabela nova (PLAN-0031 4.8), preenchido na T10.2.
        public PartyJobArt[] Jobs;
        public Sprite Crown;
        public Sprite BadgeMe;
        public Sprite BadgeOn;
        public Sprite BadgeOff;
        public Sprite FriendArtTop;
        public Sprite FriendArtBottom;
        public Sprite MiniBackground;

        public bool TryGetJob(int job, out PartyJobArt art) => throw new NotImplementedException();
    }
}

using System;
using System.Collections.Generic;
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

    // Estados de um botão da barra (mesbtn_*). Disabled é nulo quando o cliente não tem a arte.
    [Serializable]
    public struct PartyButtonArt
    {
        public Sprite Normal;
        public Sprite Over;
        public Sprite Pressed;
        public Sprite Disabled;
    }

    // SPEC-0031 FR-1, FR-18, FR-19, FR-21, FR-22; PLAN-0031 4.8. Peças de imagem da janela de grupo e amigos, vindas de
    // texture/유저인터페이스/ do cliente original. Gerado por RoPartySkinImporter (Data/UI/PartySkin.asset), nunca editado
    // à mão. Peça nula: vale o estilo do Party.uss. O ícone do título, o rodapé e as imagens de fechar e minimizar vêm do UiSkin.
    public sealed class PartySkin : ScriptableObject
    {
        // Ícones por classe (renewalparty/icon_jobs_*), só das classes que o cliente tem.
        public PartyJobArt[] Jobs;

        // Coroa do líder e selos da linha de membro.
        public Sprite Crown;
        public Sprite BadgeMe;
        public Sprite BadgeOn;
        public Sprite BadgeOff;

        // Porings do fundo da aba de amigos e fundo da mini-janela.
        public Sprite FriendArtTop;
        public Sprite FriendArtBottom;
        public Sprite MiniBackground;

        // Título azul (titlebar_*, 17 px) e fundo da barra de botões (btnbar_*, 21 px); PLAN-0031 4.12.
        public Sprite TitleLeft;
        public Sprite TitleMid;
        public Sprite TitleRight;
        public Sprite BarLeft;
        public Sprite BarMid;
        public Sprite BarRight;

        // Fundo vazio da barra de botões: coluna de 1 x 20 do fundo de mesbtn_01, sem ícone nem divisória, esticada na
        // horizontal à direita do último botão (sub-sprite do próprio asset; PLAN-0031 4.13, D18). Nulo: vale a cor lisa do USS.
        public Sprite BarFill;

        // Barra de botões (PLAN-0031 4.5).
        public PartyButtonArt Agency;       // mesbtn_partymaster_01
        public PartyButtonArt Leaf;         // mesbtn_01
        public PartyButtonArt PrivateChat;  // mesbtn_02
        public PartyButtonArt Help;         // mesbtn_03
        public PartyButtonArt Config;       // mesbtn_04
        public PartyButtonArt Delete;       // mesbtn_05
        public PartyButtonArt LockClosed;   // mesbtn_06
        public PartyButtonArt LockOpen;     // mesbtn_07
        public PartyButtonArt Leave;        // mesbtn_09
        public PartyButtonArt Invite;       // mesbtn_010
        public PartyButtonArt Sort;         // mesbtn_011

        Dictionary<int, PartyJobArt> _jobs;
        PartyJobArt[] _indexed;   // o importador troca o array: o dicionário é refeito

        // O título azul e os botões em texto das janelas de grupo; sem as três peças (ou sem skin), nulo e a janela fica como
        // as outras (PLAN-0031 4.12).
        public static Uninarok.UI.UiTitleStyle TitleStyleOf(PartySkin skin)
        {
            if (skin == null || skin.TitleLeft == null || skin.TitleMid == null || skin.TitleRight == null) return null;
            return new Uninarok.UI.UiTitleStyle(skin.TitleLeft, skin.TitleMid, skin.TitleRight, true);
        }

        public bool TryGetJob(int job, out PartyJobArt art)
        {
            if (_jobs == null || _indexed != Jobs)
            {
                _indexed = Jobs;
                _jobs = new Dictionary<int, PartyJobArt>();
                if (Jobs != null)
                    foreach (PartyJobArt entry in Jobs) _jobs[entry.Id] = entry;
            }

            return _jobs.TryGetValue(job, out art);
        }
    }
}

using System;
using UnityEngine;
using Uninarok.Audio;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-5, FR-9, FR-11, FR-14, FR-29; PLAN-0022 4.6. Ajustes do chat (Assets/Data/UI/ChatSettings.asset).
    public sealed class ChatSettings : ScriptableObject
    {
        internal static readonly float[] DefaultHeights = { 128f, 240f, 352f };

        internal const float DefaultAnnouncementSeconds = 5f;

        internal const float DefaultBalloonSeconds = 5f;

        // FR-5: as três alturas do histórico, em unidades de painel; a primeira é a inicial.
        public float[] Heights = (float[])DefaultHeights.Clone();
        [Min(0f)] public float AnnouncementSeconds = DefaultAnnouncementSeconds;
        [Min(0f)] public float BalloonSeconds = DefaultBalloonSeconds;
        // FR-11, FR-37: sussurro de quem não tem janela e entrada em sala.
        public SoundCue ButtonSound;
        // FR-29: falas sorteadas ao usar Piada Congelante e Escândalo; vazias, o personagem não diz nada.
        public string[] FrostJokeLines = Array.Empty<string>();
        public string[] ScreamLines = Array.Empty<string>();
    }
}

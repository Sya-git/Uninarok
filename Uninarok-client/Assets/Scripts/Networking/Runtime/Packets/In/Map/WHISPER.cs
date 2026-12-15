using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x09DE (ZC_WHISPER), variável. Sussurro recebido (SPEC-0022 FR-10).
    /// Pacote frio: aloca os textos.
    /// </summary>
    [InPacket(PacketIds.WHISPER, Size)]
    public readonly struct WHISPER
    {
        public const int Size = -1;
        const int NameBytes = 24;

        /// <summary>ID do personagem de quem sussurra; 0 quando o remetente não é um jogador conectado.</summary>
        public readonly uint CharId;
        public readonly string Name;
        public readonly bool IsAdmin;
        public readonly string Text;

        public WHISPER(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            CharId = r.ReadUInt32();
            Name = WireText.ReadString(r.ReadSpan(NameBytes));
            IsAdmin = r.ReadByte() != 0;
            Text = WireText.ReadString(r.ReadSpan(r.Remaining));
            r.EnsureConsumed();
        }
    }
}

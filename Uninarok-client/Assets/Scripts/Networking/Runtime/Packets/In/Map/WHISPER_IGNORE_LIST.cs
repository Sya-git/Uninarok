using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para cliente, 0x00D4 (ZC_WHISPER_LIST), variável. Nomes bloqueados, resposta a
    /// <c>WHISPER_IGNORE_LIST_REQUEST</c> (SPEC-0022 FR-12). Pacote frio: aloca o array e os nomes.
    /// </summary>
    [InPacket(PacketIds.WHISPER_IGNORE_LIST, Size)]
    public readonly struct WHISPER_IGNORE_LIST
    {
        public const int Size = -1;
        const int NameBytes = 24;

        public readonly string[] Names;

        public WHISPER_IGNORE_LIST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            if (r.Remaining % NameBytes != 0)
                throw new PacketFormatException($"WHISPER_IGNORE_LIST of {r.Remaining} byte(s) is not a multiple of {NameBytes}");
            Names = new string[r.Remaining / NameBytes];
            for (int i = 0; i < Names.Length; i++) Names[i] = WireText.ReadString(r.ReadSpan(NameBytes));
            r.EnsureConsumed();
        }
    }
}

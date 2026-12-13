using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para cliente, 0x01B3, 67 bytes. Mostra ou esconde (posição 255) uma ilustração (SPEC-0028 plan 4.1). Pacote frio: aloca o nome.</summary>
    [InPacket(PacketIds.NPC_ILLUSTRATION, Size)]
    public readonly struct NPC_ILLUSTRATION
    {
        public const int Size = 67;
        private const int ImageBytes = 64;

        public readonly string Image;
        public readonly byte Position;

        public NPC_ILLUSTRATION(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Image = WireText.ReadString(r.ReadSpan(ImageBytes));
            Position = r.ReadByte();
            r.EnsureConsumed();
        }
    }
}

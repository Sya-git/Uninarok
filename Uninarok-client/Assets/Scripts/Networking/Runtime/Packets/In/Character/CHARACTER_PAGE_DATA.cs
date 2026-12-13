using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;

namespace Uninarok.Networking.Packets.In.Character
{
    /// <summary>Servidor de personagem para cliente, 0x0B72, tamanho variável. Página de registros de personagem (SPEC-0023 plan 4.2). Pacote frio: aloca o array de registros na decodificação. Página vazia resulta em array vazio.</summary>
    [InPacket(PacketIds.CHARACTER_PAGE_DATA, Size)]
    public readonly struct CHARACTER_PAGE_DATA
    {
        public const int Size = -1;

        public readonly CharInfo[] Characters;

        public CHARACTER_PAGE_DATA(ReadOnlySpan<byte> payload)
        {
            if (payload.Length % CharInfo.WireSize != 0)
                throw new PacketFormatException(
                    $"CHARACTER_PAGE_DATA record list of {payload.Length} byte(s) is not a multiple of {CharInfo.WireSize}");

            var r = new PacketReader(payload);
            int count = payload.Length / CharInfo.WireSize;
            if (count == 0)
            {
                Characters = Array.Empty<CharInfo>();
            }
            else
            {
                var list = new CharInfo[count];
                for (int i = 0; i < count; i++) list[i] = CharInfo.Read(ref r);
                Characters = list;
            }
            r.EnsureConsumed();
        }
    }
}

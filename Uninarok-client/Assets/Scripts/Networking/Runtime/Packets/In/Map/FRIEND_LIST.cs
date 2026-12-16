using System;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0201 (ZC_FRIENDS_LIST), variável.
    /// Lista completa de amigos, uma entrada de 32 bytes por amigo (SPEC-0031 FR-8). Pacote frio: aloca o array e as
    /// strings. Um resto que não fecha uma entrada é ignorado com aviso (plano 4.1).
    /// </summary>
    [InPacket(PacketIds.FRIEND_LIST, Size)]
    public readonly struct FRIEND_LIST
    {
        public const int Size = -1;
        public const int RecordSize = 32;
        private const int NameBytes = 24;

        public readonly struct Friend
        {
            public readonly uint AccountId, CharId;
            public readonly string Name;

            internal Friend(ref PacketReader r)
            {
                AccountId = r.ReadUInt32();
                CharId = r.ReadUInt32();
                Name = WireText.ReadString(r.ReadSpan(NameBytes));
            }
        }

        public readonly Friend[] Friends;

        public FRIEND_LIST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Friends = new Friend[r.Remaining / RecordSize];
            for (int i = 0; i < Friends.Length; i++) Friends[i] = new Friend(ref r);
            if (r.Remaining != 0)
            {
                NetLog.Warn($"FRIEND_LIST: {r.Remaining} byte(s) finais ignorados (entrada de {RecordSize} bytes)");
                r.Skip(r.Remaining);
            }
            r.EnsureConsumed();
        }
    }
}

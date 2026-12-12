using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Data;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>Cliente para o servidor de mapa, 0x0B21 (CZ_SHORTCUT_KEY_CHANGE2), 13 bytes. Esboço (T1.1): corpo a implementar na T1.2.</summary>
    public readonly struct HOTKEY_CHANGE : IOutgoingPacket
    {
        public const int Size = 13;

        public HOTKEY_CHANGE(ushort tab, ushort index, in HotkeyEntry entry)
        {
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
        }
    }
}

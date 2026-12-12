using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x0B21 (CZ_SHORTCUT_KEY_CHANGE2), 13 bytes. Grava um slot (SPEC-0020 FR-6, plan H2).
    /// O servidor grava em <c>index + tab * 38</c> e só confere o total: quem envia garante tab 0..1 e index 0..37.
    /// </summary>
    [OutPacket(PacketIds.HOTKEY_CHANGE, Size)]
    public readonly struct HOTKEY_CHANGE : IOutgoingPacket
    {
        public const int Size = 13;

        public readonly ushort Tab;
        public readonly ushort Index;
        public readonly HotkeyEntry Entry;

        public HOTKEY_CHANGE(ushort tab, ushort index, in HotkeyEntry entry)
        {
            Tab = tab;
            Index = index;
            Entry = entry;
        }

        public int WireSize => Size;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.HOTKEY_CHANGE);
            w.WriteUInt16(Tab);
            w.WriteUInt16(Index);
            w.WriteByte(Entry.Type);
            w.WriteUInt32(Entry.Id);
            w.WriteInt16(Entry.Count);
        }
    }
}

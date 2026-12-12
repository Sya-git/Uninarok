using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Data;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x0B20 (ZC_SHORTCUT_KEY_LIST), 271 bytes. Uma aba de 38 atalhos (SPEC-0020 FR-6,
    /// plan H1). Pacote frio: aloca o array.
    /// </summary>
    [InPacket(PacketIds.HOTKEY_LIST, Size)]
    public readonly struct HOTKEY_LIST
    {
        public const int Size = 271, Entries = 38;

        /// <summary>Rotação; lido e ignorado.</summary>
        public readonly byte Rotate;
        /// <summary>Aba, como veio do servidor; quem consome valida a faixa.</summary>
        public readonly ushort Tab;
        public readonly HotkeyEntry[] Hotkeys;

        public HOTKEY_LIST(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Rotate = r.ReadByte();
            Tab = r.ReadUInt16();
            Hotkeys = new HotkeyEntry[Entries];
            for (int i = 0; i < Hotkeys.Length; i++)
                Hotkeys[i] = new HotkeyEntry(r.ReadByte(), r.ReadUInt32(), r.ReadInt16());
            r.EnsureConsumed();
        }
    }
}

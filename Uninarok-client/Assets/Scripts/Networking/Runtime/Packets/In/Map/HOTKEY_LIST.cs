using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Data;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x0B20 (ZC_SHORTCUT_KEY_LIST), 271 bytes. Esboço (T1.1): corpo a implementar na T1.2.</summary>
    public readonly struct HOTKEY_LIST
    {
        public const int Size = 271, Entries = 38;

        /// <summary>Rotação; lido e ignorado.</summary>
        public readonly byte Rotate;
        public readonly ushort Tab;
        public readonly HotkeyEntry[] Hotkeys;

        public HOTKEY_LIST(ReadOnlySpan<byte> payload)
        {
            Rotate = default;
            Tab = default;
            Hotkeys = default;
        }
    }
}

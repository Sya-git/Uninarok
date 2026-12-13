using Unity.Collections;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.Out.Character
{
    /// <summary>Campo de PIN no fio: exatamente 4 bytes, sem terminador NUL (por isso não usa WireText).</summary>
    internal static class PinWire
    {
        private const int WireBytes = 4;

        public static void Write(ref PacketWriter w, in FixedString32Bytes pin)
        {
            for (int i = 0; i < WireBytes; i++)
                w.WriteByte(i < pin.Length ? pin[i] : (byte)0);
        }
    }
}

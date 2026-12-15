using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x0096 (CZ_WHISPER), variável. Sussurro a um nome (SPEC-0022 FR-10).
    /// Pacote frio: guarda os textos.
    /// </summary>
    [OutPacket(PacketIds.WHISPER_SEND, Size)]
    public readonly struct WHISPER_SEND : IOutgoingPacket
    {
        public const int Size = -1;
        /// <summary>O maior texto, como o da fala pública (o Hercules recusa a partir de 256 com o NUL).</summary>
        public const int MaxText = 254;
        const int NameBytes = 24;

        readonly string _name, _text;

        /// <param name="name">Cortado em 23 bytes, em Windows-1252.</param>
        /// <param name="text">Escrito em Windows-1252 (fora dele vira '?'); cortado em <see cref="MaxText"/>.</param>
        public WHISPER_SEND(string name, string text)
        {
            _name = name;
            _text = text.Length > MaxText ? text.Substring(0, MaxText) : text;
        }

        public string Name => _name;
        public string Text => _text;

        public int WireSize => 4 + NameBytes + _text.Length + 1;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.WHISPER_SEND);
            w.WriteUInt16((ushort)WireSize);
            WireText.WriteString(ref w, NameBytes, _name);
            WireText.WriteString(ref w, _text.Length + 1, _text);
        }
    }
}

using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Core.Wire;
using Uninarok.Networking.Text;

namespace Uninarok.Networking.Packets.Out.Map
{
    /// <summary>
    /// Cliente para o servidor de mapa, 0x0108 (CZ_REQUEST_CHAT_PARTY), variável.
    /// Fala no canal do grupo; o texto vai como <c>nome : texto</c> (SPEC-0031 FR-12).
    /// Pacote frio: guarda o texto.
    /// </summary>
    [OutPacket(PacketIds.PARTY_SAY, Size)]
    public readonly struct PARTY_SAY : IOutgoingPacket
    {
        public const int Size = -1;
        /// <summary>Maior texto que o Hercules aceita, como no <see cref="GLOBAL_CHAT"/>.</summary>
        public const int MaxText = GLOBAL_CHAT.MaxText;

        readonly string _text;

        /// <param name="text">Escrito em Windows-1252 (fora dele vira '?'); a linha é cortada em <see cref="MaxText"/>.</param>
        public PARTY_SAY(string name, string text)
        {
            text = name + " : " + text;
            _text = text.Length > MaxText ? text.Substring(0, MaxText) : text;
        }

        public string Text => _text;

        public int WireSize => 4 + _text.Length + 1;

        public void Serialize(Span<byte> destination)
        {
            var w = new PacketWriter(destination);
            w.WriteUInt16(PacketIds.PARTY_SAY);
            w.WriteUInt16((ushort)WireSize);
            WireText.WriteString(ref w, WireSize - 4, _text);
        }
    }
}

using System;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x00BD, 44 bytes. Atributos e valores de combate na entrada (SPEC-0027 FR-8, FR-9).</summary>
    public readonly struct STATUS_INITIAL
    {
        public readonly short Points;
        public readonly byte Str;
        public readonly byte StrCost;
        public readonly byte Agi;
        public readonly byte AgiCost;
        public readonly byte Vit;
        public readonly byte VitCost;
        public readonly byte Int;
        public readonly byte IntCost;
        public readonly byte Dex;
        public readonly byte DexCost;
        public readonly byte Luk;
        public readonly byte LukCost;
        public readonly ushort Atk;
        public readonly ushort Atk2;
        public readonly ushort Matk;
        public readonly ushort Matk2;
        public readonly ushort Def;
        public readonly ushort Def2;
        public readonly ushort Mdef;
        public readonly ushort Mdef2;
        public readonly ushort Hit;
        public readonly ushort Flee;
        public readonly ushort Flee2;
        public readonly ushort Crit;
        public readonly ushort Aspd;

        public STATUS_INITIAL(ReadOnlySpan<byte> payload) => throw new NotImplementedException();
    }
}

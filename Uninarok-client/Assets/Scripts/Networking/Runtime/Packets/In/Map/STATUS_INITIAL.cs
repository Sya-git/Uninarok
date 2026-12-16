using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Servidor de mapa para o cliente, 0x00BD, 44 bytes. Atributos e valores de combate na entrada (SPEC-0027 FR-8, FR-9).</summary>
    [InPacket(PacketIds.STATUS_INITIAL, Size)]
    public readonly struct STATUS_INITIAL
    {
        public const int Size = 44;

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

        public STATUS_INITIAL(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            Points = r.ReadInt16();
            Str = r.ReadByte();
            StrCost = r.ReadByte();
            Agi = r.ReadByte();
            AgiCost = r.ReadByte();
            Vit = r.ReadByte();
            VitCost = r.ReadByte();
            Int = r.ReadByte();
            IntCost = r.ReadByte();
            Dex = r.ReadByte();
            DexCost = r.ReadByte();
            Luk = r.ReadByte();
            LukCost = r.ReadByte();
            Atk = r.ReadUInt16();
            Atk2 = r.ReadUInt16();
            Matk = r.ReadUInt16();
            Matk2 = r.ReadUInt16();
            Def = r.ReadUInt16();
            Def2 = r.ReadUInt16();
            Mdef = r.ReadUInt16();
            Mdef2 = r.ReadUInt16();
            Hit = r.ReadUInt16();
            Flee = r.ReadUInt16();
            Flee2 = r.ReadUInt16();
            Crit = r.ReadUInt16();
            Aspd = r.ReadUInt16();
            r.Skip(2); // plusASPD, sempre 0
            r.EnsureConsumed();
        }
    }
}

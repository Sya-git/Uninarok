// STUB de T1.1 (SPEC-0015): estes tipos existem só para o assembly de teste compilar. Sem [InPacket]/[OutPacket], sem doc.
// T1.2 substitui cada um por seu arquivo em Packets/In/Map ou Packets/Out/Map e apaga este arquivo.
using System;
using Uninarok.Networking.Core.Transport;

namespace Uninarok.Networking.Packets.In.Map
{
    public readonly struct SKILL_LIST
    {
        public const int Size = -1;
        public const int RecordSize = 37;
        public readonly struct Entry { public readonly ushort Id; public readonly int Inf; public readonly ushort Level, Sp, Range; public readonly string Name; public readonly byte UpFlag; }
        public readonly Entry[] Skills;
        public SKILL_LIST(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_ADD
    {
        public const int Size = 39;
        public readonly ushort Id; public readonly int Inf; public readonly ushort Level, Sp, Range; public readonly string Name; public readonly byte UpFlag;
        public SKILL_ADD(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_UPDATE
    {
        public const int Size = 15;
        public readonly ushort Id; public readonly int Inf; public readonly ushort Level, Sp, Range; public readonly byte UpFlag;
        public SKILL_UPDATE(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_LEVEL_UP
    {
        public const int Size = 11;
        public readonly ushort Id, Level, Sp, Range; public readonly byte UpFlag;
        public SKILL_LEVEL_UP(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_REMOVE
    {
        public const int Size = 4;
        public readonly ushort Id;
        public SKILL_REMOVE(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_CAST
    {
        public const int Size = 29;
        public readonly uint SourceId, TargetId; public readonly ushort X, Y, SkillId; public readonly uint Element, DelayMs; public readonly byte Disposable; public readonly uint AttackMt;
        public SKILL_CAST(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_CAST_CANCEL
    {
        public const int Size = 6;
        public readonly uint UnitId;
        public SKILL_CAST_CANCEL(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_DAMAGE
    {
        public const int Size = 33;
        public readonly ushort SkillId; public readonly uint SourceId, TargetId, Tick; public readonly int AttackMt, AttackedMt, Damage; public readonly short Level, Count; public readonly byte Action;
        public SKILL_DAMAGE(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_NO_DAMAGE
    {
        public const int Size = 17;
        public readonly ushort SkillId; public readonly int Level; public readonly uint TargetId, SourceId; public readonly byte Result;
        public SKILL_NO_DAMAGE(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_GROUND
    {
        public const int Size = 18;
        public readonly ushort SkillId; public readonly uint SourceId; public readonly short Level, X, Y; public readonly uint Tick;
        public SKILL_GROUND(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_UNIT_ENTRY
    {
        /// <summary>Total que o Hercules 20220406 envia; o ID de pacote é de tamanho variável (-1).</summary>
        public const int Size = -1;
        public const int PayloadSize = 19;
        public readonly uint UnitId, CreatorId; public readonly short X, Y; public readonly int Job; public readonly sbyte Radius; public readonly byte IsVisible, Level;
        public SKILL_UNIT_ENTRY(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_UNIT_REMOVE
    {
        public const int Size = 6;
        public readonly uint UnitId;
        public SKILL_UNIT_REMOVE(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_REFUSED
    {
        public const int Size = 14;
        public readonly ushort SkillId; public readonly int BType, ItemId; public readonly byte Flag, Cause;
        public SKILL_REFUSED(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct SKILL_COOLDOWN
    {
        public const int Size = 8;
        public readonly ushort SkillId; public readonly uint DelayMs;
        public SKILL_COOLDOWN(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct STATUS_CHANGE
    {
        public const int Size = 29;
        public readonly ushort Index; public readonly uint UnitId; public readonly byte State; public readonly uint Total, Left; public readonly int Val1, Val2, Val3;
        public STATUS_CHANGE(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct UNIT_SNAP
    {
        public const int Size = 10;
        public readonly uint UnitId; public readonly ushort X, Y;
        public UNIT_SNAP(ReadOnlySpan<byte> payload) => throw new NotImplementedException("stub de T1.1");
    }
}

namespace Uninarok.Networking.Packets.Out.Map
{
    public readonly struct USE_SKILL_TO_ID : IOutgoingPacket
    {
        public const int Size = 10;
        public USE_SKILL_TO_ID(ushort level, ushort skillId, uint targetId) { }
        public int WireSize => Size;
        public void Serialize(Span<byte> destination) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct USE_SKILL_TO_POS : IOutgoingPacket
    {
        public const int Size = 10;
        public USE_SKILL_TO_POS(ushort level, ushort skillId, ushort x, ushort y) { }
        public int WireSize => Size;
        public void Serialize(Span<byte> destination) => throw new NotImplementedException("stub de T1.1");
    }

    public readonly struct UPGRADE_SKILL : IOutgoingPacket
    {
        public const int Size = 4;
        public UPGRADE_SKILL(ushort skillId) { }
        public int WireSize => Size;
        public void Serialize(Span<byte> destination) => throw new NotImplementedException("stub de T1.1");
    }
}

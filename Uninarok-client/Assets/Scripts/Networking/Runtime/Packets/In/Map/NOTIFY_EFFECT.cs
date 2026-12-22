using System;
using Uninarok.Networking.Core.Protocol;
using Uninarok.Networking.Core.Wire;

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>
    /// Servidor de mapa para o cliente, 0x01F3 (<c>ZC_NOTIFY_EFFECT</c>, <c>clif_specialeffect</c>), 10 bytes. Pede um efeito
    /// visual numa unidade. O cliente só o usa para o clima do próprio personagem (SPEC-0006 FR-18, plan D34).
    /// </summary>
    [InPacket(PacketIds.NOTIFY_EFFECT, Size)]
    public readonly struct NOTIFY_EFFECT
    {
        public const int Size = 10;

        public readonly uint UnitId;
        /// <summary>ID do efeito (<c>doc/effect_list.txt</c> do Hercules).</summary>
        public readonly int EffectId;

        public NOTIFY_EFFECT(ReadOnlySpan<byte> payload)
        {
            var r = new PacketReader(payload);
            UnitId = r.ReadUInt32();
            EffectId = r.ReadInt32();
            r.EnsureConsumed();
        }
    }
}

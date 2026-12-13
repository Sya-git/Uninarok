using Unity.Collections;

namespace Uninarok.Networking.Flow
{
    /// <summary>De onde veio o motivo estruturado de uma falha (SPEC-0023 FR-4, FR-18; plan 4.3).</summary>
    public enum ReasonSource : byte { None, LoginRefusal, ServerNotice, CharacterRefusal }

    /// <summary>Motivo enviado pelo servidor para uma falha ou queda (SPEC-0023 plan 4.3).</summary>
    public readonly struct ServerReason
    {
        public readonly ReasonSource Source;
        public readonly int Code;

        /// <summary>Só em bloqueio até uma data.</summary>
        public readonly FixedString64Bytes Date;

        public ServerReason(ReasonSource source, int code, in FixedString64Bytes date = default)
        {
            Source = source;
            Code = code;
            Date = date;
        }
    }
}

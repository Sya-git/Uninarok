namespace Uninarok.Networking.Flow
{
    /// <summary>The reason the flow failed: a code and a human-readable message.</summary>
    public readonly struct FlowFailure
    {
        public readonly FailureCode Code;
        public readonly string Message;

        /// <summary>Motivo estruturado do servidor (SPEC-0023 plan 4.3).</summary>
        public ServerReason Reason { get; }

        public FlowFailure(FailureCode code, string message)
        {
            Code = code;
            Message = message;
            Reason = default;
        }

        public override string ToString() => Message == null ? Code.ToString() : Code + ": " + Message;
    }
}

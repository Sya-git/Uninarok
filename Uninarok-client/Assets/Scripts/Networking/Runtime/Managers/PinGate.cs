namespace Uninarok.Networking.Managers
{
    /// <summary>Passo do portão de PIN da seleção de personagem (SPEC-0023 FR-7, FR-8; plan 4.4).</summary>
    public enum PinGate : byte { Waiting, Enter, Create, Change, Passed }

    /// <summary>Motivo da recusa do último PIN enviado (SPEC-0023 plan 4.4).</summary>
    public enum PinError : byte { None, Wrong, Weak, Duplicated, PersonalNumber, Failed }
}

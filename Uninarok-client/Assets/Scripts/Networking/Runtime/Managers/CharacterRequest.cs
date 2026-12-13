namespace Uninarok.Networking.Managers
{
    /// <summary>Operação da seleção de personagem que espera resposta do servidor (SPEC-0023 plan 4.5).</summary>
    public enum CharacterRequest : byte { None, Delete, CancelDelete, ConfirmDelete, Move }
}

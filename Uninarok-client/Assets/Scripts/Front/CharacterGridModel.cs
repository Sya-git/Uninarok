using System;
using System.Collections.Generic;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;

namespace Uninarok.Front
{
    // SPEC-0023 FR-9, FR-11, FR-12, FR-13; PLAN-0023 4.5 e 4.9. Modelo puro da grade de seleção. Implementação: T4.2.
    public sealed class CharacterGridModel
    {
        internal const int Columns = 5;
        internal const int Rows = 3;
        internal const int SlotsPerPage = Columns * Rows;

        // Slots são índices absolutos (0 = primeira célula da primeira página).
        internal int PageCount => throw new NotImplementedException();
        internal int Page => throw new NotImplementedException();
        internal int SelectedSlot => throw new NotImplementedException();

        // Recebe a lista do servidor; mantém o slot selecionado ao recarregar.
        internal void Load(in CharacterSlots slots, IReadOnlyList<CharInfo> characters) => throw new NotImplementedException();

        internal bool IsLocked(int slot) => throw new NotImplementedException();
        internal bool IsOccupied(int slot) => throw new NotImplementedException();
        internal bool TryGetCharacter(int slot, out CharInfo character) => throw new NotImplementedException();

        // Slot selecionado vazio e destrancado.
        internal bool CanCreate => throw new NotImplementedException();

        internal void Select(int slot) => throw new NotImplementedException();
        internal void MoveSelection(int columns, int rows) => throw new NotImplementedException();
        internal void ChangePage(int delta) => throw new NotImplementedException();
        internal bool SelectById(int charId) => throw new NotImplementedException();

        // Modo de troca de slot.
        internal bool CanSwap => throw new NotImplementedException();
        internal bool IsSwapping => throw new NotImplementedException();
        internal int SwapSource => throw new NotImplementedException();
        internal bool BeginSwap() => throw new NotImplementedException();
        internal void CancelSwap() => throw new NotImplementedException();
        internal bool CanSwapWith(int slot) => throw new NotImplementedException();
    }
}

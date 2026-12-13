using System;
using System.Collections.Generic;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;

namespace Uninarok.Front
{
    // SPEC-0023 FR-9, FR-11, FR-12, FR-13; PLAN-0023 4.5 e 4.9. Modelo puro da grade de seleção.
    public sealed class CharacterGridModel
    {
        internal const int Columns = 5;
        internal const int Rows = 3;
        internal const int SlotsPerPage = Columns * Rows;

        // Uma entrada por célula de todas as páginas; só muda de tamanho no Load.
        CharInfo[] _characters = new CharInfo[SlotsPerPage];
        bool[] _occupied = new bool[SlotsPerPage];
        int _usableSlots;
        int _swapSource = -1;

        // Slots são índices absolutos (0 = primeira célula da primeira página).
        internal int PageCount => _occupied.Length / SlotsPerPage;
        internal int Page => SelectedSlot / SlotsPerPage;
        internal int SelectedSlot { get; private set; }

        // Recebe a lista do servidor; mantém o slot selecionado ao recarregar.
        internal void Load(in CharacterSlots slots, IReadOnlyList<CharInfo> characters)
        {
            _usableSlots = slots.CharSlots3;
            int total = Math.Max(_usableSlots, slots.CharSlots + slots.AvailableCharSlots);
            int cells = Math.Max(1, (total + SlotsPerPage - 1) / SlotsPerPage) * SlotsPerPage;

            if (cells != _occupied.Length)
            {
                _characters = new CharInfo[cells];
                _occupied = new bool[cells];
            }
            else
            {
                Array.Clear(_occupied, 0, cells);
            }

            for (int i = 0; i < characters.Count; i++)
            {
                CharInfo character = characters[i];
                if (!IsInside(character.Slot)) continue;

                _characters[character.Slot] = character;
                _occupied[character.Slot] = true;
            }

            if (!IsInside(SelectedSlot)) SelectedSlot = 0;
            // A origem da troca pode não valer mais na lista nova.
            CancelSwap();
        }

        internal bool IsLocked(int slot) => slot < 0 || slot >= _usableSlots;
        internal bool IsOccupied(int slot) => IsInside(slot) && _occupied[slot];

        internal bool TryGetCharacter(int slot, out CharInfo character)
        {
            bool occupied = IsOccupied(slot);
            character = occupied ? _characters[slot] : default;
            return occupied;
        }

        // Slot selecionado vazio e destrancado.
        internal bool CanCreate => !IsLocked(SelectedSlot) && !IsOccupied(SelectedSlot);

        internal void Select(int slot)
        {
            if (IsInside(slot)) SelectedSlot = slot;
        }

        // A grade é contínua entre as páginas: passar da borda segue para o slot seguinte ou anterior.
        internal void MoveSelection(int columns, int rows) => Select(SelectedSlot + columns + rows * Columns);

        internal void ChangePage(int delta) => Select(SelectedSlot + delta * SlotsPerPage);

        internal bool SelectById(int charId)
        {
            for (int slot = 0; slot < _occupied.Length; slot++)
            {
                if (!_occupied[slot] || _characters[slot].CharId != charId) continue;

                SelectedSlot = slot;
                return true;
            }

            return false;
        }

        // Modo de troca de slot.
        internal bool CanSwap => IsOccupied(SelectedSlot) && _characters[SelectedSlot].SlotChangeEnabled != 0;
        internal bool IsSwapping => _swapSource >= 0;
        internal int SwapSource => _swapSource;

        internal bool BeginSwap()
        {
            if (!CanSwap) return false;

            _swapSource = SelectedSlot;
            return true;
        }

        internal void CancelSwap() => _swapSource = -1;

        internal bool CanSwapWith(int slot) => IsSwapping && slot != _swapSource && !IsLocked(slot) && IsInside(slot);

        bool IsInside(int slot) => slot >= 0 && slot < _occupied.Length;
    }
}

using System;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;

namespace Uninarok.Front
{
    internal enum CreationRace : byte { Human, Doram }

    // SPEC-0023 FR-13, FR-14; PLAN-0023 4.11. Modelo puro da criação de personagem. Implementação: T4.8.
    public sealed class CreationModel
    {
        internal const int HumanStyleCount = 23;
        internal const int DoramStyleCount = 6;
        internal const int HairColourCount = 9;

        // Começa em Humano, estilo 1, cor 0 e nome vazio.
        internal CreationModel(byte slot, AccountSex sex) => throw new NotImplementedException();

        internal byte Slot => throw new NotImplementedException();
        internal CreationRace Race => throw new NotImplementedException();
        internal AccountSex Sex => throw new NotImplementedException();
        internal int HairStyle => throw new NotImplementedException();
        internal int HairColour => throw new NotImplementedException();
        internal string Name => throw new NotImplementedException();
        internal int StyleCount => throw new NotImplementedException();
        internal bool IsNameValid => throw new NotImplementedException();

        // Valores fora da faixa são ignorados.
        internal void SetRace(CreationRace race) => throw new NotImplementedException();
        internal void SetSex(AccountSex sex) => throw new NotImplementedException();
        internal void SetHairStyle(int style) => throw new NotImplementedException();
        internal void SetHairColour(int colour) => throw new NotImplementedException();
        internal void SetName(string name) => throw new NotImplementedException();

        // false enquanto o nome for inválido.
        internal bool TryBuildDraft(out CharacterDraft draft) => throw new NotImplementedException();
    }
}

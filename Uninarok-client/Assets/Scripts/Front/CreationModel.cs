using System;
using System.Text;
using Unity.Collections;
using Uninarok.Networking.Data;
using Uninarok.Networking.Flow;

namespace Uninarok.Front
{
    internal enum CreationRace : byte { Human, Doram }

    // SPEC-0023 FR-13, FR-14; PLAN-0023 4.11. Modelo puro da criação de personagem.
    public sealed class CreationModel
    {
        internal const int HumanStyleCount = 23;
        internal const int DoramStyleCount = 6;
        internal const int HairColourCount = 9;

        private const int MinNameBytes = 4;
        private const int MaxNameBytes = 23;   // o campo do fio tem 24, com o NUL

        // Começa em Humano, estilo 1, cor 0 e nome vazio.
        internal CreationModel(byte slot, AccountSex sex)
        {
            Slot = slot;
            Sex = AccountSex.SEX_MALE;
            SetSex(sex);
        }

        internal byte Slot { get; }
        internal CreationRace Race { get; private set; } = CreationRace.Human;
        internal AccountSex Sex { get; private set; }
        internal int HairStyle { get; private set; } = 1;   // número da imagem, a partir de 1
        internal int HairColour { get; private set; }
        internal string Name { get; private set; } = string.Empty;
        internal int StyleCount => Race == CreationRace.Doram ? DoramStyleCount : HumanStyleCount;
        internal bool IsNameValid => IsValidName(Name);
        internal PlayerJob Job => Race == CreationRace.Doram ? PlayerJob.JOB_SUMMONER : PlayerJob.JOB_NOVICE;

        // Valores fora da faixa são ignorados.
        internal void SetRace(CreationRace race)
        {
            if (race != CreationRace.Human && race != CreationRace.Doram) return;
            Race = race;
            if (HairStyle > StyleCount) HairStyle = 1;
        }

        internal void SetSex(AccountSex sex)
        {
            if (sex == AccountSex.SEX_FEMALE || sex == AccountSex.SEX_MALE) Sex = sex;
        }

        internal void SetHairStyle(int style)
        {
            if (style >= 1 && style <= StyleCount) HairStyle = style;
        }

        internal void SetHairColour(int colour)
        {
            if (colour >= 0 && colour < HairColourCount) HairColour = colour;
        }

        internal void SetName(string name) => Name = name ?? string.Empty;

        // false enquanto o nome for inválido.
        internal bool TryBuildDraft(out CharacterDraft draft)
        {
            if (!IsNameValid)
            {
                draft = default;
                return false;
            }

            var name = new FixedString32Bytes(Name);
            draft = new CharacterDraft(in name, Slot, (ushort)HairColour, (ushort)HairStyle, (uint)Job, Sex);
            return true;
        }

        // No fio cada caractere (code point) ocupa 1 byte; além disso, o texto em UTF-8 precisa caber no CharacterDraft.
        private static bool IsValidName(string name)
        {
            int wireBytes = 0;
            for (int i = 0; i < name.Length; i++)
            {
                if (char.IsSurrogatePair(name, i)) i++;
                wireBytes++;
            }

            return wireBytes >= MinNameBytes && wireBytes <= MaxNameBytes
                && Encoding.UTF8.GetByteCount(name) <= FixedString32Bytes.UTF8MaxLengthInBytes;
        }
    }
}

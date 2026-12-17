using UnityEngine;

namespace Uninarok.World.UI.Social
{
    // SPEC-0031 FR-11; PLAN-0031 4.5. A aba, o tamanho e o cadeado da janela de grupo e amigos, lembrados neste computador; a
    // posição é a da base (id "party"). As faixas são conferidas pela PartyView.
    internal sealed class PartyPrefs
    {
        const string TabKey = "Uninarok.party.tab";
        const string ColumnsKey = "Uninarok.party.columns";
        const string RowsKey = "Uninarok.party.rows";
        const string LockedKey = "Uninarok.party.locked";

        public PartyTab Tab
        {
            get => PlayerPrefs.GetInt(TabKey, (int)PartyTab.Party) == (int)PartyTab.Friends ? PartyTab.Friends : PartyTab.Party;
            set => Save(TabKey, (int)value);
        }

        /// <summary>A largura, em passos; 0 sem nada guardado.</summary>
        public int Columns
        {
            get => PlayerPrefs.GetInt(ColumnsKey, 0);
            set => Save(ColumnsKey, value);
        }

        /// <summary>A altura da lista, em linhas; 0 sem nada guardado.</summary>
        public int Rows
        {
            get => PlayerPrefs.GetInt(RowsKey, 0);
            set => Save(RowsKey, value);
        }

        public bool Locked
        {
            get => PlayerPrefs.GetInt(LockedKey, 0) != 0;
            set => Save(LockedKey, value ? 1 : 0);
        }

        // Grava já, como as posições de janela (SPEC-0018): só muda por ação do usuário.
        static void Save(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }
    }

    internal enum PartyTab
    {
        Party = 0,
        Friends = 1,
    }
}

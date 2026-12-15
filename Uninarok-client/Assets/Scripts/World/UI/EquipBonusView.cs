using System;
using UnityEngine.UIElements;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-12 a FR-14; PLAN-0027 4.7. Janela Bônus de Equip, só layout: oito abas e uma lista sempre vazia.
    // Esqueleto para os testes (T6.1); a implementação é da T6.5.
    public sealed class EquipBonusView : IDisposable
    {
        public const string WindowId = "equipment.bonus";
        public const int TabCount = 8;   // Tud, Atb, Bon, Bat, Efe, Raç, Hab, Etc

        public EquipBonusView(UiRoot root, EquipBonusSkin skin, UiSkin uiSkin, StyleSheet style,
            VisualTreeAsset windowTree, IEquipBonusPrefs prefs) => throw new NotImplementedException();

        public UiWindow Window => throw new NotImplementedException();

        /// <summary>0 = Tud; não é lembrada.</summary>
        public int SelectedTab => throw new NotImplementedException();

        public void SelectTab(int tab) => throw new NotImplementedException();

        public void Dispose() => throw new NotImplementedException();
    }
}

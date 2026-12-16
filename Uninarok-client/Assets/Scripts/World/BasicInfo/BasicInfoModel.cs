using System;

namespace Uninarok.World
{
    /// <summary>Estado da janela de informações básicas (SPEC-0025 FR-2, FR-7, FR-9; PLAN-0025 4.1).</summary>
    public sealed class BasicInfoModel
    {
        public BasicInfoModel(IBasicInfoPrefs prefs) => throw new NotImplementedException();

        public bool Compact => throw new NotImplementedException();

        /// <summary>Alterna a forma e grava na hora.</summary>
        public void ToggleCompact() => throw new NotImplementedException();

        public bool MenuOpen => throw new NotImplementedException();

        /// <summary>Alterna o menu e grava na hora.</summary>
        public void ToggleMenu() => throw new NotImplementedException();

        public bool NewItem => throw new NotImplementedException();

        /// <summary>Marca item novo só com o inventário fechado.</summary>
        public void ItemArrived(bool inventoryOpen) => throw new NotImplementedException();

        public void InventorySeen() => throw new NotImplementedException();

        /// <summary>Outro personagem: tira a marca.</summary>
        public void Reset() => throw new NotImplementedException();
    }
}

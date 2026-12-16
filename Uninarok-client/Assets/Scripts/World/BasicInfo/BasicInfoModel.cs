namespace Uninarok.World
{
    /// <summary>Estado da janela de informações básicas (SPEC-0025 FR-2, FR-7, FR-9; PLAN-0025 4.1).</summary>
    public sealed class BasicInfoModel
    {
        private readonly IBasicInfoPrefs _prefs;

        public BasicInfoModel(IBasicInfoPrefs prefs)
        {
            _prefs = prefs;
            Compact = prefs.Compact;
            MenuOpen = prefs.MenuOpen;
        }

        public bool Compact { get; private set; }

        /// <summary>Alterna a forma e grava na hora.</summary>
        public void ToggleCompact() => _prefs.Compact = Compact = !Compact;

        public bool MenuOpen { get; private set; }

        /// <summary>Alterna o menu e grava na hora.</summary>
        public void ToggleMenu() => _prefs.MenuOpen = MenuOpen = !MenuOpen;

        public bool NewItem { get; private set; }

        /// <summary>Marca item novo só com o inventário fechado.</summary>
        public void ItemArrived(bool inventoryOpen)
        {
            if (!inventoryOpen) NewItem = true;
        }

        public void InventorySeen() => NewItem = false;

        /// <summary>Outro personagem: tira a marca.</summary>
        public void Reset() => NewItem = false;
    }
}

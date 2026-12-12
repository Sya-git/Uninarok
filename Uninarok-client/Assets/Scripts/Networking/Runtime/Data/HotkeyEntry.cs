namespace Uninarok.Networking.Data
{
    /// <summary>
    /// Entrada de uma barra de atalhos, <c>{tipo u8, id u32, nível u16}</c>, 7 bytes no wire (Hercules <c>struct hotkey_data</c>).
    /// Usada por <c>HOTKEY_LIST</c> e <c>HOTKEY_CHANGE</c> (SPEC-0020 FR-6; docs/data/HotkeyEntry.md).
    /// </summary>
    public readonly struct HotkeyEntry
    {
        public const byte TypeItem = 0, TypeSkill = 1;

        /// <summary>0 item, 1 skill; outro valor é guardado como veio e tratado como "não skill".</summary>
        public readonly byte Type;
        /// <summary>ID do item ou da skill.</summary>
        public readonly uint Id;
        /// <summary>Quantidade do item ou nível da skill.</summary>
        public readonly short Count;

        public HotkeyEntry(byte type, uint id, short count)
        {
            Type = type;
            Id = id;
            Count = count;
        }

        /// <summary>Tudo zero: slot vazio.</summary>
        public bool IsEmpty => Type == 0 && Id == 0 && Count == 0;

        /// <summary>Tipo skill.</summary>
        public bool IsSkill => Type == TypeSkill;
    }
}

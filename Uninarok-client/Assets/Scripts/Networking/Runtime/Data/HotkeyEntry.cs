namespace Uninarok.Networking.Data
{
    /// <summary>Entrada de uma barra de atalhos, <c>{tipo u8, id u32, nível u16}</c> (Hercules <c>ZC_SHORTCUT_KEY_LIST</c>). Esboço (T1.1): corpo a implementar na T1.2.</summary>
    public readonly struct HotkeyEntry
    {
        public const byte TypeItem = 0, TypeSkill = 1;

        public readonly byte Type;
        public readonly uint Id;
        public readonly short Count;

        public HotkeyEntry(byte type, uint id, short count)
        {
            Type = default;
            Id = default;
            Count = default;
        }

        /// <summary>Tudo zero: slot vazio.</summary>
        public bool IsEmpty => default;

        /// <summary>Tipo skill.</summary>
        public bool IsSkill => default;
    }
}

namespace Uninarok.Networking.Packets.In.Map
{
    /// <summary>Cores de texto do fio (SPEC-0022, plano H6).</summary>
    internal static class WireColor
    {
        /// <summary>Converte 0x00BBGGRR (RGB2BGR do Hercules) em 0x00RRGGBB.</summary>
        public static uint FromBgr(uint bgr) => ((bgr & 0xFF) << 16) | (bgr & 0xFF00) | ((bgr >> 16) & 0xFF);
    }
}

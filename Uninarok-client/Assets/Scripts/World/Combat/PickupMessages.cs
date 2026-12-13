namespace Uninarok.World
{
    /// <summary>Do resultado de uma coleta recusada ao id da mensagem do cliente (SPEC-0021 FR-14; PLAN-0021 4.8).</summary>
    public static class PickupMessages
    {
        // Resultados de ZC_ITEM_PICKUP_ACK: 2 peso, 4 inventário cheio, 7 limite, 6 item de outro; o resto é o texto genérico.
        public static int MessageId(byte result) => result switch
        {
            2 => 52,
            4 => 220,
            5 => 221,
            7 => 279,
            _ => 53, // 1, 6 e os desconhecidos
        };
    }
}

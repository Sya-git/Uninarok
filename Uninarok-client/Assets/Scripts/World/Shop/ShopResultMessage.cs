using Uninarok.World.Chat;

namespace Uninarok.World
{
    /// <summary>Id da mensagem de resultado da compra/venda no chat (SPEC-0029 FR-8; PLAN-0029 4.5).</summary>
    public static class ShopResultMessage
    {
        public static int Id(bool selling, byte result)
        {
            if (result == 0) return ChatMessageIds.ShopDealCompleted;
            if (selling) return ChatMessageIds.ShopDealFailed;
            switch (result)
            {
                case 1: return ChatMessageIds.NotEnoughZeny;
                case 2: return ChatMessageIds.ShopOverweight;
                case 3: return ChatMessageIds.ShopTooManyItems;
                case 9: return ChatMessageIds.ShopAmountLimit;
                default: return ChatMessageIds.ShopDealFailed;
            }
        }
    }
}

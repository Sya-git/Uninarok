using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0028 FR-4, FR-5; PLAN-0028 4.7 e D15. Peças de imagem dos botões da conversa com NPCs, vindas do cliente
    // original. Gerado por RoNpcSkinImporter (Data/UI/NpcSkin.asset), nunca editado à mão. Não há peça de fundo: as
    // caixas são desenhadas pelo NpcDialog.uss. Peça nula: o botão mostra um rótulo simples.
    public sealed class NpcSkin : ScriptableObject
    {
        // Avançar a fala.
        public Sprite NextNormal;
        public Sprite NextOver;
        public Sprite NextPressed;

        // Encerrar a conversa.
        public Sprite CloseNormal;
        public Sprite CloseOver;
        public Sprite ClosePressed;

        // Confirmar o menu ou a entrada.
        public Sprite OkNormal;
        public Sprite OkOver;
        public Sprite OkPressed;

        // Desistir do menu.
        public Sprite CancelNormal;
        public Sprite CancelOver;
        public Sprite CancelPressed;
    }
}

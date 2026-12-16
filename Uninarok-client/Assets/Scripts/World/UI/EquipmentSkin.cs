using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-1, FR-3; PLAN-0027 4.8. Peças de imagem da janela Equipamentos, vindas do cliente original. Gerado por
    // RoEquipmentSkinImporter (Data/UI/EquipmentSkin.asset), nunca editado à mão.
    // Peça nula: a janela usa só o estilo desenhado em Equipment.uss. Título, fechar e minimizar vêm do UiSkin.
    public sealed class EquipmentSkin : ScriptableObject
    {
        // Fundo da aba Equip (equipwin_bg2).
        public Sprite Background;

        // Fundo da aba Especial (equipwin_special).
        public Sprite SpecialBackground;
    }
}

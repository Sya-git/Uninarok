using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0027 FR-13, FR-14; PLAN-0027 4.8. Peças de imagem da janela Bônus de Equip, vindas do cliente original. Gerado por
    // RoEquipBonusSkinImporter (Data/UI/EquipBonusSkin.asset), nunca editado à mão.
    // Peça nula: a janela usa só o estilo desenhado em Equipment.uss.
    public sealed class EquipBonusSkin : ScriptableObject
    {
        // Fundo da janela (bg).
        public Sprite Background;

        // Abas na ordem Tud, Atb, Bon, Bat, Efe, Raç, Hab, Etc: ligada e desligada.
        public Sprite[] TabOn = new Sprite[EquipBonusView.TabCount];
        public Sprite[] TabOff = new Sprite[EquipBonusView.TabCount];

        // Alça de redimensionar (btn_comparison_resize, a mesma imagem do inventário; PLAN-0027 D17).
        public Sprite ResizeHandle;
    }
}

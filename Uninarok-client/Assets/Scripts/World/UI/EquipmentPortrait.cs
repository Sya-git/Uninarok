using System;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.Units;

namespace Uninarok.World.UI
{
    /// <summary>
    /// O personagem de frente e parado no centro da janela Equipamentos (SPEC-0027 FR-5; PLAN-0027 4.5, D3), no padrão do
    /// <see cref="SkillWindowPortrait"/>: câmera e textura só com a janela aberta. Thread principal.
    /// </summary>
    public sealed class EquipmentPortrait : IDisposable
    {
        /// <summary>A área do retrato em pixels de referência; provisória até a T4.2 medir a imagem <c>equipwin_bg2</c>.</summary>
        public const float AreaWidth = 0f, AreaHeight = 0f;
        /// <summary>Pixels de sprite por unidade do Unity (<c>RoSpriteRules.PixelsPerUnit</c>).</summary>
        public const float PixelsPerUnit = 70f;
        /// <summary>A posição da cópia no mundo: longe de qualquer mapa e dos outros retratos.</summary>
        public const float FarY = -30000f;

        public EquipmentPortrait(UnitLoader loader, Material unitMaterial, int layer) => throw new NotImplementedException();

        public bool IsOpen => throw new NotImplementedException();

        // ---- para os testes ----

        internal Camera Camera => throw new NotImplementedException();
        internal RenderTexture Texture => throw new NotImplementedException();
        internal UnitView View => throw new NotImplementedException();

        public void SetLook(in UnitLook look) => throw new NotImplementedException();

        public void Open(Image target) => throw new NotImplementedException();

        public void Close() => throw new NotImplementedException();

        public void Tick(float seconds) => throw new NotImplementedException();

        public void Dispose() => throw new NotImplementedException();
    }
}

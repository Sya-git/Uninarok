using UnityEngine;

namespace Uninarok.RoImport.Core.MapLife
{
    /// <summary>
    /// Um emissor do <c>effecttool</c>, bruto (espaço Ragnarok, sem conversão), como o resultado T15.1 do plano 4.15 mostra:
    /// <c>Radius</c> e os vetores são <c>{x,y,z}</c>, <c>Rate</c>, <c>Size</c> e <c>Life</c> são <c>{min,max}</c>, <c>Color</c> é
    /// <c>{r,g,b,a}</c> de 0 a 255 e <c>Speed</c>, <c>MaxCount</c>, <c>SrcMode</c>, <c>DestMode</c> e <c>ZEnable</c> vêm em tabelas de
    /// um número. Os campos extras (<c>BillboardOff</c>, <c>RotateAngle</c>, <c>Scale</c>, <c>Eternity</c>) são lidos e guardados;
    /// o uso deles fica para quem converter. Esqueleto da T15.2; a T15.4 fecha o tipo.
    /// </summary>
    public readonly struct RoEmitterInfo
    {
        public RoEmitterInfo(Vector3 dir1, Vector3 dir2, Vector3 gravity, Vector3 pos, Vector3 radius, Vector2 rate, Vector2 size,
                             Vector2 life, float speed, Vector4 color, string texture, int srcMode, int destMode, int maxCount,
                             bool zEnable, bool billboardOff = false, Vector3 rotateAngle = default, Vector2 scale = default,
                             bool eternity = false)
        {
            Dir1 = dir1; Dir2 = dir2; Gravity = gravity; Pos = pos; Radius = radius; Rate = rate; Size = size; Life = life;
            Speed = speed; Color = color; Texture = texture; SrcMode = srcMode; DestMode = destMode; MaxCount = maxCount;
            ZEnable = zEnable; BillboardOff = billboardOff; RotateAngle = rotateAngle; Scale = scale; Eternity = eternity;
        }

        public Vector3 Dir1 { get; }
        public Vector3 Dir2 { get; }
        public Vector3 Gravity { get; }
        public Vector3 Pos { get; }
        public Vector3 Radius { get; }
        public Vector2 Rate { get; }
        public Vector2 Size { get; }
        public Vector2 Life { get; }
        public float Speed { get; }
        /// <summary>r, g, b, a de 0 a 255.</summary>
        public Vector4 Color { get; }
        public string Texture { get; }
        public int SrcMode { get; }
        public int DestMode { get; }
        public int MaxCount { get; }
        public bool ZEnable { get; }
        public bool BillboardOff { get; }
        public Vector3 RotateAngle { get; }
        public Vector2 Scale { get; }
        public bool Eternity { get; }
    }
}

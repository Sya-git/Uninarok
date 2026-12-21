using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.RoImport.Core.MapLife;

namespace Uninarok.RoImport.Tests.MapLife
{
    // TASKS-0006 T15.2 (FR-29, FR-34): o texto Lua de amostra do `effecttool` vira os dados esperados. Ignorados até a T15.4.
    public class RoEffectToolTableTests
    {
        const string Pending = "pending T15.4";

        [Test, Ignore(Pending)]
        public void TryParse_ReadsEveryFieldOfAnEmitter()
        {
            Assert.IsTrue(RoEffectToolTable.TryParse(RoLuaSamples.Read(RoLuaSamples.EffectTool), "prontera", out var emitters, out string reason), reason);
            Assert.AreEqual(2, emitters.Length);
            var e = emitters[0];
            Assert.AreEqual(new Vector3(12f, -7f, 31.5f), e.Pos);
            Assert.AreEqual(Vector3.one, e.Radius);
            Assert.AreEqual(new Vector2(3f, 5f), e.Rate);
            Assert.AreEqual(new Vector2(20f, 40f), e.Size);
            Assert.AreEqual(new Vector2(2000f, 3000f), e.Life);
            Assert.AreEqual(4f, e.Speed);
            Assert.AreEqual(new Vector4(5f, 15f, 20f, 50f), e.Color);
            Assert.AreEqual(@"effect\smoke1.bmp", e.Texture);
            Assert.AreEqual(5, e.SrcMode);
            Assert.AreEqual(2, e.DestMode);
            Assert.AreEqual(30, e.MaxCount);
            Assert.IsTrue(e.ZEnable);
            Assert.IsTrue(e.Eternity, "campo extra lido");
        }

        [Test, Ignore(Pending)]
        public void TryParse_MissingField_UsesTheDefaultAndWarns()
        {
            var warnings = new List<string>();
            Assert.IsTrue(RoEffectToolTable.TryParse(RoLuaSamples.Read(RoLuaSamples.EffectTool), "prontera", out var emitters, out _, warnings));
            Assert.AreEqual(2, emitters.Length, "o emissor incompleto não some");
            Assert.IsFalse(emitters[1].ZEnable, "zenable falta: o padrão");
            Assert.IsNull(emitters[1].Texture, "texture falta: sem textura");
            Assert.That(warnings, Is.Not.Empty);
            Assert.That(warnings, Has.Some.Contains("zenable"));
        }

        [Test, Ignore(Pending)]
        public void TryParse_MapWithoutTheTable_IsNotParsedAndGivesAReason()
        {
            Assert.IsFalse(RoEffectToolTable.TryParse(RoLuaSamples.Read(RoLuaSamples.EffectTool), "izlude", out var emitters, out string reason));
            Assert.IsNull(emitters);
            Assert.That(reason, Is.Not.Empty);
        }

        [Test, Ignore(Pending)]
        public void TryParse_MapNameWithAt_DropsTheAtInTheTableName()
        {
            const string lua = "_14cdn_emitterInfo = { [0] = { pos = { 1, 2, 3 }, texture = \"a.bmp\" } }";
            Assert.IsTrue(RoEffectToolTable.TryParse(RoLuaSamples.Read(lua), "1@4cdn", out var emitters, out string reason, new List<string>()), reason);
            Assert.AreEqual(1, emitters.Length);
        }
    }
}

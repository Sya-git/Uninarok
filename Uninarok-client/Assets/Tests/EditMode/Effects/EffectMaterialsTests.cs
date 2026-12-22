using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Uninarok.Effects.Tests
{
    /// <summary>EffectMaterials: one material per key, kept, 0 B on repeat lookups (SPEC-0012 FR-3, FR-9).</summary>
    public class EffectMaterialsTests
    {
        const string SettingsPath = "Assets/Settings/Effects/EffectSettings.asset";

        EffectSettings settings;
        EffectMaterials materials;
        Texture2D texA, texB;

        [SetUp]
        public void SetUp()
        {
            settings = ScriptableObject.CreateInstance<EffectSettings>();
            var real = AssetDatabase.LoadAssetAtPath<EffectSettings>(SettingsPath);
            settings.Shader = real.Shader;
            settings.PlaceholderTexture = real.PlaceholderTexture;
            settings.DepthBias = 0.75f;
            settings.BillboardDepthBias = 7f;
            materials = new EffectMaterials(settings);
            texA = new Texture2D(2, 2);
            texB = new Texture2D(2, 2);
        }

        [TearDown]
        public void TearDown()
        {
            materials.Dispose();
            UnityEngine.Object.DestroyImmediate(texA);
            UnityEngine.Object.DestroyImmediate(texB);
            UnityEngine.Object.DestroyImmediate(settings);
        }

        [Test]
        public void SettingsAsset_HasPlaceholderAndShader()
        {
            var real = AssetDatabase.LoadAssetAtPath<EffectSettings>(SettingsPath);
            Assert.IsNotNull(real.PlaceholderTexture);
            Assert.IsNotNull(real.Shader);
        }

        [Test]
        public void SettingsAsset_StrCentreSitsAboveTheFeet_D65()
        {
            // O centro do quadro do STR (320, 320) fica 0,7 célula acima dos pés da âncora (os GIFs do Cavaleiro); o
            // roBrowserLegacy o punha meia célula abaixo.
            var real = AssetDatabase.LoadAssetAtPath<EffectSettings>(SettingsPath);
            Assert.AreEqual(-0.7f, real.VerticalBaseCells, 1e-6f);
            Assert.AreEqual(-0.7f, settings.VerticalBaseCells, 1e-6f, "o padrão do código é o mesmo");
        }

        [Test]
        public void SettingsAsset_StrPlaysFasterThanItsHeader_D66()
        {
            // Medido nos GIFs do Cavaleiro (PLAN-0012 D66); o padrão do código é neutro (a taxa do arquivo).
            var real = AssetDatabase.LoadAssetAtPath<EffectSettings>(SettingsPath);
            Assert.AreEqual(1.25f, real.StrSpeed, 1e-6f);
            Assert.AreEqual(1f, settings.StrSpeed, 1e-6f);
        }

        // T8.10 (FR-7, plan D39): the floor remaps the alpha as (a - f) / (1 - f), clamped; 0 is neutral.
        [Test]
        public void RemapAlpha_FloorRemapsAndZeroIsNeutral_FR7()
        {
            Assert.AreEqual(0.37f, EffectMaterials.RemapAlpha(0.37f, 0f), 0f, "neutral");
            Assert.AreEqual(0f, EffectMaterials.RemapAlpha(0.05f, 0.1f), 1e-6f, "below the floor");
            Assert.AreEqual(0f, EffectMaterials.RemapAlpha(0.1f, 0.1f), 1e-6f, "at the floor");
            Assert.AreEqual(0.5f, EffectMaterials.RemapAlpha(0.55f, 0.1f), 1e-6f);
            Assert.AreEqual(1f, EffectMaterials.RemapAlpha(1f, 0.1f), 1e-6f);
            Assert.AreEqual(0f, EffectMaterials.RemapAlpha(0.5f, 1f), "floor 1 draws nothing");
        }

        [Test]
        public void AlphaFloor_IsPartOfTheKey_AndSetOnTheMaterial_FR7()
        {
            var plain = materials.Get(texA, 5, 2, EffectFacing.Camera, false);
            var floored = materials.Get(texA, 5, 2, EffectFacing.Camera, false, 0.1f, out _);
            Assert.AreNotSame(plain, floored);
            Assert.AreEqual(0f, plain.GetFloat("_AlphaFloor"));
            Assert.AreEqual(0.1f, floored.GetFloat("_AlphaFloor"), 1e-6f);
            Assert.AreSame(floored, materials.Get(texA, 5, 2, EffectFacing.Camera, false, 0.1f, out _));
            Assert.AreEqual(0f, new AuthoredData().AlphaFloor, "neutral default");
        }

        [Test]
        public void SameKey_GivesSameInstance()
        {
            var a = materials.Get(texA, 5, 6, EffectFacing.Camera, false);
            var b = materials.Get(texA, 5, 6, EffectFacing.Camera, false);
            Assert.AreSame(a, b);
            Assert.AreEqual(1, materials.Count);
        }

        [Test]
        public void EachKeyPart_GivesAnotherMaterial()
        {
            var baseMat = materials.Get(texA, 5, 6, EffectFacing.Camera, false);
            Assert.AreNotSame(baseMat, materials.Get(texA, 5, 6, EffectFacing.Camera, true), "wrap");
            Assert.AreNotSame(baseMat, materials.Get(texA, 2, 6, EffectFacing.Camera, false), "src");
            Assert.AreNotSame(baseMat, materials.Get(texA, 5, 2, EffectFacing.Camera, false), "dst");
            Assert.AreNotSame(baseMat, materials.Get(texA, 5, 6, EffectFacing.Ground, false), "facing");
            Assert.AreNotSame(baseMat, materials.Get(texB, 5, 6, EffectFacing.Camera, false), "texture");
            Assert.AreEqual(6, materials.Count);
        }

        Material Get(bool overlay = false, int zIndex = 0, bool beforeEntities = false)
            => materials.Get(texA, 5, 6, EffectFacing.Camera, false, 0f, out _, overlay, zIndex, beforeEntities);

        [Test]
        public void ZTest_IsPartOfTheKey_AndSetOnTheMaterial_FR12()
        {
            var normal = Get();
            var onTop = Get(overlay: true);
            Assert.AreNotSame(normal, onTop);
            Assert.AreSame(onTop, Get(overlay: true), "mesma chave, mesma instância");
            Assert.AreSame(normal, materials.Get(texA, 5, 6, EffectFacing.Camera, false), "padrão é LEqual na fila 3100 (D64)");
            Assert.AreEqual((float)CompareFunction.LessEqual, normal.GetFloat("_ZTest"));
            Assert.AreEqual((float)CompareFunction.Always, onTop.GetFloat("_ZTest"));
            Assert.AreEqual(2, materials.Count);
        }

        [Test]
        public void RenderQueue_IsPartOfTheKey_ClampedFromZIndex_FR12()
        {
            var normal = Get();
            var above = Get(zIndex: 3);
            Assert.AreNotSame(normal, above);
            Assert.AreSame(above, Get(zIndex: 3), "mesma chave, mesma instância");
            Assert.AreEqual(3100, normal.renderQueue, "depois das unidades (D64)");
            Assert.AreEqual(3103, above.renderQueue);
            Assert.AreEqual(3150, Get(zIndex: 999).renderQueue);
            Assert.AreEqual(3050, Get(zIndex: -999).renderQueue);
            Assert.AreSame(Get(zIndex: 50), Get(zIndex: 999), "a chave usa a fila, não o zIndex bruto");
        }

        [Test]
        public void Queues_EffectsAfterTheUnitSprites_BeforeEntitiesUnderThem_D64()
        {
            // As unidades desenham com Uninarok/RoSprite, na fila do shader; nenhum dos dois escreve profundidade, então só a fila
            // decide quem fica na frente.
            var sprite = Shader.Find("Uninarok/RoSprite");
            Assert.IsNotNull(sprite);
            int units = sprite.renderQueue;
            Assert.Greater(Get(zIndex: -999).renderQueue, units, "todo efeito, mesmo com zIndex mínimo, depois das unidades");
            Assert.Less(Get(beforeEntities: true).renderQueue, units, "renderBeforeEntities antes das unidades");
            Assert.Less(Get(zIndex: 999).renderQueue, (int)RenderQueue.Transparent + 200, "abaixo do Overlay (Transparent+200)");
        }

        [Test]
        public void RenderBeforeEntities_UsesTheSettingsQueue_FR12()
        {
            settings.BeforeEntitiesQueue = 2987;
            var before = Get(beforeEntities: true);
            Assert.AreEqual(2987, before.renderQueue);
            Assert.AreNotSame(Get(), before);
            Assert.AreSame(before, Get(zIndex: 7, beforeEntities: true), "o zIndex não vale antes das entidades");
        }

        [Test]
        public void RepeatedGet_AllocatesNothing()
        {
            materials.Get(texA, 5, 6, EffectFacing.Camera, true);
            materials.Get(texB, 2, 2, EffectFacing.Ground, false);
            for (int i = 0; i < 10; i++) materials.Get(texA, 5, 6, EffectFacing.Camera, true); // JIT warm-up
            Assert.That(() => System.GC.KeepAlive(new byte[64]), UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory()); // controle: a medição enxerga uma alocação
            Assert.That(() =>
            {
                for (int i = 0; i < 1000; i++)
                {
                    materials.Get(texA, 5, 6, EffectFacing.Camera, true);
                    materials.Get(texB, 2, 2, EffectFacing.Ground, false);
                }
            }, new NUnit.Framework.Constraints.NotConstraint(UnityEngine.TestTools.Constraints.Is.AllocatingGCMemory()));
        }

        [Test]
        public void NullTexture_UsesPlaceholder()
        {
            Assert.IsNotNull(settings.PlaceholderTexture);
            var viaNull = materials.Get(null, 5, 6, EffectFacing.Camera, false);
            var viaPlaceholder = materials.Get(settings.PlaceholderTexture, 5, 6, EffectFacing.Camera, false);
            Assert.AreSame(viaNull, viaPlaceholder);
            Assert.AreSame(settings.PlaceholderTexture, viaNull.GetTexture("_BaseMap"));
        }

        [Test]
        public void CreatedMaterial_HasExpectedValues()
        {
            var m = materials.Get(texA, 2, 4, EffectFacing.Camera, true, out bool known);
            Assert.IsTrue(known);
            Assert.AreSame(settings.Shader, m.shader);
            Assert.AreSame(texA, m.GetTexture("_BaseMap"));
            Assert.AreEqual((float)BlendMode.One, m.GetFloat("_SrcBlend"));
            Assert.AreEqual((float)BlendMode.OneMinusSrcColor, m.GetFloat("_DstBlend"));
            Assert.AreEqual(7f, m.GetFloat("_DepthBias"));
            Assert.IsTrue(m.IsKeywordEnabled("_FACING_CAMERA"));
            Assert.IsTrue(m.IsKeywordEnabled("_UV_REPEAT"));
            Assert.AreEqual(settings.AfterEntitiesQueue, m.renderQueue);

            var g = materials.Get(texA, 2, 4, EffectFacing.Ground, false);
            Assert.IsFalse(g.IsKeywordEnabled("_FACING_CAMERA"));
            Assert.AreEqual(0.75f, g.GetFloat("_DepthBias"));
            Assert.IsFalse(g.IsKeywordEnabled("_UV_REPEAT"));
        }

        [Test]
        public void UnknownBlendCode_FallsBackAndReports()
        {
            var m = materials.Get(texA, 99, 6, EffectFacing.Camera, false, out bool known);
            Assert.IsFalse(known);
            Assert.AreEqual((float)BlendMode.SrcAlpha, m.GetFloat("_SrcBlend"));
            Assert.AreEqual((float)BlendMode.OneMinusSrcAlpha, m.GetFloat("_DstBlend"));
            materials.Get(texA, 99, 6, EffectFacing.Camera, false, out known);
            Assert.IsFalse(known, "still reported on a cached lookup");
        }

        [Test]
        public void KeyedTexelsAreDiscarded_ForPairsThatIgnoreTextureAlpha_FR3_D37()
        {
            // One / Zero (2, 1, angelus.str) and the other non-SrcAlpha sources would draw the RGB under a keyed texel.
            Assert.AreEqual(EffectMaterials.KeyedCutoff, materials.Get(texA, 2, 1, EffectFacing.Camera, false).GetFloat("_Cutoff"));
            Assert.AreEqual(EffectMaterials.KeyedCutoff, materials.Get(texA, 2, 2, EffectFacing.Camera, false).GetFloat("_Cutoff"));
            // SrcAlpha pairs (5 / 7 additive, 5 / 6) already weigh by alpha: no cutoff, soft alpha stays soft.
            Assert.AreEqual(0f, materials.Get(texA, 5, 7, EffectFacing.Camera, false).GetFloat("_Cutoff"));
            Assert.AreEqual(0f, materials.Get(texA, 5, 6, EffectFacing.Camera, false).GetFloat("_Cutoff"));
            // An unknown code falls back to SrcAlpha / OneMinusSrcAlpha.
            Assert.AreEqual(0f, materials.Get(texA, 99, 6, EffectFacing.Camera, false).GetFloat("_Cutoff"));
        }

        [Test]
        public void Clear_DestroysMaterials()
        {
            var m = materials.Get(texA, 5, 6, EffectFacing.Camera, false);
            materials.Clear();
            Assert.IsTrue(m == null);
            Assert.AreEqual(0, materials.Count);
        }
    }
}

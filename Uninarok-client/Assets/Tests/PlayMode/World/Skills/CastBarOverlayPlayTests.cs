using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Uninarok.Map;
using Uninarok.Networking.Data;
using Uninarok.SkillData;
using Uninarok.Units;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    /// <summary>Um mundo pequeno e um catálogo montado à mão para as vistas de skills (PLAN-0015 6.1).</summary>
    internal static class SkillViewKit
    {
        internal sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        internal static int Add(WorldModel model, uint id, int x, int y) =>
            model.Upsert(id, EntityKind.Player, new EntityLook { Job = 0, HairStyle = 1, Sex = 1 }, 150, x, y, UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);

        static T Make<T>(Action<T> fill) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill(a);
            return a;
        }

        internal static SkillConstant Number(SkillConstantKey key, float n) => new SkillConstant { Key = key, Number = n };
        internal static SkillConstant Colour(SkillConstantKey key, Color32 c) => new SkillConstant { Key = key, Colour = c };

        internal static SkillConstantsAsset Constants(params SkillConstant[] k)
        {
            Array.Sort(k, (a, b) => a.Key.CompareTo(b.Key));
            return Make<SkillConstantsAsset>(a => a.Constants = k);
        }

        internal static SkillDatabase Database(SkillConstantsAsset constants, params SkillRecord[] skills) => SkillDatabase.Create(
            Make<SkillCatalogAsset>(c => { c.Skills = skills; c.Jobs = new JobRecord[0]; c.SkillIdsByJob = new int[0]; }),
            Make<SkillMotionAsset>(m => { m.Rows = new SkillMotionRow[0]; m.Defaults = new SkillMotion[3]; }),
            Make<EffectTableAsset>(e => { e.Entries = new EffectEntry[0]; e.Parts = new EffectPart[0]; e.Names = new EffectNameId[0]; }),
            Make<SkillEffectAsset>(s =>
            {
                s.Rows = new SkillEffectRow[0]; s.Refs = new SkillEffectRef[0]; s.GroundUnits = new GroundUnitEffect[0];
                s.CastAuraByElement = new int[10]; s.PerBlow = new PerBlowRule { ExceptSkills = new int[0], ExceptEffects = new int[0], DamageTypes = new byte[0] };
            }),
            Make<SkillMessageAsset>(g => g.Messages = new SkillMessage[0]),
            constants);

        internal static SkillRecord Skill(int id, string name, SkillFlags flags = SkillFlags.None) =>
            new SkillRecord { Id = id, IdName = "SK_" + id, Names = new[] { name, "", "", "" }, Flags = flags };

        internal static Camera NewCamera(Transform parent)
        {
            var go = new GameObject("Skill Camera");
            go.transform.SetParent(parent, false);
            var camera = go.AddComponent<Camera>();
            camera.fieldOfView = 15f;
            camera.nearClipPlane = 1f;
            camera.targetTexture = new RenderTexture(1280, 720, 24);
            camera.enabled = false;
            camera.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            camera.transform.position = new Vector3(0f, 0f, 0f) - camera.transform.forward * 40f;
            return camera;
        }
    }

    // SPEC-0015 FR-5, FR-15 (PLAN-0015 4.8, D8, T5.3): a barra de cast sobre a cabeça enche linear e lê as constantes da SPEC-0014.
    public class CastBarOverlayPlayTests
    {
        const int FireBall = 19, AutoCounter = 61;
        const uint Starts = 10_000;

        GameObject _root;
        WorldSettings _settings;
        WorldModel _model;
        SkillCasts _casts;
        Camera _camera;
        CastBarOverlay _overlay;
        uint _now;
        readonly System.Collections.Generic.Dictionary<uint, Vector3> _heads = new System.Collections.Generic.Dictionary<uint, Vector3>();

        [SetUp]
        public void Setup()
        {
            _root = new GameObject("Cast Bar Root");
            _settings = ScriptableObject.CreateInstance<WorldSettings>();
            _model = new WorldModel(new SkillViewKit.OpenGrid(), _settings);
            _casts = new SkillCasts();
            _camera = SkillViewKit.NewCamera(_root.transform);
            _overlay = _root.AddComponent<CastBarOverlay>();
            _overlay.enabled = false; // desenhada pelo teste
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.Destroy(_root);
            UnityEngine.Object.Destroy(_settings);
        }

        bool Head(uint id, Camera camera, out Vector3 head) => _heads.TryGetValue(id, out head);

        void Cast(uint id, int x, int y, int skill, int castMs)
        {
            int slot = SkillViewKit.Add(_model, id, x, y);
            _heads[id] = new Vector3(x * 0.1f, 2f, y * 0.1f);
            _casts.Begin(slot, new SkillCast { CasterId = id, SkillId = skill, CastMs = castMs, Starts = Starts, Ends = Starts + (uint)castMs });
        }

        static Rect ScreenRectOf(Camera camera, Mesh mesh, int quad)
        {
            var v = mesh.vertices;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                var s = camera.WorldToScreenPoint(v[quad * 4 + i]);
                minX = Mathf.Min(minX, s.x);
                maxX = Mathf.Max(maxX, s.x);
                minY = Mathf.Min(minY, s.y);
                maxY = Mathf.Max(maxY, s.y);
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        [Test]
        public void CastBarOverlay_BarOverHeadFillsLinearly_ConstantsApplied()
        {
            var constants = SkillViewKit.Constants(
                SkillViewKit.Number(SkillConstantKey.CastBarWidth, 60), SkillViewKit.Number(SkillConstantKey.CastBarHeight, 6),
                SkillViewKit.Number(SkillConstantKey.CastBarBorder, 1), SkillViewKit.Number(SkillConstantKey.CastBarOverHead, 16),
                SkillViewKit.Colour(SkillConstantKey.CastBarFill, new Color32(0x40, 0xC0, 0x40, 0xFF)),
                SkillViewKit.Colour(SkillConstantKey.CastBarBack, new Color32(0x20, 0x20, 0x20, 0xC0)),
                SkillViewKit.Colour(SkillConstantKey.CastBarBorderColour, new Color32(0, 0, 0, 0xFF)));
            var db = SkillViewKit.Database(constants, SkillViewKit.Skill(FireBall, "Fire Ball"),
                SkillViewKit.Skill(AutoCounter, "Auto Counter", SkillFlags.HideCastBar));
            Cast(7, 150, 200, FireBall, 2000);
            _overlay.Use(_model, _casts, () => _now, db, Head, null);
            var head = _camera.WorldToScreenPoint(_heads[7]);

            _now = Starts;
            _overlay.Draw(_camera);
            Assert.AreEqual(1, _overlay.DrawnBars);
            Assert.AreEqual(2, _overlay.Mesh.Count, "frame and back; nothing filled at the start");
            var frame = ScreenRectOf(_camera, _overlay.Mesh.Mesh, 0);
            Assert.AreEqual(60f, frame.width, 0.05f, "60 px wide");
            Assert.AreEqual(6f, frame.height, 0.05f);
            Assert.AreEqual(Mathf.Round(head.y) + 16f, frame.yMin, 0.05f, "16 px over the head");
            Assert.AreEqual(Mathf.Round(head.x), frame.center.x, 1f, "centred over the unit");
            Assert.AreEqual(Mathf.Round(frame.xMin), frame.xMin, 0.05f, "on whole pixels");
            var back = ScreenRectOf(_camera, _overlay.Mesh.Mesh, 1);
            Assert.AreEqual(58f, back.width, 0.05f, "1 px border");
            Assert.AreEqual(4f, back.height, 0.05f);

            _now = Starts + 1000;
            _overlay.Draw(_camera);
            Assert.AreEqual(3, _overlay.Mesh.Count);
            Assert.AreEqual(29f, ScreenRectOf(_camera, _overlay.Mesh.Mesh, 2).width, 0.05f, "half of the 58 px inside at half the cast");
            Assert.AreEqual(back.xMin, ScreenRectOf(_camera, _overlay.Mesh.Mesh, 2).xMin, 0.05f, "filling from the left");
            _now = Starts + 2000;
            _overlay.Draw(_camera);
            Assert.AreEqual(58f, ScreenRectOf(_camera, _overlay.Mesh.Mesh, 2).width, 0.05f, "full at the end");
            _now = Starts + 5000;
            _overlay.Draw(_camera);
            Assert.AreEqual(58f, ScreenRectOf(_camera, _overlay.Mesh.Mesh, 2).width, 0.05f, "never past full");

            // The constants are read every frame: no code, no new overlay.
            ref var width = ref constants.Constants[Array.FindIndex(constants.Constants, k => k.Key == SkillConstantKey.CastBarWidth)];
            width.Number = 80;
            ref var over = ref constants.Constants[Array.FindIndex(constants.Constants, k => k.Key == SkillConstantKey.CastBarOverHead)];
            over.Number = 30;
            ref var fill = ref constants.Constants[Array.FindIndex(constants.Constants, k => k.Key == SkillConstantKey.CastBarFill)];
            fill.Colour = new Color32(255, 0, 0, 255);
            _now = Starts + 1000;
            _overlay.Draw(_camera);
            frame = ScreenRectOf(_camera, _overlay.Mesh.Mesh, 0);
            Assert.AreEqual(80f, frame.width, 0.05f, "the new width");
            Assert.AreEqual(Mathf.Round(head.y) + 30f, frame.yMin, 0.05f, "the new height over the head");
            Assert.AreEqual(39f, ScreenRectOf(_camera, _overlay.Mesh.Mesh, 2).width, 0.05f, "half of 78");
            Assert.AreEqual(new Color32(255, 0, 0, 255), _overlay.Mesh.Mesh.colors32[8], "the new fill colour");

            // HideCastBar: no bar (Auto Counter).
            Cast(8, 160, 200, AutoCounter, 2000);
            _overlay.Draw(_camera);
            Assert.AreEqual(1, _overlay.DrawnBars, "only the Fire Ball caster has a bar");
        }

        [Test]
        public void CastBarOverlay_ZeroAllocation_50Bars()
        {
            var constants = SkillViewKit.Constants(
                SkillViewKit.Number(SkillConstantKey.CastBarWidth, 60), SkillViewKit.Number(SkillConstantKey.CastBarHeight, 6),
                SkillViewKit.Number(SkillConstantKey.CastBarBorder, 1), SkillViewKit.Number(SkillConstantKey.CastBarOverHead, 16));
            var db = SkillViewKit.Database(constants, SkillViewKit.Skill(FireBall, "Fire Ball"));
            for (uint i = 0; i < 50; i++) Cast(100 + i, 100 + (int)(i % 10) * 3, 100 + (int)(i / 10) * 3, FireBall, 2000);
            _overlay.Use(_model, _casts, () => _now, db, Head, null);
            _now = Starts + 700;
            _overlay.Draw(_camera);
            Assert.AreEqual(50, _overlay.DrawnBars);
            Action frames = () =>
            {
                for (int f = 0; f < 60; f++)
                {
                    _now += 5;
                    _overlay.Draw(_camera);
                }
            };
            frames();
            Assert.That(() => frames(), UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
            Assert.AreEqual(50, _overlay.DrawnBars);
        }
    }
}

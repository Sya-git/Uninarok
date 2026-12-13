using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using Uninarok.Catalog;
using Uninarok.Map;
using Uninarok.Networking.Data;
using Uninarok.Units;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0021 FR-3, FR-5, FR-15 (PLAN-0021 4.3): o que o UnitPicker mede na tela. A ordem entre os tipos é do TargetRules.
    public class UnitPickerPlayTests
    {
        // Sem célula sob o mouse: nenhum acerto pela célula.
        const int NoCell = -1;

        MapData _map;
        WorldSettings _settings;
        WorldModel _model;
        AddressablesUnitAssetSource _source;
        WorldPresenter _presenter;
        GameObject _root;
        Camera _camera;
        UnitPicker _picker;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(SpriteCatalogKeys.Index(SpriteCatalogCategory.Bodies)) == null)
                Assert.Ignore("the catalog is not imported yet (Tools/Ragnarok/Import Catalog…)");
#endif
            _map = WorldPresenterPlayTests.FlatMap();
            _settings = ScriptableObject.CreateInstance<WorldSettings>();
            _model = new WorldModel(new MapDataWalkGrid(_map), _settings);
            _root = new GameObject("Root");
            bool done = false;
            AddressablesUnitAssetSource.LoadAsync((s, e) =>
            {
                _source = s;
                done = true;
            }, SpriteCatalogCategory.GroundItems);
            for (int i = 0; i < 1800 && !done; i++) yield return null;
            Assert.IsNotNull(_source);
            _presenter = new WorldPresenter(new UnitLoader(_source), null, _root.transform, _settings) { Map = _map };

            var cameraObject = new GameObject("Pick Camera");
            cameraObject.transform.SetParent(_root.transform, false);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = 15f;
            _camera.targetTexture = new RenderTexture(1280, 720, 24);
            _camera.enabled = false;
            UnitSystem.Camera = _camera;
            _picker = new UnitPicker();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            UnitSystem.Camera = null;
            _presenter?.Dispose();
            yield return null;
            if (_root != null) Object.Destroy(_root);
            yield return null;
            _source?.Dispose();
            Object.Destroy(_map);
            Object.Destroy(_settings);
        }

        // ---- ajuda ----

        void Poring(uint id, int x, int y) =>
            _model.Upsert(id, EntityKind.Monster, new EntityLook { Job = 1002 }, 200, x, y, UninarokDirection.West, HeadDirection.Straight, EntityState.Standing);

        void Novice(uint id, int x, int y) =>
            _model.Upsert(id, EntityKind.Player, new EntityLook { Job = 0, HairStyle = 1, Sex = 1 }, 150, x, y, UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);

        IEnumerator Loaded(uint id)
        {
            bool Ready() => _presenter.ViewOf(id) is { Loaded: true } view && view.AnimationOf(PartSlot.Body) != null;
            for (int i = 0; i < 600 && !Ready(); i++) yield return null;
            Assert.IsTrue(Ready());
        }

        IEnumerator LoadedItem(uint id)
        {
            _presenter.Sync(_model);
            var item = _presenter.ItemViewOf(id);
            for (int i = 0; i < 600 && !item.Loaded; i++) yield return null;
            Assert.IsTrue(item.Loaded);
        }

        Vector3 CellCentre(int x, int y)
        {
            var position = WorldPresenter.Position(_map, x, y);
            Assert.IsTrue(_map.TryGetHeight(position, out position.y));
            return position;
        }

        void LookAt(Vector3 target, float distance)
        {
            _camera.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            _camera.transform.position = target - _camera.transform.forward * distance;
        }

        // Leva as views ao estado do modelo e da câmera: o retângulo de clique depende das duas.
        void Refresh()
        {
            _presenter.Sync(_model);
            _presenter.FaceItems(_camera.transform.rotation);
            UnitSystem.Tick(0.016f);
        }

        // O retângulo do desenho na tela.
        Rect ScreenRect(Vector3 origin, Rect rect)
        {
            var rotation = _camera.transform.rotation;
            Vector2 min = _camera.WorldToScreenPoint(origin + rotation * new Vector3(rect.xMin, rect.yMin, 0f));
            Vector2 max = _camera.WorldToScreenPoint(origin + rotation * new Vector3(rect.xMax, rect.yMax, 0f));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        Rect UnitRect(uint id)
        {
            var view = _presenter.ViewOf(id);
            Assert.Greater(view.PickRect.width, 0f, "a unidade tem desenho");
            return ScreenRect(view.transform.position, view.PickRect);
        }

        Rect ItemRect(uint id)
        {
            var view = _presenter.ItemViewOf(id);
            Assert.Greater(view.PickRect.width, 0f, "o item tem desenho");
            return ScreenRect(view.transform.position + Vector3.up * view.Height, view.PickRect);
        }

        bool Pick(Vector2 at, out TargetCandidate best, int cellX = NoCell, int cellY = NoCell, float unitMinPx = -1f) =>
            _picker.TryPick(_presenter, _model, _camera, at, cellX, cellY, AimMode.Walk,
                unitMinPx < 0f ? _settings.UnitClickAreaPx : unitMinPx, _settings.ItemClickAreaPx, out best);

        void AssertHit(Vector2 at, uint id, TargetKind kind, TargetHit hit, string message, int cellX = NoCell, int cellY = NoCell)
        {
            Assert.IsTrue(Pick(at, out var best, cellX, cellY), message);
            Assert.AreEqual((id, kind, hit), (best.Id, best.Kind, best.Hit), message);
        }

        void AssertMiss(Vector2 at, string message, int cellX = NoCell, int cellY = NoCell) =>
            Assert.IsFalse(Pick(at, out _, cellX, cellY), message);

        // ---- testes ----

        [UnityTest, Category("NeedsData")]
        public IEnumerator UnitPicker_MinArea_90Unit_50Item()
        {
            Assert.AreEqual((90f, 50f), (_settings.UnitClickAreaPx, _settings.ItemClickAreaPx), "os padrões do FR-15");
            Poring(1, 20, 22);
            _model.AddItem(501, 501, true, 60, 22, 6, 6, 1);
            _presenter.Sync(_model);
            yield return Loaded(1);
            yield return LoadedItem(501);

            // Duas distâncias: a área é em pixels de tela e não acompanha o zoom.
            foreach (float distance in new[] { 300f, 600f })
            {
                LookAt(CellCentre(40, 22), distance);
                Refresh();

                var unit = UnitRect(1);
                Assert.Less(Mathf.Max(unit.width, unit.height), 40f, "o desenho é menor que a área");
                var at = unit.center;
                AssertHit(at + new Vector2(25f, 0f), 1, TargetKind.Monster, TargetHit.Drawing, "25 px ao lado do monstro");
                AssertHit(at + new Vector2(0f, 25f), 1, TargetKind.Monster, TargetHit.Drawing, "25 px acima do monstro");
                AssertHit(at - new Vector2(25f, 25f), 1, TargetKind.Monster, TargetHit.Drawing, "o canto da área do monstro");
                AssertHit(at + new Vector2(40f, 0f), 1, TargetKind.Monster, TargetHit.Drawing, "40 px ao lado do monstro");
                AssertMiss(at + new Vector2(50f, 0f), "fora dos 90 px, ao lado");
                AssertMiss(at + new Vector2(0f, 50f), "fora dos 90 px, acima");

                var item = ItemRect(501);
                Assert.Less(Mathf.Max(item.width, item.height), 20f, "o desenho é menor que a área");
                at = item.center;
                AssertHit(at + new Vector2(20f, 0f), 501, TargetKind.Item, TargetHit.Drawing, "20 px ao lado do item");
                AssertHit(at + new Vector2(0f, 20f), 501, TargetKind.Item, TargetHit.Drawing, "20 px acima do item");
                AssertMiss(at + new Vector2(40f, 0f), "a 40 px do centro do item não o pega");
                AssertMiss(at + new Vector2(0f, 40f), "nem acima");
            }
        }

        [UnityTest, Category("NeedsData")]
        public IEnumerator UnitPicker_CellHit_Monster()
        {
            Poring(1, 20, 22);
            Novice(2, 30, 22);
            _model.AddItem(501, 501, true, 40, 22, 6, 6, 1);
            _presenter.Sync(_model);
            yield return Loaded(1);
            yield return Loaded(2);
            yield return LoadedItem(501);
            LookAt(CellCentre(30, 22), 40f);
            Refresh();

            var away = new Vector2(5f, 5f); // longe de qualquer desenho
            AssertMiss(away, "sem célula");
            AssertHit(away, 1, TargetKind.Monster, TargetHit.Cell, "a célula do monstro", 20, 22);
            AssertHit(away, 501, TargetKind.Item, TargetHit.Cell, "a célula do item", 40, 22);
            AssertMiss(away, "jogador não é acertado pela célula", 30, 22);
            AssertMiss(away, "a célula ao lado do monstro", 21, 22);
            AssertHit(UnitRect(1).center, 1, TargetKind.Monster, TargetHit.Drawing, "o desenho vale mais que a célula", 20, 22);

            // Andando, vale a célula mostrada, não a do passo: PosX 21,6 é a célula 22, com CellX ainda em 21.
            _model.Walk(1, 20, 22, 24, 22, 1000, 1000);
            _model.Advance(1320);
            Refresh();
            _model.TryGetSlot(1, out int slot);
            Assert.AreEqual((21, 22), (_model[slot].CellX, Mathf.RoundToInt(_model[slot].PosX)), "o cenário");
            AssertHit(away, 1, TargetKind.Monster, TargetHit.Cell, "a célula mostrada", 22, 22);
            AssertMiss(away, "a célula do passo", 21, 22);
        }

        [UnityTest, Category("NeedsData")]
        public IEnumerator UnitPicker_PlayerDoesNotHideItem()
        {
            Novice(2, 20, 22);
            _model.AddItem(501, 501, true, 20, 22, 6, 6, 1);
            _presenter.Sync(_model);
            yield return Loaded(2);
            yield return LoadedItem(501);
            LookAt(CellCentre(20, 22), 40f);
            Refresh();

            // Uma área de unidade grande garante que o jogador cobre o ponto.
            const float Wide = 200f;
            var at = ItemRect(501).center;
            Assert.IsTrue(Pick(at, out var best, unitMinPx: Wide));
            Assert.AreEqual((501u, TargetKind.Item), (best.Id, best.Kind), "outro jogador não esconde o item");

            _model.OwnId = 2;
            Refresh();
            Assert.IsTrue(Pick(at, out best, unitMinPx: Wide));
            Assert.AreEqual((501u, TargetKind.Item), (best.Id, best.Kind), "nem o próprio personagem");

            _model.RemoveItem(501);
            Refresh();
            Assert.IsTrue(Pick(at, out best, unitMinPx: Wide), "o jogador estava sobre o ponto");
            Assert.AreEqual((2u, TargetKind.Own), (best.Id, best.Kind));

            // Nem o monstro, mesmo com o jogador mais perto da câmera.
            _model.OwnId = 0;
            Poring(1, 20, 23);
            _presenter.Sync(_model);
            yield return Loaded(1);
            Refresh();
            Assert.IsTrue(Pick(UnitRect(1).center, out best, unitMinPx: Wide));
            Assert.AreEqual((1u, TargetKind.Monster), (best.Id, best.Kind), "o jogador na frente não esconde o monstro");
        }

        [UnityTest, Category("NeedsData")]
        public IEnumerator UnitPicker_Portal_NoSprite()
        {
            _model.Upsert(3, EntityKind.Npc, new EntityLook { Job = 45 }, 200, 20, 22, UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);
            _presenter.Sync(_model);
            for (int i = 0; i < 60; i++) yield return null;
            LookAt(CellCentre(20, 22), 40f);
            Refresh();
            var view = _presenter.ViewOf(3);
            Assert.AreEqual(0f, view.PickRect.width, "o portal não tem desenho");

            Vector2 at = _camera.WorldToScreenPoint(view.transform.position);
            AssertHit(at, 3, TargetKind.Portal, TargetHit.Drawing, "na posição do portal");
            AssertHit(at + new Vector2(25f, 25f), 3, TargetKind.Portal, TargetHit.Drawing, "dentro da área mínima");
            AssertMiss(at + new Vector2(50f, 0f), "fora da área, ao lado");
            AssertMiss(at - new Vector2(0f, 50f), "fora da área, abaixo");
            AssertMiss(new Vector2(5f, 5f), "portal não é acertado pela célula", 20, 22);
        }

        [UnityTest, Category("NeedsData")]
        public IEnumerator UnitPicker_300Units_AllocatesNothing()
        {
            for (uint i = 0; i < 300; i++) Poring(100 + i, 5 + (int)(i % 30) * 3, 5 + (int)(i / 30) * 9);
            _model.AddItem(501, 501, true, 36, 77, 6, 6, 1);
            _presenter.Sync(_model);
            yield return Loaded(399);
            yield return LoadedItem(501);
            LookAt(_presenter.ViewOf(250).transform.position, 160f); // o campo inteiro à vista
            Refresh();

            var at = UnitRect(250).center;
            Assert.IsTrue(Pick(at, out var best, 35, 77));
            Assert.AreEqual((TargetKind.Monster, TargetHit.Drawing), (best.Kind, best.Hit));
            Assert.That(() =>
            {
                for (int i = 0; i < 100; i++) Pick(at, out _, 35, 77);
            }, UnityEngine.TestTools.Constraints.Is.Not.AllocatingGCMemory());
        }
    }
}

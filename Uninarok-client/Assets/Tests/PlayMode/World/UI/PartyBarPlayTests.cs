using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Catalog;
using Uninarok.Map;
using Uninarok.Networking.Data;
using Uninarok.Units;
using Uninarok.World.View;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0031 (plano §4.7, §6; T7.1): as barras de HP dos membros do grupo no personagem, desenhadas pelo CombatOverlay a
    // partir da sessão de verdade. As views são de um WorldPresenter do próprio teste, num mapa plano.
    [Ignore("pending T7.2")]
    public sealed class PartyBarPlayTests : PartyPlayFixture
    {
        const int OwnX = 50, OwnY = 50, BobX = 52, BobY = 50;

        MapData _map;
        AddressablesUnitAssetSource _source;
        WorldPresenter _presenter;
        GameObject _barRoot;
        RenderTexture _target;
        Camera _camera;
        CombatSettings _combat;
        CombatOverlay _overlay;

        public override void Setup()
        {
            base.Setup();
            _map = null;
            _source = null;
            _presenter = null;
            _barRoot = null;
            _target = null;
        }

        // Roda antes dos TearDown das bases: o overlay lê a sessão do rig.
        [UnityTearDown]
        public IEnumerator TearDownBars()
        {
            _presenter?.Dispose();
            yield return null;
            if (_barRoot != null) Object.Destroy(_barRoot);
            yield return null;
            _source?.Dispose();
            if (_target != null) Object.Destroy(_target);
            if (_map != null) Object.Destroy(_map);
        }

        WorldModel Model => _rig.World.Session.Model;

        IEnumerator InGameWithBars()
        {
            if (AssetDatabase.LoadMainAssetAtPath(SpriteCatalogKeys.Index(SpriteCatalogCategory.Bodies)) == null)
                Assert.Ignore("the catalog is not imported yet (Tools/Ragnarok/Import Catalog…)");
            _combat = Load<CombatSettings>("Assets/Settings/World/CombatSettings.asset");
            if (_combat == null) Assert.Ignore("no combat settings");

            // O nome que o TwoMembers dá ao próprio personagem.
            _rig.CharacterName = "One";
            yield return InGame();

            bool done = false;
            AddressablesUnitAssetSource.LoadAsync((s, e) =>
            {
                _source = s;
                done = true;
            }, SpriteCatalogCategory.GroundItems);
            for (int i = 0; i < 1800 && !done; i++) yield return null;
            Assert.IsNotNull(_source);

            _map = WorldPresenterPlayTests.FlatMap();
            _barRoot = new GameObject("Party Bars");
            _presenter = new WorldPresenter(new UnitLoader(_source), null, _barRoot.transform, _rig.Settings) { Map = _map };

            var cameraObject = new GameObject("Bar Camera");
            cameraObject.transform.SetParent(_barRoot.transform, false);
            _camera = cameraObject.AddComponent<Camera>();
            _camera.fieldOfView = 15f;
            _camera.nearClipPlane = 1f;
            _target = new RenderTexture(1280, 720, 24);
            _camera.targetTexture = _target;
            _camera.enabled = false;

            _overlay = new GameObject("Overlay").AddComponent<CombatOverlay>();
            _overlay.transform.SetParent(_barRoot.transform, false);
            _overlay.enabled = false; // desenhado pelo teste
            _overlay.Use(_rig.World.Session, _presenter, _combat);

            yield return Spawn(_rig.OwnId, OwnX, OwnY);
            _camera.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            _camera.transform.position = Feet(_rig.OwnId) - _camera.transform.forward * 40f;
        }

        IEnumerator Spawn(uint id, int x, int y)
        {
            Model.Upsert(id, EntityKind.Player, new EntityLook { Job = 0, HairStyle = 1, Sex = 1 }, 150, x, y,
                UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);
            _presenter.Sync(Model);
            bool Ready() => _presenter.ViewOf(id) is { Loaded: true } view && view.AnimationOf(PartSlot.Body) != null;
            for (int i = 0; i < 600 && !Ready(); i++) yield return null;
            Assert.IsTrue(Ready());
        }

        Vector3 Feet(uint id) => _presenter.ViewOf(id).transform.position;

        void Draw() => _overlay.Draw(_camera);

        Rect QuadRect(int quad)
        {
            var v = _overlay.BarMesh.Mesh.vertices;
            Vector2 min = _camera.WorldToScreenPoint(v[quad * 4]), max = min;
            for (int i = 1; i < 4; i++)
            {
                Vector2 s = _camera.WorldToScreenPoint(v[quad * 4 + i]);
                min = Vector2.Min(min, s);
                max = Vector2.Max(max, s);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        Color32 QuadColour(int quad) => _overlay.BarMesh.Mesh.colors32[quad * 4];

        // O quad da moldura da barra debaixo destes pés; -1 sem barra ali.
        int FrameUnder(Vector3 feet)
        {
            var under = _camera.WorldToScreenPoint(feet - Vector3.up * (_combat.BarBelowFeet * _map.CellSize));
            var colour = (Color32)_combat.BarFrame;
            for (int quad = 0; quad < _overlay.BarMesh.Count; quad++)
            {
                if (!QuadColour(quad).Equals(colour)) continue;
                var rect = QuadRect(quad);
                if (Mathf.Abs(rect.center.x - Mathf.Round(under.x)) <= 1f && Mathf.Abs(rect.yMax - Mathf.Round(under.y)) <= 0.5f) return quad;
            }
            return -1;
        }

        // A barra do membro: moldura sob os pés e, no quad seguinte, a parte cheia com a cor do próprio HP.
        void AssertMemberBar(Vector3 feet, float share, string what)
        {
            int frame = FrameUnder(feet);
            Assert.GreaterOrEqual(frame, 0, $"barra sob o membro ({what})");
            Assert.AreEqual(_combat.HpBarPx.x, QuadRect(frame).width, 0.05f, what);
            Assert.AreEqual((Color32)_combat.OwnHp, QuadColour(frame + 1), what);
            Assert.AreEqual(Mathf.Round((_combat.HpBarPx.x - 2) * share), QuadRect(frame + 1).width, 0.05f, what);
        }

        // FR-5.
        [UnityTest, Category("NeedsData")]
        public IEnumerator PartyBar_FollowsTheWalkingMember()
        {
            yield return InGameWithBars();
            yield return Spawn(BobId, BobX, BobY);
            TwoMembers();
            Hp(BobId, 50, 100);

            Draw();
            Assert.AreEqual(2, _overlay.DrawnBars, "a do próprio e a do Bob");
            Vector3 before = Feet(BobId);
            AssertMemberBar(before, 0.5f, "parado");

            Model.Walk(BobId, BobX, BobY, BobX + 4, BobY, 0, 0);
            Model.Advance(2000);
            _presenter.Sync(Model);
            Draw();
            Assert.AreNotEqual(before, Feet(BobId), "o Bob andou");
            Assert.AreEqual(2, _overlay.DrawnBars);
            AssertMemberBar(Feet(BobId), 0.5f, "depois de andar");
            Assert.AreEqual(-1, FrameUnder(before), "nada fica no lugar antigo");
        }

        // FR-5: o próprio personagem só tem a barra de HP e SP que já tinha.
        [UnityTest, Category("NeedsData")]
        public IEnumerator PartyBar_NoExtraBarOnTheOwnCharacter()
        {
            yield return InGameWithBars();
            Draw();
            Assert.AreEqual(1, _overlay.DrawnBars, "sem grupo");
            int quads = _overlay.BarMesh.Count;

            TwoMembers();
            Hp(_rig.OwnId, 10, 100);
            Draw();
            Assert.AreEqual(1, _overlay.DrawnBars, "com grupo");
            Assert.AreEqual(quads, _overlay.BarMesh.Count);
        }

        // FR-4, FR-5: sem HP recebido a barra fica escondida.
        [UnityTest, Category("NeedsData")]
        public IEnumerator PartyBar_HiddenWithoutMaxHp()
        {
            yield return InGameWithBars();
            yield return Spawn(BobId, BobX, BobY);
            TwoMembers();

            Draw();
            Assert.AreEqual(1, _overlay.DrawnBars, "só a do próprio");
            Assert.AreEqual(-1, FrameUnder(Feet(BobId)));
        }

        // FR-4, FR-5: fora da vista não há barra no mundo, e o último HP recebido vale quando o membro volta.
        [UnityTest, Category("NeedsData")]
        public IEnumerator PartyBar_OutOfView_KeepsTheLastValue()
        {
            yield return InGameWithBars();
            yield return Spawn(BobId, BobX, BobY);
            TwoMembers();
            Hp(BobId, 75, 100);
            Draw();
            Vector3 feet = Feet(BobId);
            Assert.AreEqual(2, _overlay.DrawnBars);

            Model.Vanish(BobId, VanishReason.OutOfSight, 0);
            _presenter.Sync(Model);
            Draw();
            Assert.AreEqual(1, _overlay.DrawnBars, "sem barra fora da vista");
            Assert.AreEqual(-1, FrameUnder(feet));
            Assert.IsTrue(_rig.World.Session.Party.TryGetMember(BobId, out var bob));
            Assert.AreEqual((75, 100), (bob.Hp, bob.MaxHp), "o grupo guarda o último valor");

            Hp(BobId, 50, 100);
            yield return Spawn(BobId, BobX, BobY);
            Draw();
            Assert.AreEqual(2, _overlay.DrawnBars, "de volta à vista");
            AssertMemberBar(Feet(BobId), 0.5f, "o valor recebido fora da vista, sem pacote novo");
        }
    }
}

using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Catalog;
using Uninarok.Map;
using Uninarok.Networking.Data;
using Uninarok.Units;
using Uninarok.World.View;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0031 FR-4, FR-5, FR-24, FR-27 e critério de alocação (spec 5; plano §6; T7.3, T15.5): com a janela de grupo aberta,
    // as barras dos membros no mundo e as mini-janelas dos membros (online e offline) na tela, tudo parado, o nosso código por
    // frame (Update e LateUpdate do PartyBinder e o Draw do CombatOverlay) não aloca. O trabalho interno do painel do UI Toolkit fica fora do delegado medido.
    public sealed class PartyAllocationPlayTests : PartyPlayFixture
    {
        const int OwnX = 50, OwnY = 50, BobX = 52, BobY = 50;
        const int WarmUpFrames = 20;
        const int MeasuredFrames = 120;

        AddressablesUnitAssetSource _source;
        WorldPresenter _presenter;
        MapData _map;
        GameObject _barRoot;
        RenderTexture _target;
        Camera _camera;
        CombatOverlay _overlay;

        public override void Setup()
        {
            base.Setup();
            _source = null;
            _presenter = null;
            _map = null;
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

        // O próprio e o Bob no mundo, com as views de um WorldPresenter do teste num mapa plano, e o overlay desenhado à mão.
        IEnumerator AddBars()
        {
            var combat = Load<CombatSettings>("Assets/Settings/World/CombatSettings.asset");
            if (combat == null) Assert.Ignore("no combat settings");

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
            _overlay.Use(_rig.World.Session, _presenter, combat);

            yield return Spawn(_rig.OwnId, OwnX, OwnY);
            yield return Spawn(BobId, BobX, BobY);
            _camera.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            _camera.transform.position = _presenter.ViewOf(_rig.OwnId).transform.position - _camera.transform.forward * 40f;
        }

        IEnumerator Spawn(uint id, int x, int y)
        {
            _rig.World.Session.Model.Upsert(id, EntityKind.Player, new EntityLook { Job = 0, HairStyle = 1, Sex = 1 }, 150, x, y,
                UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);
            _presenter.Sync(_rig.World.Session.Model);
            bool Ready() => _presenter.ViewOf(id) is { Loaded: true } view && view.AnimationOf(PartSlot.Body) != null;
            for (int i = 0; i < 600 && !Ready(); i++) yield return null;
            Assert.IsTrue(Ready());
        }

        // Conta alocações pelo marcador "GC.Alloc": GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity.
        static bool Allocates(Action action)
            => new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(new TestDelegate(action)).IsSuccess;

        Action PerFrame(string method) => (Action)Delegate.CreateDelegate(typeof(Action), _party,
            _party.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic));

        // As duas mini-janelas na tela, a do Bob cinza quando ele está offline.
        void AssertMinis(bool bobOnline)
        {
            var minis = _partyRoot.HudLayer.Query(className: "party-mini").ToList();
            Assert.AreEqual(2, minis.Count, "as mini-janelas dos dois membros");
            foreach (VisualElement mini in minis) Assert.IsTrue(Shown(mini) && mini.worldBound.width > 0f, "mini-janela com layout");
            int offline = 0;
            foreach (VisualElement mini in minis) if (mini.ClassListContains("party-mini--offline")) offline++;
            Assert.AreEqual(bobOnline ? 0 : 1, offline, "mini-janelas cinza");
        }

        // O que está na tela é o caso pedido: sem isso o zero não provaria nada.
        void AssertOnScreen()
        {
            Assert.IsTrue(IsOpen && Shown(PartyWindow) && PartyWindow.worldBound.width > 0f, "janela de grupo aberta com layout");
            CollectionAssert.AreEqual(new[] { "One", BobName }, RowNames);
            var bob = Row(BobName);
            Assert.IsTrue(Shown(bob.Q("party-row-hp")) && bob.worldBound.height > 0f, "HP do Bob na linha");
            Assert.AreEqual("50/100", Text(bob, "party-row-hp-text"));
            Assert.AreEqual(2, _overlay.DrawnBars, "a barra do próprio e a do Bob");
        }

        // FR-4, FR-5, FR-24.
        [UnityTest, Category("NeedsData")]
        public IEnumerator StillWindowBarsAndMinis_AllocateNothingPerFrame() => Measure(bobOnline: true);

        // FR-24: a mini-janela cinza (offline) também fica parada sem alocar.
        [UnityTest, Category("NeedsData")]
        public IEnumerator StillWindowBarsAndMinis_WithAnOfflineMember_AllocateNothingPerFrame() => Measure(bobOnline: false);

        // As mini-janelas dos dois membros, pela API do PartyMiniWindows (achado no binder por reflexão).
        void AddMinis()
        {
            object mini = _party.GetType().GetField("_mini", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_party);
            Assert.IsNotNull(mini, "o PartyMiniWindows do binder");
            foreach (var member in _rig.World.Session.Party.Members) mini.GetType().GetMethod("Add").Invoke(mini, new object[] { member });
        }

        IEnumerator Measure(bool bobOnline)
        {
            if (AssetDatabase.LoadMainAssetAtPath(SpriteCatalogKeys.Index(SpriteCatalogCategory.Bodies)) == null)
                Assert.Ignore("the catalog is not imported yet (Tools/Ragnarok/Import Catalog…)");

            yield return InGameWithParty();
            yield return AddBars();
            TwoMembers(bobOnline);
            Hp(BobId, 50, 100);
            yield return Open();
            AddMinis();
            yield return Frames(3);

            Action update = PerFrame("Update"), late = PerFrame("LateUpdate");
            Action tick = () =>
            {
                update();
                late();
                _overlay.Draw(_camera);
            };
            for (int f = 0; f < WarmUpFrames; f++) { tick(); yield return null; }
            AssertOnScreen();
            AssertMinis(bobOnline);
            Assert.IsTrue(Allocates(() => GC.KeepAlive(new byte[64])), "controle: a medição enxerga uma alocação");

            int allocating = 0;
            for (int f = 0; f < MeasuredFrames; f++)
            {
                if (Allocates(tick)) allocating++;
                if (bobOnline) Assert.AreEqual(2, _overlay.DrawnBars, "barras desenhadas no frame medido");
                yield return null;
            }
            Debug.Log($"[Party] zero-allocation: {allocating} of {MeasuredFrames} frames allocated");
            Assert.AreEqual(0, allocating, $"frames que alocam, de {MeasuredFrames} (FR-4, FR-5, FR-24)");
            AssertMinis(bobOnline);
            if (bobOnline) AssertOnScreen();

            // O delegado medido é o que atualiza esta janela: uma mudança aparece na linha só por ele.
            if (!bobOnline) yield break;
            Hp(BobId, 25, 100);
            late();
            Assert.AreEqual("25/100", Text(Row(BobName), "party-row-hp-text"));
        }
    }
}

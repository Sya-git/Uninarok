using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Catalog;
using Uninarok.Map;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.UI;
using Uninarok.Units;
using Uninarok.World.UI;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0021 FR-7 a FR-11 (PLAN-0021 4.9): o TargetBinder com o mundo, o OwnInput e um mouse simulado, sem servidor.
    // Os handles abertos são contados pelo cache de operações do ResourceManager.
    public class TargetBinderPlayTests : InputTestFixture
    {
        const uint Monster = 110000002, Drop = 501;

        readonly List<Object> _created = new List<Object>();
        WorldBootstrapPlayTests.Rig _rig;
        AddressablesUnitAssetSource _source;
        WorldPresenter _presenter;
        Mouse _mouse;
        OwnInput _input;
        UiRoot _root;
        Camera _camera;
        TargetBinder _binder;

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
            _rig = new WorldBootstrapPlayTests.Rig();
        }

        [UnityTearDown]
        public IEnumerator TearDownBinder()
        {
            UnitSystem.Camera = null;
            for (int i = _created.Count - 1; i >= 0; i--)
                if (_created[i] is GameObject go && go != null) Object.Destroy(go);
            yield return null;
            _rig.Dispose(); // o WorldBootstrap solta o presenter
            yield return null;
            _source?.Dispose();
            _source = null;
            foreach (var asset in _created)
                if (asset != null) Object.Destroy(asset);
            _created.Clear();
        }

        T Track<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        static int OpenOperations()
        {
            var count = Addressables.ResourceManager.GetType().GetProperty("OperationCacheCount", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(count, "ResourceManager.OperationCacheCount");
            return (int)count.GetValue(Addressables.ResourceManager);
        }

        static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        // Mundo no chão plano, com presenter, câmera, OwnInput e UiRoot; o binder ainda não.
        IEnumerator InGame()
        {
#if UNITY_EDITOR
            if (AssetDatabase.LoadMainAssetAtPath(SpriteCatalogKeys.Index(SpriteCatalogCategory.Bodies)) == null)
                Assert.Ignore("the catalog is not imported yet (Tools/Ragnarok/Import Catalog…)");
#endif
            bool done = false;
            AddressablesUnitAssetSource.LoadAsync((s, e) =>
            {
                _source = s;
                done = true;
            }, SpriteCatalogCategory.GroundItems);
            for (int i = 0; i < 1800 && !done; i++) yield return null;
            Assert.IsNotNull(_source);

            var uiObject = Track(new GameObject("UI Root"));
            uiObject.SetActive(false);
            uiObject.AddComponent<UIDocument>().panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _root = uiObject.AddComponent<UiRoot>();
            _root.settings = Track(ScriptableObject.CreateInstance<UiSettings>());
            _root.dialogTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/Dialog.uxml");
            _root.contextMenuTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Window/ContextMenu.uxml");
            uiObject.SetActive(true);

            var inputObject = Track(new GameObject("Input"));
            inputObject.SetActive(false);
            _input = inputObject.AddComponent<OwnInput>();
            _input.World = _rig.World;
            _input.Actions = Track(Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions")));
            inputObject.SetActive(true);

            _presenter = new WorldPresenter(new UnitLoader(_source), null, Track(new GameObject("Units")).transform, _rig.Settings);
            _rig.World.UsePresenter(_presenter);
            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();

            const int n = 400;
            var map = Track(ScriptableObject.CreateInstance<MapData>());
            var flags = new byte[n * n];
            for (int i = 0; i < flags.Length; i++) flags[i] = (byte)MapCellFlags.Walkable;
            map.Assign("flat", n, n, 1f, Vector2.zero, 1f, false, new float[n * n * 4], new byte[n * n], flags, new byte[n * n]);
            _rig.World.CompleteMap(map);

            var model = _rig.World.Session.Model;
            model.Upsert(Monster, EntityKind.Monster, new EntityLook { Job = 1002 }, 200, 153, 200, UninarokDirection.West,
                         HeadDirection.Straight, EntityState.Standing);
            model.AddItem(Drop, 501, true, 147, 200, 6, 6, 3);

            _camera = Track(new GameObject("Camera")).AddComponent<Camera>();
            _camera.fieldOfView = 15f;
            _camera.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
            _camera.transform.position = new Vector3(150.5f, 0f, 200.5f) - _camera.transform.forward * 50f;
            UnitSystem.Camera = _camera;

            bool Ready() => _presenter.ViewOf(Monster) is { Loaded: true } unit && unit.PickRect.width > 0f
                            && _presenter.ItemViewOf(Drop) is { Loaded: true };
            for (int i = 0; i < 1800 && !Ready(); i++) yield return null;
            Assert.IsTrue(Ready(), "o monstro e o item carregados");

            // O presenter ainda carrega partes (as do próprio personagem, por exemplo): a contagem de base só vale parada.
            for (int i = 0, still = 0, last = -1; i < 1800 && still < 60; i++)
            {
                int now = OpenOperations();
                still = now == last ? still + 1 : 0;
                last = now;
                yield return null;
            }
        }

        TargetBinder NewBinder()
        {
            var go = Track(new GameObject("Target Binder"));
            go.SetActive(false);
            var binder = go.AddComponent<TargetBinder>();
            binder.World = _rig.World;
            binder.Input = _input;
            binder.Root = _root;
            binder.Settings = Track(ScriptableObject.CreateInstance<TargetUiSettings>());
            binder.Styles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Target.uss");
            binder.NamesTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Target/TargetNames.uxml");
            binder.NameTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Target/TargetName.uxml");
            binder.PickupTree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Target/PickupNotice.uxml");
            go.SetActive(true);
            return binder;
        }

        // O centro do desenho na tela.
        Vector2 Over(Vector3 origin, Rect drawing)
        {
            var at = origin + _camera.transform.rotation * (Vector3)drawing.center;
            return _camera.WorldToScreenPoint(at);
        }

        IEnumerator MoveTo(Vector2 at)
        {
            Set(_mouse.position, at);
            yield return Frames();
        }

        int NameRequests => _rig.Client.SentCount(PacketIds.REQUEST_UNIT_NAME);

        static bool Visible(Label label) => label.style.display == DisplayStyle.Flex;

        [UnityTest, Category("NeedsData"), Timeout(180000)]
        public IEnumerator TargetBinder_HoverWithoutServer_ShowsNames_AndReleasesEveryHandle()
        {
            yield return InGame();
            int baseline = OpenOperations();
            _binder = NewBinder();
            yield return null;
            for (int i = 0; i < 600 && _binder.Loading; i++) yield return null;
            Assert.IsFalse(_binder.Loading);
            Assert.GreaterOrEqual(OpenOperations(), baseline + 3, "controle: a contagem enxerga as três cargas");
            _rig.Client.ClearRecords();

            // O atacado, sem o mouse sobre ele, também pede o nome.
            _rig.World.Session.Combat.Attack(Monster, true);
            yield return Frames();
            Assert.AreEqual(1, NameRequests, "alvo do ataque");

            _rig.Local.NowMs += 2000; // passa o limite de 1 pedido por segundo
            var unit = _presenter.ViewOf(Monster);
            yield return MoveTo(Over(unit.transform.position, unit.PickRect));
            Assert.AreEqual(Monster, _input.HoverTarget);
            Assert.AreEqual(2, NameRequests, "o alvo sob o mouse");
            yield return Frames(30);
            Assert.AreEqual(2, NameRequests, "parado sobre o alvo não repete");

            var name = new byte[UNIT_NAME_ACK_NPC.Size - 2];
            System.BitConverter.GetBytes(Monster).CopyTo(name, 0);
            TestPackets.Text("Poring", 24).CopyTo(name, 8);
            _rig.Client.Deliver(new UNIT_NAME_ACK_NPC(name));
            yield return Frames();
            Assert.IsTrue(Visible(_binder.View.HoverLabel));
            Assert.AreEqual("Poring", _binder.View.HoverLabel.text);

            var item = _presenter.ItemViewOf(Drop);
            yield return MoveTo(Over(item.transform.position + Vector3.up * item.Height, item.PickRect));
            Assert.AreEqual(Drop, _input.HoverTarget);
            Assert.IsTrue(Visible(_binder.View.HoverLabel), "o texto do item usa os dados carregados");
            StringAssert.EndsWith(": 3 un", _binder.View.HoverLabel.text);
            Assert.AreEqual(2, NameRequests, "item não é pedido ao servidor");

            var label = _binder.View.HoverLabel;
            Object.Destroy(_binder.gameObject);
            yield return Frames();
            Assert.IsNull(label.panel, "os rótulos saem com o binder");
            Assert.AreEqual(baseline, OpenOperations(), "handles abertos");
        }

        [UnityTest, Category("NeedsData"), Timeout(180000)]
        public IEnumerator TargetBinder_DestroyedBeforeTheLoadsEnd_ReleasesEveryHandle()
        {
            yield return InGame();
            int baseline = OpenOperations();
            _binder = NewBinder();
            _binder.SendMessage("Start"); // as cargas começam e o objeto morre no mesmo quadro
            Assert.IsTrue(_binder.Loading, "ainda carregando");
            Object.DestroyImmediate(_binder.gameObject);
            yield return Frames(60);
            Assert.AreEqual(baseline, OpenOperations(), "handles abertos");
        }
    }
}

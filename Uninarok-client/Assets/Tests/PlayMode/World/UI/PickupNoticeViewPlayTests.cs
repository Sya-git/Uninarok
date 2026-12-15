using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0021 FR-13, FR-14 (PLAN-0021 4.8): o aviso de coleta, sem servidor: eventos, dados e relógio vêm do teste.
    public class PickupNoticeViewPlayTests
    {
        const uint Potion = 501, Knife = 1201;

        GameObject _root;
        TargetUiSettings _settings;
        ClientMessageTable _messages;
        ItemTableAsset _itemTable;
        VisualElement _layer;
        PickupNoticeView _view;
        float _now;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _now = 100f;
            _root = new GameObject("Notice Root");
            _settings = ScriptableObject.CreateInstance<TargetUiSettings>();

            _messages = ScriptableObject.CreateInstance<ClientMessageTable>();
            _messages.Keys = new string[697];
            _messages.Texts = new string[697];
            _messages.Texts[52] = "Peso demais.";
            _messages.Texts[696] = " - %d obtido.";
            _itemTable = ScriptableObject.CreateInstance<ItemTableAsset>();
            _itemTable.Records = new[]
            {
                new ItemTableAsset.Record { Id = Potion, Name = "Poção Vermelha", Icon = -1, UnidentifiedIcon = -1 },
                new ItemTableAsset.Record { Id = Knife, Name = "Faca", Slots = 3, Icon = -1, UnidentifiedIcon = -1 },
            };

            var document = _root.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _layer = document.rootVisualElement;
            _view = _root.AddComponent<PickupNoticeView>();
            _view.Now = () => _now;
            var styles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Target.uss");
            Assert.IsNotNull(styles);
            _view.Init(_layer, _settings, styles, AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Target/PickupNotice.uxml"));
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_settings);
            Object.Destroy(_messages);
            Object.Destroy(_itemTable);
        }

        bool Visible => _view.Box.resolvedStyle.display == DisplayStyle.Flex;

        void LoadData(ItemDatabase items, ItemIconCache icons)
        {
            _view.SetMessages(_messages);
            _view.SetItems(items, icons);
        }

        [UnityTest]
        public IEnumerator PickupNotice_Replaces_AndExpires()
        {
            var items = new ItemDatabase(_itemTable);
            using var icons = new ItemIconCache(items);

            // Antes dos dados não há texto quebrado; quando chegam, o aviso aparece.
            _view.ShowGain(new ItemGain(Potion, 3, true, 0));
            yield return null;
            Assert.IsFalse(Visible, "sem os dados");
            LoadData(items, icons);
            yield return null;
            Assert.IsTrue(Visible);
            Assert.AreEqual("Poção Vermelha - 3 obtido.", _view.Text.text);
            Assert.AreEqual(DisplayStyle.None, _view.Icon.resolvedStyle.display, "item sem ícone");

            // No alto, no centro e sem pegar o ponteiro.
            var box = _view.Box.worldBound;
            Assert.AreEqual(_layer.worldBound.center.x, box.center.x, 2f);
            Assert.Less(box.yMax, _layer.worldBound.center.y);
            var root = _layer.Q("pickup-notice");
            root.Query<VisualElement>().ForEach(e =>
            {
                Assert.AreEqual(PickingMode.Ignore, e.pickingMode, e.GetType().Name);
                Assert.IsFalse(e.ClassListContains("ui-blocks-world"));
            });

            // O aviso novo substitui o atual e reinicia o tempo.
            _now += _settings.NoticeSeconds - 1f;
            _view.ShowGain(new ItemGain(Knife, 1, true, 7));
            yield return null;
            Assert.AreEqual("+7 Faca [3] - 1 obtido.", _view.Text.text);
            Assert.AreEqual(1, root.Query<Label>().ToList().Count, "um aviso por vez");
            _now += _settings.NoticeSeconds - 0.5f;
            yield return null;
            Assert.IsTrue(Visible, "o tempo recomeçou");

            // A recusa é só o texto da mensagem.
            _view.ShowRefused(2);
            yield return null;
            Assert.IsTrue(Visible);
            Assert.AreEqual("Peso demais.", _view.Text.text);
            Assert.AreEqual(DisplayStyle.None, _view.Icon.resolvedStyle.display);

            _now += _settings.NoticeSeconds - 0.1f;
            yield return null;
            Assert.IsTrue(Visible, "ainda dentro do tempo");
            _now += 0.2f;
            yield return null;
            Assert.IsFalse(Visible, "venceu");

            _view.ShowRefused(2);
            _view.Clear();
            yield return null;
            Assert.IsFalse(Visible, "troca de mapa");
        }

        // O ícone chega depois do aviso e entra quando a versão do cache muda.
        [UnityTest]
        public IEnumerator PickupNotice_IconArrivesLater()
        {
            if (AssetDatabase.LoadMainAssetAtPath(ClientDataKeys.ItemTable) == null)
                Assert.Ignore("os dados de item não estão importados");

            var load = ItemDatabase.LoadAsync();
            yield return load;
            var items = load.Result;
            var icons = new ItemIconCache(items);
            try
            {
                LoadData(items, icons);
                _view.ShowGain(new ItemGain(Potion, 1, true, 0));
                for (int i = 0; i < 600 && _view.Icon.sprite == null; i++) yield return null;
                Assert.That(_view.Icon.sprite != null, Is.True);
                yield return null;
                Assert.AreEqual(DisplayStyle.Flex, _view.Icon.resolvedStyle.display);
            }
            finally
            {
                _view.Clear();
                icons.Dispose();
                items.Release();
                Addressables.Release(load);
            }
        }
    }
}

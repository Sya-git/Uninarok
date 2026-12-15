using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.TestTools.Constraints;
using UnityEngine.UIElements;
using Uninarok.ClientData;
using Uninarok.Networking.Data;
using Uninarok.World.UI;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Uninarok.World.PlayTests
{
    // SPEC-0021 FR-7 a FR-11 (PLAN-0021 4.7): os nomes na tela, sem servidor: modelo, nomes, alvos e pés vêm do teste.
    public class TargetNamesViewPlayTests
    {
        const uint Monster = 110000002, Player = 2000003, Drop = 501, Npc = 110000001;

        GameObject _root;
        WorldSettings _worldSettings;
        TargetUiSettings _settings;
        ClientMessageTable _messages;
        ItemTableAsset _itemTable;
        Camera _camera;
        WorldModel _model;
        TargetNamesView _view;
        uint _hover, _marked;
        readonly Dictionary<uint, UnitName> _names = new Dictionary<uint, UnitName>();
        readonly Dictionary<uint, Vector3> _feet = new Dictionary<uint, Vector3>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _hover = _marked = 0;
            _names.Clear();
            _feet.Clear();
            _root = new GameObject("Names Root");
            _camera = SkillViewKit.NewCamera(_root.transform);
            _worldSettings = ScriptableObject.CreateInstance<WorldSettings>();
            _settings = ScriptableObject.CreateInstance<TargetUiSettings>();

            _model = new WorldModel(new SkillViewKit.OpenGrid(), _worldSettings);
            _model.Upsert(Monster, EntityKind.Monster, new EntityLook { Job = 1002 }, 200, 100, 100, UninarokDirection.South,
                          HeadDirection.Straight, EntityState.Standing);
            _model.Upsert(Npc, EntityKind.Npc, new EntityLook { Job = 112 }, 200, 101, 100, UninarokDirection.South,
                          HeadDirection.Straight, EntityState.Standing);
            SkillViewKit.Add(_model, Player, 102, 100);
            _model.AddItem(Drop, 501, true, 103, 100, 6, 6, 3);

            Name(Monster, "Poring", 1);
            Name(Npc, "Kafra#prt", 2);
            Name(Player, "Alice", 3, party: "Grupo A", guild: "Guilda B");
            _feet[Monster] = new Vector3(-2f, 0f, 0f);
            _feet[Npc] = new Vector3(-1f, 0f, 0f);
            _feet[Player] = new Vector3(2f, 0f, 0f);
            _feet[Drop] = new Vector3(1f, 0f, 0f);

            _messages = ScriptableObject.CreateInstance<ClientMessageTable>();
            _messages.Keys = new string[184];
            _messages.Texts = new string[184];
            _messages.Texts[183] = "%s : %d un";
            _itemTable = ScriptableObject.CreateInstance<ItemTableAsset>();
            _itemTable.Records = new[]
            {
                new ItemTableAsset.Record { Id = 501, Name = "Poção Vermelha", UnidentifiedName = "Poção", Icon = -1, UnidentifiedIcon = -1 },
            };

            var go = new GameObject("Names");
            go.transform.SetParent(_root.transform, false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/GamePanelSettings.asset");
            _view = go.AddComponent<TargetNamesView>();
            _view.enabled = false; // atualizada pelo teste
            _view.Model = () => _model;
            _view.Hover = () => _hover;
            _view.Marked = () => _marked;
            _view.Names = TryName;
            _view.Anchor = TryFeet;
            _view.CameraSource = () => _camera;
            var styles = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Target.uss");
            Assert.IsNotNull(styles);
            _view.Init(null, null, document.rootVisualElement, _settings, styles,
                AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Target/TargetNames.uxml"), AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/Target/TargetName.uxml"));
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_worldSettings);
            Object.Destroy(_settings);
            Object.Destroy(_messages);
            Object.Destroy(_itemTable);
        }

        bool TryName(uint id, out UnitName name) => _names.TryGetValue(id, out name);
        bool TryFeet(uint id, out Vector3 feet) => _feet.TryGetValue(id, out feet);

        void Name(uint id, string name, int version, string party = "", string guild = "") =>
            _names[id] = new UnitName { Name = name, Party = party, Guild = guild, Position = "", Version = version };

        void LoadData()
        {
            _view.SetMessages(_messages);
            _view.SetItems(new ItemDatabase(_itemTable));
        }

        // O estilo nunca escrito também tem value Flex (o zero do enum): a comparação inclui a palavra-chave.
        static bool Visible(Label label) => label.style.display == DisplayStyle.Flex;
        static float X(Label label) => label.parent.style.translate.value.x.value;

        [UnityTest]
        public IEnumerator TargetNamesView_KnownTargets_NoGcAlloc()
        {
            LoadData();
            var targets = new[] { Monster, Drop, Player, Npc };
            var texts = new[] { "Poring", "Poção Vermelha : 3 un", "Alice (Grupo A)\nGuilda B", "Kafra" };
            var colours = new[] { _settings.Monster, _settings.Item, _settings.Player, _settings.Npc };
            _marked = Monster;
            for (int i = 0; i < targets.Length; i++)
            {
                _hover = targets[i];
                _view.Refresh();
                yield return null;
                _view.Refresh();
                Assert.IsTrue(Visible(_view.HoverLabel), texts[i]);
                Assert.AreEqual(texts[i], _view.HoverLabel.text);
                Assert.AreEqual(colours[i], _view.HoverLabel.style.color.value, texts[i]);
            }

            // Parado, andando e trocando entre alvos já conhecidos.
            int frame = 0;
            TestDelegate step = () =>
            {
                _hover = targets[frame / 4 % targets.Length];
                _feet[targets[0]] = new Vector3(-2f + frame % 7 * 0.1f, 0f, 0f);
                _view.Refresh();
                frame++;
            };
            for (int i = 0; i < 40; i++)
            {
                step();
                yield return null;
            }
            int allocating = 0;
            var constraint = new AllocatingGCMemoryConstraint();
            Assert.IsTrue(constraint.ApplyTo(new TestDelegate(() => System.GC.KeepAlive(new byte[64]))).IsSuccess,
                          "controle: a medição enxerga uma alocação");
            for (int i = 0; i < 200; i++)
            {
                if (constraint.ApplyTo(step).IsSuccess) allocating++;
                yield return null;
            }
            Assert.AreEqual(0, allocating, "quadros que alocam, de 200");
            Assert.That(step, Is.Not.AllocatingGCMemory());
        }

        [UnityTest]
        public IEnumerator TargetNamesView_HidesOffScreen()
        {
            var label = _view.HoverLabel;
            Assert.AreEqual(PickingMode.Ignore, label.pickingMode);

            // Antes dos dados o item não tem texto; quando eles chegam, aparece.
            _hover = Drop;
            _view.Refresh();
            Assert.IsFalse(Visible(label), "sem os dados");
            LoadData();
            _view.Refresh();
            Assert.IsTrue(Visible(label));
            Assert.AreEqual("Poção Vermelha : 3 un", label.text);

            _hover = Monster;
            _view.Refresh();
            yield return null;
            _view.Refresh();
            Assert.IsTrue(Visible(label));
            float left = X(label);
            _feet[Monster] = new Vector3(2f, 0f, 0f);
            _view.Refresh();
            Assert.Greater(X(label), left, "o nome acompanha quem anda");

            _feet[Monster] = new Vector3(500f, 0f, 0f);
            _view.Refresh();
            Assert.IsFalse(Visible(label), "fora do pixelRect");
            _feet[Monster] = _camera.transform.position - _camera.transform.forward * 5f;
            _view.Refresh();
            Assert.IsFalse(Visible(label), "atrás da câmera");
            _feet.Remove(Monster);
            _view.Refresh();
            Assert.IsFalse(Visible(label), "sem vista");
            _feet[Monster] = Vector3.zero;
            _view.Refresh();
            Assert.IsTrue(Visible(label), "de volta à tela");

            // O servidor atualiza o nome: nada de texto antigo.
            Name(Monster, "Drops", 7);
            _view.Refresh();
            Assert.AreEqual("Drops", label.text);
            _names.Remove(Monster);
            _view.Refresh();
            Assert.IsFalse(Visible(label), "nome ainda desconhecido");

            _hover = Npc;
            _view.Refresh();
            Assert.IsTrue(Visible(label));
            _hover = 0;
            _view.Refresh();
            Assert.IsFalse(Visible(label), "o mouse saiu");
            _hover = Npc;
            _view.Refresh();
            _view.Clear();
            Assert.IsFalse(Visible(label), "troca de mapa");
        }

        [UnityTest]
        public IEnumerator TargetNamesView_NewText_IsCentredAtOnce()
        {
            LoadData();
            yield return null;
            foreach (var target in new[] { Npc, Player, Monster })
            {
                _hover = target;
                _view.Refresh();
                float first = X(_view.HoverLabel);
                yield return null;
                _view.Refresh();
                Assert.AreEqual(first, X(_view.HoverLabel), 1f, "o nome não desliza depois de aparecer");
            }
        }

        [UnityTest]
        public IEnumerator TargetNamesView_AttackTargetStays()
        {
            var hover = _view.HoverLabel;
            var attacked = _view.AttackedLabel;

            _marked = Monster;
            _view.Refresh();
            Assert.IsTrue(Visible(attacked), "sem o mouse sobre o monstro");
            Assert.AreEqual("Poring", attacked.text);
            Assert.AreEqual(_settings.Monster, attacked.style.color.value);
            Assert.IsFalse(Visible(hover));

            _hover = Monster;
            _view.Refresh();
            Assert.IsTrue(Visible(hover));
            Assert.IsFalse(Visible(attacked), "o alvo sob o mouse não se repete");

            _hover = Player;
            _view.Refresh();
            yield return null;
            _view.Refresh();
            yield return null;
            Assert.IsTrue(Visible(hover));
            Assert.IsTrue(Visible(attacked));
            Assert.Greater(hover.resolvedStyle.height, attacked.resolvedStyle.height * 1.5f, "guild na segunda linha");

            _model.SetState(Monster, EntityState.Dead);
            _view.Refresh();
            Assert.IsFalse(Visible(attacked), "o alvo morreu");

            _model.SetState(Monster, EntityState.Standing);
            _marked = 0;
            _view.Refresh();
            Assert.IsFalse(Visible(attacked), "o ataque acabou");
        }
    }
}

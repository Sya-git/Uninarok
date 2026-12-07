using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.Catalog;
using Uninarok.Map;
using Uninarok.Networking.Data;
using Uninarok.Units;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0012 FR-13, FR-6 (plano 4.12): a posição de uma entidade para os efeitos, pelo id de servidor.
    public class PresenterEffectEntitiesTests
    {
        MapData _map;
        WorldSettings _settings;
        WorldModel _model;
        AddressablesUnitAssetSource _source;
        WorldPresenter _presenter;
        GameObject _root;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
#if UNITY_EDITOR
            if (UnityEditor.AssetDatabase.LoadMainAssetAtPath(SpriteCatalogKeys.Index(SpriteCatalogCategory.Bodies)) == null)
                Assert.Ignore("the catalog is not imported yet (Tools/Ragnarok/Import Catalog…)");
#endif
            // Um mapa plano: 40 x 40 células de 0,5, altura 2, tudo andável.
            const int n = 40;
            _map = ScriptableObject.CreateInstance<MapData>();
            var flags = new byte[n * n];
            for (int i = 0; i < flags.Length; i++) flags[i] = (byte)MapCellFlags.Walkable;
            var heights = new float[n * n * 4];
            for (int i = 0; i < heights.Length; i++) heights[i] = 2f;
            _map.Assign("flat", n, n, 0.5f, new Vector2(-10f, -20f), 1f, false, heights, new byte[n * n], flags, new byte[n * n]);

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
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _presenter?.Dispose();
            yield return null;
            if (_root != null) Object.Destroy(_root);
            yield return null;
            _source?.Dispose();
            Object.Destroy(_map);
            Object.Destroy(_settings);
        }

        void Poring(uint id, int x, int y) =>
            _model.Upsert(id, EntityKind.Monster, new EntityLook { Job = 1002 }, 200, x, y, UninarokDirection.West, HeadDirection.Straight, EntityState.Standing);

        [UnityTest, Category("NeedsData")]
        public IEnumerator ACreatedUnit_GivesItsFeet_AndFollowsItsWalk()
        {
            var entities = new PresenterEffectEntities(_presenter);
            Poring(7, 10, 20);
            _presenter.Sync(_model);

            Assert.IsTrue(entities.TryGetPosition(7, out var feet));
            Assert.AreEqual(new Vector3(-10f + 10.5f * 0.5f, 2f, -20f + 20.5f * 0.5f), feet, "o centro da célula 10,20, no chão");

            _model.Walk(7, 10, 20, 15, 20, 0, 0);
            _model.Advance(500);
            _presenter.Sync(_model);
            Assert.IsTrue(entities.TryGetPosition(7, out feet));
            Assert.AreEqual(-10f + 13f * 0.5f, feet.x, 1e-4f, "2,5 células adiante");
            yield return null;
        }

        [UnityTest, Category("NeedsData")]
        public IEnumerator AnAbsentId_OrAUnitThatLeft_GivesFalse()
        {
            var entities = new PresenterEffectEntities(_presenter);
            Assert.IsFalse(entities.TryGetPosition(7, out _), "antes do primeiro sync");
            Poring(7, 10, 20);
            _presenter.Sync(_model);
            Assert.IsFalse(entities.TryGetPosition(8, out var feet), "um id que não existe");
            Assert.AreEqual(Vector3.zero, feet);

            _model.Vanish(7, VanishReason.OutOfSight, 0);
            _presenter.Sync(_model);
            Assert.IsFalse(entities.TryGetPosition(7, out _), "saiu de vista");
            yield return null;
        }
    }
}

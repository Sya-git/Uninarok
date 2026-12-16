using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.Catalog;
using Uninarok.Map;
using Uninarok.Networking.Data;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Tests;
using Uninarok.Units;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0010 FR-1, FR-12, FR-15 (PLAN-0010 4.7): map entry with the simulated connection and the real map scenes.
    public class WorldBootstrapPlayTests
    {
        internal sealed class Rig : System.IDisposable
        {
            public readonly FakeNetworkClient Client = new FakeNetworkClient();
            public readonly FakeClock Local = new FakeClock { NowMs = 1_000 };
            public readonly NetworkFlow Flow;
            public readonly WorldSettings Settings = ScriptableObject.CreateInstance<WorldSettings>();
            public readonly WorldBootstrap World;

            public Rig(CombatSettings combat = null)
            {
                Flow = new NetworkFlow(Client, Local, new NetworkSettings(), new ServerEndpoint("127.0.0.1", 6900, default, 0, 0, 0));
                var go = new GameObject("World");
                go.SetActive(false);
                World = go.AddComponent<WorldBootstrap>();
                World.Settings = Settings;
                World.Combat = combat;
                World.Connect(Client, Flow, Local);
                go.SetActive(true);
            }

            /// <summary>Nome do personagem, lido no <see cref="Enter"/>; vazio, a própria fala começa em " : ".</summary>
            public string CharacterName = "";

            byte[] Character()
            {
                var c = new Uninarok.Networking.Data.CharInfo
                {
                    CharId = 140593, Name = new Unity.Collections.FixedString32Bytes(CharacterName), Hp = 40, MaxHp = 40, DefaultWalkSpeed = 150, Class = 0, Hair = 1,
                    Sex = Uninarok.Networking.Data.AccountSex.SEX_MALE,
                };
                var b = new byte[Uninarok.Networking.Data.CharInfo.WireSize];
                var w = new Uninarok.Networking.Core.Wire.PacketWriter(b);
                c.Write(ref w);
                return b;
            }

            public uint OwnId => Flow.Context.AccountId;

            /// <summary>Login to the map server, which accepts the entry on 150,200 facing south.</summary>
            public void Enter(string map)
            {
                Flow.StartLogin("u", "p");
                Client.RaiseConnected(ConnectionRole.Login);
                Client.Deliver(TestPackets.AcceptLogin(TestPackets.ServerEntry(new byte[] { 10, 0, 0, 1 }, 6121, "First")));
                Flow.SelectServer(0);
                Client.RaiseConnected(ConnectionRole.Character);
                Client.Deliver(TestPackets.CharacterData(Character()));
                Client.Deliver(TestPackets.PinLoginState(0));
                Flow.SelectCharacter(0);
                Client.Deliver(TestPackets.MapAccepted(140593, map, new byte[] { 10, 0, 0, 2 }, 6122));
                Client.RaiseConnected(ConnectionRole.Map);
                Client.ClearRecords();
                Client.Deliver(TestPackets.AuthenticationAccepted());
            }

            public void ChangeMap(string map, int x, int y)
            {
                var b = new byte[MAP_CHANGE.Size - 2];
                System.Text.Encoding.ASCII.GetBytes(map).CopyTo(b, 0);
                b[16] = (byte)x;
                b[17] = (byte)(x >> 8);
                b[18] = (byte)y;
                b[19] = (byte)(y >> 8);
                Client.Deliver(new MAP_CHANGE(b));
            }

            public IEnumerator WaitInGame()
            {
                for (int i = 0; i < 1800 && Flow.State == FlowState.LoadingMap; i++) yield return null;
                Assert.AreEqual(FlowState.InGame, Flow.State);
            }

            public Entity Own
            {
                get
                {
                    Assert.IsTrue(World.Session.Model.TryGetSlot(OwnId, out int slot));
                    return World.Session.Model[slot];
                }
            }

            public void Dispose()
            {
                if (World != null) Object.Destroy(World.gameObject);
                Flow.Dispose();
                Object.Destroy(Settings);
            }
        }

        internal static void NeedsMap(string name)
        {
            var group = AddressableAssetSettingsDefaultObject.Settings != null ? AddressableAssetSettingsDefaultObject.Settings.FindGroup("maps") : null;
            if (group != null)
                foreach (var e in group.entries)
                    if (e.address == MapSceneKeys.Scene(name)) return;
            Assert.Ignore($"map {name} is not registered (Tools/Ragnarok/Register Map Scenes)");
        }

        static bool IsLoaded(string map)
        {
            var scene = SceneManager.GetSceneByName(map);
            return scene.IsValid() && scene.isLoaded;
        }

        Rig _rig;
        // Só o teste do som os usa; saem depois do mundo.
        AddressablesUnitAssetSource _source;
        readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp() => _rig = new Rig();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _rig.Dispose();
            for (int i = 0; i < 300 && SceneManager.sceneCount > 1; i++) yield return null;
            if (_source != null)
            {
                yield return null;
                _source.Dispose();
                _source = null;
            }
            foreach (var o in _created) Object.Destroy(o);
            _created.Clear();
        }

        T Keep<T>(T created) where T : Object
        {
            _created.Add(created);
            return created;
        }

        [UnityTest]
        public IEnumerator MissingScene_OneWarning_TheSessionIsKept_AndTheMapIsReportedLoaded()
        {
            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            int warnings = 0;
            void Count(string text, string stack, LogType type)
            {
                if (type == LogType.Warning) warnings++;
            }
            Application.logMessageReceived += Count;
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.MAP_LOADED));
            Assert.AreEqual(0, _rig.Client.DisconnectCalls);
            Assert.IsNull(_rig.World.Map);
            Assert.AreEqual((150, 200), (_rig.Own.CellX, _rig.Own.CellY), "the world is tracked");
            Assert.AreEqual(WalkRequestResult.NoPath, _rig.World.Session.Own.RequestWalk(151, 200), "nothing is known to be walkable");
            for (int i = 0; i < 30; i++) yield return null;
            Application.logMessageReceived -= Count;
            Assert.AreEqual(1, warnings, "one warning, not one per frame");
        }

        // SPEC-0017 T4.3 (FR-5; PLAN-0017 4.5): o número de dano toca o som de acerto no alvo.
        [UnityTest, Category("NeedsData")]
        public IEnumerator ADamageNumber_PlaysTheHitSoundOnTheTarget()
        {
            if (AssetDatabase.LoadMainAssetAtPath(SpriteCatalogKeys.Index(SpriteCatalogCategory.Bodies)) == null)
                Assert.Ignore("the catalog is not imported yet (Tools/Ragnarok/Import Catalog…)");
            var combat = AssetDatabase.LoadAssetAtPath<CombatSettings>("Assets/Settings/World/CombatSettings.asset");
            if (combat == null) Assert.Ignore("no combat settings");
            bool done = false;
            AddressablesUnitAssetSource.LoadAsync((s, e) =>
            {
                _source = s;
                done = true;
            }, SpriteCatalogCategory.GroundItems);
            for (int i = 0; i < 1800 && !done; i++) yield return null;
            Assert.IsNotNull(_source);

            var map = Keep(WorldPresenterPlayTests.FlatMap());
            var category = Keep(ScriptableObject.CreateInstance<SoundCategory>());
            var cue = Keep(ScriptableObject.CreateInstance<SoundCue>());
            var hits = Keep(ScriptableObject.CreateInstance<WeaponHitSounds>());
            hits.Rows[0].Sound = cue; // a mão nua do novice
            var centre = new FakeSoundCentre();
            _rig.Dispose();
            _rig = new Rig(combat);
            var world = _rig.World;
            world.Clock.Start(1_000, _rig.Local.NowMs); // sem entrada no servidor o relógio ficaria em 0
            world.CompleteMap(map);
            world.UseAssets(_source);
            world.Presenter.Sounds = new UnitSounds(centre, category, hits);
            var model = world.Session.Model;
            model.Upsert(1, EntityKind.Monster, new EntityLook { Job = 1002 }, 200, 13, 20, UninarokDirection.West, HeadDirection.Straight, EntityState.Standing);
            model.Upsert(2, EntityKind.Player, new EntityLook { Job = 0, HairStyle = 1, Sex = 1 }, 150, 12, 20, UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);
            yield return null;
            var target = world.Presenter.ViewOf(1);
            Assert.IsNotNull(target);

            world.Session.Timeline.Add(new Blow(2, 1, world.Clock.Now, 500, 300, 10, 0, 1, BlowKind.Normal, false, 0));
            yield return null;
            Assert.IsFalse(centre.Calls.Exists(c => c.Cue == cue), "nada antes do número");
            _rig.Local.NowMs += 600;
            yield return null;
            yield return null;
            var played = centre.Calls.FindAll(c => c.Cue == cue);
            Assert.AreEqual(1, played.Count);
            Assert.AreEqual(SoundCallKind.PlayOn, played[0].Kind);
            Assert.AreSame(target.transform, played[0].Unit);
            Assert.AreSame(category, played[0].Category);
        }

        [UnityTest, Category("NeedsData")]
        public IEnumerator Entry_LoadsTheMap_ThenReportsIt_AndAMapChangeSwapsTheScene()
        {
            NeedsMap("prt_fild08");
            _rig.Enter("prt_fild08.gat");
            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.MAP_LOADED), "not before the scene is there");
            Assert.AreEqual(FlowState.LoadingMap, _rig.Flow.State);
            yield return _rig.WaitInGame();
            Assert.IsTrue(IsLoaded("prt_fild08"));
            Assert.AreEqual("prt_fild08", _rig.World.Map.MapName);
            Assert.AreEqual("prt_fild08", SceneManager.GetActiveScene().name, "its lighting settings are used");
            Assert.AreEqual((150, 200), (_rig.Own.CellX, _rig.Own.CellY));

            // the same map again: the scene stays
            _rig.Client.ClearRecords();
            _rig.ChangeMap("prt_fild08.gat", 170, 300);
            yield return _rig.WaitInGame();
            Assert.AreEqual((170, 300), (_rig.Own.CellX, _rig.Own.CellY));
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.MAP_LOADED));

            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.ChangeMap("nowhere.gat", 10, 11);
            yield return _rig.WaitInGame();
            for (int i = 0; i < 300 && IsLoaded("prt_fild08"); i++) yield return null;
            Assert.IsFalse(IsLoaded("prt_fild08"), "unloaded");
            Assert.AreEqual((10, 11), (_rig.Own.CellX, _rig.Own.CellY));
        }

        // SPEC-0023 FR-17 (PLAN-0023 4.12): o progresso que a tela de carregamento lê.
        [UnityTest, Category("NeedsData")]
        public IEnumerator MapLoadProgressReachesOneOnMapReady()
        {
            NeedsMap("prt_fild08");
            Assert.AreEqual(0f, _rig.World.MapLoadProgress);
            _rig.Enter("prt_fild08.gat");
            Assert.Less(_rig.World.MapLoadProgress, 1f);
            for (int i = 0; i < 1800 && !_rig.World.MapReady; i++)
            {
                Assert.That(_rig.World.MapLoadProgress, Is.InRange(0f, 1f));
                yield return null;
            }
            Assert.IsTrue(_rig.World.MapReady);
            Assert.AreEqual(1f, _rig.World.MapLoadProgress);
        }

        [UnityTest, Category("NeedsData")]
        public IEnumerator AMapChangeWhileLoading_EndsOnTheNewMap()
        {
            NeedsMap("prt_fild08");
            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.Enter("prt_fild08.gat");
            yield return null;
            _rig.ChangeMap("nowhere.gat", 10, 11);
            yield return _rig.WaitInGame();
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.MAP_LOADED));
            Assert.AreEqual((10, 11), (_rig.Own.CellX, _rig.Own.CellY));
            for (int i = 0; i < 600 && SceneManager.sceneCount > 1; i++) yield return null;
            Assert.IsFalse(IsLoaded("prt_fild08"));
        }

        [UnityTest, Category("NeedsData")]
        public IEnumerator ADisconnect_LeavesNothing()
        {
            NeedsMap("prt_fild08");
            _rig.Enter("prt_fild08.gat");
            yield return _rig.WaitInGame();
            _rig.Client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "gone"), ConnectionRole.Map);
            Assert.IsNull(_rig.World.Session.Model);
            Assert.IsNull(_rig.World.Map);
            for (int i = 0; i < 300 && IsLoaded("prt_fild08"); i++) yield return null;
            Assert.IsFalse(IsLoaded("prt_fild08"));
        }
    }
}

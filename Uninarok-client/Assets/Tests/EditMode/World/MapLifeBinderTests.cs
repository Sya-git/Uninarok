using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Uninarok.Map;
using Uninarok.MapLife;
using Uninarok.World.View;

namespace Uninarok.World.Tests
{
    // SPEC-0006 FR-18 a FR-24 (PLAN-0006 4.18, T17.10): a ligação do clima, da noite e dos fogos; o que só nasce com pedido e o que
    // LeaveMap esvazia.
    [TestFixture]
    public sealed class MapLifeBinderTests
    {
        MomentsRig _rig;
        MapLifeBinder _binder;
        MapWeatherSettings _settings;
        VolumeProfile _profile;
        GameObject _parent;
        GameObject _cameraObject;
        readonly List<string> _warnings = new List<string>();

        [SetUp]
        public void SetUp()
        {
            // Fogos 297 e 301 estão na tabela; o 299 não.
            var db = new EffectDbBuilder()
                .Effect(MapAtmosphere.FireworkA, EffectDbBuilder.Part("fw_a.str"))
                .Effect(MapAtmosphere.FireworkC, EffectDbBuilder.Part("fw_c.str"))
                .Build();
            _rig = new MomentsRig(db);
            _binder = new MapLifeBinder(_rig.Moments, () => _rig.Now, id => db.TryGetEffect(id, out _), _warnings.Add);
            _settings = ScriptableObject.CreateInstance<MapWeatherSettings>();
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _parent = new GameObject("binder-parent");
            _cameraObject = new GameObject("binder-camera");
            var camera = _cameraObject.AddComponent<Camera>();
            _binder.UseWeather(_settings, _profile, _parent.transform, () => camera);
        }

        [TearDown]
        public void TearDown()
        {
            _binder.Leave();
            Object.DestroyImmediate(_parent);
            Object.DestroyImmediate(_cameraObject);
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_profile);
            _rig.Dispose();
        }

        [Test]
        public void NothingIsCreated_WithoutRequests()
        {
            Assert.AreEqual(0, MapWeatherVolume.Count);
            Assert.IsNull(_binder.Night);
            Assert.AreEqual(0, _binder.CloudFieldCount);
            Assert.AreEqual(0, _parent.transform.childCount);
        }

        [Test]
        public void Snow_CreatesOneSystem_AndRepeatedRequestsDoNotDuplicate()
        {
            _binder.OnMapEffect(1, MapAtmosphere.Snow);
            _binder.OnMapEffect(1, MapAtmosphere.Snow);

            Assert.AreEqual(1, MapWeatherVolume.Count);
            Assert.IsTrue(MapWeatherVolume.IsShowing(MapAtmosphere.Snow));
            Assert.AreEqual(1, _binder.Atmosphere.ActiveCount);
        }

        [Test]
        public void DifferentWeathersAdd_AndFogChangesRenderSettingsUntilLeave()
        {
            bool fog = RenderSettings.fog;
            var color = RenderSettings.fogColor;

            _binder.OnMapEffect(1, MapAtmosphere.Snow);
            _binder.OnMapEffect(1, MapAtmosphere.Fog);
            _binder.OnMapEffect(1, MapAtmosphere.Sakura);

            Assert.AreEqual(2, MapWeatherVolume.Count);
            Assert.AreEqual(3, _binder.Atmosphere.ActiveCount);
            Assert.IsTrue(RenderSettings.fog);

            _binder.Leave();
            Assert.AreEqual(fog, RenderSettings.fog);
            Assert.AreEqual(color, RenderSettings.fogColor);
        }

        [Test]
        public void Clouds_CreateOneField_PerId()
        {
            _binder.OnMapEffect(1, MapAtmosphere.Clouds);
            _binder.OnMapEffect(1, MapAtmosphere.Clouds);
            _binder.OnMapEffect(1, MapAtmosphere.CloudsDense);

            Assert.AreEqual(2, _binder.CloudFieldCount);
        }

        [Test]
        public void NightTrue_CreatesVolume_AndFalseFadesItOut()
        {
            _binder.OnNightChanged(true);
            Assert.IsNotNull(_binder.Night);
            Assert.IsTrue(_binder.Night.HasVolume);
            Assert.IsTrue(_binder.Atmosphere.Night);
            Assert.IsTrue(_cameraObject.GetComponent<Camera>().GetUniversalAdditionalCameraData().renderPostProcessing);

            _binder.OnNightChanged(false);
            _binder.Tick(MapNight.NightFadeSeconds * 2f, null, Vector3.zero, 0f);
            Assert.IsFalse(_binder.Night.HasVolume);
            Assert.IsFalse(_binder.Atmosphere.Night);
        }

        [Test]
        public void DayFirst_CreatesNoNight()
        {
            _binder.OnNightChanged(false);
            Assert.IsNull(_binder.Night);
        }

        [Test]
        public void Leave_EmptiesAtmosphere_AndDestroysWhatBelongedToTheMap()
        {
            _binder.OnMapEffect(1, MapAtmosphere.Snow);
            _binder.OnMapEffect(1, MapAtmosphere.Clouds);
            _binder.OnMapEffect(1, MapAtmosphere.Fog);
            _binder.OnNightChanged(true);
            var night = _binder.Night;

            _binder.Leave();

            Assert.AreEqual(0, _binder.Atmosphere.ActiveCount);
            Assert.IsFalse(_binder.Atmosphere.Night);
            Assert.IsNull(_binder.Night);
            Assert.IsFalse(night.HasVolume);
            Assert.AreEqual(0, MapWeatherVolume.Count);
            Assert.AreEqual(0, _binder.CloudFieldCount);
            Assert.AreEqual(0, MapEmitters.Count);
            Assert.AreEqual(0, _parent.transform.childCount);
        }

        [Test]
        public void AfterLeave_TheSameWeatherStartsAgain()
        {
            _binder.OnMapEffect(1, MapAtmosphere.Snow);
            _binder.Leave();
            _binder.OnMapEffect(1, MapAtmosphere.Snow);

            Assert.IsTrue(MapWeatherVolume.IsShowing(MapAtmosphere.Snow));
        }

        [Test]
        public void Firework_PlaysOnTheCharacterEachRequest()
        {
            _binder.OnMapEffect(7, MapAtmosphere.FireworkA);
            _binder.OnMapEffect(7, MapAtmosphere.FireworkA);
            _rig.Step(32);

            var started = _rig.Fx.Of("fw_a.str");
            Assert.AreEqual(2, started.Count);
            Assert.AreEqual(SkillPlaceKind.Unit, started[0].Place.Kind);
            Assert.AreEqual(7u, started[0].Place.UnitId);
            Assert.AreEqual(0, _warnings.Count);
        }

        [Test]
        public void FireworkOutsideTheTable_WarnsOnce()
        {
            _binder.OnMapEffect(7, MapAtmosphere.FireworkB);
            _binder.OnMapEffect(7, MapAtmosphere.FireworkB);
            _rig.Step(32);

            Assert.AreEqual(1, _warnings.Count);
            Assert.AreEqual(0, _rig.Fx.Started.Count);
        }

        [Test]
        public void WithoutSettings_WeatherIsNotShown_AndWarnsOnce()
        {
            _binder.UseWeather(null, null, _parent.transform, null);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("MapWeatherSettings"));

            _binder.OnMapEffect(1, MapAtmosphere.Snow);
            _binder.OnMapEffect(1, MapAtmosphere.Rain);

            Assert.AreEqual(0, MapWeatherVolume.Count);
            Assert.AreEqual(2, _binder.Atmosphere.ActiveCount);
        }

        static MapData MapWith(MapSkyData sky, Color? background = null)
        {
            var map = ScriptableObject.CreateInstance<MapData>();
            var settings = new MapSettings();
            if (background.HasValue) settings.AssignBackground(background.Value);
            map.AssignSettings(settings);
            map.AssignLife(null, sky);
            return map;
        }

        // FR-30: mapa sem entrada em MapData.sky não cria MapSky.
        [Test]
        public void MapWithoutSky_CreatesNoSky()
        {
            var map = MapWith(null);
            try
            {
                _binder.OnMapLoaded(map);

                Assert.IsNull(_binder.Sky);
                Assert.AreEqual(0, _parent.transform.childCount);
            }
            finally { Object.DestroyImmediate(map); }
        }

        // FR-30: mapa com entrada cria o céu sob o pai; Leave o destrói; carregar duas vezes não duplica.
        [Test]
        public void MapWithSky_CreatesSky_AndLeaveDestroysIt()
        {
            var map = MapWith(new MapSkyData { starEffect = true });
            try
            {
                _binder.OnMapLoaded(map);
                _binder.OnMapLoaded(map);

                Assert.IsNotNull(_binder.Sky);
                Assert.IsTrue(_binder.Sky.HasStars);
                Assert.AreEqual(1, _parent.transform.childCount);

                _binder.Leave();

                Assert.IsNull(_binder.Sky);
                Assert.AreEqual(0, _parent.transform.childCount);
            }
            finally { Object.DestroyImmediate(map); }
        }

        // FR-34: o fundo da câmera vem da BG_Color gravada no MapData.
        [Test]
        public void Backdrop_UsesTheBgColorOfTheMap()
        {
            var colour = new Color(0.1f, 0.2f, 0.4f, 1f);
            var map = MapWith(null, colour);
            var camera = _cameraObject.GetComponent<Camera>();
            try
            {
                MapBackdrop.Apply(camera, map.Settings);

                Assert.AreEqual(CameraClearFlags.SolidColor, camera.clearFlags);
                Assert.AreEqual(colour, camera.backgroundColor);
            }
            finally { MapBackdrop.Reset(camera); Object.DestroyImmediate(map); }
        }
    }
}

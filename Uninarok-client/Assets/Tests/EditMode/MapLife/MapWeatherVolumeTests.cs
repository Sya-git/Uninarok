using NUnit.Framework;
using UnityEngine;

namespace Uninarok.MapLife.Tests
{
    // TASKS-0006 T17.2 (FR-19 a FR-23): caixa de clima sobre o frustum no chão, taxa proporcional à área, neblina e noite sem tocar a interface.
    public class MapWeatherVolumeTests
    {
        GameObject _go;
        Camera _cam;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("weather-cam");
            _cam = _go.AddComponent<Camera>();
            _cam.fieldOfView = 15f;
            _cam.aspect = 16f / 9f;
            _cam.transform.position = new Vector3(10f, 30f, 10f);
            _cam.transform.rotation = Quaternion.Euler(50f, 0f, 0f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_go);

        static bool OnGround(Camera cam, Vector2 viewport, out Vector3 p)
        {
            var ray = cam.ViewportPointToRay(viewport);
            p = default;
            if (ray.direction.y >= 0f) return false;
            p = ray.origin + ray.direction * (-ray.origin.y / ray.direction.y);
            return true;
        }

        [Test]
        public void AreaFor_CoversFrustumOnGround()
        {
            var area = MapWeatherVolume.AreaFor(_cam);
            foreach (var v in new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) })
            {
                Assert.IsTrue(OnGround(_cam, v, out var p));
                p.y = area.center.y;
                Assert.IsTrue(area.Contains(p), $"canto {v} fora da caixa {area}");
            }
        }

        [Test]
        public void AreaFor_FollowsCameraFocus()
        {
            var before = MapWeatherVolume.AreaFor(_cam);
            _cam.transform.position += new Vector3(25f, 0f, -15f);
            var after = MapWeatherVolume.AreaFor(_cam);
            Assert.AreEqual(25f, after.center.x - before.center.x, 0.01f);
            Assert.AreEqual(-15f, after.center.z - before.center.z, 0.01f);
            Assert.AreEqual(before.size.x, after.size.x, 0.01f);
        }

        [Test]
        public void Rate_IsProportionalToArea()
        {
            var small = new Bounds(Vector3.zero, new Vector3(10f, 1f, 10f));
            var big = new Bounds(Vector3.zero, new Vector3(20f, 1f, 10f));
            var a = MapWeatherVolume.RateFor(small, 2f);
            var b = MapWeatherVolume.RateFor(big, 2f);
            Assert.AreEqual(200f, a, 0.001f);
            Assert.AreEqual(2f, b / a, 0.001f);
        }

        // FR-19 a FR-21: um ParticleSystem por clima, criado só no pedido, num suporte que segue o foco; taxa proporcional à área.
        [Test]
        public void Show_CreatesSystemPerWeather_AndFollowsFocus()
        {
            var settings = ScriptableObject.CreateInstance<MapWeatherSettings>();
            var parent = new GameObject("weather-parent");
            try
            {
                MapWeatherVolume.Initialize(settings, parent.transform);
                Assert.AreEqual(0, MapWeatherVolume.Count, "nada é criado sem pedido");
                Assert.IsFalse(MapWeatherVolume.Show(999), "id desconhecido é ignorado");
                foreach (int id in new[] { MapAtmosphere.Snow, MapAtmosphere.Rain, MapAtmosphere.Sakura, MapAtmosphere.Leaves })
                    Assert.IsTrue(MapWeatherVolume.Show(id));
                Assert.AreEqual(4, MapWeatherVolume.Count);
                Assert.IsTrue(MapWeatherVolume.Show(MapAtmosphere.Snow));
                Assert.AreEqual(4, MapWeatherVolume.Count, "pedido repetido não duplica");

                // a queda só vale se os três eixos da velocidade usam o mesmo modo de curva (senão o clima fica parado no alto)
                foreach (int id in new[] { MapAtmosphere.Snow, MapAtmosphere.Rain, MapAtmosphere.Sakura, MapAtmosphere.Leaves })
                {
                    var v = MapWeatherVolume.SystemFor(id).velocityOverLifetime;
                    Assert.AreEqual(v.x.mode, v.y.mode, $"clima {id}: modo de x e y iguais");
                    Assert.AreEqual(v.x.mode, v.z.mode, $"clima {id}: modo de x e z iguais");
                    Assert.Less(v.y.constantMax, 0f, $"clima {id}: cai");
                }

                MapWeatherVolume.UpdateFocus(_cam);
                var snow = MapWeatherVolume.SystemFor(MapAtmosphere.Snow);
                var area = MapWeatherVolume.AreaFor(_cam, 0f, settings.areaMargin);
                Assert.AreEqual(area.center.x, snow.transform.position.x, 0.01f);
                Assert.AreEqual(area.center.z, snow.transform.position.z, 0.01f);
                Assert.AreEqual(area.size.x, snow.shape.scale.x, 0.01f);
                Assert.AreEqual(MapWeatherVolume.RateFor(area, settings.snow.ratePerSquareUnit), snow.emission.rateOverTime.constant, 0.01f);

                _cam.transform.position += new Vector3(25f, 0f, -15f);
                MapWeatherVolume.UpdateFocus(_cam);
                Assert.AreEqual(area.center.x + 25f, snow.transform.position.x, 0.01f);
                Assert.AreEqual(area.center.z - 15f, snow.transform.position.z, 0.01f);
            }
            finally
            {
                MapWeatherVolume.Clear();
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(settings);
            }
        }

        [Test]
        public void Fog_TurnsOnAndRestores()
        {
            var prevEnabled = RenderSettings.fog;
            var prevMode = RenderSettings.fogMode;
            var prevColor = RenderSettings.fogColor;
            var prevStart = RenderSettings.fogStartDistance;
            var prevEnd = RenderSettings.fogEndDistance;
            var s = ScriptableObject.CreateInstance<MapWeatherSettings>();
            try
            {
                s.fogColor = new Color(0.5f, 0.6f, 0.7f, 1f);
                s.fogStart = 12f;
                s.fogEnd = 90f;
                MapWeatherVolume.ApplyFog(s);
                Assert.IsTrue(RenderSettings.fog);
                Assert.AreEqual(FogMode.Linear, RenderSettings.fogMode);
                Assert.AreEqual(s.fogColor, RenderSettings.fogColor);
                Assert.AreEqual(12f, RenderSettings.fogStartDistance);
                Assert.AreEqual(90f, RenderSettings.fogEndDistance);
                MapWeatherVolume.RestoreFog();
                Assert.AreEqual(prevEnabled, RenderSettings.fog);
                Assert.AreEqual(prevMode, RenderSettings.fogMode);
                Assert.AreEqual(prevColor, RenderSettings.fogColor);
                Assert.AreEqual(prevStart, RenderSettings.fogStartDistance);
                Assert.AreEqual(prevEnd, RenderSettings.fogEndDistance);
            }
            finally
            {
                Object.DestroyImmediate(s);
                RenderSettings.fog = prevEnabled;
                RenderSettings.fogMode = prevMode;
                RenderSettings.fogColor = prevColor;
                RenderSettings.fogStartDistance = prevStart;
                RenderSettings.fogEndDistance = prevEnd;
            }
        }

        // FR-22/FR-23, D32: o Volume global age só em câmeras cuja máscara de camadas de volume inclui a camada dele (a câmera do
        // mundo). As câmeras de miniatura e a interface (UI Toolkit, painel à parte) não a incluem e não escurecem.
        [Test]
        public void NightVolume_AffectsOnlyWorldCamera_NotInterface()
        {
            int worldMask = 1 << MapNight.VolumeLayer;
            int otherMask = ~(1 << MapNight.VolumeLayer);
            Assert.IsTrue(MapNight.AppliesTo(MapNight.VolumeLayer, worldMask));
            Assert.IsFalse(MapNight.AppliesTo(MapNight.VolumeLayer, otherMask), "câmera de UI/miniatura não recebe o Volume");
            Assert.IsFalse(MapNight.AppliesTo(MapNight.VolumeLayer, 0));
        }
    }
}

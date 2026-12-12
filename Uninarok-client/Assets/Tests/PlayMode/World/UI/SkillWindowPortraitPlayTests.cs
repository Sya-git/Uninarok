using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Data;
using Uninarok.Networking.Tests;
using Uninarok.Units;
using Uninarok.Units.Editor;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0019 FR-8 (PLAN-0019 4.8, D20-D22): o personagem sentado da janela de skills, sobre o catálogo importado (sem servidor).
    [Category("NeedsData")]
    public class SkillWindowPortraitPlayTests
    {
        const string LayerName = "UiPortrait";

        sealed class OpenGrid : IWalkGrid
        {
            public int Width => 64;
            public int Height => 64;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        AssetDatabaseUnitAssetSource _source;
        SkillWindowPortrait _portrait;
        Image _image;
        UnitView _mapView;
        WorldSettings _settings;
        int _layer;

        [SetUp]
        public void SetUp()
        {
            _source = AssetDatabaseUnitAssetSource.Create();
            if (_source == null || _source.Tables == null) Assert.Ignore("o catálogo e as tabelas de composição não estão importados");
            _layer = LayerMask.NameToLayer(LayerName);
            Assert.GreaterOrEqual(_layer, 0, "a camada " + LayerName);
            _portrait = new SkillWindowPortrait(new UnitLoader(_source), null, _layer);
            _image = new Image();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _portrait?.Dispose();
            if (_mapView != null) Object.Destroy(_mapView.gameObject);
            if (_settings != null) Object.DestroyImmediate(_settings);
            yield return null;
            _portrait = null;
            _mapView = null;
        }

        static UnitLook Novice() => new UnitLook { Kind = UnitKind.Player, JobId = (int)PlayerJob.JOB_NOVICE, Sex = AccountSex.SEX_MALE, HairStyle = 1 };

        static UnitLook Swordsman() => new UnitLook
        {
            Kind = UnitKind.Player, JobId = (int)PlayerJob.JOB_SWORDMAN, Sex = AccountSex.SEX_MALE, HairStyle = 2, HairColour = 3, Weapon = 2, WeaponItem = 1101,
        };

        [UnityTest]
        public IEnumerator Open_CreatesCameraAndTextureOnThePortraitLayer_CloseDestroysThem()
        {
            _portrait.SetLook(Novice());
            Assert.IsFalse(_portrait.IsOpen);
            Assert.IsNull(_portrait.Camera, "sem câmera antes de abrir");

            _portrait.Open(_image);
            Camera camera = _portrait.Camera;
            RenderTexture texture = _portrait.Texture;
            Assert.IsTrue(_portrait.IsOpen);
            Assert.IsNotNull(camera);
            Assert.AreEqual(_layer, camera.gameObject.layer);
            Assert.AreEqual(1 << _layer, camera.cullingMask, "só a camada do portrait");
            Assert.AreEqual(new Color(0f, 0f, 0f, 0f), camera.backgroundColor, "fundo transparente");
            Assert.AreSame(texture, camera.targetTexture);
            Assert.AreSame(texture, _image.image, "o Image mostra a textura");
            Assert.AreEqual(Mathf.CeilToInt(SkillWindowPortrait.AreaWidth), texture.width, "a área 56 x 80, na escala 1 de um Image fora do painel");
            Assert.AreEqual(Mathf.CeilToInt(SkillWindowPortrait.AreaHeight), texture.height);

            _portrait.Close();
            Assert.IsFalse(_portrait.IsOpen);
            Assert.IsNull(_portrait.Camera);
            Assert.IsNull(_portrait.Texture);
            Assert.IsNull(_image.image, "o Image fica vazio");
            Assert.IsFalse(texture.IsCreated(), "a textura foi liberada");
            yield return null;
            Assert.IsTrue(camera == null, "a câmera foi destruída");

            // Reabrir cria de novo; a cópia é a mesma.
            UnitView copy = _portrait.View;
            _portrait.Open(_image);
            Assert.IsNotNull(_portrait.Camera);
            Assert.AreSame(copy, _portrait.View, "o UnitView é reaproveitado");
            Assert.IsTrue(copy.gameObject.activeSelf);
        }

        // FR-8 (D36): o corpo sentado sai em 1:1, cerca de 49 x 70 px (captura do cliente original: 49 x 71), a ~6 px da borda esquerda da área.
        [UnityTest]
        public IEnumerator RenderedBody_IsAbout49x70Pixels_AtAbout6PxFromTheLeftEdge()
        {
            _portrait.SetLook(Novice());
            _portrait.Open(_image);
            Assert.IsTrue(_portrait.Camera.orthographic, "câmera ortográfica");
            Assert.AreEqual(SkillWindowPortrait.AreaHeight / 2f / 70f, _portrait.Camera.orthographicSize, 1e-5f, "1 px de sprite = 1 px da interface");
            for (int i = 0; i < 120 && !_portrait.View.Loaded; i++) { _portrait.Tick(0.016f); yield return null; }
            Assert.IsTrue(_portrait.View.Loaded, "a aparência carregou");
            for (int i = 0; i < 5; i++) { _portrait.Tick(0.016f); yield return null; }
            yield return new WaitForEndOfFrame();

            RenderTexture rt = _portrait.Texture;
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var readable = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            readable.Apply();
            RenderTexture.active = previous;

            int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
            Color32[] pixels = readable.GetPixels32();
            Object.Destroy(readable);
            for (int y = 0; y < rt.height; y++)
                for (int x = 0; x < rt.width; x++)
                    if (pixels[y * rt.width + x].a > 8)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
            Assert.GreaterOrEqual(maxX, 0, "algo foi desenhado");
            int w = maxX - minX + 1, h = maxY - minY + 1;
            Debug.Log("[Portrait bbox] x=" + minX + " w=" + w + " h=" + h + " feetAboveBottom=" + minY + " (textura " + rt.width + "x" + rt.height + ")");
            Assert.AreEqual(49, w, 3, "largura do corpo");
            Assert.AreEqual(70, h, 3, "altura do corpo");
            Assert.AreEqual(6, minX, 3, "borda esquerda relativa à área");
            Assert.That(minY, Is.InRange(8, 18), "pés perto da base da área");
        }

        [UnityTest]
        public IEnumerator Copy_PlaysSit_StaysFarFromTheMap_OnThePortraitLayer_AndIsNotInTheUnitSystem()
        {
            int before = UnitSystem.Count;
            _portrait.SetLook(Swordsman());
            _portrait.Open(_image);
            UnitView copy = _portrait.View;
            Assert.AreEqual(before, UnitSystem.Count, "a cópia não está no UnitSystem");

            _portrait.Tick(0f);
            Assert.AreEqual((int)PcAnimation.Sit, copy.AnimationNumber, "sentado");
            Assert.AreEqual(UninarokDirection.South, copy.Facing);
            Assert.IsFalse(copy.ShadowEnabled);
            Assert.AreEqual(SkillWindowPortrait.FarY, copy.transform.position.y, 0.001f, "longe do mapa");
            Assert.IsTrue(copy.Loaded, "a aparência carregou");
            Assert.AreEqual(Swordsman(), copy.Look);
            foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
                Assert.AreEqual(_layer, t.gameObject.layer, "camada de " + t.name);
            Assert.AreEqual(_layer, copy.ActorOf(PartSlot.Body).gameObject.layer);

            // Fechar e reabrir não põe a cópia de volta no UnitSystem (o OnEnable da cópia a registra).
            _portrait.Close();
            _portrait.Open(_image);
            Assert.AreEqual(before, UnitSystem.Count);

            // Uma nova aparência vale com a janela aberta, e as peças nascem na camada do portrait.
            _portrait.SetLook(Novice());
            _portrait.Tick(0f);
            Assert.AreEqual(Novice(), copy.Look);
            Assert.AreEqual((int)PcAnimation.Sit, copy.AnimationNumber, "continua sentado");
            foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
                Assert.AreEqual(_layer, t.gameObject.layer, "camada de " + t.name);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Doridori_AlternatesTheHeadEvery150ms_ForTwoSeconds_ThenGoesStraight_KeepingSit()
        {
            _portrait.SetLook(Novice());
            _portrait.Open(_image);
            UnitView copy = _portrait.View;
            _portrait.Tick(0f);
            Assert.AreEqual(HeadFacing.Straight, copy.HeadFacing, "reta antes");

            _portrait.Doridori();
            // Pontos no meio de cada intervalo de 150 ms: 75, 225, 375 ... ms.
            _portrait.Tick(0.075f);
            Assert.AreEqual(HeadFacing.Left, copy.HeadFacing, "começa pela esquerda");
            float t = 0.075f;
            int steps = 0;
            var expected = HeadFacing.Left;
            while (t + 0.15f < SkillWindowPortrait.DoridoriSeconds)
            {
                _portrait.Tick(0.15f);
                t += 0.15f;
                expected = expected == HeadFacing.Left ? HeadFacing.Right : HeadFacing.Left;
                Assert.AreEqual(expected, copy.HeadFacing, "em " + t.ToString("F3") + " s");
                Assert.AreEqual((int)PcAnimation.Sit, copy.AnimationNumber, "o giro não tira do Sit");
                steps++;
            }
            Assert.AreEqual(12, steps, "13 posições da cabeça em 2 s, a primeira já vista");

            _portrait.Tick(0.15f);   // passou dos 2 s
            Assert.AreEqual(HeadFacing.Straight, copy.HeadFacing, "volta reta");
            _portrait.Tick(1f);
            Assert.AreEqual(HeadFacing.Straight, copy.HeadFacing, "e fica");
            Assert.AreEqual((int)PcAnimation.Sit, copy.AnimationNumber);

            // Um novo Doridori no meio do giro recomeça a contagem, pela esquerda.
            _portrait.Doridori();
            _portrait.Tick(0.375f);
            _portrait.Doridori();
            _portrait.Tick(0.01f);
            Assert.AreEqual(HeadFacing.Left, copy.HeadFacing, "recomeçou");
            _portrait.Tick(1.9f);
            Assert.AreEqual(HeadFacing.Left, copy.HeadFacing, "ainda dentro dos 2 s do recomeço (1,91 s)");
            _portrait.Tick(0.2f);
            Assert.AreEqual(HeadFacing.Straight, copy.HeadFacing);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Portrait_DoesNotChangeTheMapUnitTheModelOrThePackets()
        {
            // O personagem do mapa: uma cópia de UnitView no UnitSystem, de pé, e a entidade do modelo.
            _mapView = UnitView.Create(new UnitLoader(_source), null, null, "Map Unit");
            _mapView.SetLook(Swordsman());
            _mapView.Play(PcAnimation.Idle);
            _mapView.Facing = UninarokDirection.East;
            _mapView.HeadFacing = HeadFacing.Right;
            _settings = ScriptableObject.CreateInstance<WorldSettings>();
            var model = new WorldModel(new OpenGrid(), _settings, 16) { OwnId = 150000 };
            var look = new EntityLook { Job = (short)PlayerJob.JOB_SWORDMAN, HairStyle = 2 };
            model.Upsert(150000, EntityKind.Player, in look, 150, 10, 10, UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);
            model.TryGetSlot(150000, out int slot);
            Entity entityBefore = model[slot];
            var client = new FakeNetworkClient();
            int countBefore = UnitSystem.Count;
            Assert.IsTrue(countBefore >= 1);

            _portrait.SetLook(Novice());
            _portrait.Open(_image);
            _portrait.Doridori();
            for (int i = 0; i < 20; i++) _portrait.Tick(0.1f);
            _portrait.Close();
            yield return null;

            Assert.AreEqual(countBefore, UnitSystem.Count, "o UnitSystem tem o mesmo número de unidades");
            Assert.AreEqual(UninarokDirection.East, _mapView.Facing);
            Assert.AreEqual(HeadFacing.Right, _mapView.HeadFacing, "a cabeça do mapa não girou");
            Assert.AreEqual((int)PcAnimation.Idle, _mapView.AnimationNumber);
            Assert.AreEqual(Swordsman(), _mapView.Look);
            Entity entityAfter = model[slot];
            Assert.AreEqual(entityBefore.Look, entityAfter.Look);
            Assert.AreEqual(entityBefore.Facing, entityAfter.Facing);
            Assert.AreEqual(entityBefore.Head, entityAfter.Head, "o modelo não vira a cabeça (o /doridori de verdade manda CHANGE_DIRECTION)");
            Assert.AreEqual(entityBefore.State, entityAfter.State);
            Assert.AreEqual(0, client.Sent.Count, "nenhum pacote sai");
        }
    }
}

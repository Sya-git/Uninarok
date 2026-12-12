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
            Assert.AreEqual(Mathf.CeilToInt(SkillWindowPortrait.AreaWidth), texture.width, "a área 56 x 96, na escala 1 de um Image fora do painel");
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

        sealed class Box
        {
            public int MinX, MaxX, MinY, MaxY, Width, Height, TextureWidth, TextureHeight;
        }

        // Abre o portrait com o look, espera carregar, lê a RenderTexture, grava o PNG em Logs/PortraitRender e mede a caixa do que foi desenhado
        // (y = 0 é a base da área).
        IEnumerator Render(UnitLook look, string pngName, Box box)
        {
            _portrait.SetLook(look);
            _portrait.Open(_image);
            Assert.IsTrue(_portrait.Camera.orthographic, "câmera ortográfica");
            Assert.AreEqual(SkillWindowPortrait.AreaHeight / 2f / 70f, _portrait.Camera.orthographicSize, 1e-5f, "1 px de sprite = 1 px da interface");
            for (int i = 0; i < 180 && !_portrait.View.Loaded; i++) { _portrait.Tick(0.016f); yield return null; }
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

            string dir = System.IO.Path.Combine(Application.dataPath, "../Logs/PortraitRender");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, pngName + ".png"), readable.EncodeToPNG());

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
            box.MinX = minX; box.MaxX = maxX; box.MinY = minY; box.MaxY = maxY;
            box.Width = maxX - minX + 1; box.Height = maxY - minY + 1;
            box.TextureWidth = rt.width; box.TextureHeight = rt.height;
            Debug.Log("[Portrait bbox] " + pngName + " x=" + minX + " w=" + box.Width + " h=" + box.Height + " feetAboveBottom=" + minY
                + " topClearance=" + (rt.height - 1 - maxY) + " (textura " + rt.width + "x" + rt.height + ")");
            _portrait.Close();
        }

        // FR-8 (D36): o corpo sentado, olhando a sudeste, sai em 1:1, cerca de 56 x 76 px (medido: tão largo quanto a área), os pés a 13 px da base.
        [UnityTest]
        public IEnumerator RenderedBody_IsAboutAsWideAsTheArea76Tall_FeetAbout13PxAboveTheBase()
        {
            var box = new Box();
            yield return Render(Novice(), "novice", box);
            Assert.GreaterOrEqual(box.Width, 50, "largura do corpo (as pernas vão para a direita)");
            Assert.AreEqual(76, box.Height, 4, "altura do corpo");
            Assert.AreEqual(13, box.MinY, 3, "pés a 13 px da base da área");
            Assert.That(box.MinX, Is.InRange(0, 3), "encostado à esquerda da área");
            Assert.GreaterOrEqual(SkillWindowPortrait.AreaHeight - 1 - box.MaxY, 2f, "folga em cima");
        }

        // FR-8 (emenda 2026-12-11): cabelo e cobertura de cabeça cabem na área, com folga de 2 px ou mais em cima. O homem com cobertura
        // confere também os pés (13 px); o corpo feminino senta com a âncora ~11 px acima, por isso nele só vale a folga de cima.
        [UnityTest]
        public IEnumerator RenderedBody_WithHairAndHeadgear_DoesNotTouchTheTopOfTheArea()
        {
            var male = new UnitLook { Kind = UnitKind.Player, JobId = (int)PlayerJob.JOB_NOVICE, Sex = AccountSex.SEX_MALE, HairStyle = 1, HairColour = 3, HeadTop = HeadTopForTest };
            var box = new Box();
            yield return Render(male, "male_hair_headgear", box);
            Assert.AreEqual(13, box.MinY, 3, "pés a 13 px da base da área");
            Assert.GreaterOrEqual(SkillWindowPortrait.AreaHeight - 1 - box.MaxY, 2f, "a cabeça não toca a linha de cima (homem)");

            var female = new UnitLook { Kind = UnitKind.Player, JobId = (int)PlayerJob.JOB_NOVICE, Sex = AccountSex.SEX_FEMALE, HairStyle = HairForTest, HairColour = 3, HeadTop = HeadTopForTest };
            yield return Render(female, "female_hair_headgear", box);
            Assert.GreaterOrEqual(SkillWindowPortrait.AreaHeight - 1 - box.MaxY, 2f, "a cabeça não toca a linha de cima (mulher)");
        }

        const int HairForTest = 2, HeadTopForTest = 16;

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
            Assert.AreEqual(UninarokDirection.SouthEast, copy.Facing, "olha para baixo e à direita (FR-8)");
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
        public IEnumerator Doridori_IsOneCycle_Left150ms_Right150ms_ThenStraight_KeepingSit()
        {
            _portrait.SetLook(Novice());
            _portrait.Open(_image);
            UnitView copy = _portrait.View;
            _portrait.Tick(0f);
            Assert.AreEqual(HeadFacing.Straight, copy.HeadFacing, "reta antes");

            Assert.AreEqual(0.3f, SkillWindowPortrait.DoridoriSeconds, 1e-6f, "um ciclo único de 0,3 s");
            _portrait.Doridori();
            _portrait.Tick(0.075f);
            Assert.AreEqual(HeadFacing.Left, copy.HeadFacing, "começa pela esquerda (75 ms)");
            Assert.AreEqual((int)PcAnimation.Sit, copy.AnimationNumber, "o giro não tira do Sit");
            _portrait.Tick(0.15f);
            Assert.AreEqual(HeadFacing.Right, copy.HeadFacing, "depois a direita (225 ms)");
            _portrait.Tick(0.1f);
            Assert.AreEqual(HeadFacing.Straight, copy.HeadFacing, "e volta reta (325 ms)");
            _portrait.Tick(1f);
            Assert.AreEqual(HeadFacing.Straight, copy.HeadFacing, "e fica");
            Assert.AreEqual((int)PcAnimation.Sit, copy.AnimationNumber);

            // Um novo Doridori no meio do giro recomeça o ciclo, pela esquerda.
            _portrait.Doridori();
            _portrait.Tick(0.2f);
            Assert.AreEqual(HeadFacing.Right, copy.HeadFacing);
            _portrait.Doridori();
            _portrait.Tick(0.01f);
            Assert.AreEqual(HeadFacing.Left, copy.HeadFacing, "recomeçou");
            _portrait.Tick(0.4f);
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

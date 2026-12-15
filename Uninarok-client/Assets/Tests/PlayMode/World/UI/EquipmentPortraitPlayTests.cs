using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Data;
using Uninarok.Units;
using Uninarok.Units.Editor;
using Uninarok.World.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0027 FR-5 (PLAN-0027 4.5, D3): o personagem de frente e parado da janela Equipamentos, sobre o catálogo importado
    // (sem servidor).
    [Category("NeedsData")]
    public class EquipmentPortraitPlayTests
    {
        const string LayerName = "UiPortrait";
        const int HeadTopForTest = 16;

        AssetDatabaseUnitAssetSource _source;
        EquipmentPortrait _portrait;
        Image _image;
        int _layer;

        [SetUp]
        public void SetUp()
        {
            _source = AssetDatabaseUnitAssetSource.Create();
            if (_source == null || _source.Tables == null) Assert.Ignore("o catálogo e as tabelas de composição não estão importados");
            _layer = LayerMask.NameToLayer(LayerName);
            Assert.GreaterOrEqual(_layer, 0, "a camada " + LayerName);
            _portrait = new EquipmentPortrait(new UnitLoader(_source), null, _layer);
            _image = new Image();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _portrait?.Dispose();
            yield return null;
            _portrait = null;
        }

        static UnitLook Novice(int headTop = 0) => new UnitLook
        {
            Kind = UnitKind.Player, JobId = (int)PlayerJob.JOB_NOVICE, Sex = AccountSex.SEX_MALE, HairStyle = 1, HeadTop = (ushort)headTop,
        };

        [Ignore("pending T4.2")]
        [UnityTest]
        public IEnumerator Open_CreatesCameraAndTexture_CloseReleasesThem()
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
            Assert.AreEqual(1 << _layer, camera.cullingMask, "só a camada do retrato");
            Assert.IsTrue(camera.orthographic);
            Assert.AreEqual(EquipmentPortrait.AreaHeight / 2f / EquipmentPortrait.PixelsPerUnit, camera.orthographicSize, 1e-5f,
                "1 px de sprite = 1 px da interface");
            Assert.AreEqual(new Color(0f, 0f, 0f, 0f), camera.backgroundColor, "fundo transparente");
            Assert.AreSame(texture, camera.targetTexture);
            Assert.AreSame(texture, _image.image, "o Image mostra a textura");
            Assert.Greater(EquipmentPortrait.AreaWidth, 0f);
            Assert.Greater(EquipmentPortrait.AreaHeight, 0f);
            Assert.AreEqual(Mathf.CeilToInt(EquipmentPortrait.AreaWidth), texture.width, "escala 1 de um Image fora do painel");
            Assert.AreEqual(Mathf.CeilToInt(EquipmentPortrait.AreaHeight), texture.height);

            _portrait.Close();
            Assert.IsFalse(_portrait.IsOpen);
            Assert.IsNull(_portrait.Camera);
            Assert.IsNull(_portrait.Texture);
            Assert.IsNull(_image.image, "o Image fica vazio");
            Assert.IsFalse(texture.IsCreated(), "a textura foi liberada");
            yield return null;
            Assert.IsTrue(camera == null, "a câmera foi destruída");
        }

        [Ignore("pending T4.2")]
        [UnityTest]
        public IEnumerator Copy_FacesSouthAndIdles_FarFromTheMap_AndIsNotInTheUnitSystem()
        {
            Assert.AreEqual(-30000f, EquipmentPortrait.FarY);
            int before = UnitSystem.Count;
            _portrait.SetLook(Novice());
            _portrait.Open(_image);
            UnitView copy = _portrait.View;
            _portrait.Tick(0f);

            Assert.AreEqual(before, UnitSystem.Count, "a cópia não está no UnitSystem");
            Assert.AreEqual((int)PcAnimation.Idle, copy.AnimationNumber, "parado");
            Assert.AreEqual(UninarokDirection.South, copy.Facing, "de frente (FR-5)");
            Assert.AreEqual(HeadFacing.Straight, copy.HeadFacing, "sem giro de cabeça");
            Assert.IsFalse(copy.ShadowEnabled);
            Assert.AreEqual(EquipmentPortrait.FarY, copy.transform.position.y, 0.001f);
            foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
                Assert.AreEqual(_layer, t.gameObject.layer, "camada de " + t.name);

            _portrait.Close();
            _portrait.Open(_image);
            Assert.AreSame(copy, _portrait.View, "o UnitView é reaproveitado");
            Assert.AreEqual(before, UnitSystem.Count, "reabrir não a devolve ao UnitSystem");
            yield return null;
        }

        // FR-5: trocar de chapéu muda o personagem com a janela aberta.
        [Ignore("pending T4.2")]
        [UnityTest]
        public IEnumerator SetLook_WhileOpen_ChangesTheCopy()
        {
            _portrait.SetLook(Novice());
            _portrait.Open(_image);
            UnitView copy = _portrait.View;
            _portrait.Tick(0f);

            _portrait.SetLook(Novice(HeadTopForTest));
            _portrait.Tick(0f);
            Assert.AreEqual(Novice(HeadTopForTest), copy.Look);
            Assert.AreEqual((int)PcAnimation.Idle, copy.AnimationNumber, "continua parado");
            foreach (Transform t in copy.GetComponentsInChildren<Transform>(true))
                Assert.AreEqual(_layer, t.gameObject.layer, "camada de " + t.name);
            yield return null;
        }

        [Ignore("pending T4.2")]
        [UnityTest]
        public IEnumerator Dispose_WhileOpen_ReleasesCameraTextureAndCopy()
        {
            _portrait.SetLook(Novice());
            _portrait.Open(_image);
            Camera camera = _portrait.Camera;
            RenderTexture texture = _portrait.Texture;
            UnitView copy = _portrait.View;

            _portrait.Dispose();
            _portrait = null;
            yield return null;

            Assert.IsTrue(camera == null);
            Assert.IsFalse(texture != null && texture.IsCreated());
            Assert.IsTrue(copy == null);
            Assert.IsNull(_image.image);
        }
    }
}

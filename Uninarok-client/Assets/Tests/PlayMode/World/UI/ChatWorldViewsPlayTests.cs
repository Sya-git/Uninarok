using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.Sprites;
using Uninarok.UI;
using Uninarok.World.View;
using Object = UnityEngine.Object;

namespace Uninarok.World.PlayTests
{
    // SPEC-0022 FR-9, FR-20 (plano §4.7, §4.8; T5.1): balões e emotes sobre as unidades. A cabeça da unidade, a câmera e o
    // sprite do emote são trocados pelo teste (ChatBinder.Head, CameraSource e EmoteSprites, antes do Start), então não
    // dependem dos dados do cliente. Escritos antes do código.
    // SPEC-0022 FR-23 a FR-25 (plano §4.7; T6.1): as placas de sala (classe chat-room-plate, cadeado
    // chat-room-plate__lock) e o clique nelas; a janela da sala é a UiWindow "chat.room".
    public class ChatWorldViewsPlayTests : ChatPlayFixture
    {
        const string BalloonClass = "chat-balloon";
        const uint MonsterId = 3000001;
        const int OneCycleType = 3;
        const string PlateClass = "chat-room-plate";
        const string LockClass = "chat-room-plate__lock";
        const string PasswordFieldClass = "ui-dialog__field";
        const uint ChatId = 501;
        const byte Private = 0, Public = 1, PkZone = 3;

        Camera _camera;
        Vector3 _head;
        bool _unitsInSight;
        SpriteAnimation _emotes;

        // ---- montagem ----

        protected override void ConfigureChat()
        {
            if (_camera == null)
            {
                _head = Vector3.zero;
                _camera = Track(new GameObject("Camera")).AddComponent<Camera>();
                _camera.orthographic = true;
                _camera.orthographicSize = 5f;
                _camera.transform.position = new Vector3(0f, 0f, -10f);
                _emotes = BuildEmotes();
            }

            _unitsInSight = true;
            SetMember(_chat, "Head", new UnitHead(HeadOf));
            SetMember(_chat, "CameraSource", new Func<Camera>(() => _camera));
            SetMember(_chat, "EmoteSprites", new Action<int, Action<SpriteAnimation, int>>(LoadEmote));
        }

        public override void Setup()
        {
            base.Setup();
            _camera = null;
        }

        bool HeadOf(uint id, Camera camera, out Vector3 head)
        {
            head = _head;
            return _unitsInSight;
        }

        // Tipos 0 e 2 têm ações longas; o 3 dura 200 ms; os outros não têm ação (nada é chamado).
        void LoadEmote(int type, Action<SpriteAnimation, int> loaded)
        {
            if (type == 0) loaded(_emotes, 0);
            else if (type == 2) loaded(_emotes, 1);
            else if (type == OneCycleType) loaded(_emotes, 2);
        }

        SpriteAnimation BuildEmotes()
        {
            var animation = Make<SpriteAnimation>();
            animation.PixelsPerUnit = 10f;
            animation.FileActionCount = 3;
            animation.ActionMap = new short[] { 0, 1, 2 };
            animation.Actions = new[]
            {
                new SpriteAnimation.ActionData { FirstFrame = 0, FrameCount = 1, FrameMs = 60000f },
                new SpriteAnimation.ActionData { FirstFrame = 0, FrameCount = 1, FrameMs = 60000f },
                new SpriteAnimation.ActionData { FirstFrame = 0, FrameCount = 1, FrameMs = 200f },
            };
            animation.Frames = new[] { new SpriteAnimation.FrameData { FirstLayer = 0, LayerCount = 0, EventId = -1 } };
            return animation;
        }

        // ---- ajudas ----

        static bool Shown(VisualElement element) =>
            element.resolvedStyle.display != DisplayStyle.None && element.resolvedStyle.visibility == Visibility.Visible;

        Label[] Balloons => _root.WorldLayer.Query<Label>(className: BalloonClass).ToList().Where(Shown).ToArray();

        Label OnlyBalloon
        {
            get
            {
                var balloons = Balloons;
                Assert.AreEqual(1, balloons.Length, "balões: " + string.Join(" | ", balloons.Select(b => b.text)));
                return balloons[0];
            }
        }

        SpriteActor[] Emotes => Object.FindObjectsByType<SpriteActor>()
            .Where(a => a.Data == _emotes && a.isActiveAndEnabled).ToArray();

        void Say(uint unit, string text) => _rig.Client.Deliver(new UNIT_MESSAGE(Hex(Le(unit) + Chars(text) + "00")));

        void Emote(uint unit, int type) => _rig.Client.Deliver(new EMOTION(Hex(Le(unit) + $"{type:X2}")));

        IEnumerator ChangeMap()
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("elsewhere.*no converted scene"));
            _rig.ChangeMap("elsewhere.gat", 10, 10);
            yield return _rig.WaitInGame();
            yield return Frames(5);
        }

        static IEnumerator Wait(float seconds)
        {
            for (float end = Time.unscaledTime + seconds; Time.unscaledTime < end;) yield return null;
            yield return Frames();
        }

        // ---- balões (T5.3) ----

        [UnityTest]
        public IEnumerator Balloon_AppearsOverTheSpeaker_AndFollowsIt()
        {
            yield return InGameWithChat();
            SpawnPlayer();

            Say(PlayerId, "Bob : oi");
            yield return Frames(5);
            var balloon = OnlyBalloon;
            Assert.AreEqual("Bob : oi", balloon.text);
            float before = balloon.worldBound.center.x;

            _head = new Vector3(2f, 0f, 0f);
            yield return Frames(5);
            Assert.Greater(OnlyBalloon.worldBound.center.x, before + 1f, "FR-9: acompanha a unidade andando");
        }

        [UnityTest]
        public IEnumerator Balloon_GoesAwayByItself_AndTheNextLineStartsTheTimeAgain()
        {
            SetSetting("BalloonSeconds", 1f);
            yield return InGameWithChat();
            SpawnPlayer();

            Say(PlayerId, "primeira");
            yield return Wait(0.6f);
            Say(PlayerId, "segunda");
            yield return Wait(0.6f);
            Assert.AreEqual("segunda", OnlyBalloon.text, "a fala nova troca o texto e o prazo");

            yield return Wait(0.8f);
            Assert.IsEmpty(Balloons, "FR-9: some sozinho");
        }

        [UnityTest]
        public IEnumerator Balloons_AreOnePerUnit_PlainText_AndIgnoreThePointer()
        {
            yield return InGameWithChat();
            SpawnPlayer();

            Say(PlayerId, "<b>^FF0000texto");
            Say(MonsterId, "grr");
            // A própria fala: o personagem do rig não tem nome, então começa em " : ".
            _rig.Client.Deliver(new OWN_MESSAGE(Hex(Chars(" : minha") + "00")));
            yield return Frames(5);

            CollectionAssert.AreEquivalent(new[] { "<b>^FF0000texto", "grr", " : minha" }, Balloons.Select(b => b.text).ToArray());
            foreach (var balloon in Balloons)
            {
                Assert.IsFalse(balloon.enableRichText);
                Assert.AreEqual(PickingMode.Ignore, balloon.pickingMode);
            }
        }

        [UnityTest]
        public IEnumerator Balloon_ShowsWithTheWindowHidden_AndGoesWithTheUnitAndTheMap()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            SetMember(_chat, "WindowVisible", false);
            yield return Frames();

            Say(PlayerId, "oi");
            yield return Frames(5);
            Assert.AreEqual("oi", OnlyBalloon.text, "FR-5: escondida, os balões continuam");

            _unitsInSight = false;
            yield return Frames(5);
            Assert.IsEmpty(Balloons, "sem a unidade, sem balão");

            _unitsInSight = true;
            Say(PlayerId, "de novo");
            yield return Frames(5);
            yield return ChangeMap();
            Assert.IsEmpty(Balloons, "a troca de mapa apaga os balões");
        }

        // ---- emotes (T5.4) ----

        [UnityTest]
        public IEnumerator Emote_OfAMonster_AppearsOverIt_AndASecondReplacesIt()
        {
            yield return InGameWithChat();
            _head = new Vector3(3f, 1f, 0f);

            Emote(MonsterId, 0);
            yield return Frames(5);
            Assert.AreEqual(1, Emotes.Length, "FR-20: o emote aparece");
            Assert.AreEqual(0, Emotes[0].Animation);
            Assert.AreEqual(_head.x, Emotes[0].transform.position.x, 0.5f, "sobre a unidade");
            Assert.GreaterOrEqual(Emotes[0].transform.position.y, _head.y - 0.5f, "acima da cabeça");

            Emote(MonsterId, 2);
            yield return Frames(5);
            Assert.AreEqual(1, Emotes.Length, "FR-20: o novo substitui o anterior");
            Assert.AreEqual(1, Emotes[0].Animation);
        }

        [UnityTest]
        public IEnumerator Emotes_AreOnePerUnit_AndATypeWithoutActionDoesNothing()
        {
            yield return InGameWithChat();

            Emote(_rig.OwnId, 0);
            Emote(MonsterId, 2);
            Emote(PlayerId, 40);
            yield return Frames(5);

            CollectionAssert.AreEquivalent(new[] { 0, 1 }, Emotes.Select(a => a.Animation).ToArray());
        }

        [UnityTest]
        public IEnumerator Emote_PlaysOneCycle_AndGoesAwayWithTheMap()
        {
            yield return InGameWithChat();

            Emote(MonsterId, OneCycleType);
            yield return Wait(0.8f);
            Assert.IsEmpty(Emotes, "um ciclo só");

            Emote(MonsterId, 0);
            yield return Frames(5);
            yield return ChangeMap();
            Assert.IsEmpty(Emotes, "a troca de mapa apaga os emotes");
        }

        // ---- placas de sala (T6.4) ----

        VisualElement[] Plates => _root.WorldLayer.Query(className: PlateClass).ToList().Where(Shown).ToArray();

        VisualElement OnlyPlate
        {
            get
            {
                var plates = Plates;
                Assert.AreEqual(1, plates.Length, "placas: " + string.Join(" | ", plates.Select(TextsOf)));
                return plates[0];
            }
        }

        static string TextsOf(VisualElement plate) =>
            string.Join(" ", plate.Query<TextElement>().ToList().Where(Shown).Select(t => t.text));

        static bool Locked(VisualElement plate) => plate.Q(className: LockClass) is VisualElement icon && Shown(icon);

        static string Room(uint owner, int limit, int users, byte type, string title) =>
            Le(owner) + Le(ChatId) + Le16(limit) + Le16(users) + $"{type:X2}" + Chars(title);

        static string Le16(int v) => $"{v & 0xFF:X2}{(v >> 8) & 0xFF:X2}";

        void Plate(int users = 1, byte type = Public, string title = "Sala", int limit = 20) =>
            _rig.Client.Deliver(new ROOM_ENTRY(Hex(Room(PlayerId, limit, users, type, title))));

        object Rooms => GetMember(_rig.World.Session, "Rooms");

        TextField PasswordField => UiTop.Q<TextField>(className: PasswordFieldClass);

        bool RoomWindowOpen => UiTop.Q<UiWindow>("chat.room") is UiWindow window && window.IsOpen;

        // O 0x00D9 enviado, byte a byte.
        void AssertJoinSent(string password)
        {
            var packet = new ROOM_JOIN(ChatId, password);
            var bytes = new byte[packet.WireSize];
            packet.Serialize(bytes);
            Assert.AreEqual(1, Sent(PacketIds.ROOM_JOIN));
            CollectionAssert.AreEqual(bytes, _rig.Client.Sent.Last().Bytes);
        }

        [UnityTest]
        public IEnumerator Plate_ShowsTitleAndOccupancy_OverTheOwner_AndFollowsTheRoom()
        {
            yield return InGameWithChat();
            SpawnPlayer();

            Plate(users: 1, title: "Sala ção");
            yield return Frames(5);
            var plate = OnlyPlate;
            StringAssert.Contains("Sala ção", TextsOf(plate));
            StringAssert.Contains("1/20", TextsOf(plate));
            Assert.IsFalse(Locked(plate), "pública não tem cadeado");
            Assert.IsTrue(plate.ClassListContains("ui-blocks-world"));
            float before = plate.worldBound.center.x;

            _head = new Vector3(2f, 0f, 0f);
            yield return Frames(5);
            Assert.Greater(OnlyPlate.worldBound.center.x, before + 1f, "acompanha o dono");

            Plate(users: 2, title: "Sala ção");
            yield return Frames(5);
            StringAssert.Contains("2/20", TextsOf(OnlyPlate), "FR-24: alguém entrou");

            _rig.Client.Deliver(new ROOM_CHANGE(Hex(Room(PlayerId, 10, 2, Private, "Outra"))));
            yield return Frames(5);
            StringAssert.Contains("Outra", TextsOf(OnlyPlate));
            StringAssert.Contains("2/10", TextsOf(OnlyPlate));
            Assert.IsTrue(Locked(OnlyPlate), "privada tem cadeado");

            _rig.Client.Deliver(new ROOM_REMOVE(Hex(Le(ChatId))));
            yield return Frames(5);
            Assert.IsEmpty(Plates, "FR-24: a sala fechou");
        }

        [UnityTest]
        public IEnumerator Plate_HidesWithTheOwnerOutOfSight()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            Plate();
            yield return Frames(5);
            Assert.AreEqual(1, Plates.Length);

            _unitsInSight = false;
            yield return Frames(5);
            Assert.IsEmpty(Plates, "dono fora da vista");

            _unitsInSight = true;
            yield return Frames(5);
            Assert.AreEqual(1, Plates.Length);
        }

        [UnityTest, Ignore("pending: limpeza das placas na troca de mapa (BACKLOG, SPEC-0022 T6.2)")]
        public IEnumerator Plate_GoesWithTheMap()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            Plate();
            yield return Frames(5);
            Assert.AreEqual(1, Plates.Length);

            yield return ChangeMap();
            Assert.IsEmpty(Plates, "a troca de mapa apaga as placas");
        }

        [UnityTest]
        public IEnumerator Plate_OfMyOwnRoom_AppearsAfterTheAck()
        {
            yield return InGameWithChat();

            Assert.IsTrue((bool)Call(Rooms, "Create", "Minha sala", 20, true, ""));
            _rig.Client.Deliver(new ROOM_CREATE_ACK(Hex("00")));
            yield return Frames(5);

            StringAssert.Contains("Minha sala", TextsOf(OnlyPlate));
            StringAssert.Contains("1/20", TextsOf(OnlyPlate));
        }

        [UnityTest]
        public IEnumerator Click_OnAPublicPlate_AsksToJoin_WithoutADialog()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            Plate();
            yield return Frames(5);
            _rig.Client.ClearRecords();

            yield return Click(OnlyPlate);

            Assert.IsNull(PasswordField);
            AssertJoinSent("");
        }

        [UnityTest]
        public IEnumerator Click_OnAPrivatePlate_AsksThePassword_AndAWrongOneDoesNotOpenTheRoom()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            Plate(type: Private);
            yield return Frames(5);
            _rig.Client.ClearRecords();

            yield return Click(OnlyPlate);
            var field = PasswordField;
            Assert.IsNotNull(field, "FR-25: caixa de senha");
            Assert.IsTrue(field.isPasswordField);
            Assert.AreEqual(8, field.maxLength);
            Assert.AreEqual(0, Sent(PacketIds.ROOM_JOIN), "só depois da senha");

            yield return Enter(field, "errada");
            AssertJoinSent("errada");

            int lines = Lines.Count;
            _rig.Client.Deliver(new ROOM_JOIN_REFUSED(Hex("01")));
            yield return Frames(5);

            Assert.AreEqual(lines + 1, Lines.Count, "FR-25: o chat diz o motivo");
            Assert.IsNull(GetMember(Rooms, "Current"));
            Assert.IsFalse(RoomWindowOpen);
        }

        [UnityTest]
        public IEnumerator Click_OnAPkZonePlate_DoesNothing()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            Plate(type: PkZone);
            yield return Frames(5);
            _rig.Client.ClearRecords();

            yield return Click(OnlyPlate);

            Assert.IsNull(PasswordField);
            Assert.AreEqual(0, Sent(PacketIds.ROOM_JOIN));
        }
    }
}

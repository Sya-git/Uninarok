using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Audio.Testing;
using Uninarok.Networking.Packets.In.Map;

namespace Uninarok.World.PlayTests
{
    // SPEC-0022 FR-11, FR-37 (plano §4.3, §4.6, D13): o som de botão do chat, com o FakeSoundCentre. Escritos antes do código
    // (T4.1; o de sala, T6.1).
    public class ChatSoundTests : ChatPlayFixture
    {
        const string OpenOnWhisper = "Abrir janela ao receber sussurro";

        int Clicks => _sounds.Calls.Count(c => c.Kind == SoundCallKind.PlayUi && c.Cue == _click);

        // A marca fica no menu do botão de destinatários.
        IEnumerator ToggleTheOption()
        {
            yield return Click(Window.Q<Button>("chat-recipients"));
            yield return Choose(OpenOnWhisper);
        }

        IEnumerator AssertTheOption(bool on, string why)
        {
            yield return Click(Window.Q<Button>("chat-recipients"));
            Assert.AreEqual(on, Item(OpenOnWhisper).ClassListContains(CheckedItemClass), why);
            yield return Click(Backdrop);
        }

        [UnityTest]
        public IEnumerator ButtonSound_PlaysTheCueOfTheSettings_AsAUiSound()
        {
            yield return InGameWithChat();
            _sounds.Clear();

            Call(_chat, "PlayButtonSound");

            Assert.AreEqual(1, Clicks);
            Assert.AreEqual(1, _sounds.Calls.Count);
        }

        [UnityTest]
        public IEnumerator ButtonSound_WithoutTheCue_WarnsAndPlaysNothing()
        {
            SetSetting("ButtonSound", null);
            yield return InGame();
            // Os logs esperados são consumidos em ordem: o do binder vem depois do aviso de mapa do InGame.
            LogAssert.Expect(LogType.Warning, new Regex("(?i)sound|som|cue"));
            yield return AddChat();
            _sounds.Clear();

            Call(_chat, "PlayButtonSound");
            Call(_chat, "PlayButtonSound");

            Assert.IsEmpty(_sounds.Calls);
        }

        [UnityTest]
        public IEnumerator NewWhisper_WithTheOptionOn_OpensTheWindowAndPlaysOnce()
        {
            yield return InGameWithChat();
            yield return ToggleTheOption();
            _sounds.Clear();

            ReceiveWhisper("Bob", "oi");
            yield return Frames(5);
            Assert.AreEqual(1, Clicks, "FR-11");
            Assert.IsNotNull(Conversation());
            Assert.IsTrue(Conversation().IsOpen);
            CollectionAssert.Contains(LinesOf(Conversation()), "( De Bob ) : oi");

            ReceiveWhisper("Bob", "de novo");
            yield return Frames(5);
            Assert.AreEqual(1, Clicks, "a janela já está aberta");
        }

        [UnityTest]
        public IEnumerator NewWhisper_WithTheOptionOff_IsSilent_AndOffIsTheDefault()
        {
            yield return InGameWithChat();
            yield return AssertTheOption(false, "vem desligada");
            _sounds.Clear();

            ReceiveWhisper("Bob", "oi");
            yield return Frames(5);

            Assert.AreEqual(0, Clicks);
            Assert.IsTrue(Conversation() == null || !Conversation().IsOpen);
        }

        [UnityTest]
        public IEnumerator Whisper_OfAWindowAlreadyOpen_IsSilent()
        {
            yield return InGameWithChat();
            yield return ToggleTheOption();
            yield return OpenWhisper("Bob");
            _sounds.Clear();

            ReceiveWhisper("Bob", "oi");
            yield return Frames(5);

            Assert.AreEqual(0, Clicks);
        }

        [UnityTest]
        public IEnumerator TheOption_IsRemembered()
        {
            yield return InGameWithChat();
            yield return ToggleTheOption();

            yield return RemoveChat();
            yield return AddChat();

            yield return AssertTheOption(true, "lembrada");
        }

        // ---- sala (FR-37) ----

        [UnityTest, Ignore("pending T6.8")]
        public IEnumerator RoomEntry_OfAnotherPerson_PlaysTheButtonSound_AndTheListOnJoiningDoesNot()
        {
            const uint chatId = 501;
            yield return InGameWithChat();
            object rooms = GetMember(_rig.World.Session, "Rooms");
            // Sala pública do Bob, 1/20, título "Sala"; entra-se nela.
            _rig.Client.Deliver(new ROOM_ENTRY(Hex(Le(PlayerId) + Le(chatId) + "1400" + "0100" + "01" + Chars("Sala"))));
            Assert.IsTrue((bool)Call(rooms, "Join", chatId, ""));
            _sounds.Clear();

            _rig.Client.Deliver(new ROOM_JOINED(Hex(Le(chatId) + Le(0u) + Member("Bob") + Le(1u) + Member("Eu"))));
            yield return Frames(5);
            Assert.AreEqual(0, Clicks, "a lista recebida ao entrar não toca");

            _rig.Client.Deliver(new ROOM_MEMBER_ENTRY(Hex("0300" + Member("Ana"))));
            yield return Frames(5);
            Assert.AreEqual(1, Clicks, "FR-37");

            _rig.Client.Deliver(new ROOM_MEMBER_EXIT(Hex("0200" + Member("Ana") + "00")));
            yield return Frames(5);
            Assert.AreEqual(1, Clicks, "a saída não toca");
        }

        // Nome de membro no fio: 24 bytes.
        static string Member(string name) => Chars(name).PadRight(48, '0');
    }
}

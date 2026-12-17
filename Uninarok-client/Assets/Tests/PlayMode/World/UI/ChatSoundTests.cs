using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Uninarok.Audio.Testing;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.UI;

namespace Uninarok.World.PlayTests
{
    // SPEC-0022 FR-11, FR-37 (plano §4.3, §4.6, D13): o som de botão do chat, com o FakeSoundCentre. Escritos antes do código
    // (T4.1; o de sala, T6.1).
    public class ChatSoundTests : ChatPlayFixture
    {
        int Clicks => _sounds.Calls.Count(c => c.Kind == SoundCallKind.PlayUi && c.Cue == _click);

        // A marca vem com a janela de grupo e amigos (SPEC-0031); aqui se liga a preferência.
        object ChatPreferences => GetMember(_chat, "Prefs");

        void TurnTheOptionOn() => SetMember(ChatPreferences, "OpenOnWhisper", true);

        bool OptionOn => (bool)GetMember(ChatPreferences, "OpenOnWhisper");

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
            TurnTheOptionOn();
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
            Assert.IsFalse(OptionOn, "vem desligada");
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
            TurnTheOptionOn();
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
            TurnTheOptionOn();

            yield return RemoveChat();
            yield return AddChat();

            Assert.IsTrue(OptionOn, "lembrada");
        }

        // ---- opções de sussurro (SPEC-0031 FR-17, plano §4.11; T14.1, código na T14.2) ----

        const string Pending = "pending T14.2";

        bool Option(string name) => (bool)GetMember(_chat, name);

        void Set(string name, bool value) => SetMember(_chat, name, value);

        // Lista de amigos de nomes dados (aid, cid, nome de 24 bytes).
        void FriendsAre(params string[] names)
        {
            string body = string.Concat(names.Select((n, i) => Le((uint)(200000 + i)) + Le((uint)(300000 + i)) + Chars(n).PadRight(48, '0')));
            _rig.Client.Deliver(new FRIEND_LIST(Hex(body)));
        }

        // Há janela de conversa aberta com o título "Conversa com <nome>".
        bool IsOpen(string name) => UiTop.Query<UiWindow>().ToList().Any(w =>
            w.name != null && w.name.StartsWith("chat.whisper.") && w.IsOpen &&
            w.Query<Label>().ToList().Any(l => string.Equals(l.text, "Conversa com " + name, System.StringComparison.OrdinalIgnoreCase)));

        [UnityTest, Ignore(Pending)]
        public IEnumerator WhisperOptions_AllStartOff_AndAreRemembered()
        {
            yield return InGameWithChat();
            Assert.IsFalse(Option("OpenOnStrangerWhisper"), "FR-17");
            Assert.IsFalse(Option("OpenOnContactWhisper"), "FR-17");
            Assert.IsFalse(Option("NotifyOnWhisper"), "FR-17");

            Set("OpenOnStrangerWhisper", true);
            Set("OpenOnContactWhisper", true);
            Set("NotifyOnWhisper", true);
            yield return RemoveChat();
            yield return AddChat();

            Assert.IsTrue(Option("OpenOnStrangerWhisper"), "lembrada");
            Assert.IsTrue(Option("OpenOnContactWhisper"), "lembrada");
            Assert.IsTrue(Option("NotifyOnWhisper"), "lembrada");
        }

        [UnityTest, Ignore(Pending)]
        public IEnumerator StrangerOption_OpensOnlyForANameOutsideTheFriendsList()
        {
            yield return InGameWithChat();
            FriendsAre("Ana");
            Set("OpenOnStrangerWhisper", true);

            ReceiveWhisper("Ana", "oi");
            yield return Frames(5);
            Assert.IsFalse(IsOpen("Ana"), "contato não abre com a opção de não-contato");

            ReceiveWhisper("Bob", "oi");
            yield return Frames(5);
            Assert.IsTrue(IsOpen("Bob"), "FR-17");
        }

        [UnityTest, Ignore(Pending)]
        public IEnumerator ContactOption_OpensOnlyForAFriend_IgnoringCase()
        {
            yield return InGameWithChat();
            FriendsAre("Ana");
            Set("OpenOnContactWhisper", true);

            ReceiveWhisper("Bob", "oi");
            yield return Frames(5);
            Assert.IsFalse(IsOpen("Bob"), "não-contato não abre com a opção de contato");

            ReceiveWhisper("aNA", "oi");
            yield return Frames(5);
            Assert.IsTrue(IsOpen("aNA"), "FR-17: sem diferenciar caixa");
        }

        [UnityTest, Ignore(Pending)]
        public IEnumerator Notify_PlaysOncePerNewPerson_WithoutOpeningTheWindow()
        {
            yield return InGameWithChat();
            Set("NotifyOnWhisper", true);
            _sounds.Clear();

            ReceiveWhisper("Bob", "oi");
            yield return Frames(5);
            Assert.AreEqual(1, Clicks, "FR-17: alguém novo toca");
            Assert.IsFalse(IsOpen("Bob"), "avisar não abre");

            ReceiveWhisper("Bob", "de novo");
            yield return Frames(5);
            Assert.AreEqual(1, Clicks, "já ouvido desde a entrada: não toca de novo");

            ReceiveWhisper("Cid", "oi");
            yield return Frames(5);
            Assert.AreEqual(2, Clicks, "outra pessoa nova toca");
        }

        [UnityTest, Ignore(Pending)]
        public IEnumerator OpeningWithoutNotify_IsSilent()
        {
            yield return InGameWithChat();
            Set("OpenOnStrangerWhisper", true);
            _sounds.Clear();

            ReceiveWhisper("Bob", "oi");
            yield return Frames(5);

            Assert.IsTrue(IsOpen("Bob"), "FR-17");
            Assert.AreEqual(0, Clicks, "abrir sozinho não toca");
        }

        [UnityTest, Ignore(Pending)]
        public IEnumerator OpeningWithNotify_PlaysOnce()
        {
            yield return InGameWithChat();
            Set("OpenOnStrangerWhisper", true);
            Set("NotifyOnWhisper", true);
            _sounds.Clear();

            ReceiveWhisper("Bob", "oi");
            yield return Frames(5);
            ReceiveWhisper("Bob", "de novo");
            yield return Frames(5);

            Assert.IsTrue(IsOpen("Bob"));
            Assert.AreEqual(1, Clicks, "FR-17: uma vez, abrindo a janela");
        }

        [UnityTest, Ignore(Pending)]
        public IEnumerator AllOff_WhisperIsSilentAndStaysClosed()
        {
            yield return InGameWithChat();
            FriendsAre("Ana");
            _sounds.Clear();

            ReceiveWhisper("Ana", "oi");
            ReceiveWhisper("Bob", "oi");
            yield return Frames(5);

            Assert.AreEqual(0, Clicks);
            Assert.IsFalse(IsOpen("Ana"));
            Assert.IsFalse(IsOpen("Bob"));
        }

        // ---- sala (FR-37) ----

        [UnityTest]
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

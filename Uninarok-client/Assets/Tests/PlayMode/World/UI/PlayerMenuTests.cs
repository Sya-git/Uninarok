using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using NUnit.Framework;
using UnityEngine.TestTools;
using Uninarok.Networking.Packets;

namespace Uninarok.World.PlayTests
{
    // SPEC-0022 FR-11, FR-12, FR-36 (plano §4.11, D11): o registro de opções do menu do jogador e as duas desta spec. Escritos
    // antes do código (T4.1).
    public class PlayerMenuTests : ChatPlayFixture
    {
        static object NewMenu()
        {
            var type = WorldUiType("PlayerMenu");
            Assert.IsNotNull(type, "sem o tipo Uninarok.World.UI.Chat.PlayerMenu");
            return Activator.CreateInstance(type, true);
        }

        static object Target(uint unit, string name)
        {
            var type = WorldUiType("PlayerMenuTarget");
            Assert.IsNotNull(type, "sem o tipo Uninarok.World.UI.Chat.PlayerMenuTarget");
            return Activator.CreateInstance(type, unit, name);
        }

        // Add(int, Func<PlayerMenuTarget, UiMenuItem?>); text null: opção ausente para o alvo.
        static void Add(object menu, int order, Func<object, string> text)
        {
            var itemType = UiType("UiMenuItem");
            var targetType = WorldUiType("PlayerMenuTarget");
            var nullable = typeof(Nullable<>).MakeGenericType(itemType);
            Func<object, object> make = target =>
            {
                string value = text(target);
                return value == null ? null : Activator.CreateInstance(itemType, value, (Action)(() => { }), false, true);
            };
            var parameter = Expression.Parameter(targetType);
            var body = Expression.Convert(
                Expression.Invoke(Expression.Constant(make), Expression.Convert(parameter, typeof(object))), nullable);
            var factory = Expression.Lambda(typeof(Func<,>).MakeGenericType(targetType, nullable), body, parameter).Compile();
            Call(menu, "Add", order, factory);
        }

        static List<object> Build(object menu, object target) =>
            ((IEnumerable)Call(menu, "Build", target)).Cast<object>().ToList();

        static string[] Texts(object menu, object target) => Build(menu, target).Select(i => (string)GetMember(i, "Text")).ToArray();

        [UnityTest, Ignore("pending T4.14")]
        public IEnumerator Build_FollowsTheOrder_NotTheRegistration()
        {
            object menu = NewMenu();
            Add(menu, 200, _ => "b");
            Add(menu, 100, _ => "a");
            Add(menu, 300, _ => "c");

            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, Texts(menu, Target(PlayerId, "Bob")));
            yield break;
        }

        [UnityTest, Ignore("pending T4.14")]
        public IEnumerator Build_LeavesOutTheOptionThatDoesNotApplyToTheTarget()
        {
            object menu = NewMenu();
            Add(menu, 1, target => (string)GetMember(target, "Name") == "Bob" ? "só do Bob" : null);
            Add(menu, 2, target => "unidade " + GetMember(target, "UnitId"));

            CollectionAssert.AreEqual(new[] { "só do Bob", "unidade 7" }, Texts(menu, Target(7, "Bob")));
            CollectionAssert.AreEqual(new[] { "unidade 8" }, Texts(menu, Target(8, null)));
            yield break;
        }

        [UnityTest, Ignore("pending T4.14")]
        public IEnumerator AnotherRegistration_AddsToTheOptionsOfThisSpec()
        {
            yield return InGameWithChat();
            object menu = GetMember(_chat, "PlayerMenu");

            Add(menu, 150, _ => "de outra spec");

            CollectionAssert.AreEqual(new[] { "Conversa 1:1", "de outra spec", "Bloquear" }, Texts(menu, Target(PlayerId, "Bob")));
        }

        [UnityTest, Ignore("pending T4.14")]
        public IEnumerator Block_SendsTheWhisperIgnore()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            ReceivePlayerName("Bob");
            yield return RequestPlayerMenu(PlayerId);

            yield return Choose("Bloquear");

            Assert.AreEqual(1, Sent(PacketIds.WHISPER_IGNORE), "FR-12: 0x00CF");
            Assert.AreEqual(0, Sent(PacketIds.GLOBAL_CHAT));
        }

        [UnityTest, Ignore("pending T4.14")]
        public IEnumerator NameThatArrivesWithTheMenuOpen_IsReadWhenTheOptionIsChosen()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            yield return RequestPlayerMenu(PlayerId);
            ReceivePlayerName("Bob");

            yield return Choose("Conversa 1:1");

            Assert.IsNotNull(Conversation());
            Assert.IsTrue(Conversation().IsOpen);
        }

        [UnityTest, Ignore("pending T4.14")]
        public IEnumerator NameStillMissing_DoesNothingButAskForItAgain()
        {
            yield return InGameWithChat();
            SpawnPlayer();
            yield return RequestPlayerMenu(PlayerId);
            _rig.Local.NowMs += 2000; // passa o limite de 1 pedido por segundo
            _rig.Client.ClearRecords();

            yield return Choose("Bloquear");

            Assert.AreEqual(1, Sent(PacketIds.REQUEST_UNIT_NAME));
            Assert.AreEqual(1, _rig.Client.Sent.Count, "nada mais");

            yield return RequestPlayerMenu(PlayerId);
            yield return Choose("Conversa 1:1");
            Assert.IsTrue(Conversation() == null || !Conversation().IsOpen);
        }
    }
}

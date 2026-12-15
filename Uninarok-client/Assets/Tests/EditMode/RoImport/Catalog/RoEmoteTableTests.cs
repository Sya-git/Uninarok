using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Catalog.Tables;

namespace Uninarok.RoImport.Tests.Catalog
{
    // SPEC-0022 FR-21 (plano §4.8, D8; T5.1): o par tipo de emote -> id de mensagem que o emotionlist declara e a lista de
    // comandos gerada dele (Data/UI/ChatEmotes.asset). Escritos antes do código: o que ainda não existe é achado por nome.
    public class RoEmoteTableTests
    {
        const string AssetPath = "Assets/Data/UI/ChatEmotes.asset";
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static object Member(object target, string name)
        {
            var type = target.GetType();
            var field = type.GetField(name, Any);
            if (field != null) return field.GetValue(target);
            var property = type.GetProperty(name, Any);
            Assert.IsNotNull(property, $"{type.Name} sem o membro {name}");
            return property.GetValue(target);
        }

        static IReadOnlyDictionary<int, int> MessageIds(string lua)
        {
            Assert.That(RoEmoteTable.TryRead(lua, out var table, out string reason), Is.True, reason);
            return (IReadOnlyDictionary<int, int>)Member(table, "MessageIds");
        }

        [Test]
        public void MessageIds_AreThePairsTheListDeclares()
        {
            // A forma do emotionlist do cliente: o nome sem MSI (o dado) vem com -1.
            const string lua = "ET_SURPRISE = 0\nET_DELIGHT = 2\nET_DICE1 = 58\n" +
                               "MSI_EMOTION_SURPRISE = 544\nMSI_EMOTION_DELIGHT = 546\n" +
                               "EMOTION_ORDERLIST = { ET_SURPRISE, ET_DELIGHT }\nEmotionList = {}\nEmotionMsgList = {}\n" +
                               "InsertEmotionListTable(ET_SURPRISE, MSI_EMOTION_SURPRISE, 0)\n" +
                               "InsertEmotionMsgListTable(ET_SURPRISE, c_GetMsgString(MSI_EMOTION_SURPRISE))\n" +
                               "InsertEmotionListTable(ET_DELIGHT, MSI_EMOTION_DELIGHT, 2)\n" +
                               "InsertEmotionMsgListTable(ET_DELIGHT, \"/delight\")\n" +
                               "InsertEmotionListTable(ET_DICE1, -1, 57)\n" +
                               "InsertEmotionMsgListTable(ET_DICE1, \"/dice\")";

            CollectionAssert.AreEquivalent(new Dictionary<int, int> { { 0, 544 }, { 2, 546 } }, MessageIds(lua));
        }

        [Test, Category(CatalogTestFiles.Category)]
        public void MessageIds_OfTheClientList()
        {
            var ids = MessageIds(CatalogTestFiles.TableLua("emotion/emotionlist.lub"));

            Assert.AreEqual(544, ids[0], "/!");
            Assert.AreEqual(545, ids[1], "/?");
            Assert.AreEqual(546, ids[2], "/ho");
            Assert.IsFalse(ids.ContainsKey(58), "o dado não tem mensagem");
        }

        [TestCase("/!", 0)]
        [TestCase("/?", 1)]
        [TestCase("/ho", 2)]
        [TestCase("/dice", 58)] // o primeiro dado
        public void ChatEmotesAsset_HasTheCommandOfTheType(string command, int type)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetPath);
            Assert.IsNotNull(asset, "sem o asset " + AssetPath);
            var entries = ((IEnumerable)Member(asset, "Entries")).Cast<object>()
                .Where(e => (string)Member(e, "Command") == command).ToList();

            Assert.AreEqual(1, entries.Count, "um emote por comando: " + command);
            Assert.AreEqual(type, (int)Member(entries[0], "Type"));
        }

        // D18: os apelidos são os declarados no cliente; "/help" fica com a ajuda do chat (FR-18).
        [Test]
        public void ChatEmotesAsset_HasTheDeclaredAliases_AndLeavesHelpToTheChat()
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetPath);
            Assert.IsNotNull(asset, "sem o asset " + AssetPath);
            var entries = ((IEnumerable)Member(asset, "Entries")).Cast<object>().ToList();
            var commands = entries.SelectMany(e => new[] { (string)Member(e, "Command") }.Concat((string[])Member(e, "Aliases"))).ToList();
            var dice = entries.Single(e => (string)Member(e, "Command") == "/dice");

            CollectionAssert.AreEqual(new[] { "/e19" }, (string[])Member(dice, "Aliases"));
            CollectionAssert.DoesNotContain(commands, "/help");
            CollectionAssert.AllItemsAreUnique(commands.Select(c => c.ToLowerInvariant()).ToList());
        }
    }
}

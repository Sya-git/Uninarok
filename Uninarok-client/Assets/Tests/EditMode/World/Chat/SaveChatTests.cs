using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0022 FR-30 (plano §4.2, §4.4, §6): /savechat. Escritos antes do código (T7.1), por reflexão. A aba atual vem de
    // OwnChat.UseCurrentTab (sem ela, a primeira) e a pasta de OwnChat.SaveFolder, que o teste troca para não escrever no
    // computador de quem roda.
    public sealed class SaveChatTests
    {
        Rig _rig;
        OwnChatKit _chat;
        string _folder;

        [SetUp]
        public void SetUp()
        {
            _rig = new Rig().ToInGame(OwnCharacterTests.Character());
            _chat = new OwnChatKit(_rig.Session);
            _folder = Path.Combine(Application.temporaryCachePath, "savechat-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count, "nenhum tratador falhou");
            _rig.Dispose();
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
            else if (File.Exists(_folder)) File.Delete(_folder);
        }

        void UseFolder(string folder) => ChatKit.Set(_chat.Chat, "SaveFolder", folder);

        void Add(string category, string text, bool markup = false)
        {
            var line = _chat.Log.NewLine(category, text);
            ChatKit.Set(line, "Markup", markup);
            ChatKit.Call(_chat.Log.Log, "Add", line);
        }

        string SavedFile()
        {
            var files = Directory.GetFiles(_folder);
            Assert.AreEqual(1, files.Length, "um arquivo por /savechat");
            StringAssert.IsMatch(@"^chat-\d{8}-\d{6}\.txt$", Path.GetFileName(files[0]));
            return files[0];
        }

        [Test, Ignore("pending T7.6")]
        public void SaveFolder_IsTheChatFolderOfThisComputer()
        {
            string expected = Path.Combine(Application.persistentDataPath, "chat");

            Assert.AreEqual(Path.GetFullPath(expected), Path.GetFullPath((string)ChatKit.Get(_chat.Chat, "SaveFolder")));
        }

        [Test, Ignore("pending T7.6")]
        public void Savechat_WritesTheLinesOfTheCurrentTab_WithoutMarkup_AndShowsThePath()
        {
            Assert.IsTrue(_chat.Log.AddTab("itens"));
            ChatKit.Set(_chat.Log.Tabs[1], "Filter", LogKit.Category("Item"));
            _chat.Log.ClearLines();
            Add("Talk", "One : fala");
            Add("Item", "Obtido: Maçã (1)");
            Add("Item", "^FF0000Aviso^000000 do servidor", markup: true);
            ChatKit.Call(_chat.Chat, "UseCurrentTab", new Func<int>(() => 1));
            UseFolder(_folder);

            _chat.Submit("/savechat");

            string file = SavedFile();
            CollectionAssert.AreEqual(new[] { "Obtido: Maçã (1)", "Aviso do servidor" }, File.ReadAllLines(file));
            StringAssert.Contains(Path.GetFileName(file), _chat.Lines.Last().Text);
            StringAssert.Contains(Path.GetFileName(_folder), _chat.Lines.Last().Text);
            Assert.AreEqual(0, _rig.Client.Sent.Count);
        }

        // Sem marcação, o ^RRGGBB é texto do jogador e fica.
        [Test, Ignore("pending T7.6")]
        public void Savechat_KeepsWhatThePlayerTyped()
        {
            Add("Talk", "One : ^FF0000oi <b>");
            UseFolder(_folder);

            _chat.Submit("/savechat");

            CollectionAssert.AreEqual(new[] { "One : ^FF0000oi <b>" }, File.ReadAllLines(SavedFile()));
        }

        [Test, Ignore("pending T7.6")]
        public void Savechat_WhenTheFileCannotBeWritten_AddsAnErrorLine()
        {
            File.WriteAllText(_folder, "um arquivo no lugar da pasta");
            UseFolder(_folder);

            _chat.Submit("/savechat");

            Assert.AreEqual("Error", _chat.Only.Kind);
        }
    }
}

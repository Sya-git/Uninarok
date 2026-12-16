using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using NUnit.Framework;
using Uninarok.Networking.Core.Transport;
using Uninarok.World.Chat;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0022 (plano §4.2, §4.4, §6; T2.1): os testes de núcleo do chat são escritos antes do código, então os tipos e
    // membros que ainda não existem são achados por nome, por reflexão.

    /// <summary>Uma <c>ChatLine</c> lida por reflexão; os enums vêm pelo nome.</summary>
    internal readonly struct Line
    {
        public readonly string Kind, Category, Text;
        public readonly uint? Color;
        public readonly bool Markup;

        public Line(object line)
        {
            Kind = ChatKit.Get(line, "Kind").ToString();
            Category = ChatKit.Get(line, "Category").ToString();
            Text = (string)ChatKit.Get(line, "Text");
            Color = (uint?)ChatKit.Get(line, "Color");
            Markup = (bool)ChatKit.Get(line, "Markup");
        }

        public override string ToString() => $"{Kind}/{Category}: {Text}";
    }

    internal static class ChatKit
    {
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        public static Type TypeOf(string name)
        {
            var type = typeof(WorldSession).Assembly.GetType("Uninarok.World.Chat." + name);
            Assert.IsNotNull(type, $"sem o tipo Uninarok.World.Chat.{name}");
            return type;
        }

        public static object New(string name) => Activator.CreateInstance(TypeOf(name), true);

        static Type Of(object target) => target as Type ?? target.GetType();

        /// <summary>Campo ou propriedade; <paramref name="target"/> pode ser um <see cref="Type"/> (estáticos e const).</summary>
        public static object Get(object target, string name)
        {
            var type = Of(target);
            var instance = target is Type ? null : target;
            var field = type.GetField(name, Any);
            if (field != null) return field.GetValue(instance);
            var property = type.GetProperty(name, Any);
            Assert.IsNotNull(property, $"{type.Name} sem o membro {name}");
            return property.GetValue(instance);
        }

        public static void Set(object target, string name, object value)
        {
            var type = target.GetType();
            var field = type.GetField(name, Any);
            if (field != null) { field.SetValue(target, value); return; }
            var property = type.GetProperty(name, Any);
            Assert.IsNotNull(property, $"{type.Name} sem o membro {name}");
            property.SetValue(target, value);
        }

        /// <summary>Chama o método pelo nome e pelo número de parâmetros; os <c>out</c> voltam em <paramref name="args"/>.</summary>
        public static object Call(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethods(Any).SingleOrDefault(m => m.Name == name && m.GetParameters().Length == args.Length);
            Assert.IsNotNull(method, $"{target.GetType().Name} sem o método {name} de {args.Length} parâmetro(s)");
            return method.Invoke(target, args);
        }

        public static void On(object target, string eventName, Delegate handler) => Event(target, eventName).AddEventHandler(target, handler);

        /// <summary>Assina um evento cujos tipos de parâmetro ainda não existem: os argumentos chegam como objetos.</summary>
        public static void OnAny(object target, string eventName, Action<object[]> handler)
        {
            var info = Event(target, eventName);
            var parameters = info.EventHandlerType.GetMethod("Invoke").GetParameters()
                .Select(p => Expression.Parameter(p.ParameterType)).ToArray();
            var body = Expression.Invoke(Expression.Constant(handler),
                Expression.NewArrayInit(typeof(object), parameters.Select(p => Expression.Convert(p, typeof(object)))));
            info.AddEventHandler(target, Expression.Lambda(info.EventHandlerType, body, parameters).Compile());
        }

        static EventInfo Event(object target, string name)
        {
            var info = target.GetType().GetEvent(name, Any);
            Assert.IsNotNull(info, $"{target.GetType().Name} sem o evento {name}");
            return info;
        }

        public static byte[] Bytes(IOutgoingPacket packet)
        {
            var bytes = new byte[packet.WireSize];
            packet.Serialize(bytes);
            return bytes;
        }

        // Windows-1252: os caracteres usados nos testes têm o mesmo valor do code point.
        public static string Chars(string s) => string.Concat(s.Select(c => ((int)c).ToString("X2")));

        public static string FixedChars(string s, int bytes) => Chars(s).PadRight(bytes * 2, '0');

        public static string Le64(long v) => Le(unchecked((uint)v)) + Le(unchecked((uint)(v >> 32)));
    }

    /// <summary>O <c>ChatLog</c> visto por reflexão. As linhas de uma aba são <c>ChatTab.Lines</c>, da mais antiga à mais nova.</summary>
    internal sealed class LogKit
    {
        public readonly object Log;

        public LogKit(object log) => Log = log;

        public static object Category(string name) => Enum.Parse(ChatKit.TypeOf("ChatCategory"), name);

        /// <summary>Todas as categorias marcadas.</summary>
        public static object AllCategories => Enum.ToObject(ChatKit.TypeOf("ChatCategory"), (byte)63);

        public object[] Tabs => ((IEnumerable)ChatKit.Get(Log, "Tabs")).Cast<object>().ToArray();

        public bool AddTab(string name) => (bool)ChatKit.Call(Log, "AddTab", name);
        public bool RemoveTab(int index) => (bool)ChatKit.Call(Log, "RemoveTab", index);
        public void ClearLines() => ChatKit.Call(Log, "ClearLines");

        /// <summary>Deixa uma aba só, com o filtro pedido, e sem linhas.</summary>
        public void SingleTab(object filter)
        {
            if (Tabs.Length == 0) AddTab("teste");
            while (Tabs.Length > 1) Assert.IsTrue(RemoveTab(Tabs.Length - 1));
            ChatKit.Set(Tabs[0], "Filter", filter);
            ClearLines();
        }

        public object NewLine(string category, string text, string kind = "Notice")
        {
            var line = ChatKit.New("ChatLine");
            ChatKit.Set(line, "Kind", Enum.Parse(ChatKit.TypeOf("ChatKind"), kind));
            ChatKit.Set(line, "Category", Category(category));
            ChatKit.Set(line, "Text", text);
            return line;
        }

        public void Add(string category, string text) => ChatKit.Call(Log, "Add", NewLine(category, text));

        public Line[] Lines(int tab = 0) =>
            ((IEnumerable)ChatKit.Get(Tabs[tab], "Lines")).Cast<object>().Select(l => new Line(l)).ToArray();
    }

    /// <summary>
    /// O <c>OwnChat</c> da sessão (<c>WorldSession.Chat</c>), com uma aba que recebe tudo e uma tabela de mensagens de teste:
    /// o id N é <c>mN</c>, salvo os dois com <c>%d</c> e <c>%s</c>; acima de 5000 não existe.
    /// </summary>
    internal sealed class OwnChatKit
    {
        public const int ValueMessage = 100, TextMessage = 101;

        public readonly object Chat;
        public readonly LogKit Log;

        public OwnChatKit(WorldSession session)
        {
            Chat = ChatKit.Get(session, "Chat");
            Log = new LogKit(ChatKit.Get(Chat, "Log"));
            var table = new Dictionary<int, string> { { ValueMessage, "valor %d" }, { TextMessage, "texto %s" } };
            Func<int, string> message = id => id > 5000 ? null : table.TryGetValue(id, out var text) ? text : $"m{id}";
            Func<uint, bool, string> itemName = (id, identified) => id == 909 ? "Jellopy" : $"item{id}";
            ChatKit.Call(Chat, "UseTexts", message, itemName);
            Log.SingleTab(LogKit.AllCategories);
        }

        public void Submit(string line, string whisperTo = null, ChatDestination destination = ChatDestination.All) =>
            ((OwnChat)Chat).Submit(line, whisperTo, destination);

        public Line[] Lines => Log.Lines();

        /// <summary>A única linha desde o começo (ou desde o último <see cref="LogKit.ClearLines"/>).</summary>
        public Line Only
        {
            get
            {
                var lines = Lines;
                Assert.AreEqual(1, lines.Length, "linhas: " + string.Join(" | ", lines));
                return lines[0];
            }
        }
    }
}

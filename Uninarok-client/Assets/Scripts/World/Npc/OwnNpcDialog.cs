using System;
using System.Collections.Generic;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Dispatch;
using Uninarok.Networking.Flow;

namespace Uninarok.World
{
    /// <summary>O que a conversa espera do jogador (PLAN-0028 4.2).</summary>
    public enum NpcPrompt : byte { None, Next, Close, Menu, Number, Text }

    /// <summary>A conversa com um NPC (SPEC-0028; PLAN-0028 4.2). Esqueleto: o comportamento entra em T3.6 a T3.8.</summary>
    public sealed class OwnNpcDialog
    {
        internal OwnNpcDialog(WorldSession session, INetworkClient client, NetworkFlow flow) { }

        public bool BoxOpen { get; }
        public string Text { get; } = "";
        public NpcPrompt Prompt { get; }
        public IReadOnlyList<string> Options { get; } = Array.Empty<string>();
        public string Illustration { get; }
        public byte IllustrationPosition { get; }
        public bool IsOpen => BoxOpen || Prompt != NpcPrompt.None;
        public event Action Changed { add { } remove { } }

        public bool Talk(uint npcId) => false;
        public bool Next() => false;
        public bool PressClose() => false;
        public bool Choose(int index) => false;
        public bool CancelMenu() => false;
        public bool AnswerNumber(int value) => false;
        public bool AnswerText(string value) => false;
        public void Tick(double now) { }

        internal void Register(Subscriptions subscriptions) { }
        internal void Close() { }
        internal void Reset() { }
        internal void FlushPendingClose() { }
    }
}

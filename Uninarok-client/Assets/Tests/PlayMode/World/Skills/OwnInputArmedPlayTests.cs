using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.World.View;

namespace Uninarok.World.PlayTests
{
    // SPEC-0015 FR-2, FR-7 (PLAN-0015 4.8, T5.2): o clique do mouse com Fire Wall armada, por dispositivos simulados, até a sessão
    // de uma conexão simulada: o esquerdo envia um uso de chão, o direito desarma sem enviar, e nenhum anda.
    public class OwnInputArmedPlayTests : InputTestFixture
    {
        const int FireWall = 18, Level = 5;

        // Sem cena o mundo não conhece o mapa: um chão aberto dá o alcance de tiro que o uso pede.
        internal sealed class OpenGrid : IWalkGrid
        {
            public int Width => 400;
            public int Height => 400;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        WorldBootstrapPlayTests.Rig _rig;
        GameObject _go;
        InputActionAsset _actions;
        OwnInput _input;
        SkillSettings _settings;
        Mouse _mouse;
        double _now = 100.0;

        public override void Setup()
        {
            base.Setup();
            _mouse = InputSystem.AddDevice<Mouse>();
            _rig = new WorldBootstrapPlayTests.Rig();
            _go = new GameObject("Input");
            _go.SetActive(false); // sem Update: o teste dá cada quadro por Step
            _input = _go.AddComponent<OwnInput>();
            _actions = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Scripts/World/View/WorldInputActions.inputactions"));
            _input.World = _rig.World;
            _input.Actions = _actions;
        }

        [UnityTearDown]
        public IEnumerator TearDownInput()
        {
            _input.Unbind();
            Object.Destroy(_go);
            if (_settings != null) Object.Destroy(_settings);
            _rig.Dispose();
            yield return null;
            Object.Destroy(_actions);
        }

        static string Le16(int v) => (v & 0xFF).ToString("X2") + ((v >> 8) & 0xFF).ToString("X2");

        static byte[] Hex(string hex)
        {
            var b = new byte[hex.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = System.Convert.ToByte(hex.Substring(i * 2, 2), 16);
            return b;
        }

        // Um SKILL_LIST com Fire Wall nível 5: inf de chão, 40 SP, alcance 9, nome vazio.
        internal static SKILL_LIST FireWallList()
        {
            var b = new StringBuilder();
            b.Append(Le16(FireWall)).Append("02000000").Append(Le16(Level)).Append(Le16(40)).Append(Le16(9)).Append('0', 48).Append("00");
            return new SKILL_LIST(Hex(b.ToString()));
        }

        IEnumerator Armed()
        {
            LogAssert.Expect(LogType.Warning, new Regex("nowhere.*no converted scene"));
            _rig.Enter("nowhere.gat");
            yield return _rig.WaitInGame();
            _rig.World.Session.BeginMap(new OpenGrid());
            _settings = ScriptableObject.CreateInstance<SkillSettings>();
            _rig.World.Session.UseSkills(_settings, null, null);
            _rig.Client.Deliver(FireWallList());
            _input.Bind();
            _rig.Client.ClearRecords();
            Assert.AreEqual(SkillUseResult.Armed, _rig.World.Session.SkillUse.Choose(FireWall));
        }

        void Frame(bool over = true, int x = 152, int y = 203)
        {
            InputSystem.Update(); // in Play Mode the fixture only queues the events
            _now += 0.016;
            _input.Step(_now, over, x, y);
        }

        int Uses => _rig.Client.SentCount(PacketIds.USE_SKILL_TO_POS);
        int Walks => _rig.Client.SentCount(PacketIds.REQUEST_MOVE);
        SkillUseState State => _rig.World.Session.SkillUse.State;

        [UnityTest]
        public IEnumerator OwnInput_ArmedClick_SendsUse_RightClickCancels()
        {
            yield return Armed();
            Assert.AreEqual(SkillUseState.Armed, State);

            // O esquerdo na célula envia um uso de chão e não anda.
            Press(_mouse.leftButton);
            Frame();
            Assert.AreEqual((1, 0), (Uses, Walks), "um pedido de chão e nenhum andar");
            Release(_mouse.leftButton);
            for (int i = 0; i < 20; i++) Frame();
            Assert.AreEqual((1, 0), (Uses, Walks));

            // Armada de novo: o direito solto no lugar desarma sem enviar nada.
            _rig.World.Session.SkillUse.Cancel();
            Assert.AreEqual(SkillUseResult.Armed, _rig.World.Session.SkillUse.Choose(FireWall));
            _rig.Client.ClearRecords();
            Press(_mouse.rightButton);
            Frame();
            Assert.AreEqual(SkillUseState.Armed, State, "ao apertar ainda não cancela");
            Release(_mouse.rightButton);
            Frame();
            Assert.AreEqual(SkillUseState.Idle, State, "o direito desarma");
            Assert.AreEqual(0, _rig.Client.Sent.Count, "sem enviar");

            // Desarmada, o esquerdo volta a andar.
            Press(_mouse.leftButton);
            Frame();
            Assert.AreEqual(0, Uses, "nada armado: nenhum uso");
        }

        [UnityTest]
        public IEnumerator OwnInput_ArmedSkill_EscCancels_RightDragDoesNot_AndClickOutsideTheMapDoesNothing()
        {
            yield return Armed();
            Press(_mouse.leftButton);
            Frame(over: false);
            Release(_mouse.leftButton);
            Frame(over: false);
            Assert.AreEqual((0, 0, SkillUseState.Armed), (Uses, Walks, State), "fora do mapa: nada muda");

            Move(_mouse.position, new Vector2(100f, 100f));
            Press(_mouse.rightButton);
            Frame();
            Move(_mouse.position, new Vector2(160f, 100f)); // arrasto da câmera
            Release(_mouse.rightButton);
            Frame();
            Assert.AreEqual(SkillUseState.Armed, State, "o direito com arrasto não desarma");

            // O Esc chega por TryCancelArmedSkill (SPEC-0018: quem lê a tecla é o UiWorldBinder).
            Assert.IsTrue(_input.TryCancelArmedSkill());
            Frame();
            Assert.AreEqual((SkillUseState.Idle, 0), (State, _rig.Client.Sent.Count), "Esc desarma sem enviar");
            Assert.IsFalse(_input.TryCancelArmedSkill(), "nada armado: o Esc segue adiante");
        }
    }
}

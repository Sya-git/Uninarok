using System.Linq;
using NUnit.Framework;
using Uninarok.Networking.Client;
using Uninarok.Networking.Core.Transport;
using Uninarok.Networking.Flow;
using Uninarok.Networking.Packets;
using Uninarok.Networking.Packets.In.Map;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0028 FR-1 a FR-9, FR-11, FR-12 (plano §4.2, §6): a conversa com NPCs, com a conexão simulada e sem cena.
    // O fechamento da conversa por troca de mapa e morte é ligado pelo WorldSession; onde um caso de tarefa anterior precisa
    // dele, chama Close, Reset ou FlushPendingClose direto.
    public class OwnNpcDialogTests
    {
        const uint NpcId = 0x06000123, OtherNpc = 0x06000456;

        Rig _rig;

        [SetUp]
        public void SetUp() => _rig = new Rig().ToInGame(OwnCharacterTests.Character());

        [TearDown]
        public void TearDown()
        {
            Assert.AreEqual(0, _rig.Client.HandlerErrors.Count, "nenhum tratador falhou");
            _rig.Dispose();
        }

        OwnNpcDialog Dialog => _rig.Session.NpcDialog;
        OwnCharacter Own => _rig.Session.Own;
        uint OwnId => _rig.Flow.Context.AccountId;
        int SentCount => _rig.Client.Sent.Count;

        // ---- pacotes de entrada (a carga, sem o id nem o tamanho) ----

        // Windows-1252: os caracteres usados aqui têm o mesmo valor do code point.
        static string Chars(string s) => string.Concat(s.Select(c => ((int)c).ToString("X2")));

        void Say(string text, uint npc = NpcId) => _rig.Client.Deliver(new NPC_DIALOG_TEXT(Hex(Le(npc) + Chars(text) + "00")));
        void NextButton() => _rig.Client.Deliver(new NPC_DIALOG_NEXT(Hex(Le(NpcId))));
        void CloseButton() => _rig.Client.Deliver(new NPC_DIALOG_CLOSE(Hex(Le(NpcId))));
        void ClearText() => _rig.Client.Deliver(new NPC_DIALOG_CLEAR(Hex(Le(NpcId))));
        void Menu(string options) => _rig.Client.Deliver(new NPC_DIALOG_MENU(Hex(Le(NpcId) + Chars(options) + "00")));
        void AskNumber() => _rig.Client.Deliver(new NPC_INPUT_NUMBER(Hex(Le(NpcId))));
        void AskText() => _rig.Client.Deliver(new NPC_INPUT_TEXT(Hex(Le(NpcId))));
        void Shop() => _rig.Client.Deliver(new NPC_SHOP_SELECT(Hex(Le(NpcId))));
        void Storage(int amount) => _rig.Client.Deliver(new STORAGE_COUNT(Hex(Le16(amount) + Le16(600))));
        void Bar(uint seconds) => _rig.Client.Deliver(new PROGRESS_BAR(Hex(Le(0x00FF00u) + Le(seconds))));
        void CancelBar() => _rig.Client.Deliver(new PROGRESS_CANCEL(new byte[0]));

        void Illustration(string image, byte position) =>
            _rig.Client.Deliver(new NPC_ILLUSTRATION(Hex(Chars(image) + new string('0', (64 - image.Length) * 2) + $"{position:X2}")));

        // ---- fluxo ----

        /// <summary>O servidor move o personagem no mesmo servidor de mapa: o fluxo vai a LoadingMap.</summary>
        void Warp() => _rig.Client.Deliver(new MAP_CHANGE(new byte[20]));

        void FinishLoading()
        {
            _rig.Session.BeginMap(_rig.Grid);
            _rig.Flow.MapLoaded();
        }

        void Die(uint id) => _rig.Client.Deliver(VanishPacket(id, (byte)VanishReason.Died));

        // ---- saída esperada ----

        /// <summary>O único envio até aqui é este.</summary>
        void AssertOnlySent(string hex)
        {
            Assert.AreEqual(1, SentCount, "envios");
            CollectionAssert.AreEqual(Hex(hex), _rig.Client.Sent[0].Bytes);
        }

        static string NextRequest => "B900" + Le(NpcId);
        static string CloseRequest => "4601" + Le(NpcId);
        static string Choice(int choice) => "B800" + Le(NpcId) + $"{choice:X2}";

        void AssertClosed()
        {
            Assert.IsFalse(Dialog.IsOpen, "IsOpen");
            Assert.IsFalse(Dialog.BoxOpen, "BoxOpen");
            Assert.AreEqual(NpcPrompt.None, Dialog.Prompt);
            Assert.AreEqual("", Dialog.Text);
            Assert.IsNull(Dialog.Illustration);
            Assert.IsFalse(Own.Locked, "trava solta");
        }

        // ---- Talk (FR-1, FR-8) ----

        [Test]
        public void Talk_SendsTheClick_AndDoesNotLockBeforeTheAnswer()
        {
            Assert.IsTrue(Dialog.Talk(NpcId));
            AssertOnlySent("9000" + Le(NpcId) + "01");
            Assert.IsFalse(Dialog.IsOpen);
            Assert.IsFalse(Own.Locked);
        }

        [Test]
        public void Talk_WithTheDialogOpen_SendsNothing()
        {
            Say("Olá");
            Assert.IsFalse(Dialog.Talk(OtherNpc));
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void Talk_Locked_SendsNothing()
        {
            Own.SetLock(ActionLock.ChatRoom, true);
            Assert.IsFalse(Dialog.Talk(NpcId));
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void Talk_Dead_SendsNothing()
        {
            Die(OwnId);
            _rig.Client.ClearRecords();
            Assert.IsFalse(Dialog.Talk(NpcId));
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void Talk_SendFails_ReturnsFalse()
        {
            _rig.Client.AcceptSends = false;
            Assert.IsFalse(Dialog.Talk(NpcId));
            Assert.IsFalse(Own.Locked);
        }

        // ---- texto e avanço (FR-2, FR-3, FR-4) ----

        [Test]
        public void Text_OpensTheBoxAndLocks_WithoutTalk()
        {
            int changes = 0;
            Dialog.Changed += () => changes++;
            Say("Olá");
            Assert.IsTrue(Dialog.BoxOpen);
            Assert.IsTrue(Dialog.IsOpen);
            Assert.AreEqual(NpcPrompt.None, Dialog.Prompt);
            Assert.AreEqual("Olá", Dialog.Text);
            Assert.IsTrue(Own.Locked);
            Assert.Greater(changes, 0);
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void Text_Accumulates_OneLinePerMessage_KeptRaw()
        {
            Say("Olá, ^FF0000você^000000!");
            Say("<ITEM>Poção<INFO>501</INFO></ITEM>");
            Assert.AreEqual("Olá, ^FF0000você^000000!\n<ITEM>Poção<INFO>501</INFO></ITEM>", Dialog.Text);
        }

        [Test]
        public void Text_EmptyMessage_IsAnEmptyLine()
        {
            Say("");
            Say("abaixo");
            Assert.AreEqual("\nabaixo", Dialog.Text);
        }

        [Test]
        public void Text_HasNoCarriageReturn()
        {
            Say("um\r\ndois\rtrês");
            StringAssert.DoesNotContain("\r", Dialog.Text);
            StringAssert.StartsWith("um", Dialog.Text);
            StringAssert.EndsWith("três", Dialog.Text);
        }

        [Test]
        public void Next_AsksTheRest_AndClearsTheText_Once()
        {
            Say("Primeira");
            NextButton();
            Assert.AreEqual(NpcPrompt.Next, Dialog.Prompt);
            Assert.IsTrue(Dialog.Next());
            AssertOnlySent(NextRequest);
            Assert.AreEqual("", Dialog.Text);
            Assert.AreEqual(NpcPrompt.None, Dialog.Prompt);
            Assert.IsTrue(Dialog.BoxOpen);
            Assert.IsTrue(Own.Locked);
            Assert.IsFalse(Dialog.Next(), "um duplo Enter não envia duas vezes");
            Assert.AreEqual(1, SentCount);

            Say("Segunda");
            Assert.AreEqual("Segunda", Dialog.Text);
        }

        [Test]
        public void Next_SendFails_KeepsThePrompt()
        {
            Say("Primeira");
            NextButton();
            _rig.Client.AcceptSends = false;
            Assert.IsFalse(Dialog.Next());
            Assert.AreEqual(NpcPrompt.Next, Dialog.Prompt);
            Assert.AreEqual("Primeira", Dialog.Text);

            _rig.Client.AcceptSends = true;
            Assert.IsTrue(Dialog.Next());
            AssertOnlySent(NextRequest);
        }

        [Test]
        public void Actions_WithoutTheirPrompt_SendNothing()
        {
            Say("Olá");
            Assert.IsFalse(Dialog.Next());
            Assert.IsFalse(Dialog.PressClose());
            Assert.IsFalse(Dialog.Choose(0));
            Assert.IsFalse(Dialog.CancelMenu());
            Assert.IsFalse(Dialog.AnswerNumber(1));
            Assert.IsFalse(Dialog.AnswerText("a"));
            Assert.AreEqual(0, SentCount);
            Assert.IsTrue(Dialog.BoxOpen);
        }

        [Test]
        public void ClearPacket_EmptiesTheText_AndKeepsTheBox()
        {
            Say("Olá");
            ClearText();
            Assert.AreEqual("", Dialog.Text);
            Assert.IsTrue(Dialog.BoxOpen);
            Assert.IsTrue(Own.Locked);
        }

        // ---- fechar (FR-4, FR-9) ----

        [Test]
        public void Close_ShowsTheButton_AndPressingItEndsTheDialog_Once()
        {
            Say("Adeus");
            CloseButton();
            Assert.AreEqual(NpcPrompt.Close, Dialog.Prompt);
            Assert.AreEqual("Adeus", Dialog.Text);
            Assert.AreEqual(0, SentCount, "com a caixa aberta, quem responde é o jogador");

            int changes = 0;
            Dialog.Changed += () => changes++;
            Assert.IsTrue(Dialog.PressClose());
            AssertOnlySent(CloseRequest);
            AssertClosed();
            Assert.Greater(changes, 0);
            Assert.IsFalse(Dialog.PressClose());
            Assert.AreEqual(1, SentCount);
        }

        [Test]
        public void Close_AfterNext_ShowsTheButtonOnTheEmptyBox()
        {
            Say("Olá");
            NextButton();
            Dialog.Next();
            CloseButton();
            Assert.IsTrue(Dialog.BoxOpen);
            Assert.AreEqual(NpcPrompt.Close, Dialog.Prompt);
        }

        [Test]
        public void PressClose_SendFails_KeepsTheDialog()
        {
            Say("Adeus");
            CloseButton();
            _rig.Client.AcceptSends = false;
            Assert.IsFalse(Dialog.PressClose());
            Assert.AreEqual(NpcPrompt.Close, Dialog.Prompt);
            Assert.IsTrue(Own.Locked);
        }

        // ---- 0x00B6 sem caixa (FR-9, H4) ----

        [Test]
        public void CloseWithoutBox_InGame_IsAnsweredAtOnce()
        {
            CloseButton();
            AssertOnlySent(CloseRequest);
            AssertClosed();
        }

        [Test]
        public void CloseWithoutBox_WhileLoading_WaitsForTheFlush()
        {
            Warp();
            _rig.Client.ClearRecords();
            CloseButton();
            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.NPC_CLOSE_REQUEST), "o servidor ignoraria antes do MAP_LOADED");
            AssertClosed();

            FinishLoading();
            Dialog.FlushPendingClose();
            Dialog.FlushPendingClose();
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.NPC_CLOSE_REQUEST));
            CollectionAssert.AreEqual(Hex(CloseRequest), _rig.Client.Sent.Last(s => s.Id == PacketIds.NPC_CLOSE_REQUEST).Bytes);
        }

        [Test]
        public void Reset_DiscardsTheDeferredClose()
        {
            Warp();
            CloseButton();
            Dialog.Reset();
            FinishLoading();
            Dialog.FlushPendingClose();
            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.NPC_CLOSE_REQUEST));
        }

        // ---- menu (FR-5, H3, H5) ----

        [Test]
        public void Menu_DropsEmptyOptions_AndSendsTheIndexOfTheShownList()
        {
            Say("Escolha");
            Menu(":Salvar::Armazém:Sair:");
            Assert.AreEqual(NpcPrompt.Menu, Dialog.Prompt);
            CollectionAssert.AreEqual(new[] { "Salvar", "Armazém", "Sair" }, Dialog.Options);

            Assert.IsFalse(Dialog.Choose(-1));
            Assert.IsFalse(Dialog.Choose(3), "fora da faixa o servidor desconecta");
            Assert.AreEqual(0, SentCount);

            Assert.IsTrue(Dialog.Choose(1));
            AssertOnlySent(Choice(2));
            Assert.AreEqual(NpcPrompt.None, Dialog.Prompt);
            Assert.IsTrue(Dialog.BoxOpen);
            Assert.IsFalse(Dialog.Choose(1));
            Assert.AreEqual(1, SentCount);
        }

        [Test]
        public void Menu_WithoutText_OpensAndLocks()
        {
            Menu("Sim:Não");
            Assert.IsTrue(Dialog.IsOpen);
            Assert.IsFalse(Dialog.BoxOpen);
            Assert.IsTrue(Own.Locked);
            Assert.IsTrue(Dialog.Choose(0));
            AssertOnlySent(Choice(1));
        }

        [Test]
        public void Menu_SendFails_KeepsThePrompt()
        {
            Menu("Sim:Não");
            _rig.Client.AcceptSends = false;
            Assert.IsFalse(Dialog.Choose(0));
            Assert.IsFalse(Dialog.CancelMenu());
            Assert.AreEqual(NpcPrompt.Menu, Dialog.Prompt);
            Assert.IsTrue(Own.Locked);
        }

        [Test]
        public void CancelMenu_SendsCancel_AndClosesTheDialog()
        {
            Say("Escolha");
            Menu("Sim:Não");
            Assert.IsTrue(Dialog.CancelMenu());
            AssertOnlySent(Choice(255));
            AssertClosed();
            Assert.IsFalse(Dialog.CancelMenu());
            Assert.AreEqual(1, SentCount);
        }

        [Test]
        public void Menu_WithNoOption_IsCancelledAtOnce()
        {
            Say("Escolha");
            Menu("::");
            AssertOnlySent(Choice(255));
            AssertClosed();
        }

        [Test]
        public void Menu_WithoutText_Answered_ClosesAndUnlocks_AndTheNextPacketReopens()
        {
            Menu("Sim:Não");
            Assert.IsTrue(Dialog.Choose(0));
            AssertClosed(); // D18: sem caixa nem pedido, a conversa acaba

            Say("Feito.");
            Assert.IsTrue(Dialog.BoxOpen);
            Assert.IsTrue(Own.Locked);
            Assert.AreEqual("Feito.", Dialog.Text);
        }

        [Test]
        public void Menu_KeepsOnlyWhatTheChoiceByteReaches()
        {
            Menu(string.Join(":", Enumerable.Repeat("a", 300)));
            Assert.AreEqual(254, Dialog.Options.Count);
            Assert.IsFalse(Dialog.Choose(254), "255 é o cancelamento");
            Assert.AreEqual(0, SentCount);
            Assert.IsTrue(Dialog.Choose(253));
            AssertOnlySent(Choice(254));
        }

        [Test]
        public void Action_WhileLoading_SendsNothing_AndKeepsThePrompt()
        {
            Warp();
            _rig.Client.ClearRecords();
            Menu("Sim:Não");
            Assert.IsFalse(Dialog.Choose(0), "antes do MAP_LOADED o servidor ignora (H4)");
            Assert.IsFalse(Dialog.CancelMenu());
            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.NPC_MENU_CHOICE));
            Assert.AreEqual(NpcPrompt.Menu, Dialog.Prompt);

            _rig.Flow.MapLoaded();
            Assert.IsTrue(Dialog.Choose(0));
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.NPC_MENU_CHOICE));
        }

        // ---- número e texto (FR-6) ----

        [Test]
        public void Number_SendsTheValue_Once()
        {
            AskNumber();
            Assert.AreEqual(NpcPrompt.Number, Dialog.Prompt);
            Assert.IsTrue(Dialog.IsOpen);
            Assert.IsTrue(Own.Locked);
            Assert.IsFalse(Dialog.AnswerText("100"));

            Assert.IsTrue(Dialog.AnswerNumber(100));
            AssertOnlySent("4301" + Le(NpcId) + Le(100u));
            Assert.AreEqual(NpcPrompt.None, Dialog.Prompt);
            Assert.IsFalse(Dialog.AnswerNumber(100));
            Assert.AreEqual(1, SentCount);
        }

        [Test]
        public void Number_WithoutText_Answered_ClosesAndUnlocks()
        {
            AskNumber();
            Assert.IsTrue(Dialog.AnswerNumber(1));
            AssertClosed(); // D18
        }

        [Test]
        public void Text_Answer_SendsTheText_AndNothingWhenEmpty()
        {
            Say("Qual o nome?");
            AskText();
            Assert.AreEqual(NpcPrompt.Text, Dialog.Prompt);
            Assert.IsFalse(Dialog.AnswerNumber(1));
            Assert.IsFalse(Dialog.AnswerText(""));
            Assert.AreEqual(0, SentCount);
            Assert.AreEqual(NpcPrompt.Text, Dialog.Prompt);

            Assert.IsTrue(Dialog.AnswerText("Olá"));
            AssertOnlySent("D501" + Le16(12) + Le(NpcId) + Chars("Olá") + "00");
            Assert.AreEqual(NpcPrompt.None, Dialog.Prompt);
            Assert.IsTrue(Dialog.BoxOpen);
        }

        [Test]
        public void Answer_SendFails_KeepsThePrompt()
        {
            AskNumber();
            _rig.Client.AcceptSends = false;
            Assert.IsFalse(Dialog.AnswerNumber(5));
            Assert.AreEqual(NpcPrompt.Number, Dialog.Prompt);
        }

        // ---- ilustração (FR-7) ----

        [Test]
        public void Illustration_IsKeptWithItsPosition_AndDoesNotOpenOrLock()
        {
            int changes = 0;
            Dialog.Changed += () => changes++;
            Illustration("kafra_01", 2);
            Assert.AreEqual("kafra_01", Dialog.Illustration);
            Assert.AreEqual(2, Dialog.IllustrationPosition);
            Assert.IsFalse(Dialog.IsOpen);
            Assert.IsFalse(Own.Locked);
            Assert.Greater(changes, 0);
        }

        [TestCase("kafra_01", (byte)255, TestName = "Illustration_Position255_Hides")]
        [TestCase("", (byte)2, TestName = "Illustration_EmptyName_Hides")]
        public void Illustration_Hides(string image, byte position)
        {
            Illustration("kafra_01", 2);
            Illustration(image, position);
            Assert.IsNull(Dialog.Illustration);
        }

        [Test]
        public void Illustration_GoesAwayWithTheDialog()
        {
            Say("Olá");
            Illustration("kafra_01", 2);
            CloseButton();
            Dialog.PressClose();
            AssertClosed();
        }

        // ---- loja e armazém (FR-11, H8, H9) ----

        [Test]
        public void Shop_SendsNothing_AndTheLockBelongsToTheShop()
        {
            Shop();
            Assert.AreEqual(0, SentCount);
            AssertDialogClosedAndShopHoldsTheLock();
        }

        [Test]
        public void Shop_ClosesTheOpenDialog_WithoutSending()
        {
            Say("Bem-vindo");
            Shop();
            Assert.AreEqual(0, SentCount);
            AssertDialogClosedAndShopHoldsTheLock();
        }

        // SPEC-0029 (FR-10): desde a loja, o 0x00C4 abre a OwnNpcShop, que toma a trava Shop; a conversa só fecha.
        void AssertDialogClosedAndShopHoldsTheLock()
        {
            Assert.IsFalse(Dialog.IsOpen, "IsOpen");
            Assert.IsFalse(Dialog.BoxOpen, "BoxOpen");
            Assert.AreEqual(NpcPrompt.None, Dialog.Prompt);
            Assert.AreEqual("", Dialog.Text);
            Assert.IsTrue(_rig.Session.Shop.IsOpen, "a loja abriu");
            Assert.IsTrue(Own.Locked, "trava da loja");
            _rig.Session.Shop.Close();
            Assert.IsFalse(Own.Locked, "trava solta ao fechar a loja");
        }

        [TestCase(0, TestName = "Storage_Empty_IsClosedAtOnce")]
        [TestCase(37, TestName = "Storage_WithItems_IsClosedAtOnce")]
        public void Storage_IsClosedAtOnce(int amount)
        {
            Storage(amount);
            AssertOnlySent("9301");
            AssertClosed();
        }

        // ---- barra de progresso (FR-12, H10) ----

        int BarAnswers => _rig.Client.SentCount(PacketIds.PROGRESS_DONE);

        [Test]
        public void ProgressBar_AnswersOnce_AndNotBeforeTheTime()
        {
            Bar(5);
            AssertClosed();
            Dialog.Tick(100);
            Dialog.Tick(104.9);
            Assert.AreEqual(0, SentCount);
            Dialog.Tick(105);
            AssertOnlySent("F102");
            Dialog.Tick(200);
            Assert.AreEqual(1, SentCount);
        }

        [Test]
        public void ProgressBar_TimeCountsFromTheFirstTick()
        {
            Bar(1);
            Dialog.Tick(50);
            Assert.AreEqual(0, BarAnswers);
            Dialog.Tick(51);
            Assert.AreEqual(1, BarAnswers);
        }

        [Test]
        public void ProgressBar_Cancelled_IsNotAnswered()
        {
            Bar(5);
            Dialog.Tick(0);
            CancelBar();
            Dialog.Tick(10);
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void ProgressBar_SurvivesTheMapChange_AndWaitsForInGame()
        {
            Bar(5);
            Dialog.Tick(0);
            Warp();
            Dialog.Close();
            Dialog.Tick(10);
            Assert.AreEqual(0, BarAnswers, "carregando o mapa");
            FinishLoading();
            Dialog.Tick(11);
            Assert.AreEqual(1, BarAnswers);
        }

        [Test]
        public void ProgressBar_WaitsWhileDead()
        {
            Bar(5);
            Dialog.Tick(0);
            Die(OwnId);
            Dialog.Tick(10);
            Assert.AreEqual(0, BarAnswers);
            _rig.Client.Deliver(new RESURRECTION(Hex(Le(OwnId) + Le16(0))));
            Dialog.Tick(11);
            Assert.AreEqual(1, BarAnswers);
        }

        [Test]
        public void ProgressBar_Reset_DiscardsIt()
        {
            Bar(5);
            Dialog.Tick(0);
            Dialog.Reset();
            Dialog.Tick(10);
            Assert.AreEqual(0, SentCount);
        }

        // ---- troca de mapa, morte e desconexão (FR-9, H4, H7): as ligações do WorldSession ----

        [Test]
        public void MapChange_ClosesTheDialog_WithoutSending()
        {
            Say("Vou te levar.");
            Illustration("kafra_01", 2);
            _rig.Client.ClearRecords();
            Warp();
            AssertClosed();
            FinishLoading();
            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.NPC_CLOSE_REQUEST));
        }

        [Test]
        public void Warp_ThenClose_IsAnsweredWhenInGame()
        {
            Say("Vou te levar.");
            Warp();
            CloseButton();
            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.NPC_CLOSE_REQUEST));
            FinishLoading();
            Assert.AreEqual(1, _rig.Client.SentCount(PacketIds.NPC_CLOSE_REQUEST));
            AssertClosed();
        }

        // `warp; mes;`: a fala chega com o mapa carregando e o BeginMap (que chama EndMap) não a apaga (H4).
        [Test]
        public void Warp_ThenText_SurvivesTheNewMap()
        {
            Warp();
            Say("Chegamos.");
            FinishLoading();
            Assert.IsTrue(Dialog.BoxOpen);
            Assert.AreEqual("Chegamos.", Dialog.Text);
            Assert.IsTrue(Own.Locked);
        }

        [Test]
        public void OwnDeath_ClosesTheDialog_WithoutSending()
        {
            Menu("Sim:Não");
            _rig.Client.ClearRecords();
            Die(OwnId);
            AssertClosed();
            Assert.AreEqual(0, SentCount);
        }

        [Test]
        public void OtherUnitDeath_KeepsTheDialog()
        {
            _rig.Client.Deliver(Stand(OtherNpc, 151, 200));
            Say("Olá");
            Die(OtherNpc);
            Assert.IsTrue(Dialog.BoxOpen);
            Assert.IsTrue(Own.Locked);
        }

        [Test]
        public void Disconnect_ClosesTheDialog()
        {
            Say("Olá");
            _rig.Client.RaiseDisconnected(new CloseInfo(CloseReason.RemoteClosed, "gone"), ConnectionRole.Map);
            AssertClosed();
        }

        [Test]
        public void MapServerChange_DiscardsTheDeferredClose()
        {
            Warp();
            CloseButton();
            _rig.Client.Deliver(new MAP_SERVER_CHANGE(new byte[MAP_SERVER_CHANGE.Size - 2]));
            Assert.AreEqual(FlowState.ConnectingToMap, _rig.Flow.State);
            _rig.Client.RaiseConnected(ConnectionRole.Map);
            _rig.Client.Deliver(Uninarok.Networking.Tests.TestPackets.AuthenticationAccepted());
            FinishLoading();
            Assert.AreEqual(FlowState.InGame, _rig.Flow.State);
            Assert.AreEqual(0, _rig.Client.SentCount(PacketIds.NPC_CLOSE_REQUEST));
        }
    }
}

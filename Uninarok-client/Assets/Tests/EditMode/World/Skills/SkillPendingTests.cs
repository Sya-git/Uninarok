using NUnit.Framework;
using Uninarok.Networking.Packets;
using Uninarok.SkillData;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.SkillWindowKit;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0019 FR-3, FR-6, FR-7, FR-8 (PLAN-0019 4.4, 6): pendentes, Aplicar e hover do modelo da janela de skills.
    // Escritos antes do código (T3.1): cada caso nasce com [Ignore] e a tarefa que o implementa (T3.5 a T3.7) o liga.
    // Cenário comum: acólito; Curar (28) ← Aumentar Agilidade (29, pede Curar 3) ← Diminuir Agilidade (30, pede Aumentar Agilidade 1).
    public class SkillPendingTests
    {
        SkillDatabase _db;

        [SetUp]
        public void SetUp() => _db = SkillWindowKit.Db();

        static int Heal_(SkillWindowModel m) => IndexOf(m, SkillTab.First, Heal.Id);
        static int Inc(SkillWindowModel m) => IndexOf(m, SkillTab.First, IncreaseAgi.Id);
        static int Dec(SkillWindowModel m) => IndexOf(m, SkillTab.First, DecreaseAgi.Id);

        // ---- pendentes (T3.5, FR-3) ----

        [Test]
        public void WithZeroPoints_NothingIsBlue()
        {
            using var r = Open(Acolyte, 0, L(Heal, 3, up: true), L(IncreaseAgi, 1, up: true));
            var m = Synced(r, _db);

            for (int i = 0; i < m.CellCount(SkillTab.First); i++)
            {
                Assert.AreNotEqual(SkillCellLook.Blue, m.Cell(SkillTab.First, i).Look);
                Assert.IsFalse(m.Cell(SkillTab.First, i).Raisable);
            }
            Assert.AreEqual(0, m.SkillPoints);
        }

        [Test]
        public void BlueLook_FollowsRaisable_AndGoesAwayWhenPointsAreSpentInPending()
        {
            using var r = Open(Acolyte, 1, L(Heal, 5, up: true), L(IncreaseAgi, 0));
            var m = Synced(r, _db);

            Assert.IsTrue(m.Cell(SkillTab.First, Heal_(m)).Raisable);
            Assert.AreEqual(SkillCellLook.Blue, m.Cell(SkillTab.First, Heal_(m)).Look);
            Assert.AreEqual(SkillCellLook.Plain, m.Cell(SkillTab.First, Inc(m)).Look, "o servidor não liberou");

            m.Click(SkillTab.First, Heal_(m));   // gasta o único ponto em pendente
            Assert.AreEqual(SkillCellLook.Plain, m.Cell(SkillTab.First, Heal_(m)).Look);
            Assert.IsFalse(m.Cell(SkillTab.First, Heal_(m)).Raisable);
        }

        [Test]
        public void OnePoint_ClickOnDecreaseAgi_GivesPlusOne_RemainingZero_AndSendsNothing()
        {
            using var r = Open(Acolyte, 1, L(Heal, 3, up: true), L(IncreaseAgi, 1, up: true), L(DecreaseAgi, 0, up: true));
            var m = Synced(r, _db);
            r.Rig.Client.ClearRecords();

            m.Click(SkillTab.First, Dec(m));

            Assert.AreEqual(1, m.Cell(SkillTab.First, Dec(m)).Pending);
            Assert.AreEqual(1, m.PendingTotal);
            Assert.AreEqual(0, m.Remaining);
            Assert.AreEqual(1, m.SkillPoints, "os pontos do servidor não mudam");
            Assert.AreEqual(0, r.Rig.Client.Sent.Count, "nada vai ao servidor antes do Aplicar");
            Assert.AreNotEqual(SkillCellLook.Blue, m.Cell(SkillTab.First, Heal_(m)).Look, "sem pontos sobrando nada fica azul");
        }

        [Test]
        public void ResetPending_RemovesPending_WithoutSending()
        {
            using var r = Open(Acolyte, 1, L(Heal, 3, up: true), L(IncreaseAgi, 1, up: true), L(DecreaseAgi, 0, up: true));
            var m = Synced(r, _db);
            m.Click(SkillTab.First, Dec(m));
            r.Rig.Client.ClearRecords();

            m.ResetPending();

            Assert.AreEqual(0, m.PendingTotal);
            Assert.AreEqual(1, m.Remaining);
            Assert.AreEqual(0, m.Cell(SkillTab.First, Dec(m)).Pending);
            Assert.AreEqual(0, r.Rig.Client.Sent.Count);
        }

        [Test]
        public void ClosingTheWindow_DiscardsPending_AndSendsNothing()
        {
            // Fechar (X, Esc, Alt+S, CloseAll) chega ao modelo como ResetPending (4.4, D25).
            using var r = Open(Acolyte, 1, L(Heal, 3, up: true), L(IncreaseAgi, 1, up: true), L(DecreaseAgi, 0, up: true));
            var m = Synced(r, _db);
            m.Click(SkillTab.First, Dec(m));
            r.Rig.Client.ClearRecords();

            m.ResetPending();
            m.Sync(r.Session, _db, r.Now);

            Assert.AreEqual(0, m.PendingTotal);
            Assert.IsFalse(m.CanApply);
            Assert.AreEqual(0, r.Rig.Client.Sent.Count);
        }

        [Test]
        public void ClickOnAGraySkill_AddsPrerequisitesBeforeIt_OnlyWhenThePointsSuffice()
        {
            // Curar 3 aprendida; Aumentar Agilidade em 0 (liberada) e Diminuir Agilidade nem listada pelo servidor.
            using var r = Open(Acolyte, 2, L(Heal, 3, up: true), L(IncreaseAgi, 0, up: true));
            var m = Synced(r, _db);

            m.Click(SkillTab.First, Dec(m));

            Assert.AreEqual(1, Pending(m, SkillTab.First, IncreaseAgi.Id), "o pré-requisito entra");
            Assert.AreEqual(1, Pending(m, SkillTab.First, DecreaseAgi.Id));
            Assert.AreEqual(2, m.PendingTotal);
            Assert.AreEqual(0, m.Remaining);

            m.ResetPending();
            using var poor = Open(Acolyte, 1, L(Heal, 3, up: true), L(IncreaseAgi, 0, up: true));
            var m2 = Synced(poor, _db);
            m2.Click(SkillTab.First, Dec(m2));
            Assert.AreEqual(0, m2.PendingTotal, "com um ponto os dois não cabem: nada muda");
            Assert.AreEqual(1, m2.Remaining);
        }

        [Test]
        public void ClickOnAGraySkillWithMetPrerequisites_AddsOnlyItsOwnPlusOne()
        {
            // Captura 3: skill cinza com pré-requisitos já cumpridos recebe só o seu +1.
            using var r = Open(Acolyte, 3, L(Heal, 5, up: true), L(IncreaseAgi, 2, up: true));
            var m = Synced(r, _db);

            m.Click(SkillTab.First, Dec(m));

            Assert.AreEqual(1, m.PendingTotal);
            Assert.AreEqual(1, Pending(m, SkillTab.First, DecreaseAgi.Id));
            Assert.AreEqual(2, m.Remaining);
        }

        [Test]
        public void Click_RespectsTheMaximumLevel()
        {
            using var r = Open(Swordman, 3, L(Endure, 10, up: true), L(Cure, 1, up: true));
            var m = Synced(r, _db);
            int endure = IndexOf(m, SkillTab.First, Endure.Id);

            m.Click(SkillTab.First, endure);

            Assert.AreEqual(0, m.Cell(SkillTab.First, endure).Pending, "já no máximo (10 de 10)");
            Assert.AreEqual(0, m.PendingTotal);
            Assert.IsFalse(m.Cell(SkillTab.First, endure).Raisable);
        }

        [Test]
        public void Etc_NeverGetsPending()
        {
            using var r = Open(Swordman, 2, Sword, L(Teleport, 1, up: true));
            var m = Synced(r, _db);

            m.Click(SkillTab.Etc, 0);

            Assert.AreEqual(Teleport.Id, m.Cell(SkillTab.Etc, 0).SkillId);
            Assert.AreEqual(0, m.PendingTotal);
            Assert.AreEqual(2, m.Remaining);
        }

        // ---- Aplicar (T3.6, FR-3) ----

        static SkillWindowModel TwoStepPending(SkillRig r, SkillDatabase db)
        {
            var m = Synced(r, db);
            m.Click(SkillTab.First, Dec(m));   // fila: Aumentar Agilidade, depois Diminuir Agilidade
            return m;
        }

        [Test]
        public void Apply_SendsOneRequestPerLevel_OneInFlight_PrerequisiteFirst()
        {
            using var r = Open(Acolyte, 2, L(Heal, 3, up: true), L(IncreaseAgi, 0, up: true));
            var m = TwoStepPending(r, _db);
            r.Rig.Client.ClearRecords();

            Assert.IsTrue(m.CanApply);
            m.Apply();
            m.Sync(r.Session, _db, r.Now);

            Assert.IsTrue(m.Applying);
            Assert.AreEqual(1, r.Count(PacketIds.UPGRADE_SKILL), "um pedido em voo");
            Assert.AreEqual(UpgradeBytes(IncreaseAgi.Id), r.Rig.Client.Sent[0].Bytes, "o pré-requisito antes da dependente");
            Run(r, m, _db, 500);
            Assert.AreEqual(1, r.Count(PacketIds.UPGRADE_SKILL), "sem resposta o segundo não sai");
            Assert.IsFalse(m.CanApply, "Aplicar fica desabilitado em curso");
        }

        [Test]
        public void Apply_AdvancesWithLevelUpAndSkillList_UntilTheQueueIsEmpty()
        {
            using var r = Open(Acolyte, 2, L(Heal, 3, up: true), L(IncreaseAgi, 0, up: true));
            var m = TwoStepPending(r, _db);
            m.Apply();
            m.Sync(r.Session, _db, r.Now);
            r.Rig.Client.ClearRecords();

            ServerRaises(r, IncreaseAgi.Id, 1, 1, L(Heal, 3, up: true), L(IncreaseAgi, 1, up: true), L(DecreaseAgi, 0, up: true));
            m.Sync(r.Session, _db, r.Now);

            Assert.AreEqual(1, r.Count(PacketIds.UPGRADE_SKILL), "a dependente só sai depois do 0x010F");
            Assert.AreEqual(UpgradeBytes(DecreaseAgi.Id), r.Rig.Client.Sent[0].Bytes);
            Assert.AreEqual(1, m.PendingTotal, "o nível confirmado saiu dos pendentes");
            Assert.AreEqual(1, m.SkillPoints);
            Assert.AreEqual(0, m.Remaining);

            ServerRaises(r, DecreaseAgi.Id, 1, 0, L(Heal, 3), L(IncreaseAgi, 1), L(DecreaseAgi, 1));
            m.Sync(r.Session, _db, r.Now);

            Assert.IsFalse(m.Applying);
            Assert.AreEqual(0, m.PendingTotal);
            Assert.AreEqual(1, r.Count(PacketIds.UPGRADE_SKILL), "nenhum pedido a mais depois do da dependente");
        }

        [Test]
        public void Apply_WithoutReplyInApplyReplyMs_Stops_KeepsTheRest_AndEnablesTheButtons()
        {
            using var r = Open(Acolyte, 2, L(Heal, 3, up: true), L(IncreaseAgi, 0, up: true));
            var m = TwoStepPending(r, _db);
            m.Apply();
            m.Sync(r.Session, _db, r.Now);

            Run(r, m, _db, SkillWindowModel.ApplyReplyMs - 100);
            Assert.IsTrue(m.Applying, "ainda dentro do prazo");
            Run(r, m, _db, 300);

            Assert.IsFalse(m.Applying, "o servidor recusou (H5)");
            Assert.AreEqual(2, m.PendingTotal, "os pendentes ficam, na mesma ordem");
            Assert.IsTrue(m.CanApply, "Aplicar volta a ficar habilitado");
            Assert.AreEqual(1, r.Count(PacketIds.UPGRADE_SKILL), "nada é reenviado sozinho");
            m.ResetPending();
            Assert.AreEqual(0, m.PendingTotal, "Resetar também");
        }

        [Test]
        public void ServerPointsBelowPending_ClearAllPending()
        {
            using var r = Open(Acolyte, 2, L(Heal, 3, up: true), L(IncreaseAgi, 0, up: true));
            var m = TwoStepPending(r, _db);
            Assert.AreEqual(2, m.PendingTotal);

            r.Rig.Client.Deliver(Parameter(OwnStatus.VarSkillPoint, 1));   // gastos por outro meio (@skpoint, subida de nível)
            m.Sync(r.Session, _db, r.Now);

            Assert.AreEqual(0, m.PendingTotal, "pontos do servidor abaixo do pendente: limpa tudo");
            Assert.AreEqual(1, m.Remaining);
        }

        [Test]
        public void ClosingDuringApply_SendsNothingMore_AndTheInFlightReplyOnlyUpdatesTheList()
        {
            using var r = Open(Acolyte, 2, L(Heal, 3, up: true), L(IncreaseAgi, 0, up: true));
            var m = TwoStepPending(r, _db);
            m.Apply();
            m.Sync(r.Session, _db, r.Now);
            Assert.AreEqual(1, r.Count(PacketIds.UPGRADE_SKILL));

            m.ResetPending();   // fechar a janela
            Assert.IsFalse(m.Applying);
            Assert.AreEqual(0, m.PendingTotal, "o resto da fila some");

            ServerRaises(r, IncreaseAgi.Id, 1, 1, L(Heal, 3, up: true), L(IncreaseAgi, 1, up: true), L(DecreaseAgi, 0, up: true));
            m.Sync(r.Session, _db, r.Now);
            Run(r, m, _db, 300);

            Assert.AreEqual(1, r.Count(PacketIds.UPGRADE_SKILL), "nada mais foi enviado");
            Assert.AreEqual(1, m.Cell(SkillTab.First, Inc(m)).Learned, "a resposta só atualizou a lista");
        }

        // ---- hover (T3.7, FR-6, FR-7, FR-8) ----

        [Test]
        public void Hover_OnDecreaseAgi_PaintsItAndAllItsPrerequisitesRed_WithTheNeededLevel()
        {
            using var r = Open(Acolyte, 0, L(Heal, 3, up: true), L(IncreaseAgi, 0, up: true));
            var m = Synced(r, _db);

            m.Hover(SkillTab.First, Dec(m));

            Assert.AreEqual(SkillCellLook.Red, m.Cell(SkillTab.First, Dec(m)).Look);
            Assert.AreEqual(0, m.Cell(SkillTab.First, Dec(m)).NeedLevel, "na própria skill, 0");
            Assert.AreEqual(SkillCellLook.Red, m.Cell(SkillTab.First, Inc(m)).Look);
            Assert.AreEqual(1, m.Cell(SkillTab.First, Inc(m)).NeedLevel, "Aumentar Agilidade 1");
            Assert.AreEqual(SkillCellLook.Red, m.Cell(SkillTab.First, Heal_(m)).Look);
            Assert.AreEqual(3, m.Cell(SkillTab.First, Heal_(m)).NeedLevel, "Curar 3, recursivo");
        }

        [Test]
        public void Hover_PaintsPrerequisitesRed_EvenWhenAlreadyMet()
        {
            using var r = Open(Acolyte, 0, L(Heal, 5), L(IncreaseAgi, 2), L(DecreaseAgi, 0, up: true));
            var m = Synced(r, _db);

            m.Hover(SkillTab.First, Dec(m));

            Assert.AreEqual(SkillCellLook.Red, m.Cell(SkillTab.First, Inc(m)).Look, "cumprido, mas vermelho");
            Assert.AreEqual(SkillCellLook.Red, m.Cell(SkillTab.First, Heal_(m)).Look);
            Assert.AreEqual(3, m.Cell(SkillTab.First, Heal_(m)).NeedLevel);
        }

        [Test]
        public void Hover_Leaving_BringsTheBlueBack()
        {
            using var r = Open(Acolyte, 1, L(Heal, 5, up: true), L(IncreaseAgi, 0, up: true));
            var m = Synced(r, _db);
            Assert.AreEqual(SkillCellLook.Blue, m.Cell(SkillTab.First, Heal_(m)).Look);

            m.Hover(SkillTab.First, Dec(m));
            Assert.AreEqual(SkillCellLook.Red, m.Cell(SkillTab.First, Heal_(m)).Look, "o vermelho toma o lugar do azul");

            m.Hover(SkillTab.First, -1);
            Assert.AreEqual(SkillCellLook.Blue, m.Cell(SkillTab.First, Heal_(m)).Look);
            Assert.AreEqual(0, m.Cell(SkillTab.First, Inc(m)).NeedLevel);
        }

        [Test]
        public void TabMissing_IsTrueOnlyForAPrerequisiteNotYetAcquired_InAnotherTab_AndPendingDoesNotCount()
        {
            // Skill da 2ª classe (aba 2) que pede uma da 1ª (aba 1): o título da aba 1 fica vermelho.
            using var r = Open(Knight, 1, Sword, L(TwoHand, 0, up: true), L(TwoHandQuicken, 0));
            var m = Synced(r, _db);
            int quicken = IndexOf(m, SkillTab.Second, TwoHandQuicken.Id);
            Assert.IsFalse(m.TabMissing(SkillTab.First), "sem hover nada fica marcado");

            m.Hover(SkillTab.Second, quicken);
            Assert.IsTrue(m.TabMissing(SkillTab.First), "Two-Hand Sword Mastery 1 ainda não adquirida");
            Assert.IsFalse(m.TabMissing(SkillTab.Second));

            m.Click(SkillTab.First, IndexOf(m, SkillTab.First, TwoHand.Id));   // +1 pendente não conta como adquirido
            Assert.IsTrue(m.TabMissing(SkillTab.First));

            using var ok = Open(Knight, 0, Sword, L(TwoHand, 1), L(TwoHandQuicken, 0));
            var m2 = Synced(ok, _db);
            m2.Hover(SkillTab.Second, IndexOf(m2, SkillTab.Second, TwoHandQuicken.Id));
            Assert.IsFalse(m2.TabMissing(SkillTab.First), "adquirido: aba sem marca");
        }

        [Test]
        public void HoverChanges_RisesOnlyWhenTheMouseEntersASkillFromNoSkill()
        {
            using var r = Open(Acolyte, 0, L(Heal, 3), L(IncreaseAgi, 1));
            var m = Synced(r, _db);
            int heal = Heal_(m), inc = Inc(m), empty = IndexOf(m, SkillTab.First, 0);
            int n = m.HoverChanges;

            m.Hover(SkillTab.First, heal);
            Assert.AreEqual(n + 1, m.HoverChanges, "de nenhuma para uma skill conta");
            m.Hover(SkillTab.First, heal);
            Assert.AreEqual(n + 1, m.HoverChanges, "repetir a mesma não conta");

            // De uma skill para a vizinha: o sair e o entrar chegam no mesmo quadro, sem EndHoverFrame no meio.
            m.Hover(SkillTab.First, -1);
            m.Hover(SkillTab.First, inc);
            m.EndHoverFrame();
            Assert.AreEqual(n + 1, m.HoverChanges, "de skill para skill não conta");

            // Sai de toda skill (um quadro inteiro fora) e entra de novo: conta.
            m.Hover(SkillTab.First, -1);
            m.EndHoverFrame();
            m.Hover(SkillTab.First, inc);
            Assert.AreEqual(n + 2, m.HoverChanges, "depois de sair de toda skill, a entrada conta");

            // Célula vazia entre duas skills é "nenhuma".
            m.Hover(SkillTab.First, empty);
            m.EndHoverFrame();
            m.Hover(SkillTab.First, heal);
            Assert.AreEqual(n + 3, m.HoverChanges, "passar por célula vazia e entrar numa skill conta");
        }

        [Test]
        public void ClearHover_ArmsTheNextEntry_SoTheFirstHoverAfterReopeningCounts()
        {
            using var r = Open(Acolyte, 0, L(Heal, 3), L(IncreaseAgi, 1));
            var m = Synced(r, _db);
            int heal = Heal_(m), inc = Inc(m);

            m.Hover(SkillTab.First, heal);
            int n = m.HoverChanges;
            m.ClearHover();
            m.Hover(SkillTab.First, inc);
            Assert.AreEqual(n + 1, m.HoverChanges, "depois de fechar e reabrir, a primeira skill conta");
            m.Hover(SkillTab.First, -1);
            m.Hover(SkillTab.First, heal);
            Assert.AreEqual(n + 1, m.HoverChanges, "a vizinha no mesmo quadro não conta");
        }
    }
}

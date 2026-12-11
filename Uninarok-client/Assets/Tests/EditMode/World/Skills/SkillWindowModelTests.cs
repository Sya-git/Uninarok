using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Uninarok.SkillData;
using Uninarok.Networking.Packets;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.SkillWindowKit;

namespace Uninarok.World.Tests
{
    // SPEC-0019 FR-1, FR-4, FR-5, FR-9 (PLAN-0019 4.3, 6): o modelo da janela de skills, sem cena, sem UI e sem dados do cliente.
    // Escritos antes do código (T3.1): cada caso nasce com [Ignore] e a tarefa que o implementa (T3.2 a T3.5) o liga.
    public class SkillWindowModelTests
    {
        SkillDatabase _db;

        [SetUp]
        public void SetUp() => _db = SkillWindowKit.Db();

        // ---- abas (T3.2, FR-1, FR-7) ----

        [Test]
        public void Swordman_FirstTab_HoldsNoviceAndSwordmanSkillsInTheirSlots()
        {
            using var r = Open(Swordman, 0, Sword, Bash, Endure);
            var m = Synced(r, _db);

            Assert.IsTrue(m.HasTab(SkillTab.First));
            Assert.AreEqual(Basic.Id, m.Cell(SkillTab.First, 0).SkillId, "novice 0");
            Assert.AreEqual(Sword.Id, m.Cell(SkillTab.First, 1).SkillId, "swordman 1");
            Assert.AreEqual(Bash.Id, m.Cell(SkillTab.First, 2).SkillId);
            Assert.AreEqual(Endure.Id, m.Cell(SkillTab.First, 4).SkillId);
            Assert.AreEqual(FirstAid.Id, m.Cell(SkillTab.First, 7).SkillId, "novice 7: linha 2");
            Assert.AreEqual(0, m.Cell(SkillTab.First, 6).SkillId, "célula vazia");
            Assert.AreEqual(6 * SkillWindowModel.Columns, m.CellCount(SkillTab.First), "no mínimo 6 linhas");
            Assert.AreEqual(Sword.Id, m.Cell(SkillTab.First, 1).SkillId);
            Assert.AreEqual(10, m.Cell(SkillTab.First, 1).Learned);
        }

        [Test]
        public void Knight_HasSecondTab_WithItsOwnSkills_AndFirstKeepsTheFirstClass()
        {
            using var r = Open(Knight, 0, Sword, Bash, L(TwoHandQuicken, 1));
            var m = Synced(r, _db);

            Assert.IsTrue(m.HasTab(SkillTab.Second));
            Assert.AreEqual(TwoHandQuicken.Id, m.Cell(SkillTab.Second, 2).SkillId);
            Assert.AreEqual(Bash.Id, m.Cell(SkillTab.First, 2).SkillId, "a 1ª classe do cavaleiro fica na aba 1");
            Assert.AreEqual(-1, IndexOf(m, SkillTab.First, TwoHandQuicken.Id));
        }

        [Test]
        public void Novice_HasNoSecondTab_ButHasFirstAndEtc()
        {
            using var r = Open(Novice, 0, Basic);
            var m = Synced(r, _db);

            Assert.IsTrue(m.HasTab(SkillTab.First));
            Assert.IsFalse(m.HasTab(SkillTab.Second));
            Assert.IsTrue(m.HasTab(SkillTab.Etc));
        }

        [Test]
        public void CurrentClassTab_IsTheJobsDepth_FirstForNoviceAndFirstClass_SecondBeyond()
        {
            using (var r = Open(Novice, 0, Basic))
                Assert.AreEqual(SkillTab.First, Synced(r, _db).CurrentClassTab);
            using (var r = Open(Swordman, 0, Sword))
                Assert.AreEqual(SkillTab.First, Synced(r, _db).CurrentClassTab);
            using (var r = Open(Knight, 0, Sword))
                Assert.AreEqual(SkillTab.Second, Synced(r, _db).CurrentClassTab);
        }

        [Test]
        public void CardSkill_GoesToEtc_InIdOrder_AndNotToTheTree()
        {
            using var r = Open(Swordman, 0, Sword, Teleport, FirstAid);
            var m = Synced(r, _db);

            // Teleport (26) não está na árvore de nenhum job da cadeia; Primeiros Socorros (142) está na do noviço.
            Assert.AreEqual(Teleport.Id, m.Cell(SkillTab.Etc, 0).SkillId);
            Assert.AreEqual(-1, IndexOf(m, SkillTab.First, Teleport.Id));
            Assert.AreEqual(-1, IndexOf(m, SkillTab.Etc, FirstAid.Id));
            Assert.AreEqual(1, m.Cell(SkillTab.Etc, 0).Learned);
        }

        [Test]
        public void Etc_ListsServerSkillsOutsideTheTree_ByIncreasingId_InConsecutiveCells()
        {
            using var r = Open(Swordman, 0, Sword, L(FreeCast, 5), Teleport);
            var m = Synced(r, _db);

            Assert.AreEqual(Teleport.Id, m.Cell(SkillTab.Etc, 0).SkillId, "26 antes de 331");
            Assert.AreEqual(FreeCast.Id, m.Cell(SkillTab.Etc, 1).SkillId);
            Assert.AreEqual(0, m.Cell(SkillTab.Etc, 2).SkillId);
        }

        [Test]
        public void SlotCollision_ShallowJobKeepsTheCell_TheOtherGoesAfterTheLastSlot_WithOneWarning()
        {
            var db = SkillWindowKit.Db(collide: true);   // a SM_SWORD do swordman cai no slot 0 do noviço
            // O Rig loga a transição do fluxo de rede (Info) ao montar a sessão; NoUnexpectedReceived conta tudo desde o início.
            for (int i = 0; i < 8; i++)
                LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex(@"\[Net\] Flow \w+ -> \w+"));
            using var r = Open(Swordman, 0, Sword, Bash, Endure);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("."));

            var m = Synced(r, db);

            Assert.AreEqual(Basic.Id, m.Cell(SkillTab.First, 0).SkillId, "o job mais raso fica com a célula");
            int moved = IndexOf(m, SkillTab.First, Sword.Id);
            Assert.Greater(moved, 14, "depois do maior slot da aba (noviço 14)");
            Assert.AreEqual(Bash.Id, m.Cell(SkillTab.First, 2).SkillId, "os outros não se movem");
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void NullCatalog_TreeTabsAreEmpty_EtcHoldsTheWholeList_WithAWarning()
        {
            using var r = Open(Swordman, 0, Sword, Bash);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("."));

            var m = Synced(r, null);

            Assert.AreEqual(Sword.Id, m.Cell(SkillTab.Etc, 0).SkillId, "a lista toda, por id");
            Assert.AreEqual(Bash.Id, m.Cell(SkillTab.Etc, 1).SkillId);
            Assert.AreEqual(-1, IndexOf(m, SkillTab.First, Sword.Id));
        }

        // ---- escolha de nível e uso (T3.3, FR-4, FR-5) ----

        [Test, Ignore("T3.3: nível escolhido e Use")]
        public void Step_MovesChosenBetweenOneAndLearned_OnlyWithSeparateLevels()
        {
            using var r = Open(Acolyte, 0, L(Heal, 5), L(IncreaseAgi, 3));
            var m = Synced(r, _db);
            int heal = IndexOf(m, SkillTab.First, Heal.Id), agi = IndexOf(m, SkillTab.First, IncreaseAgi.Id);

            Assert.AreEqual(5, m.Cell(SkillTab.First, heal).Chosen, "sem entrada acompanha o aprendido");
            Assert.IsFalse(m.CanStep(SkillTab.First, heal, +1), "já no aprendido");
            Assert.IsTrue(m.CanStep(SkillTab.First, heal, -1));
            m.Step(SkillTab.First, heal, -1);
            Assert.AreEqual(4, m.Cell(SkillTab.First, heal).Chosen);
            for (int i = 0; i < 10; i++) m.Step(SkillTab.First, heal, -1);
            Assert.AreEqual(1, m.Cell(SkillTab.First, heal).Chosen, "o limite é 1");
            Assert.IsFalse(m.CanStep(SkillTab.First, heal, -1));

            Assert.IsFalse(m.CanStep(SkillTab.First, agi, -1), "sem níveis separados usa sempre o aprendido");
            m.Step(SkillTab.First, agi, -1);
            Assert.AreEqual(3, m.Cell(SkillTab.First, agi).Chosen);
        }

        [Test, Ignore("T3.3: nível escolhido e Use")]
        public void Step_SavesAtOnce_AndGoingBackToLearnedDropsTheEntry()
        {
            var store = new InMemorySkillLevelStore();
            using var r = Open(Acolyte, 0, L(Heal, 5));
            var m = Synced(r, _db, store);
            int heal = IndexOf(m, SkillTab.First, Heal.Id);

            m.Step(SkillTab.First, heal, -1);
            Assert.AreEqual(1, store.Saves);
            Assert.AreEqual(4, store.Data[CharacterId][Heal.Id]);

            m.Step(SkillTab.First, heal, +1);
            Assert.AreEqual(2, store.Saves);
            Assert.IsFalse(store.Data[CharacterId].ContainsKey(Heal.Id), "voltar até o aprendido apaga a entrada");
        }

        [Test, Ignore("T3.3: nível escolhido e Use")]
        public void ChosenLevel_IsLoadedPerCharacter_AndOthersAreUntouched()
        {
            var store = new InMemorySkillLevelStore();
            store.Data[CharacterId] = new System.Collections.Generic.Dictionary<int, int> { { Heal.Id, 2 } };
            store.Data[999] = new System.Collections.Generic.Dictionary<int, int> { { Heal.Id, 4 } };
            using var r = Open(Acolyte, 0, L(Heal, 5));
            var m = Synced(r, _db, store);

            Assert.AreEqual(2, m.Cell(SkillTab.First, IndexOf(m, SkillTab.First, Heal.Id)).Chosen);
            Assert.AreEqual(4, store.Data[999][Heal.Id]);
        }

        [Test, Ignore("T3.3: nível escolhido e Use")]
        public void ChosenLevel_IsClamped_OnlyAfterListReceived_AndSavedIfItChanged()
        {
            var store = new InMemorySkillLevelStore();
            store.Data[CharacterId] = new System.Collections.Generic.Dictionary<int, int> { { Heal.Id, 5 }, { Bash.Id, 3 } };
            var settings = ScriptableObject.CreateInstance<SkillSettings>();
            using var rig = new Uninarok.World.Tests.WorldSessionTests.Rig().ToInGame(Uninarok.World.Tests.OwnCharacterTests.Character(c => { c.Class = Acolyte; return c; }));
            rig.Session.UseSkills(settings, SkillTestKit.Db(), new Uninarok.Audio.Testing.FakeSoundCentre());
            var m = new SkillWindowModel(store);

            m.Sync(rig.Session, _db, rig.Clock.Now);
            Assert.AreEqual(0, store.Saves, "antes de ListReceived nada é limitado");
            Assert.IsFalse(rig.Session.Skills.ListReceived);

            rig.Client.Deliver(List(L(Heal, 3), L(Bash, 0)));
            m.Sync(rig.Session, _db, rig.Clock.Now);

            Assert.IsTrue(rig.Session.Skills.ListReceived);
            Assert.AreEqual(3, m.Cell(SkillTab.First, IndexOf(m, SkillTab.First, Heal.Id)).Chosen, "maior que o aprendido vira o aprendido");
            Assert.IsFalse(store.Data[CharacterId].ContainsKey(Bash.Id), "nível 0: a entrada é apagada");
            Assert.AreEqual(1, store.Saves);
            Object.DestroyImmediate(settings);
        }

        [Test, Ignore("T3.3: nível escolhido e Use")]
        public void LearnedRising_KeepsTheChosenEntry()
        {
            using var r = Open(Acolyte, 0, L(Heal, 5));
            var m = Synced(r, _db);
            int heal = IndexOf(m, SkillTab.First, Heal.Id);
            m.Step(SkillTab.First, heal, -1);

            r.Rig.Client.Deliver(List(L(Heal, 6)));
            m.Sync(r.Session, _db, r.Now);

            Assert.AreEqual(4, m.Cell(SkillTab.First, heal).Chosen, "o aprendido sobe, o escolhido fica");
            Assert.AreEqual(6, m.Cell(SkillTab.First, heal).Learned);
        }

        [Test, Ignore("T3.3: nível escolhido e Use")]
        public void Use_Endure_IsSentAtOnce_AtTheChosenLevel()
        {
            using var r = Open(Swordman, 0, Endure);
            var m = Synced(r, _db);
            int i = IndexOf(m, SkillTab.First, Endure.Id);
            m.Step(SkillTab.First, i, -1);
            m.Step(SkillTab.First, i, -1);
            r.Rig.Client.ClearRecords();

            Assert.AreEqual(SkillUseResult.Sent, m.Use(SkillTab.First, i));
            Assert.AreEqual(UseOnIdBytes(8, Endure.Id, r.Own), r.Rig.Client.Sent[0].Bytes, "nível escolhido 8 de 10");
        }

        [Test, Ignore("T3.3: nível escolhido e Use")]
        public void Use_FireBolt_ChosenAtLevel3_ArmsLevel3()
        {
            using var r = Open(Wizard, 0, L(FireBolt, 10));
            var m = Synced(r, _db);
            int i = IndexOf(m, SkillTab.First, FireBolt.Id);
            for (int n = 0; n < 7; n++) m.Step(SkillTab.First, i, -1);

            Assert.AreEqual(SkillUseResult.Armed, m.Use(SkillTab.First, i));
            Assert.AreEqual(3, r.Session.SkillUse.ArmedLevel);
        }

        [Test, Ignore("T3.3: nível escolhido e Use")]
        public void Use_PassiveAndNotLearned_SendNothing()
        {
            using var r = Open(Swordman, 0, Sword, Bash);
            var m = Synced(r, _db);
            r.Rig.Client.ClearRecords();

            Assert.AreEqual(SkillUseResult.Passive, m.Use(SkillTab.First, IndexOf(m, SkillTab.First, Sword.Id)));
            Assert.AreEqual(SkillUseResult.NotLearned, m.Use(SkillTab.First, IndexOf(m, SkillTab.First, Endure.Id)));
            Assert.AreEqual(0, r.Rig.Client.Sent.Count);
        }

        // Duplo clique (D24): cada clique soma pendente e o segundo também usa; o +1 do primeiro não é desfeito.
        [Test, Ignore("T3.5: pendentes (o Use é da T3.3)")]
        public void DoubleClick_OnABlueSkillWithTwoPoints_LeavesPlusTwo_AndUsesTheSkill()
        {
            using var r = Open(Swordman, 2, L(Endure, 3, up: true));
            var m = Synced(r, _db);
            int i = IndexOf(m, SkillTab.First, Endure.Id);
            r.Rig.Client.ClearRecords();

            m.Click(SkillTab.First, i);
            m.Click(SkillTab.First, i);
            var result = m.Use(SkillTab.First, i);

            Assert.AreEqual(2, m.Cell(SkillTab.First, i).Pending);
            Assert.AreEqual(0, m.Remaining);
            Assert.AreEqual(SkillUseResult.Sent, result, "Endure é em si mesmo");
            Assert.AreEqual(1, r.Count(PacketIds.USE_SKILL_TO_ID));
            Assert.AreEqual(0, r.Count(PacketIds.UPGRADE_SKILL), "só o Aplicar envia o pedido de nível");
        }

        // ---- lista (T3.4, FR-9) ----

        [Test, Ignore("T3.4: modo lista")]
        public void Rows_FollowNoviceThenAcolyteBySlot_OnlyCellsWithASkill()
        {
            using var r = Open(Acolyte, 0, L(Heal, 5), L(IncreaseAgi, 1), L(Cure, 1));
            var m = Synced(r, _db);

            int rows = m.RowCount(SkillTab.First);
            var ids = new int[rows];
            for (int row = 0; row < rows; row++) ids[row] = m.Cell(SkillTab.First, m.RowCell(SkillTab.First, row)).SkillId;
            // noviço 0, 7, 14; depois acólito 1, 2, 3, 5
            CollectionAssert.AreEqual(new[] { Basic.Id, FirstAid.Id, 143, Heal.Id, IncreaseAgi.Id, DecreaseAgi.Id, Cure.Id }, ids);
        }

        [Test, Ignore("T3.4: modo lista")]
        public void RowCell_PointsToTheSameCellAsTheGrid()
        {
            using var r = Open(Acolyte, 0, L(Heal, 5));
            var m = Synced(r, _db);

            int row = 3;   // Curar: depois dos três do noviço
            int cell = m.RowCell(SkillTab.First, row);
            Assert.AreEqual(Heal.Id, m.Cell(SkillTab.First, cell).SkillId);
            Assert.AreEqual(IndexOf(m, SkillTab.First, Heal.Id), cell);
        }

        [Test, Ignore("T3.4: modo lista")]
        public void Sp_IsTheChosenLevelsCost_AndFollowsTheArrow()
        {
            using var r = Open(Acolyte, 0, L(Heal, 5));
            var m = Synced(r, _db);
            int heal = IndexOf(m, SkillTab.First, Heal.Id);

            Assert.AreEqual(25, m.Cell(SkillTab.First, heal).Sp, "Curar 5 = 25");
            m.Step(SkillTab.First, heal, -1);
            Assert.AreEqual(22, m.Cell(SkillTab.First, heal).Sp, "seta para 4 = SP do 4");
        }

        [Test, Ignore("T3.4: modo lista")]
        public void Sp_IsEmptyForUnlearned_AndFallsBackToTheServersSpWithoutCatalogData()
        {
            using var r = Open(Swordman, 0, Sword, FirstAid);
            var m = Synced(r, _db);

            Assert.AreEqual(-1, m.Cell(SkillTab.First, IndexOf(m, SkillTab.First, Endure.Id)).Sp, "não aprendida");
            // NV_FIRSTAID não tem SpAmount no catálogo: usa o SP do servidor no nível aprendido (Chosen == Learned)
            Assert.AreEqual(FirstAid.Sp, m.Cell(SkillTab.First, IndexOf(m, SkillTab.First, FirstAid.Id)).Sp);
        }

        // Raisable é a condição do azul sem o hover (4.4): Upgradable, pontos e efetivo abaixo do máximo. O fundo azul é da T3.5.
        [Test, Ignore("T3.4: modo lista (Raisable)")]
        public void Raisable_NeedsPointsAndUpgradable_AndEffectiveBelowTheMaximum()
        {
            using var r = Open(Acolyte, 1, L(Heal, 5, up: true), L(IncreaseAgi, 0));
            var m = Synced(r, _db);
            int heal = IndexOf(m, SkillTab.First, Heal.Id), agi = IndexOf(m, SkillTab.First, IncreaseAgi.Id);

            Assert.IsTrue(m.Cell(SkillTab.First, heal).Raisable);
            Assert.IsFalse(m.Cell(SkillTab.First, agi).Raisable, "o servidor não liberou");
        }

        [Test, Ignore("T3.4: modo lista")]
        public void PassiveSkill_HasTargetPassive_SoTheListShowsPassivaInsteadOfSp()
        {
            using var r = Open(Swordman, 0, Sword);
            var m = Synced(r, _db);
            ref readonly var c = ref m.Cell(SkillTab.First, IndexOf(m, SkillTab.First, Sword.Id));

            Assert.AreEqual(SkillTarget.Passive, c.Target, "a vista mostra Passiva no lugar do SP (4.9)");
        }
    }
}

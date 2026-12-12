using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using Uninarok.Networking.Data;
using Uninarok.SkillData;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    /// <summary>Store em memória do nível escolhido (FR-4): conta as gravações para os testes.</summary>
    internal sealed class InMemorySkillLevelStore : ISkillLevelStore
    {
        public readonly Dictionary<int, Dictionary<int, int>> Data = new Dictionary<int, Dictionary<int, int>>();
        public int Saves;

        public void Load(int characterId, Dictionary<int, int> levels)
        {
            levels.Clear();
            if (!Data.TryGetValue(characterId, out var saved)) return;
            foreach (var kv in saved) levels[kv.Key] = kv.Value;
        }

        public void Save(int characterId, Dictionary<int, int> levels)
        {
            Saves++;
            Data[characterId] = new Dictionary<int, int>(levels);
        }
    }

    /// <summary>
    /// O catálogo pequeno e as sessões das janelas de skills (SPEC-0019, PLAN-0019 6): montado à mão a partir do 4.1, sem dados do cliente.
    /// Jobs: Novice 0, Swordman 1, Acolyte 4, Knight 7 (← Swordman), Wizard 9; SP e pré-requisitos como no cliente.
    /// </summary>
    [NoAutoStaticsCleanup] // definições somente leitura, nada a reiniciar
    internal static class SkillWindowKit
    {
        public const int Novice = 0, Swordman = 1, Acolyte = 4, Knight = 7, Wizard = 9;
        public const int CharacterId = 140593;   // o de OwnCharacterTests.Character

        // ids reais; os que o SkillTestKit já tem são reaproveitados
        public static readonly SkillSpec Basic = new SkillSpec(1, "NV_BASIC", 0, 9, sp: 0, range: 0);
        public static readonly SkillSpec FirstAid = new SkillSpec(142, "NV_FIRSTAID", 0x04, 1, sp: 3, range: 0);
        public static readonly SkillSpec TwoHand = new SkillSpec(55, "SM_TWOHAND", 0, 10, sp: 0, range: 0);
        public static readonly SkillSpec DecreaseAgi = new SkillSpec(30, "AL_DECAGI", 0x01, 10, sp: 15, range: 9);
        public static readonly SkillSpec Cure = new SkillSpec(72, "AL_CURE", 0x10, 1, sp: 15, range: 9);
        public static readonly SkillSpec TwoHandQuicken = new SkillSpec(60, "KN_TWOHANDQUICKEN", 0x04, 10, sp: 14, range: 0);
        public static readonly SkillSpec Teleport = new SkillSpec(26, "AL_TELEPORT", 0x04, 1, sp: 10, range: 0);   // de carta: fora da árvore

        // id, nome, máximo, níveis separados, pré-requisitos (skill, nível), SP por nível (vazio = sem dado)
        readonly struct Def
        {
            public readonly int Id, Max;
            public readonly string IdName;
            public readonly bool Separate;
            public readonly (int Skill, int Level)[] Needs;
            public readonly int[] Sp;

            public Def(int id, string idName, int max, bool separate = false, (int, int)[] needs = null, int[] sp = null)
            {
                Id = id; IdName = idName; Max = max; Separate = separate; Needs = needs ?? new (int, int)[0]; Sp = sp ?? new int[0];
            }
        }

        static readonly int[] HealSp = { 13, 16, 19, 22, 25, 28, 31, 34, 37, 40 };   // Curar 5 = 25 (H9)

        static readonly Def[] Defs =
        {
            new Def(1, "NV_BASIC", 9), new Def(142, "NV_FIRSTAID", 1), new Def(143, "NV_TRICKDEAD", 1),
            new Def(2, "SM_SWORD", 10), new Def(5, "SM_BASH", 10, sp: new[] { 8, 8, 8, 8, 8, 15, 15, 15, 15, 15 }),
            new Def(7, "SM_MAGNUM", 10), new Def(8, "SM_ENDURE", 10, separate: true, sp: new[] { 10, 10, 10, 10, 10, 10, 10, 10, 10, 10 }),
            new Def(55, "SM_TWOHAND", 10),
            new Def(28, "AL_HEAL", 10, separate: true, sp: HealSp),
            new Def(29, "AL_INCAGI", 10, needs: new[] { (28, 3) }, sp: new[] { 18, 21, 24, 27, 30, 33, 36, 39, 42, 45 }),
            new Def(30, "AL_DECAGI", 10, needs: new[] { (29, 1) }),
            new Def(72, "AL_CURE", 1, needs: new[] { (28, 2) }),
            new Def(57, "KN_SPEARMASTERY", 10), new Def(60, "KN_TWOHANDQUICKEN", 10, needs: new[] { (55, 1) }),
            new Def(19, "MG_FIREBOLT", 10, separate: true, sp: new[] { 12, 14, 16, 18, 20, 22, 24, 26, 28, 30 }),
            new Def(26, "AL_TELEPORT", 2),
        };

        // job, pai, (skill, slot)...: slots como no cliente (novice 0, 7, 14; swordman 1..)
        static readonly (int Job, string Name, int Parent, (int Skill, int Slot)[] Skills)[] Jobs =
        {
            (Novice, "Novice", -1, new[] { (1, 0), (142, 7), (143, 14) }),
            (Swordman, "Swordman", Novice, new[] { (2, 1), (5, 2), (7, 3), (8, 4), (55, 5) }),
            (Acolyte, "Acolyte", Novice, new[] { (28, 1), (29, 2), (30, 3), (72, 5) }),
            (Knight, "Knight", Swordman, new[] { (57, 1), (60, 2) }),
            (Wizard, "Wizard", Novice, new[] { (19, 0) }),
        };

        static T Make<T>(Action<T> fill) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill(a);
            return a;
        }

        /// <param name="collide">O Swordman passa a ter uma skill no slot 0, o do noviço (regra de colisão, 4.3).</param>
        public static SkillDatabase Db(bool collide = false)
        {
            var skills = new List<SkillRecord>();
            var needs = new List<SkillPrerequisite>();
            var sp = new List<int>();
            foreach (var d in Defs)
            {
                var r = new SkillRecord
                {
                    Id = d.Id, IdName = d.IdName, Names = new[] { d.IdName, d.IdName, d.IdName, d.IdName },
                    SeparateLevels = d.Separate, MaxLevel = (byte)d.Max, FirstNeed = needs.Count, NeedCount = d.Needs.Length,
                    FirstSp = sp.Count, SpCount = d.Sp.Length,
                };
                foreach (var (s, l) in d.Needs) needs.Add(new SkillPrerequisite { SkillId = s, Level = (byte)l });
                sp.AddRange(d.Sp);
                skills.Add(r);
            }

            var ids = new List<int>();
            var slots = new List<int>();
            var jobs = new List<JobRecord>();
            foreach (var j in Jobs)
            {
                jobs.Add(new JobRecord { Job = j.Job, Name = j.Name, Parent = j.Parent, FirstSkill = ids.Count, SkillCount = j.Skills.Length, Covered = true });
                foreach (var (skill, slot) in j.Skills)
                {
                    ids.Add(skill);
                    slots.Add(collide && j.Job == Swordman && skill == 2 ? 0 : slot);
                }
            }

            return SkillDatabase.Create(
                Make<SkillCatalogAsset>(c =>
                {
                    c.Skills = skills.ToArray(); c.Jobs = jobs.ToArray(); c.SkillIdsByJob = ids.ToArray(); c.SkillSlotsByJob = slots.ToArray();
                    c.Prerequisites = needs.ToArray(); c.SpAmounts = sp.ToArray();
                }),
                Make<SkillMotionAsset>(m => { m.Rows = new SkillMotionRow[0]; m.Defaults = new SkillMotion[3]; }),
                Make<EffectTableAsset>(e => { e.Entries = new EffectEntry[0]; e.Parts = new EffectPart[0]; e.Names = new EffectNameId[0]; }),
                Make<SkillEffectAsset>(s =>
                {
                    s.Rows = new SkillEffectRow[0]; s.Refs = new SkillEffectRef[0]; s.GroundUnits = new GroundUnitEffect[0];
                    s.CastAuraByElement = new int[10]; s.PerBlow = new PerBlowRule { ExceptSkills = new int[0], ExceptEffects = new int[0], DamageTypes = new byte[0] };
                }),
                Make<SkillMessageAsset>(g => g.Messages = new SkillMessage[0]),
                Make<SkillConstantsAsset>(k => k.Constants = new SkillConstant[0]));
        }

        /// <summary>A mesma skill com outro nível aprendido e, se for o caso, <c>Upgradable</c> do servidor.</summary>
        public static SkillSpec L(in SkillSpec s, int level, bool up = false) => new SkillSpec(s.Id, s.IdName, s.Inf, level, s.Sp, s.Range, s.Flags, up);

        /// <summary>O personagem do job dado, com os pontos de skill do <c>CharInfo</c> e a lista do servidor já entregue.</summary>
        public static SkillRig Open(int job, int points, params SkillSpec[] list) =>
            new SkillRig(c => { c.Class = (short)job; c.SkillPoint = (short)points; return c; }, list);

        /// <summary>Um modelo ligado a um job, já sincronizado uma vez.</summary>
        public static SkillWindowModel Synced(SkillRig r, SkillDatabase db, ISkillLevelStore store = null)
        {
            var m = new SkillWindowModel(store ?? new InMemorySkillLevelStore());
            m.Sync(r.Session, db, r.Now);
            return m;
        }

        /// <summary>O relógio e o modelo, em passos de 50 ms, como o binder faz por frame.</summary>
        public static void Run(SkillRig r, SkillWindowModel m, SkillDatabase db, int ms)
        {
            for (int t = 0; t < ms; t += 50)
            {
                r.Rig.Local.AdvanceMs(50);
                r.Rig.Model.Advance(r.Now);
                r.Session.SkillUse.Tick(r.Now);
                m.Sync(r.Session, db, r.Now);
            }
        }

        /// <summary>O índice da célula da skill na aba; -1 se não está.</summary>
        public static int IndexOf(SkillWindowModel m, SkillTab tab, int skillId)
        {
            for (int i = 0; i < m.CellCount(tab); i++)
                if (m.Cell(tab, i).SkillId == skillId) return i;
            return -1;
        }

        public static int Pending(SkillWindowModel m, SkillTab tab, int skillId) => m.Cell(tab, IndexOf(m, tab, skillId)).Pending;

        /// <summary>O <c>UPGRADE_SKILL</c> (0x0112) esperado.</summary>
        public static byte[] UpgradeBytes(int skillId) => Hex("1201" + Le16(skillId));

        /// <summary>A resposta do servidor a um pedido (H3): <c>0x010E</c> com o nível novo, os pontos que sobraram (<c>0x00B0</c>) e a lista inteira.</summary>
        public static void ServerRaises(SkillRig r, int skillId, int newLevel, int pointsLeft, params SkillSpec[] listAfter)
        {
            r.Rig.Client.Deliver(LevelUp(skillId, newLevel, 10, 9, false));
            r.Rig.Client.Deliver(Parameter(OwnStatus.VarSkillPoint, pointsLeft));
            r.Rig.Client.Deliver(List(listAfter));
        }
    }
}

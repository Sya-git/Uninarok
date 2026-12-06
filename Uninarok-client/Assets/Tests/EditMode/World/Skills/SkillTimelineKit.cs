using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.SkillData;
using static Uninarok.World.Tests.SkillTestKit;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-10..FR-13 (PLAN-0015 6.1): o SkillTimeline ligado a um mundo, efeitos, palco e som falsos, sem sessão de rede
    // (a ligação da sessão é de T4.4). O personagem próprio está em (150, 200).
    internal sealed class SkillTimelineRig : IDisposable
    {
        internal sealed class FakeJobs : IJobRows
        {
            public int RowJobOf(int job) => job;
            public byte RowSexOf(int job, byte sex) => sex;
        }

        public readonly SkillRig World;
        public readonly SkillTimeline Timeline;
        public readonly FakeSkillEffects Fx = new FakeSkillEffects();
        public readonly FakeSkillStage Stage = new FakeSkillStage();
        public readonly FakeSoundCentre Sound = new FakeSoundCentre();
        public readonly SoundCategory Category = ScriptableObject.CreateInstance<SoundCategory>();
        public readonly List<SkillEvent> Events = new List<SkillEvent>();
        readonly CombatSettings _combat = ScriptableObject.CreateInstance<CombatSettings>();

        public SkillTimelineRig(SkillDatabase db, params SkillSpec[] learned)
        {
            World = new SkillRig(null, learned);
            World.Settings.EffectsCategory = Category;
            World.Session.UseCombat(_combat);
            Timeline = new SkillTimeline(World.Settings, World.Rig.Model.Capacity);
            Timeline.Use(World.Rig.Model, World.Session.SkillUnits, World.Session.Casts, World.Session.Timeline);
            Timeline.UseData(db, new FakeJobs());
            Timeline.Moments.Use(db, Fx, Stage, Sound, Category);
            Timeline.Event += Record;
            Stage.Place(Own, new Vector3(150, 0, 200));
        }

        void Record(in SkillEvent e) => Events.Add(e);

        public uint Own => World.Own;
        public uint Now => World.Now;

        public void Monster(uint id, int x, int y)
        {
            World.Monster(id, x, y);
            Stage.Place(id, new Vector3(x, 0, y));
        }

        /// <summary>O relógio, o modelo e a linha do tempo, em quadros de 16 ms.</summary>
        public void Run(int ms)
        {
            for (int t = 0; t < ms; t += EffectDbBuilder.FrameMs)
            {
                World.Rig.Local.AdvanceMs(EffectDbBuilder.FrameMs);
                World.Rig.Model.Advance(Now);
                Fx.Now = Now;
                Timeline.Advance(Now);
            }
        }

        public void Cast(SkillSpec skill, uint target, uint ms, int x = 0, int y = 0, uint element = 0) =>
            Timeline.OnCast(SkillTestKit.Cast(Own, target, skill.Id, ms, x, y, element), Now);

        /// <summary>Um <c>SKILL_DAMAGE</c> de <paramref name="count"/> golpes, com o movimento de ataque de 400 ms; <paramref name="action"/> é o tipo de dano.</summary>
        public static SKILL_DAMAGE Damage(SkillSpec skill, uint source, uint target, uint tick, int count = 1, int damage = 100, int attackMt = 400, int action = 6) =>
            new SKILL_DAMAGE(Hex(Le16(skill.Id) + Le(source) + Le(target) + Le(tick) + Le((uint)attackMt) + Le(300u) + Le((uint)damage)
                                 + Le16(skill.Level) + Le16(count) + $"{action:X2}"));

        public static SKILL_NO_DAMAGE NoDamage(SkillSpec skill, uint source, uint target, int result = 1) =>
            new SKILL_NO_DAMAGE(Hex(Le16(skill.Id) + Le((uint)skill.Level) + Le(target) + Le(source) + $"{result:X2}"));

        public static SKILL_GROUND Ground(SkillSpec skill, uint source, int x, int y, uint tick) =>
            new SKILL_GROUND(Hex(Le16(skill.Id) + Le(source) + Le16(skill.Level) + Le16(x) + Le16(y) + Le(tick)));

        public List<SkillEventKind> Kinds() => Events.ConvertAll(e => e.Kind);

        public void Dispose()
        {
            Stage.Dispose();
            World.Dispose();
            UnityEngine.Object.DestroyImmediate(_combat);
            UnityEngine.Object.DestroyImmediate(Category);
        }
    }
}

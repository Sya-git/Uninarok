using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.SkillData;
using static Uninarok.World.Tests.EffectDbBuilder;
using static Uninarok.World.Tests.SkillTestKit;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-15 (PLAN-0015 5, 6.1): com 300 unidades à vista, 50 lançando e 100 números na tela, a atualização de skills não
    // aloca nada por quadro. Efeitos e som são contadores sem lista: os falsos de SkillMomentsKit guardam cada chamada numa List.
    // As partes que precisam de MonoBehaviour (barras, rótulos, carriers, marcadores) estão no teste de PlayMode de mesmo nome.
    // A variante HeldResults (FR-16) é a mesma carga com os 50 monstros que golpeiam como 50 lançadores a mais, de resultado retido.
    public class SkillZeroAllocationTests
    {
        // Conta alocações pelo marcador "GC.Alloc": GC.GetAllocatedBytesForCurrentThread devolve sempre 0 neste Unity.
        static bool Allocates(Action action)
            => new UnityEngine.TestTools.Constraints.AllocatingGCMemoryConstraint().ApplyTo(new TestDelegate(action)).IsSuccess;

        const int Units = 300, Casters = 50, Numbers = 100, WarmUpFrames = 300, MeasuredFrames = 600, FrameMs = 16;
        const uint FirstCaster = 3000, FirstMonster = 4000;
        // FR-16: o único asset que usa golpes e quadros sem pacotes novos para os retidos saírem (mais que o maior prazo).
        const string HitAsset = "lances.hit";
        const int DrainFrames = 300;

        // O comportamento de cada início do asset por golpe vai nos bits baixos do token, sem coleções. São 5 (e não 4) para não
        // andarem juntos com o multi-hit, um pacote em cada 4.
        enum HitMode { Ready, FewerObjects, Silent, ReadyToo, Failed }

        sealed class CountingEffects : ISkillEffects
        {
            const int Modes = 5;
            public int Starts, Stops, Next = 1, AlignedHitStarts;
            public readonly int[] ByMode = new int[Modes];
            int _hitStarts;

            public void Seek(int token, float seconds) { }

            public int Start(string asset, in SkillPlace place, in EffectPart part, bool loop)
            {
                Starts++;
                int token = Next++ * Modes;
                if (asset != HitAsset) return token;
                if (place.Align != 0) AlignedHitStarts++;
                var mode = (HitMode)(_hitStarts++ % Modes);
                ByMode[(int)mode]++;
                return mode == HitMode.Failed ? -1 : token + (int)mode;
            }

            public void Stop(int token) => Stops++;
            public bool UsesHits(string asset) => asset == HitAsset;

            public bool TryGetHitTime(int token, int hit, out float seconds)
            {
                seconds = 0.4f + hit * 0.15f;
                var mode = (HitMode)(token % Modes);
                return mode != HitMode.Silent && (mode != HitMode.FewerObjects || hit == 0);
            }
        }

        sealed class CountingSound : ISoundCentre
        {
            public int Plays;
            public bool TryResolve(string name, out SoundCue cue) { cue = null; return false; }
            public void PlayAt(SoundCue cue, Vector3 position, SoundCategory category = null, float volume = 1f) => Plays++;
            public void PlayOn(SoundCue cue, Transform unit, SoundCategory category = null, float volume = 1f) => Plays++;
            public void PlayUi(SoundCue cue, SoundCategory category = null, float volume = 1f) => Plays++;
            public SoundHandle StartAt(SoundCue cue, Vector3 position, bool loop, SoundCategory category = null, float volume = 1f) => default;
            public SoundHandle StartOn(SoundCue cue, Transform unit, bool loop, SoundCategory category = null, float volume = 1f) => default;
            public SoundHandle StartUi(SoundCue cue, bool loop, SoundCategory category = null, float volume = 1f) => default;
            public void Stop(SoundHandle handle) { }
            public bool IsPlaying(SoundHandle handle) => false;
            public PreloadHandle Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope = PreloadScope.Map) => default;
            public bool IsDone(PreloadHandle handle) => true;
            public Awaitable WaitAsync(PreloadHandle handle) => throw new NotSupportedException();
            public void Release(PreloadHandle handle) { }
        }

        int _events, _hitEvents;
        void CountEvent(in SkillEvent e)
        {
            _events++;
            if (e.Kind == SkillEventKind.Hit) _hitEvents++;
        }

        static SkillMotion Motion(SkillAction cast, SkillAction use, bool frozen = true) =>
            new SkillMotion { Cast = cast, CastFrozen = frozen, Use = use };

        [Test]
        public void Skills_ZeroAllocation_300Units50Casting100Numbers() => RunLoad(held: false);

        [Test]
        public void Skills_ZeroAllocation_300Units50Casting100Numbers_HeldResults() => RunLoad(held: true);

        void RunLoad(bool held)
        {
            _events = _hitEvents = 0;
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            var fire = FireBolt;
            var roles = new List<RoleRef>
            {
                new RoleRef(SkillEffectRole.Casting, 1), new RoleRef(SkillEffectRole.Release, 2), new RoleRef(SkillEffectRole.ToTarget, 3),
                new RoleRef(SkillEffectRole.BeforeHit, 4), new RoleRef(SkillEffectRole.Target, 5), new RoleRef(SkillEffectRole.Hit, 6),
                new RoleRef(SkillEffectRole.Caster, 7),
                new RoleRef(SkillEffectRole.FirstHit, 6),   // D36: o acerto 0 de cada resultado toca também o FirstHit
            };
            // travel.str continua no mesmo papel: mede também as partes comuns de ToTarget de um resultado retido (D27).
            if (held) roles.Add(new RoleRef(SkillEffectRole.ToTarget, 11));
            var db = new EffectDbBuilder()
                .Effect(1, Part("cast.str", cue: cue, loop: true, attached: true))
                .Effect(2, Part("release.str", cue: cue))
                .Effect(3, Part("travel.str"))
                .Effect(4, Part("before.str", delay: 50))
                .Effect(5, Part("target.str", cue: cue))
                .Effect(6, Part("hit.str", cue: cue, duplicates: 2, interval: 50))
                .Effect(7, Part("caster.str"))
                .Effect(8, Part("aura.str", loop: true))
                .Effect(9, Part("lockon.str", loop: true))
                .Effect(10, Part("blow.str", delay: 30))
                .Effect(11, Part(HitAsset, cue: cue, kind: EffectPartKind.Procedural))
                .Skill(fire.Id, roles.ToArray())
                .Aura(0, 8).LockOn(9).PerBlow(10)
                .DefaultMotion(CasterKind.Player, Motion(SkillAction.Skill, SkillAction.Skill))
                .DefaultMotion(CasterKind.Doram, Motion(SkillAction.Skill, SkillAction.Attack2))
                .DefaultMotion(CasterKind.Monster, Motion(SkillAction.None, SkillAction.Attack, frozen: false))
                .Constant(SkillConstantKey.SkillNameSeconds, 3)
                .Build();

            using var t = new SkillTimelineRig(db, fire);
            // O rig grava cada evento numa List: sem folga, ela dobra de capacidade (e aloca) em quadros soltos da medida.
            t.Events.Capacity = 1 << 16;
            var fx = new CountingEffects();
            var sound = new CountingSound();
            t.Timeline.Moments.Use(db, fx, t.Stage, sound, t.Category);
            t.Timeline.Event += CountEvent;

            var session = t.World.Session;
            var model = t.World.Rig.Model;
            Assert.GreaterOrEqual(model.Capacity, Units + 1, "the world model must hold the load");

            // 300 units: 50 players that cast, 250 monsters (the last 50 of them strike).
            for (uint i = 0; i < Casters; i++)
            {
                t.World.Player(FirstCaster + i, 100 + (int)(i % 10) * 2, 100 + (int)(i / 10) * 2);
                t.Stage.Place(FirstCaster + i, new Vector3(100 + (int)(i % 10) * 2, 0, 100 + (int)(i / 10) * 2));
            }
            for (uint i = 0; i < Units - Casters; i++) t.Monster(FirstMonster + i, 120 + (int)(i % 25), 120 + (int)(i / 25));
            Assert.AreEqual(Units + 1, model.Count, "300 units and the own character");

            // The packets are built before the measure; the update itself only delivers them.
            var casts = new SKILL_CAST_Plan[Casters];
            for (int i = 0; i < Casters; i++)
            {
                Assert.IsTrue(model.TryGetSlot(FirstCaster + (uint)i, out int slot));
                casts[i] = new SKILL_CAST_Plan { Slot = slot, Packet = SkillTestKit.Cast(FirstCaster + (uint)i, FirstMonster + (uint)i, fire.Id, 2000u + (uint)i * 20u) };
            }
            const int Blows = 64;
            var blows = new Uninarok.Networking.Packets.In.Map.SKILL_DAMAGE[Blows];
            for (int i = 0; i < Blows; i++)
            {
                uint attacker = FirstMonster + (uint)(Units - Casters - 1 - i % 50), target = FirstMonster + (uint)(i * 3 % 200);
                bool multi = i % 4 == 0;
                blows[i] = SkillTimelineRig.Damage(fire, attacker, target, 7000u + (uint)i, count: multi ? 3 : 1, damage: 90 + i, attackMt: 400, action: multi ? 8 : 6);
            }

            int hitsSent = 0, blowNext = 0, peakNumbers = 0, minNumbers = int.MaxValue, castsActive = 0;
            int allocatingFrames = 0;
            string allocatingList = "";
            bool started = false;

            void Frame(int f)
            {
                t.World.Rig.Local.AdvanceMs(FrameMs);
                uint now = t.Now;
                model.Advance(now);
                session.SkillUse.Tick(now);
                for (int i = 0; i < casts.Length; i++)
                    if (!session.Casts.Of(casts[i].Slot).Active) t.Timeline.OnCast(in casts[i].Packet, now);
                // Two packets in three frames: a number shows 400 ms after its packet and lasts 1500 ms, so about 110 stay up.
                if (f % 3 != 0)
                {
                    ref readonly var blow = ref blows[blowNext++ % Blows];
                    hitsSent += blow.Count;
                    t.Timeline.OnDamage(in blow, now);
                }
                t.Timeline.Advance(now);
                session.Timeline.Advance(now);
                _ = session.Casts.OwnCasting(now);
            }

            // Controle: a medição enxerga uma alocação.
            Assert.IsTrue(Allocates(() => GC.KeepAlive(new byte[64])), "controle: a medição enxerga uma alocação");
            for (int f = 0; f < WarmUpFrames + MeasuredFrames; f++)
            {
                if (f < WarmUpFrames) { Frame(f); continue; }
                int frame = f;
                if (Allocates(() => Frame(frame))) { allocatingFrames++; allocatingList += " " + (frame - WarmUpFrames); }
                int n = session.Timeline.Numbers.Length;
                peakNumbers = Math.Max(peakNumbers, n);
                minNumbers = Math.Min(minNumbers, n);
                started = true;
            }
            Assert.IsTrue(started);

            for (int i = 0; i < casts.Length; i++) if (session.Casts.Of(casts[i].Slot).Active) castsActive++;
            Debug.Log($"[Skills] zero-allocation load: {allocatingFrames} of {MeasuredFrames} frames allocated; numbers {minNumbers}..{peakNumbers}; casting {castsActive}; effects {fx.Starts}/{fx.Stops}; sounds {sound.Plays}; events {_events}");

            Assert.GreaterOrEqual(minNumbers, Numbers, $"100 numbers stay on screen through the measure ({minNumbers}..{peakNumbers})");
            Assert.GreaterOrEqual(castsActive, Casters - 5, "about 50 casts stay in progress");
            Assert.Greater(fx.Starts, 0, "effects were played");
            Assert.Greater(sound.Plays, 0, "sounds were played");
            Assert.AreEqual(0, allocatingFrames, "frames of the skills update that allocate, out of 600 (FR-15); measured frames:" + allocatingList);

            // Sem pacotes novos, tudo o que ficou pendente ou retido sai.
            for (int f = 0; f < DrainFrames; f++)
            {
                t.World.Rig.Local.AdvanceMs(FrameMs);
                uint now = t.Now;
                model.Advance(now);
                t.Timeline.Advance(now);
                session.Timeline.Advance(now);
            }
            Assert.AreEqual(hitsSent, _hitEvents, "every hit sent was announced");
            if (held)
            {
                Debug.Log($"[Skills] held results: {fx.AlignedHitStarts} aligned starts for {blowNext} packets, {hitsSent} hits; by mode {string.Join("/", fx.ByMode)}");
                Assert.AreEqual(blowNext, fx.AlignedHitStarts, "every damage packet was a held result, started once (FR-16)");
                foreach (int n in fx.ByMode) Assert.Greater(n, 0, "every kind of answer was measured");
            }

            t.Timeline.Event -= CountEvent;
            UnityEngine.Object.DestroyImmediate(cue);
        }

        struct SKILL_CAST_Plan
        {
            public int Slot;
            public Uninarok.Networking.Packets.In.Map.SKILL_CAST Packet;
        }
    }
}

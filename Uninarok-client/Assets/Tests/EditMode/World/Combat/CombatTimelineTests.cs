using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.Networking.Data;
using Uninarok.SkillData;

namespace Uninarok.World.Tests
{
    // SPEC-0011 FR-4, FR-5, FR-9, FR-10 (PLAN-0011 4.6): what is shown of each blow, and when, on a model with no scene.
    // The own player P stands at (10, 10), a monster M at (11, 10), another player Q at (10, 12); times start at 10,000.
    public class CombatTimelineTests
    {
        sealed class Grid : IWalkGrid
        {
            public int Width => 64;
            public int Height => 64;
            public bool IsPassable(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
            public bool BlocksSight(int x, int y) => !IsPassable(x, y);
        }

        const uint P = 2000000, Q = 2000003, M = 0x068EB5EC, N = 0x068EB5ED;
        const uint T = 10_000;

        WorldSettings _world;
        CombatSettings _settings;
        WorldModel _model;
        CombatTimeline _timeline;
        int _p, _q, _m;

        [SetUp]
        public void SetUp()
        {
            _world = ScriptableObject.CreateInstance<WorldSettings>();
            _settings = ScriptableObject.CreateInstance<CombatSettings>();
            _model = new WorldModel(new Grid(), _world, 64);
            _p = _model.Upsert(P, EntityKind.Player, default, 150, 10, 10, UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);
            _q = _model.Upsert(Q, EntityKind.Player, default, 150, 10, 12, UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);
            _m = _model.Upsert(M, EntityKind.Monster, new EntityLook { Job = 1002 }, 400, 11, 10, UninarokDirection.West, HeadDirection.Straight, EntityState.Standing);
            _model.OwnId = P;
            _timeline = new CombatTimeline(_settings, _model.Capacity);
            _timeline.Use(_model);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            Object.DestroyImmediate(_world);
        }

        static Blow Hit(uint attacker, uint target, uint at, int damage, int attackMs = 500, int hurtMs = 300, BlowKind kind = BlowKind.Normal,
                        short hits = 1, int left = 0, bool endured = false) =>
            new Blow(attacker, target, at, attackMs, hurtMs, damage, left, hits, kind, endured, 0);

        void Add(in Blow blow) => _timeline.Add(blow);

        void At(uint now)
        {
            _model.Advance(now);
            _timeline.Advance(now);
        }

        MotionKind KindOf(int slot) => _timeline.MotionOf(slot).Kind;

        List<DamageNumber> NumbersNow()
        {
            var list = new List<DamageNumber>();
            foreach (var n in _timeline.Numbers) list.Add(n);
            return list;
        }

        // ---- SPEC-0015 FR-4, FR-8: casts, skill uses, skill blows, heals ----

        static SkillMotion Use(SkillAction use, byte first = 0, byte count = 0) => new SkillMotion { Use = use, SliceFirst = first, SliceCount = count };

        [Test]
        public void CombatTimeline_EnumValues_ExistingNumbersAreStable()
        {
            // New values are appended: nothing that exists changed its number (PLAN-0015 4.5).
            Assert.AreEqual(new[] { 0, 1, 2, 3, 4 },
                new[] { (int)MotionKind.None, (int)MotionKind.Attack, (int)MotionKind.Hurt, (int)MotionKind.PickUp, (int)MotionKind.Standby });
            Assert.AreEqual(new[] { 0, 1, 2, 3, 4 },
                new[] { (int)NumberKind.Normal, (int)NumberKind.Critical, (int)NumberKind.Miss, (int)NumberKind.Lucky, (int)NumberKind.Total });
            Assert.AreEqual((5, 6, 5), ((int)MotionKind.Cast, (int)MotionKind.SkillUse, (int)NumberKind.Heal));
        }

        [Test]
        public void CombatTimeline_StartCast_FreezesForTheCastTime_PlayersOnly()
        {
            _timeline.StartCast(_p, SkillAction.Skill, T, 1500);
            _timeline.StartCast(_m, SkillAction.Skill, T, 1500);
            At(T);
            var cast = _timeline.MotionOf(_p);
            Assert.AreEqual((MotionKind.Cast, SkillAction.Skill, T, 1500), (cast.Kind, cast.Action, cast.Starts, cast.DurationMs));
            Assert.AreEqual(MotionKind.None, KindOf(_m), "monsters keep no cast pose");
            int version = cast.Version;
            At(T + 1499);
            Assert.AreEqual((MotionKind.Cast, version), (KindOf(_p), _timeline.MotionOf(_p).Version));
            At(T + 1500);
            Assert.AreEqual(MotionKind.None, KindOf(_p), "the cast time is over");
        }

        // SPEC-0015 FR-4 (PLAN-0015 4.4, D33): a row that does not freeze the cast plays the action once and holds its last frame.
        [Test]
        public void CombatTimeline_StartCast_NotFrozen_CarriesTheFlag_ForTheWholeCast()
        {
            _timeline.StartCast(_p, SkillAction.PickUp, T, 500, frozen: false);
            _timeline.StartCast(_q, SkillAction.Skill, T, 500);
            At(T);
            var p = _timeline.MotionOf(_p);
            Assert.AreEqual((MotionKind.Cast, SkillAction.PickUp, 500, false), (p.Kind, p.Action, p.DurationMs, p.Frozen), "tocada uma vez, sem congelar");
            Assert.IsTrue(_timeline.MotionOf(_q).Frozen, "as linhas atuais seguem congeladas no frame 0");
            At(T + 499);
            Assert.AreEqual(MotionKind.Cast, KindOf(_p));
            At(T + 500);
            Assert.AreEqual(MotionKind.None, KindOf(_p), "o tempo de cast acabou");
        }

        [Test]
        public void CombatTimeline_StartCast_NoTimeOrNoAction_ShowsNothing()
        {
            _timeline.StartCast(_p, SkillAction.Skill, T, 0);
            _timeline.StartCast(_q, SkillAction.None, T, 1000);
            At(T);
            Assert.AreEqual((MotionKind.None, MotionKind.None), (KindOf(_p), KindOf(_q)));
        }

        [Test]
        public void CombatTimeline_Cast_IsNotReplacedByDamage()
        {
            _timeline.StartCast(_q, SkillAction.Skill, T, 2000);
            Add(Hit(M, Q, T + 100, 30, attackMs: 200, hurtMs: 300));
            At(T + 100);
            At(T + 300);
            Assert.AreEqual(1, NumbersNow().Count, "the number is shown");
            Assert.AreEqual(MotionKind.Cast, KindOf(_q), "but the hurt does not replace the cast");
        }

        [Test]
        public void CombatTimeline_StartSkillUse_PlaysOnceHoldsMaxOfAttackAndHold_ThenStandby()
        {
            var m = Use(SkillAction.Skill, 2, 3);
            _timeline.StartSkillUse(_p, m, T, 300, 400);
            At(T);
            var use = _timeline.MotionOf(_p);
            Assert.AreEqual((MotionKind.SkillUse, SkillAction.Skill, 400), (use.Kind, use.Action, use.DurationMs));
            Assert.AreEqual((2, 3, 0), ((int)use.SliceFirst, (int)use.SliceCount, use.PlayMs), "a slice; a non-attack action plays at its own speed");
            At(T + 399);
            Assert.AreEqual(MotionKind.SkillUse, KindOf(_p));
            At(T + 400);
            Assert.AreEqual(MotionKind.Standby, KindOf(_p), "a player stands by after the use");
        }

        [Test]
        public void CombatTimeline_StartSkillUse_AttackActionStretchedToAttackMs()
        {
            _timeline.StartSkillUse(_p, Use(SkillAction.Attack2), T, 800, 400);
            _timeline.StartSkillUse(_m, Use(SkillAction.Attack), T, 700, 400);
            At(T);
            var p = _timeline.MotionOf(_p);
            Assert.AreEqual((MotionKind.SkillUse, 800, 800, 2), (p.Kind, p.DurationMs, p.PlayMs, (int)p.AttackNumber));
            var mo = _timeline.MotionOf(_m);
            Assert.AreEqual((MotionKind.SkillUse, 700, 700), (mo.Kind, mo.DurationMs, mo.PlayMs));
            At(T + 700);
            Assert.AreEqual(MotionKind.None, KindOf(_m), "a monster does not stand by");
        }

        [Test]
        public void CombatTimeline_StartSkillUse_ReplacesCast_NoneActionEndsIt()
        {
            _timeline.StartCast(_p, SkillAction.Skill, T, 3000);
            _timeline.StartCast(_q, SkillAction.Skill, T, 3000);
            At(T);
            _timeline.StartSkillUse(_p, Use(SkillAction.Skill), T + 100, 0, 400);
            _timeline.StartSkillUse(_q, Use(SkillAction.None), T + 100, 0, 400);
            At(T + 100);
            Assert.AreEqual((MotionKind.SkillUse, MotionKind.None), (KindOf(_p), KindOf(_q)));
        }

        [Test]
        public void CombatTimeline_AddSkillBlow_SameNumberAndHurtAsABlow_WithTheSkillMotion()
        {
            _timeline.AddSkillBlow(Hit(P, M, T, 50, attackMs: 300, hurtMs: 200), Use(SkillAction.Skill), 400);
            At(T);
            var use = _timeline.MotionOf(_p);
            Assert.AreEqual((MotionKind.SkillUse, 400), (use.Kind, use.DurationMs));
            Assert.AreEqual(0, _timeline.Projectiles.Length, "the effects of a skill are not projectiles");
            At(T + 300);
            var numbers = NumbersNow();
            Assert.AreEqual(1, numbers.Count);
            Assert.AreEqual((M, 50, NumberKind.Normal), (numbers[0].TargetId, numbers[0].Value, numbers[0].Kind));
            Assert.AreEqual(MotionKind.Hurt, KindOf(_m));
        }

        [Test]
        public void CombatTimeline_AddSkillBlow_NegativeDamageIsAHeal()
        {
            _timeline.AddSkillBlow(Hit(P, Q, T, -120, attackMs: 200, hurtMs: 200), Use(SkillAction.Skill), 400);
            At(T + 200);
            var numbers = NumbersNow();
            Assert.AreEqual(1, numbers.Count);
            Assert.AreEqual((Q, 120, NumberKind.Heal), (numbers[0].TargetId, numbers[0].Value, numbers[0].Kind));
            Assert.AreEqual(MotionKind.None, KindOf(_q), "a heal hurts nothing");
        }

        [Test]
        public void CombatTimeline_AddHeal_ShowsAtItsMoment_GreenAndHoldsNoDeath()
        {
            _timeline.AddHeal(Q, 77, T + 100);
            _timeline.AddHeal(Q, 0, T + 100);
            At(T + 99);
            Assert.AreEqual(0, NumbersNow().Count);
            Assert.IsFalse(_timeline.HoldsDeath(_q, T + 99));
            At(T + 100);
            var numbers = NumbersNow();
            Assert.AreEqual(1, numbers.Count, "no number for nothing healed");
            Assert.AreEqual((Q, 77, NumberKind.Heal, true), (numbers[0].TargetId, numbers[0].Value, numbers[0].Kind, numbers[0].OnPlayer));
            Assert.AreEqual(_settings.NumberHeal, NumberMotion.ColourOf(NumberKind.Heal, true, _settings));
            Assert.Greater(_settings.NumberHeal.g, _settings.NumberHeal.r);
            Assert.Greater(_settings.NumberHeal.g, _settings.NumberHeal.b);
            At(T + 100 + (uint)_settings.NumberMs);
            Assert.AreEqual(1, NumbersNow().Count, "a heal number outlives a damage number (D16)");
            At(T + 100 + (uint)_settings.HealLifeMs);
            Assert.AreEqual(0, NumbersNow().Count, "the life of a heal number");
        }

        // ---- FR-4: motions and hit moments ----

        [Test]
        public void CombatTimeline_AttackLasts500_HitAt500_Hurt300()
        {
            Add(Hit(P, M, T, 10));
            At(T);
            var attack = _timeline.MotionOf(_p);
            Assert.AreEqual((MotionKind.Attack, T, 500), (attack.Kind, attack.Starts, attack.DurationMs));
            Assert.That(attack.AttackNumber, Is.InRange(1, 3));
            Assert.AreEqual(MotionKind.None, KindOf(_m));
            At(T + 499);
            Assert.AreEqual(0, NumbersNow().Count, "nothing before the hit moment");
            Assert.AreEqual(MotionKind.None, KindOf(_m));

            At(T + 500);
            var numbers = NumbersNow();
            Assert.AreEqual(1, numbers.Count);
            Assert.AreEqual((T + 500, M, 10, NumberKind.Normal, false), (numbers[0].Starts, numbers[0].TargetId, numbers[0].Value, numbers[0].Kind, numbers[0].OnPlayer));
            Assert.AreEqual((11f, 10f), (numbers[0].X, numbers[0].Y), "where the target is shown at the hit");
            var hurt = _timeline.MotionOf(_m);
            Assert.AreEqual((MotionKind.Hurt, T + 500, 300), (hurt.Kind, hurt.Starts, hurt.DurationMs));
            Assert.AreEqual(MotionKind.Standby, KindOf(_p), "a player stands by after an attack (D11)");

            At(T + 800);
            Assert.AreEqual(MotionKind.None, KindOf(_m), "the hurt is over");
            Assert.AreEqual(MotionKind.Standby, KindOf(_p), "until it does something else");
        }

        [Test]
        public void CombatTimeline_EnduredHasNumberNoHurt()
        {
            Add(Hit(P, M, T, 25, endured: true));
            At(T + 500);
            Assert.AreEqual(1, NumbersNow().Count);
            Assert.AreEqual(MotionKind.None, KindOf(_m));
        }

        // SPEC-0022 FR-19 (plano §4.9): /miss.
        [Test]
        public void CombatTimeline_ShowMissOff_ShowsNoMissText()
        {
            _timeline.ShowMiss = false;
            Add(Hit(M, P, T, 0));
            At(T);
            Assert.AreEqual(MotionKind.Attack, KindOf(_m), "o ataque segue");
            At(T + 500);
            Assert.AreEqual(0, NumbersNow().Count);
        }

        [Test]
        public void CombatTimeline_MissNoHurt()
        {
            Add(Hit(M, P, T, 0));
            At(T);
            Assert.AreEqual(MotionKind.Attack, KindOf(_m), "a monster's attack plays though it misses");
            At(T + 500);
            var numbers = NumbersNow();
            Assert.AreEqual(1, numbers.Count);
            // D31 (footage A): the miss is shown over the unit that missed, white over a monster.
            Assert.AreEqual((NumberKind.Miss, M, false), (numbers[0].Kind, numbers[0].TargetId, numbers[0].OnPlayer), "over the monster that missed");
            Assert.AreEqual((11f, 10f), (numbers[0].X, numbers[0].Y), "where the attacker is shown at the hit moment");
            Assert.AreEqual(MotionKind.None, KindOf(_p));

            // The own miss: red, over the own character.
            _timeline.Clear();
            Add(Hit(P, M, T + 1000, 0));
            At(T + 1500);
            numbers = NumbersNow();
            Assert.AreEqual(1, numbers.Count);
            Assert.AreEqual((NumberKind.Miss, P, true), (numbers[0].Kind, numbers[0].TargetId, numbers[0].OnPlayer), "over the own character, red");
            Assert.AreEqual((10f, 10f), (numbers[0].X, numbers[0].Y));
            Assert.AreEqual(MotionKind.None, KindOf(_m), "no hurt on the target");

            // A pending miss does not hold the death of the unit that missed (FR-9).
            _timeline.Clear();
            Add(Hit(M, P, T + 2000, 0));
            _model.Vanish(M, VanishReason.Died, T + 2100);
            At(T + 2100);
            Assert.IsFalse(_timeline.HoldsDeath(_m, T + 2100), "a miss is not a hit on the attacker");
            At(T + 2500);
            Assert.IsFalse(_timeline.HoldsDeath(_m, T + 2500), "nor is its picture");
        }

        [Test]
        public void CombatTimeline_LuckyOverTheDodgingUnit()
        {
            Add(Hit(M, P, T, 0, kind: BlowKind.LuckyDodge));
            At(T + 500);
            var numbers = NumbersNow();
            Assert.AreEqual(1, numbers.Count);
            Assert.AreEqual((NumberKind.Lucky, P), (numbers[0].Kind, numbers[0].TargetId), "lucky stays over the target");
        }

        [Test]
        public void CombatTimeline_WalkKeepsPosition()
        {
            _model.Walk(M, 11, 10, 16, 10, T, T);
            Add(Hit(P, M, T, 10));
            At(T + 500);
            Assert.AreEqual(MotionKind.Hurt, KindOf(_m));
            float x = _model[_m].PosX;
            At(T + 700);
            Assert.IsTrue(_model[_m].Walking);
            Assert.Greater(_model[_m].PosX, x, "the walk goes on underneath the hurt");
            Assert.AreEqual(MotionKind.Hurt, KindOf(_m), "a walk does not end a hurt");
            Assert.AreEqual(x, NumbersNow()[0].X, "the number stays where the target was at the hit");

            Add(Hit(Q, M, T + 1000, 10));
            At(T + 1000);
            Assert.AreEqual(MotionKind.Attack, KindOf(_q));
            _model.Walk(Q, 10, 12, 10, 18, T + 1100, T + 1100);
            At(T + 1150);
            Assert.AreEqual(MotionKind.None, KindOf(_q), "a walk that starts ends an attack motion");
        }

        [TestCase(false, TestName = "CombatTimeline_HurtWhileWalking_PlayerWalksOn")]
        [TestCase(true, TestName = "CombatTimeline_WalkStartsDuringHurt_PlayerWalksOn")]
        public void CombatTimeline_HurtOnAWalk(bool startsDuringHurt)
        {
            if (!startsDuringHurt) _model.Walk(P, 10, 10, 18, 10, T, T);
            Add(Hit(M, P, T, 10));
            At(T + 500);
            Assert.AreEqual(MotionKind.Hurt, KindOf(_p));
            if (startsDuringHurt) _model.Walk(P, 10, 10, 18, 10, T + 600, T + 600);
            At(T + 799);
            Assert.AreEqual(MotionKind.Hurt, KindOf(_p), "o andar não termina o dano recebido");
            At(T + 800);
            Assert.IsTrue(_model[_p].Walking);
            Assert.AreEqual(MotionKind.None, KindOf(_p), "volta ao andar, sem standby");
        }

        [Test]
        public void CombatTimeline_NewBlowRestarts()
        {
            Add(Hit(P, M, T, 10));
            At(T);
            int version = _timeline.MotionOf(_p).Version;
            Add(Hit(P, M, T + 300, 10));
            At(T + 300);
            var motion = _timeline.MotionOf(_p);
            Assert.AreEqual((MotionKind.Attack, T + 300), (motion.Kind, motion.Starts));
            Assert.AreNotEqual(version, motion.Version);
            At(T + 800);
            Assert.AreEqual(2, NumbersNow().Count, "both blows hit");
        }

        [Test]
        public void CombatTimeline_SlowMonster1320_HitAt1320()
        {
            Add(Hit(M, P, T, 40, attackMs: 1320, hurtMs: 288));
            At(T);
            Assert.AreEqual((MotionKind.Attack, 1320), (KindOf(_m), _timeline.MotionOf(_m).DurationMs));
            At(T + 1319);
            Assert.AreEqual(0, NumbersNow().Count, "not at the server's 1,000 ms cap (D3)");
            At(T + 1320);
            Assert.AreEqual(1, NumbersNow().Count);
            Assert.AreEqual((MotionKind.Hurt, T + 1320), (KindOf(_p), _timeline.MotionOf(_p).Starts));
        }

        [Test]
        public void CombatTimeline_SelfDamage()
        {
            Add(Hit(P, P, T, 5, attackMs: 0, hurtMs: 0));
            At(T);
            var numbers = NumbersNow();
            Assert.AreEqual(1, numbers.Count, "at once (H11)");
            Assert.AreEqual((5, true), (numbers[0].Value, numbers[0].OnPlayer));
            Assert.AreEqual(MotionKind.None, KindOf(_p), "no attack on oneself, no hurt with a hurt time of 0");

            Add(Hit(P, P, T + 100, -20, attackMs: 0, hurtMs: 0));
            At(T + 100);
            Assert.AreEqual(1, NumbersNow().Count, "a heal shows nothing here");
        }

        // Records what reaches it; the type it answers is set by the test.
        sealed class FakeHands : IWeaponTypes, IJobRows
        {
            public int Type;
            public readonly List<(int Job, int Right, int Left)> TypeCalls = new List<(int, int, int)>();
            public int RowJobOf(int job) => job == 4001 ? 9 : -1;
            public byte RowSexOf(int job, byte sex) => job == 4001 && sex == 1 ? (byte)0 : (byte)200;

            public int TypeOf(int job, int right, int left)
            {
                TypeCalls.Add((job, right, left));
                return Type;
            }

            /// <summary>O tipo de cada mão; null: <see cref="Type"/> nas duas.</summary>
            public (int First, int Second)? Hands;
            public readonly List<(int Job, int Right, int Left)> HandCalls = new List<(int, int, int)>();

            public void HandTypesOf(int job, int right, int left, out int first, out int second)
            {
                HandCalls.Add((job, right, left));
                (first, second) = Hands ?? (Type, Type);
            }
        }

        // FR-15, FR-4: the server's job and both hands reach the type, the row job and row sex reach the number, and the same
        // type reaches the projectile rules. Job 4001 uses the Wizard row (9), male as female (row sex 0); a Rod there is Attack3
        // (a male Wizard's would be Attack2, the server's job has no row: Attack1).
        [Test]
        public void CombatTimeline_AttackNumber_BothHandsAndRowJob()
        {
            var hands = new FakeHands { Type = 10 };
            _timeline.Weapons = hands;
            _timeline.Jobs = hands;
            const uint R = 2000009;
            int r = _model.Upsert(R, EntityKind.Player, new EntityLook { Job = 4001, Weapon = 111, Shield = 222, Sex = 1 }, 150, 12, 10,
                                  UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);

            Add(Hit(R, M, T, 10));
            At(T);
            Assert.AreEqual(3, _timeline.MotionOf(r).AttackNumber, "Rod on the Wizard female row");
            Assert.IsNotEmpty(hands.TypeCalls);
            foreach (var call in hands.TypeCalls) Assert.AreEqual((4001, 111, 222), call, "the server's job and both hands");
            Assert.AreEqual(0, _timeline.Projectiles.Length, "a Rod has no projectile");

            hands.Type = ProjectileRules.WeaponTypeBow;
            Add(Hit(R, M, T + 1000, 10));
            At(T + 1000);
            Assert.AreEqual(1, _timeline.MotionOf(r).AttackNumber, "a Bow has no Wizard row");
            Assert.AreEqual(1, _timeline.Projectiles.Length, "the combined type, not the right hand (111), reaches the projectile rules");
            Assert.AreEqual(ProjectileKind.Arrow, _timeline.Projectiles[0].Kind);
        }

        // ---- FR-5: which numbers ----

        [Test]
        public void CombatTimeline_Kinds()
        {
            var rows = new (Blow blow, NumberKind? kind)[]
            {
                (Hit(P, M, T, 12), NumberKind.Normal),
                (Hit(P, M, T, 30, kind: BlowKind.Critical), NumberKind.Critical),
                (Hit(P, M, T, 0), NumberKind.Miss),
                (Hit(M, P, T, 0, kind: BlowKind.LuckyDodge), NumberKind.Lucky),
                (Hit(P, M, T, -5), null),
            };
            foreach (var r in rows)
            {
                _timeline.Clear();
                Add(r.blow);
                At(T + 500);
                var numbers = NumbersNow();
                if (r.kind == null)
                {
                    Assert.AreEqual(0, numbers.Count, "negative damage");
                    continue;
                }
                Assert.AreEqual(1, numbers.Count, r.kind.ToString());
                Assert.AreEqual(r.kind.Value, numbers[0].Kind);
                Assert.AreEqual(r.blow.Damage > 0 ? r.blow.Damage : 0, numbers[0].Value);
                bool hurt = r.kind == NumberKind.Normal || r.kind == NumberKind.Critical;
                Assert.AreEqual(hurt, KindOf(r.blow.TargetId == M ? _m : _p) == MotionKind.Hurt, r.kind + ": hurt");
            }
        }

        static int TotalsOf(List<DamageNumber> numbers, out int value)
        {
            int count = 0;
            value = -1;
            foreach (var n in numbers)
                if (n.Kind == NumberKind.Total)
                {
                    count++;
                    value = n.Value;
                }
            return count;
        }

        // FR-5, D32, D36 (roBrowserLegacy, no footage sample): without a second hand the parts are 200 ms apart; the total shows
        // the running sum from the first part and is replaced by each following number of the blow.
        [Test]
        public void CombatTimeline_DoubleAttackNoLeftHand300_150_150_300()
        {
            Add(Hit(P, M, T, 300, kind: BlowKind.MultiHit, hits: 2));
            At(T + 500);
            var numbers = NumbersNow();
            Assert.AreEqual(2, numbers.Count, "the first part and the running total");
            Assert.That(numbers.Exists(n => n.Kind == NumberKind.Normal && n.Value == 150 && n.Starts == T + 500));
            Assert.AreEqual(1, TotalsOf(numbers, out int total));
            Assert.AreEqual(150, total, "the total starts with the first part");
            At(T + 699);
            Assert.AreEqual(2, NumbersNow().Count);
            At(T + 700);
            numbers = NumbersNow();
            Assert.AreEqual(3, numbers.Count, "two parts and one total, 200 ms later");
            Assert.That(numbers.Exists(n => n.Kind == NumberKind.Normal && n.Value == 150 && n.Starts == T + 700));
            Assert.AreEqual(1, TotalsOf(numbers, out total), "the total is replaced, not added");
            Assert.AreEqual(300, total);
            Assert.That(numbers.Exists(n => n.Kind == NumberKind.Total && n.Starts == T + 700), "a new total that grows again");
            Assert.AreEqual((MotionKind.Hurt, T + 700), (KindOf(_m), _timeline.MotionOf(_m).Starts), "each part starts its own hurt");
        }

        // D36: with a second hand the parts are 100 ms apart (footage C).
        [Test]
        public void CombatTimeline_DoubleAttackWithLeftHand_PartsAt0And100()
        {
            Add(Hit(P, M, T, 300, kind: BlowKind.MultiHit, hits: 2, left: 50));
            At(T + 599);
            Assert.AreEqual(1, NumbersNow().FindAll(n => n.Kind == NumberKind.Normal).Count);
            At(T + 600);
            var numbers = NumbersNow();
            Assert.That(numbers.Exists(n => n.Kind == NumberKind.Normal && n.Value == 150 && n.Starts == T + 600), "part 2, 100 ms later");
            Assert.AreEqual((MotionKind.Hurt, T + 600), (KindOf(_m), _timeline.MotionOf(_m).Starts), "each part starts its own hurt");
        }

        // D32 (footage C: 549, 1098, then 1261 with the left hand): the second hand is part of the running total.
        [Test]
        public void CombatTimeline_DoubleAttackDualWield_TotalIncludesLeftHand()
        {
            Add(Hit(P, M, T, 1098, kind: BlowKind.MultiHit, hits: 2, left: 163));
            At(T + 500);
            Assert.AreEqual(1, TotalsOf(NumbersNow(), out int total));
            Assert.AreEqual(549, total);
            At(T + 600);
            Assert.AreEqual(1, TotalsOf(NumbersNow(), out total));
            Assert.AreEqual(1098, total);
            At(T + 849);
            TotalsOf(NumbersNow(), out total);
            Assert.AreEqual(1098, total, "until the second hand lands");
            At(T + 850);
            var numbers = NumbersNow();
            Assert.That(numbers.Exists(n => n.Kind == NumberKind.Normal && n.Value == 163 && n.Starts == T + 850), "the second hand 350 ms after the first part");
            Assert.AreEqual(1, TotalsOf(numbers, out total));
            Assert.AreEqual(1261, total, "the total ends equal to the blow's damage of both hands");

            // A newer blow's total replaces the older one at once.
            Add(Hit(P, M, T + 1000, 40, kind: BlowKind.MultiHit, hits: 2));
            At(T + 1500);
            Assert.AreEqual(1, TotalsOf(NumbersNow(), out total));
            Assert.AreEqual(20, total);
        }

        [Test]
        public void CombatTimeline_MultiHit_TotalOnlyOverNonPlayer()
        {
            // FR-5, D28: the parts always, the total only when the target is not a player.
            Add(Hit(P, M, T, 300, kind: BlowKind.MultiHit, hits: 2));
            Add(Hit(M, Q, T, 300, kind: BlowKind.MultiHit, hits: 2, left: 30));
            At(T + 850);
            int totalsOnM = 0, partsOnM = 0, totalsOnQ = 0, partsOnQ = 0;
            foreach (var n in _timeline.Numbers)
            {
                bool total = n.Kind == NumberKind.Total;
                if (n.TargetId == M) { if (total) totalsOnM++; else partsOnM++; }
                else if (n.TargetId == Q) { if (total) totalsOnQ++; else partsOnQ++; }
            }
            Assert.AreEqual((2, 1), (partsOnM, totalsOnM), "over a monster: the parts and a total");
            Assert.AreEqual((3, 0), (partsOnQ, totalsOnQ), "over a player: the parts, the second hand and no total");
        }

        [Test]
        public void CombatTimeline_NumberColours_PartsWhiteOrRed_TotalYellowGreen()
        {
            // FR-6, D28.
            Assert.AreEqual((0.9f, 0.9f, 0.15f), (_settings.NumberTotal.r, _settings.NumberTotal.g, _settings.NumberTotal.b));
            Assert.AreEqual(Color.white, NumberMotion.ColourOf(NumberKind.Normal, false, _settings));
            Assert.AreEqual(Color.red, NumberMotion.ColourOf(NumberKind.Normal, true, _settings));
            Assert.AreEqual(_settings.NumberTotal, NumberMotion.ColourOf(NumberKind.Total, false, _settings));
            Assert.AreEqual(_settings.NumberCritical, NumberMotion.ColourOf(NumberKind.Critical, true, _settings));
        }

        [Test]
        public void CombatTimeline_DualWield_TwoNumbers()
        {
            Add(Hit(P, M, T, 100, left: 40));
            At(T + 500);
            Assert.AreEqual(1, NumbersNow().Count);
            At(T + 849);
            Assert.AreEqual(1, NumbersNow().Count);
            At(T + 850);
            var numbers = NumbersNow();
            Assert.AreEqual(2, numbers.Count, "no total without a multi-hit (footage C: 532 + 168 showed none)");
            Assert.That(numbers.Exists(n => n.Value == 40 && n.Starts == T + 850), "the second hand 350 ms after the first");
        }

        [Test]
        public void CombatTimeline_SplitAlwaysSums()
        {
            _settings.MultiHitMs = 0;
            _settings.MultiHitNoLeftMs = 0;
            _settings.LeftHandMs = 0;
            foreach (int left in new[] { 0, 13 })
            foreach (int damage in new[] { 1, 7, 97, 1000, 12345 })
            {
                for (short hits = 1; hits <= 100; hits++)
                {
                    _timeline.Clear();
                    Add(Hit(P, M, T, damage, kind: BlowKind.MultiHit, hits: hits, left: left));
                    At(T + 500);
                    int sum = 0, parts = 0, total = -1;
                    foreach (var n in _timeline.Numbers)
                    {
                        if (n.Kind == NumberKind.Total) total = n.Value;
                        else
                        {
                            sum += n.Value;
                            parts++;
                        }
                    }
                    string what = $"{damage} in {hits}, left {left}";
                    Assert.AreEqual(damage + left, sum, what + ": the parts and the second hand sum to the blow");
                    int split = damage < hits ? 1 : hits;
                    Assert.AreEqual(split + (left > 0 ? 1 : 0), parts, what + ": a total smaller than the hits is one number");
                    if (split > 1) Assert.AreEqual(damage + left, total, what + ": the running total ends equal to the blow");
                    else Assert.AreEqual(-1, total, what + ": no total without parts");
                }
            }
        }

        // ---- SPEC-0017 FR-5: som de acerto (PLAN-0017 4.5) ----

        List<(uint Target, int Row)> ListenHits()
        {
            var hits = new List<(uint, int)>();
            _timeline.HitShown += (target, row) => hits.Add((target, row));
            return hits;
        }

        [Test]
        public void CombatTimeline_HitShown_OncePerNumber_AtItsMoment_NotForTheTotal()
        {
            _timeline.Weapons = new FakeHands { Type = 2 };
            var hits = ListenHits();
            Add(Hit(P, M, T, 300, kind: BlowKind.MultiHit, hits: 2));
            At(T + 499);
            Assert.IsEmpty(hits, "nada antes do número");
            At(T + 500);
            Assert.AreEqual(new[] { (M, 2) }, hits, "um som pela primeira parte, nenhum pelo total");
            At(T + 699);
            Assert.AreEqual(1, hits.Count);
            At(T + 700);
            Assert.AreEqual(new[] { (M, 2), (M, 2) }, hits);
            At(T + 5000);
            Assert.AreEqual(2, hits.Count, "cada número soa uma vez");

            Add(Hit(P, M, T + 6000, 30, kind: BlowKind.Critical));
            At(T + 6500);
            Assert.AreEqual((M, 2), hits[2], "o crítico também soa");
            Assert.AreEqual(3, hits.Count);
        }

        [Test]
        public void CombatTimeline_HitShown_TwoHands_EachItsRow_DecidedAtTheBlow()
        {
            var hands = new FakeHands { Hands = (2, 6) };
            _timeline.Weapons = hands;
            _model.Upsert(N, EntityKind.Player, new EntityLook { Job = 4013, Weapon = 111, Shield = 222 }, 150, 12, 10,
                                  UninarokDirection.South, HeadDirection.Straight, EntityState.Standing);
            var hits = ListenHits();
            Add(Hit(N, M, T, 300, kind: BlowKind.MultiHit, hits: 2, left: 50));
            Assert.AreEqual(new[] { (4013, 111, 222) }, hands.HandCalls, "o job do servidor e as duas mãos");
            hands.Hands = (8, 9); // a troca de arma depois do golpe não muda o som dele
            At(T + 600);
            Assert.AreEqual(new[] { (M, 2), (M, 2) }, hits, "as partes são da primeira mão");
            At(T + 849);
            Assert.AreEqual(2, hits.Count);
            At(T + 850);
            Assert.AreEqual((M, 6), hits[2], "a segunda mão no momento do número dela");
            Assert.AreEqual(3, hits.Count);
        }

        [Test]
        public void CombatTimeline_HitShown_NonPlayerUnknownAndNoCatalog()
        {
            var hands = new FakeHands { Type = 2 };
            _timeline.Weapons = hands;
            var hits = ListenHits();
            Add(Hit(M, P, T, 100, left: 40));
            At(T + 850);
            Assert.AreEqual(new[] { (P, WeaponHitSounds.NonPlayer), (P, WeaponHitSounds.NonPlayer) }, hits, "não jogador, nas duas mãos");
            Assert.IsEmpty(hands.HandCalls);

            hits.Clear();
            Add(Hit(N, M, T + 1000, 100, left: 40)); // N não está no modelo
            At(T + 1850);
            Assert.AreEqual(new[] { (M, WeaponHitSounds.None), (M, WeaponHitSounds.None) }, hits, "atacante desconhecido");

            hits.Clear();
            _timeline.Weapons = null;
            Add(Hit(P, M, T + 2000, 100, left: 40));
            At(T + 2850);
            Assert.AreEqual(new[] { (M, 0), (M, 0) }, hits, "sem catálogo, o jogador usa a linha 0");
        }

        [Test]
        public void CombatTimeline_HitShown_NotForMissLuckyZeroOrHeal()
        {
            var hits = ListenHits();
            Add(Hit(P, M, T, 0));
            Add(Hit(M, P, T, 0, kind: BlowKind.LuckyDodge));
            Add(Hit(P, M, T, 0, kind: BlowKind.MultiHit, hits: 3));
            Add(Hit(P, M, T, -20));
            _timeline.AddHeal(Q, 77, T + 500);
            At(T + 500);
            Assert.AreEqual(4, NumbersNow().Count, "os dois misses, o lucky e a cura aparecem");
            Assert.IsEmpty(hits);
        }

        [Test]
        public void CombatTimeline_HitShown_SkillBlowsHaveNoSound()
        {
            _timeline.Weapons = new FakeHands { Type = 2 };
            var hits = ListenHits();
            _timeline.AddSkillBlow(Hit(P, M, T, 50, left: 20), Use(SkillAction.Skill), 400);
            int token = HoldBlow(Hit(P, M, T, 60));
            _timeline.ReleaseSkillBlow(token, new uint[] { T + 600 });
            HoldBlow(Hit(P, M, T, 70), deadline: T + 700);
            At(T + 700);
            At(T + 900);
            Assert.AreEqual(4, hits.Count, "um por número, com a linha None");
            foreach (var h in hits) Assert.AreEqual(WeaponHitSounds.None, h.Row);
        }

        // ---- SPEC-0017 FR-6: golpe de mão vazia (PLAN-0017 4.6) ----

        [Test]
        public void CombatTimeline_BareSwing_PlayerWithoutWeapon_AlsoOnAMiss()
        {
            _timeline.Weapons = new FakeHands { Type = 0 };
            Add(Hit(P, M, T, 10));
            Add(Hit(Q, M, T, 0));
            Assert.AreEqual((MotionKind.Attack, true), (KindOf(_p), _timeline.MotionOf(_p).BareSwing), "acerto");
            Assert.AreEqual((MotionKind.Attack, true), (KindOf(_q), _timeline.MotionOf(_q).BareSwing), "miss");
            At(T + 500);
            Assert.AreEqual(MotionKind.Standby, KindOf(_p));
            Assert.IsFalse(_timeline.MotionOf(_p).BareSwing, "só o movimento de ataque");

            // Sem catálogo o jogador usa a linha 0, como no som de acerto.
            _timeline.Weapons = null;
            Add(Hit(P, M, T + 1000, 10));
            Assert.IsTrue(_timeline.MotionOf(_p).BareSwing);
        }

        [Test]
        public void CombatTimeline_BareSwing_NotWithAWeaponASkillOrAMonster()
        {
            var hands = new FakeHands { Type = 2 };
            _timeline.Weapons = hands;
            Add(Hit(P, M, T, 10));
            Add(Hit(M, Q, T, 10));
            Assert.AreEqual((MotionKind.Attack, false), (KindOf(_p), _timeline.MotionOf(_p).BareSwing), "com arma");
            Assert.AreEqual((MotionKind.Attack, false), (KindOf(_m), _timeline.MotionOf(_m).BareSwing), "monstro");

            hands.Type = 0;
            _timeline.AddSkillBlow(Hit(P, M, T + 1000, 10), Use(SkillAction.Attack), 400);
            Assert.AreEqual((MotionKind.SkillUse, false), (KindOf(_p), _timeline.MotionOf(_p).BareSwing), "skill");
            _timeline.HoldSkillBlow(Hit(Q, M, T + 1000, 10), Use(SkillAction.Attack), 400, T + 5000);
            Assert.AreEqual((MotionKind.SkillUse, false), (KindOf(_q), _timeline.MotionOf(_q).BareSwing), "skill retida");
        }

        // ---- SPEC-0015 FR-8, FR-16: golpes de skill retidos (PLAN-0015 4.11) ----

        int HoldBlow(in Blow blow, uint deadline = T + 5000) => _timeline.HoldSkillBlow(blow, Use(SkillAction.Skill), 400, deadline);

        List<DamageNumber> NumbersOf(NumberKind kind) => NumbersNow().FindAll(n => n.Kind == kind);

        [Test]
        public void CombatTimeline_HoldSkillBlow_NoNumbersUntilReleased_MotionStartsAtOnce()
        {
            int token = HoldBlow(Hit(P, M, T, 50));
            Assert.Greater(token, 0);
            At(T);
            Assert.AreEqual(MotionKind.SkillUse, KindOf(_p));
            At(T + 800);
            Assert.AreEqual(0, NumbersNow().Count, "passou o attackMs e nada saiu");
            _timeline.ReleaseSkillBlow(token, new uint[] { T + 900 });
            At(T + 899);
            Assert.AreEqual(0, NumbersNow().Count);
            At(T + 900);
            var numbers = NumbersNow();
            Assert.AreEqual(1, numbers.Count);
            Assert.AreEqual((M, 50, T + 900), (numbers[0].TargetId, numbers[0].Value, numbers[0].Starts));
            Assert.AreEqual(MotionKind.Hurt, KindOf(_m));
        }

        [Test]
        public void CombatTimeline_HoldSkillBlow_HoldsTheDeath()
        {
            int token = HoldBlow(Hit(P, M, T, 50));
            At(T);
            _model.Vanish(M, VanishReason.Died, T + 200);
            At(T + 800);
            Assert.IsTrue(_timeline.HoldsDeath(_m, T + 800), "o golpe retido ainda não foi mostrado");
            _timeline.ReleaseSkillBlow(token, new uint[] { T + 900 });
            At(T + 900);
            Assert.IsTrue(_timeline.HoldsDeath(_m, T + 1149));
            Assert.IsFalse(_timeline.HoldsDeath(_m, T + 1150));
        }

        [Test]
        public void CombatTimeline_HoldSkillBlow_MultiHitAndTotalAtTheGivenMoments()
        {
            int token = HoldBlow(Hit(P, M, T, 300, kind: BlowKind.MultiHit, hits: 3));
            var moments = new uint[] { T + 600, T + 650, T + 750 };
            _timeline.ReleaseSkillBlow(token, moments);
            for (int i = 0; i < moments.Length; i++)
            {
                At(moments[i] - 1);
                Assert.AreEqual(i, NumbersOf(NumberKind.Normal).Count);
                At(moments[i]);
                Assert.AreEqual(i + 1, NumbersOf(NumberKind.Normal).Count);
                var total = NumbersOf(NumberKind.Total);
                Assert.AreEqual(1, total.Count);
                Assert.AreEqual((100 * (i + 1), moments[i]), (total[0].Value, total[0].Starts));
            }
        }

        [Test]
        public void CombatTimeline_HoldSkillBlow_LeftHandAfterTheFirstMoment()
        {
            int token = HoldBlow(Hit(P, M, T, 50, left: 20));
            _timeline.ReleaseSkillBlow(token, new uint[] { T + 700 });
            uint left = T + 700 + (uint)_settings.LeftHandMs;
            At(left - 1);
            Assert.AreEqual(1, NumbersNow().Count);
            At(left);
            var numbers = NumbersNow();
            Assert.AreEqual(2, numbers.Count);
            Assert.IsTrue(numbers.Exists(n => n.Value == 20 && n.Starts == left));
        }

        [Test]
        public void CombatTimeline_HoldSkillBlow_ReleasedWithoutMoments_UsesTheBlowTiming()
        {
            int token = HoldBlow(Hit(P, M, T, 50));
            At(T + 100);
            _timeline.ReleaseSkillBlow(token, new uint[0]);
            At(T + 499);
            Assert.AreEqual(0, NumbersNow().Count);
            At(T + 500);
            Assert.AreEqual(1, NumbersNow().Count);
        }

        [Test]
        public void CombatTimeline_HoldSkillBlow_Forgotten_IsReleasedAtTheDeadline_FromNow()
        {
            int token = HoldBlow(Hit(P, M, T, 50), deadline: T + 1500);
            At(T + 1499);
            Assert.AreEqual(0, NumbersNow().Count);
            At(T + 1500);
            At(T + 1501);
            var numbers = NumbersNow();
            Assert.AreEqual(1, numbers.Count);
            Assert.AreEqual(T + 1500, numbers[0].Starts);
            _timeline.ReleaseSkillBlow(token, new uint[] { T + 1600 });
            At(T + 1600);
            Assert.AreEqual(1, NumbersNow().Count, "um token já solto não mostra de novo");
        }

        [Test]
        public void CombatTimeline_HoldSkillBlow_Clear_ForgetsTheHeld()
        {
            int token = HoldBlow(Hit(P, M, T, 50), deadline: T + 1500);
            _timeline.Clear();
            _timeline.ReleaseSkillBlow(token, new uint[] { T + 600 });
            At(T + 2000);
            Assert.AreEqual(0, NumbersNow().Count);
        }

        [Test]
        public void CombatTimeline_HoldSkillBlow_Full_ReturnsZeroAndShowsAsASkillBlow()
        {
            const int Held = 256;
            for (int i = 0; i < Held; i++) Assert.Greater(HoldBlow(Hit(P, M, T, 50)), 0);
            Assert.AreEqual(0, HoldBlow(Hit(P, Q, T, 7)));
            At(T + 500);
            var numbers = NumbersNow();
            Assert.AreEqual(1, numbers.Count, "só o golpe sem vaga é mostrado");
            Assert.AreEqual((Q, 7), (numbers[0].TargetId, numbers[0].Value));
        }

        // ---- FR-9, FR-10: death after the hit, pickup ----

        [Test]
        public void CombatTimeline_DeathHeldUntilHit()
        {
            Add(Hit(P, M, T, 50));
            At(T);
            _model.Vanish(M, VanishReason.Died, T + 200);
            At(T + 300);
            Assert.AreEqual(EntityState.Dead, _model[_m].State, "the model changes at once (D2)");
            Assert.IsTrue(_timeline.HoldsDeath(_m, T + 300), "a hit is pending");
            At(T + 500);
            Assert.AreEqual(MotionKind.Hurt, KindOf(_m));
            Assert.IsTrue(_timeline.HoldsDeath(_m, T + 749));
            Assert.IsFalse(_timeline.HoldsDeath(_m, T + 750), "250 ms after the last hit moment (H9)");

            // A slow monster's notice can come before its hit moment (H8): a hit at 1,320, the notice at 1,000.
            int n = _model.Upsert(N, EntityKind.Monster, new EntityLook { Job = 1037 }, 400, 12, 12, UninarokDirection.West, HeadDirection.Straight, EntityState.Standing);
            Add(Hit(M, N, T + 2000, 99, attackMs: 1320));
            Add(Hit(P, N, T + 2000, 99, attackMs: 1320));
            _model.Vanish(N, VanishReason.Died, T + 3000);
            At(T + 3000);
            Assert.IsTrue(_timeline.HoldsDeath(n, T + 3319));
            At(T + 3320);
            Assert.AreEqual(MotionKind.Hurt, KindOf(n));
            Assert.IsTrue(_timeline.HoldsDeath(n, T + 3569));
            Assert.IsFalse(_timeline.HoldsDeath(n, T + 3570));
        }

        [Test]
        public void CombatTimeline_MonsterHurt250()
        {
            Add(Hit(P, M, T, 50, hurtMs: 400));
            At(T + 500);
            _model.Vanish(M, VanishReason.Died, T + 750); // as the server sends it
            At(T + 750);
            Assert.IsFalse(_timeline.HoldsDeath(_m, T + 750), "the hurt had its 250 ms");
            Assert.IsFalse(_timeline.HoldsDeath(_q, T + 750), "not dead");
        }

        [Test]
        public void CombatTimeline_OwnDeath()
        {
            Add(Hit(M, P, T, 500, attackMs: 600));
            At(T);
            _model.Vanish(P, VanishReason.Died, T + 300);
            At(T + 300);
            Assert.IsTrue(_timeline.HoldsDeath(_p, T + 300), "the hit is pending");
            At(T + 600);
            Assert.IsFalse(_timeline.HoldsDeath(_p, T + 600), "a player dies at its hit (0 ms)");
            Assert.AreEqual(MotionKind.None, KindOf(_p), "death ends every motion");
        }

        [Test]
        public void CombatTimeline_PickUpMotion()
        {
            _model.AddItem(9001, 501, true, 11, 11, 6, 6, 1);
            _timeline.AddPickUp(Q, 9001, T);
            At(T);
            var motion = _timeline.MotionOf(_q);
            Assert.AreEqual((MotionKind.PickUp, T, 0), (motion.Kind, motion.Starts, motion.DurationMs), "once, at its own speed");
            _timeline.AddPickUp(M, 9001, T);
            At(T);
            Assert.AreEqual(MotionKind.None, KindOf(_m), "monsters that loot have no motion");
            _model.Walk(Q, 10, 12, 10, 18, T + 100, T + 100);
            At(T + 150);
            Assert.AreEqual(MotionKind.None, KindOf(_q), "a walk ends it");
        }
    }
}

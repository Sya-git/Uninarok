using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Uninarok.Audio.Testing;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.SkillData;
using static Uninarok.World.Tests.WorldSessionTests;

namespace Uninarok.World.Tests
{
    /// <summary>Uma skill de teste: o que o servidor dá e o que o catálogo sabe dela.</summary>
    internal readonly struct SkillSpec
    {
        public readonly int Id, Inf, Level, Sp, Range;
        public readonly string IdName;
        public readonly SkillFlags Flags;
        public readonly bool Up;

        public SkillSpec(int id, string idName, int inf, int level, int sp = 10, int range = 9, SkillFlags flags = SkillFlags.None, bool up = false)
        {
            Id = id; IdName = idName; Inf = inf; Level = level; Sp = sp; Range = range; Flags = flags; Up = up;
        }
    }

    /// <summary>Skills e pacotes de skill montados à mão para os testes de SPEC-0015 (modelo, regras, uso próprio, andar).</summary>
    internal static class SkillTestKit
    {
        // ids reais do Ragnarok; inf do S3: 0x01 ataque, 0x02 chão, 0x04 si mesmo, 0x10 suporte, 0x20 armadilha.
        public static readonly SkillSpec Bash = new SkillSpec(5, "SM_BASH", 0x01, 10, sp: 15, range: 1);
        public static readonly SkillSpec FireBolt = new SkillSpec(19, "MG_FIREBOLT", 0x01, 10, sp: 12, range: 9);
        public static readonly SkillSpec FireWall = new SkillSpec(18, "MG_FIREWALL", 0x02, 5, sp: 40, range: 9);
        public static readonly SkillSpec Endure = new SkillSpec(8, "SM_ENDURE", 0x04, 10, sp: 10, range: 0);
        public static readonly SkillSpec IncreaseAgi = new SkillSpec(29, "AL_INCAGI", 0x10, 10, sp: 18, range: 9);
        public static readonly SkillSpec Heal = new SkillSpec(28, "AL_HEAL", 0x10, 10, sp: 40, range: 9);
        public static readonly SkillSpec Sword = new SkillSpec(2, "SM_SWORD", 0, 10, sp: 0, range: 0);
        public static readonly SkillSpec LandMine = new SkillSpec(116, "HT_LANDMINE", 0x22, 5, sp: 10, range: 3);
        public static readonly SkillSpec FreeCast = new SkillSpec(331, "SA_FREECAST", 0, 5, sp: 0, range: 0);
        public static readonly SkillSpec MagnumBreak = new SkillSpec(7, "SM_MAGNUM", 0x04, 10, sp: 30, range: 0);
        public static readonly SkillSpec TrickDead = new SkillSpec(143, "NV_TRICKDEAD", 0x04, 1, sp: 5, range: 0);
        // flags de free-cast do catálogo (SPEC-0014): uma skill de classe e uma de guild.
        public static readonly SkillSpec FreeCastFlagged = new SkillSpec(40, "XX_FREECASTNORMAL", 0x01, 5, flags: SkillFlags.FreeCastNormal);
        public static readonly SkillSpec GuildSkill = new SkillSpec(10005, "GD_GUILDSKILL", 0x04, 1, flags: SkillFlags.Guild);

        public static readonly SkillSpec[] Catalog =
        {
            Bash, FireBolt, FireWall, Endure, IncreaseAgi, Heal, Sword, LandMine, FreeCast, MagnumBreak, FreeCastFlagged, GuildSkill, TrickDead,
        };

        public const uint MonsterA = 0x068EB5EC, PlayerB = 2000003;

        static T Make<T>(Action<T> fill) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill(a);
            return a;
        }

        /// <summary>O catálogo de teste e a tabela de recusas: causa 1 = "Insufficient SP".</summary>
        public static SkillDatabase Db()
        {
            var skills = new List<SkillRecord>();
            foreach (var s in Catalog)
                skills.Add(new SkillRecord { Id = s.Id, IdName = s.IdName, Names = new[] { s.IdName, "", "", "" }, Flags = s.Flags });
            return SkillDatabase.Create(
                Make<SkillCatalogAsset>(c => { c.Skills = skills.ToArray(); c.Jobs = new JobRecord[0]; c.SkillIdsByJob = new int[0]; }),
                Make<SkillMotionAsset>(m => { m.Rows = new SkillMotionRow[0]; m.Defaults = new SkillMotion[3]; }),
                Make<EffectTableAsset>(e => { e.Entries = new EffectEntry[0]; e.Parts = new EffectPart[0]; e.Names = new EffectNameId[0]; }),
                Make<SkillEffectAsset>(s =>
                {
                    s.Rows = new SkillEffectRow[0]; s.Refs = new SkillEffectRef[0]; s.GroundUnits = new GroundUnitEffect[0];
                    s.CastAuraByElement = new int[10]; s.PerBlow = new PerBlowRule { ExceptSkills = new int[0], ExceptEffects = new int[0], DamageTypes = new byte[0] };
                }),
                Make<SkillMessageAsset>(g => g.Messages = new[] { new SkillMessage { Cause = 1, CauseName = "SKILLFAIL_SP", Texts = new[] { "Insufficient SP", "", "", "" } } }),
                Make<SkillConstantsAsset>(k => k.Constants = new SkillConstant[0]));
        }

        // ---- pacotes (a carga, sem o id) ----

        static void Name(StringBuilder b)
        {
            b.Append('0', 48); // nome de 24 bytes, vazio
        }

        static string Record(in SkillSpec s)
        {
            var b = new StringBuilder();
            b.Append(Le16(s.Id)).Append(Le((uint)s.Inf)).Append(Le16(s.Level)).Append(Le16(s.Sp)).Append(Le16(s.Range));
            Name(b);
            b.Append(s.Up ? "01" : "00");
            return b.ToString();
        }

        public static SKILL_LIST List(params SkillSpec[] skills)
        {
            var b = new StringBuilder();
            foreach (var s in skills) b.Append(Record(s));
            return new SKILL_LIST(Hex(b.ToString()));
        }

        public static SKILL_ADD Add(in SkillSpec s) => new SKILL_ADD(Hex(Record(s)));

        public static SKILL_UPDATE Update(in SkillSpec s) =>
            new SKILL_UPDATE(Hex(Le16(s.Id) + Le((uint)s.Inf) + Le16(s.Level) + Le16(s.Sp) + Le16(s.Range) + (s.Up ? "01" : "00")));

        public static SKILL_LEVEL_UP LevelUp(int id, int level, int sp, int range, bool up) =>
            new SKILL_LEVEL_UP(Hex(Le16(id) + Le16(level) + Le16(sp) + Le16(range) + (up ? "01" : "00")));

        public static SKILL_REMOVE Remove(int id) => new SKILL_REMOVE(Hex(Le16(id)));

        public static SKILL_CAST Cast(uint source, uint target, int skill, uint delayMs, int x = 0, int y = 0, uint element = 0) =>
            new SKILL_CAST(Hex(Le(source) + Le(target) + Le16(x) + Le16(y) + Le16(skill) + Le(element) + Le(delayMs) + "01" + Le(500u)));

        public static SKILL_REFUSED Refused(int skill, int cause) =>
            new SKILL_REFUSED(Hex(Le16(skill) + Le(0u) + Le(0u) + "00" + $"{cause:X2}"));

        public static SKILL_COOLDOWN Cooldown(int skill, uint ms) => new SKILL_COOLDOWN(Hex(Le16(skill) + Le(ms)));

        public static STATUS_CHANGE PostDelay(uint unit, uint leftMs) =>
            new STATUS_CHANGE(Hex(Le16(46) + Le(unit) + "01" + Le(leftMs) + Le(leftMs) + Le(0u) + Le(0u) + Le(0u)));

        /// <summary>Fingir de Morto (ícone 29, FR-4) começa por <c>0x0983</c>, como com <c>display_status_timers</c>.</summary>
        public static STATUS_CHANGE TrickDeadOn(uint unit) =>
            new STATUS_CHANGE(Hex(Le16(29) + Le(unit) + "01" + Le(9999u) + Le(9999u) + Le(1u) + Le(0u) + Le(0u)));

        /// <summary>O ícone 29 por <c>0x0196</c>: estado 0 é o fim, 1 o início sem <c>display_status_timers</c>.</summary>
        public static STATUS_CHANGE_END TrickDeadState(uint unit, bool on) => new STATUS_CHANGE_END(Hex(Le16(29) + Le(unit) + (on ? "01" : "00")));

        public static SKILL_UNIT_ENTRY UnitEntry(uint id, uint creator, int x, int y, int type, int radius = 3, bool visible = true, int level = 5) =>
            new SKILL_UNIT_ENTRY(Hex(Le(id) + Le(creator) + Le16(x) + Le16(y) + Le((uint)type) + $"{radius:X2}" + (visible ? "01" : "00") + $"{level:X2}"));

        // ---- pacotes de saída esperados ----

        public static byte[] UseOnIdBytes(int level, int skill, uint target) => Hex("3804" + Le16(level) + Le16(skill) + Le(target));
        public static byte[] UseOnPosBytes(int level, int skill, int x, int y) => Hex("6603" + Le16(level) + Le16(skill) + Le16(x) + Le16(y));
    }

    /// <summary>A sessão em jogo, com o catálogo de teste, o <see cref="SkillSettings"/> padrão e as skills aprendidas dadas.</summary>
    internal sealed class SkillRig : IDisposable
    {
        public readonly Rig Rig;
        public readonly SkillDatabase Db = SkillTestKit.Db();
        public readonly SkillSettings Settings = ScriptableObject.CreateInstance<SkillSettings>();

        public SkillRig(Func<CharInfo, CharInfo> character = null, params SkillSpec[] learned)
        {
            Rig = new Rig().ToInGame(OwnCharacterTests.Character(character));
            Rig.Session.UseSkills(Settings, Db, new FakeSoundCentre());
            Rig.Client.Deliver(SkillTestKit.List(learned));
            Rig.Client.ClearRecords();
        }

        public WorldSession Session => Rig.Session;
        public uint Own => Rig.Flow.Context.AccountId;
        public uint Now => Rig.Clock.Now;

        public void Monster(uint id, int x, int y) => Rig.Client.Deliver(Stand(id, x, y));
        // Um jogador precisa de id de personagem: tipo 0 sem ele é um monstro com aparência de classe (WorldSession.KindOf).
        public void Player(uint id, int x, int y) => Rig.Client.Deliver(Stand(id, x, y, type: 0, gid: id, job: 1));

        /// <summary>O relógio, o modelo e o uso de skills, em passos de 50 ms.</summary>
        public void Run(int ms)
        {
            for (int t = 0; t < ms; t += 50)
            {
                Rig.Local.AdvanceMs(50);
                Rig.Model.Advance(Now);
                Session.SkillUse.Tick(Now);
            }
        }

        /// <summary>Um cast próprio em andamento, como o modelo o terá depois do <c>SKILL_CAST</c> do servidor.</summary>
        public void OwnCast(SkillSpec skill, uint ms)
        {
            Assert.IsTrue(Rig.Model.TryGetSlot(Own, out int slot));
            Session.Casts.Begin(slot, new SkillCast
            {
                CasterId = Own, TargetId = Own, SkillId = skill.Id, Level = skill.Level, CastMs = (int)ms, Starts = Now, Ends = Now + ms, Active = true,
            });
            Session.SkillUse.OnCast(SkillTestKit.Cast(Own, Own, skill.Id, ms), Now);
        }

        public int Count(ushort id) => Rig.Client.SentCount(id);

        public void Dispose()
        {
            Rig.Dispose();
            UnityEngine.Object.DestroyImmediate(Settings);
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Uninarok.RoImport.Core.Skills;
using Uninarok.SkillData;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// PLAN-0014 6 (FR-1 to FR-7): the acceptance values of SPEC-0014 section 4 and of plan 6, read back through
    /// <see cref="SkillDatabase"/> over the committed data (the real client files, the Hercules db and the authored CSVs).
    /// The expected values come from the spec and the plan, not from our CSVs. NeedsData: ignored when the data folder is absent.
    /// A value the committed data does not hold fails here with the actual value; it is never adjusted to match.
    /// </summary>
    [Category("NeedsData")]
    public class SkillDataReferenceTests
    {
        SkillDataReferenceData _ref;
        SkillDatabase Db => _ref.Db;

        [OneTimeSetUp]
        public void Build() => _ref = SkillDataReferenceData.Create();

        [OneTimeTearDown]
        public void Release() => _ref?.Dispose();

        // ---- FR-2: the catalog and the job table ----

        [Test]
        public void Fr2_Bash_HasADisplayNameInEveryPresentLanguage()
        {
            int bash = _ref.SkillId("SM_BASH");
            Assert.AreEqual(5, bash, "Bash is skill id 5");
            Assert.AreEqual("Bash", Db.DisplayName(bash), "the default display name is en-US");
            Assert.AreEqual("Bash", Db.DisplayName(bash, SkillLanguage.EnUs));
            Assert.That(Db.DisplayName(bash, SkillLanguage.PtBr), Is.Not.Empty, "pt-BR name");
            Assert.That(Db.DisplayName(bash, SkillLanguage.EsEs), Is.Not.Empty, "es-ES name");
            SkillRecord skill = _ref.Skill("SM_BASH");
            Assert.That(skill.Names[(int)SkillLanguage.EnUs], Is.EqualTo("Bash"));
            Assert.That(skill.Names[(int)SkillLanguage.PtBr], Is.Not.Empty);
            Assert.That(skill.Names[(int)SkillLanguage.EsEs], Is.Not.Empty);
        }

        [Test]
        public void Fr2_Bash_GuildFlagClear_EmergencyCall_GuildFlagSet()
        {
            Assert.IsFalse(_ref.Skill("SM_BASH").Flags.HasFlag(SkillFlags.Guild), "Bash is not a guild skill");
            Assert.IsTrue(_ref.Skill("GD_EMERGENCYCALL").Flags.HasFlag(SkillFlags.Guild), "Emergency Call is a guild skill");
        }

        [Test]
        public void Fr2_ExceedBreak_IsFreeCastReduced_FromAServerRow()
        {
            SkillFlags flags = _ref.Skill("LG_EXEEDBREAK").Flags;
            Assert.IsTrue(flags.HasFlag(SkillFlags.FreeCastReduced), "Exceed Break has FreeCastReduced");
            Assert.IsFalse(flags.HasFlag(SkillFlags.FreeCastNormal), "and not FreeCastNormal");

            RoSkillFlagRow row = _ref.Authored.Flags.FirstOrDefault(r => r.Skill.Text == "LG_EXEEDBREAK");
            Assert.IsNotNull(row, "the authored flag row of Exceed Break");
            Assert.AreEqual(DataSource.Server, row.Source, "its source is Server");
        }

        [Test]
        public void Fr2_HealAmount_OnTheFourServerSkills_OffIncreaseAgiAndBash()
        {
            foreach (string name in new[] { "AL_HEAL", "AB_HIGHNESSHEAL", "SU_TUNABELLY", "HLIF_HEAL" })
                Assert.IsTrue(_ref.Skill(name).Flags.HasFlag(SkillFlags.HealAmount), name + " tem HealAmount");
            Assert.IsFalse(_ref.Skill("AL_INCAGI").Flags.HasFlag(SkillFlags.HealAmount), "Increase AGI não tem");
            Assert.IsFalse(_ref.Skill("SM_BASH").Flags.HasFlag(SkillFlags.HealAmount), "Bash não tem");
        }

        [Test]
        public void Fr2_Hiding_HidesTheName()
        {
            Assert.IsTrue(_ref.Skill("TF_HIDING").Flags.HasFlag(SkillFlags.HideName), "Hiding hides the caster's skill name");
        }

        [Test]
        public void Fr2_JobTable_HasThePlanJobsWithTheirParents()
        {
            // Parents of plan 1 (JOB_INHERIT_LIST): Dancer <- Archer; Taekwon, Gunslinger, Ninja, Super Novice <- Novice;
            // Star Gladiator and Soul Linker <- Taekwon; Knight <- Swordman.
            var parents = new Dictionary<string, string>
            {
                { "JT_KNIGHT", "JT_SWORDMAN" },
                { "JT_DANCER", "JT_ARCHER" },
                { "JT_TAEKWON", "JT_NOVICE" },
                { "JT_STAR", "JT_TAEKWON" },
                { "JT_LINKER", "JT_TAEKWON" },
                { "JT_GUNSLINGER", "JT_NOVICE" },
                { "JT_NINJA", "JT_NOVICE" },
                { "JT_SUPERNOVICE", "JT_NOVICE" },
            };
            foreach (var pair in parents)
            {
                JobRecord job = _ref.Job(pair.Key);
                Assert.IsTrue(Db.TryGetJob(job.Job, out JobRecord viaFacade), pair.Key + " is not reachable through the facade");
                Assert.AreEqual(_ref.Job(pair.Value).Job, viaFacade.Parent, pair.Key + " parent");
            }
            Assert.AreEqual(-1, _ref.Job("JT_NOVICE").Parent, "Novice has no parent");
        }

        [Test]
        public void Fr2_JobTable_HasEveryCoveredJob_AndTheKnightListHasBowlingBash()
        {
            JobRecord knight = _ref.Job("JT_KNIGHT");
            Assert.IsTrue(knight.Covered, "Knight is a covered job");
            Assert.That(Db.SkillsOf(knight).ToArray(), Has.Member(_ref.SkillId("KN_BOWLINGBASH")), "the Knight list holds Bowling Bash");
            Assert.That(Db.SkillsOf(knight).Count, Is.EqualTo(knight.SkillCount));

            foreach (string name in _ref.Authored.CoveredJobs.Select(r => r.Job))
                Assert.IsTrue(_ref.Job(name).Covered, name + " is a decoded job and covered");
        }

        // ---- FR-3: motions ----

        [Test]
        public void Fr3_Bash_Player_UsesAttack()
        {
            SkillMotion motion = Db.Motion(_ref.SkillId("SM_BASH"), CasterKind.Player);
            Assert.AreEqual(SkillAction.Attack, motion.Use);
        }

        [Test]
        public void Fr3_FireBolt_Player_CastsSkillAndUsesSkill()
        {
            SkillMotion motion = Db.Motion(_ref.SkillId("MG_FIREBOLT"), CasterKind.Player);
            Assert.AreEqual(SkillAction.Skill, motion.Cast, "cast");
            Assert.AreEqual(SkillAction.Skill, motion.Use, "use");
        }

        [Test]
        public void Fr3_FireBolt_Doram_UsesAttack2()
        {
            Assert.AreEqual(SkillAction.Attack2, Db.Motion(_ref.SkillId("MG_FIREBOLT"), CasterKind.Doram).Use);
        }

        [Test]
        public void Fr3_FireBolt_Monster_HasNoCast_AndItsAttackOnUse()
        {
            SkillMotion motion = Db.Motion(_ref.SkillId("MG_FIREBOLT"), CasterKind.Monster);
            Assert.AreEqual(SkillAction.None, motion.Cast, "no cast pose");
            Assert.AreEqual(SkillAction.Attack, motion.Use, "its own attack");
        }

        [Test]
        public void Fr3_BodyRelocation_UsesIdle_AndIsAFastMove()
        {
            SkillMotion motion = Db.Motion(_ref.SkillId("MO_BODYRELOCATION"), CasterKind.Player);
            Assert.AreEqual(SkillAction.Idle, motion.Use, "use");
            Assert.IsTrue(motion.FastMove, "fast-move flag");
        }

        [Test]
        public void Fr3_RagingTrifectaBlow_UsesAttack_WithItsFrameSlice()
        {
            SkillMotion motion = Db.Motion(_ref.SkillId("MO_TRIPLEATTACK"), CasterKind.Player);
            Assert.AreEqual(SkillAction.Attack, motion.Use, "use");
            Assert.That(motion.SliceCount, Is.GreaterThan(0), "a slice of frames, not the whole action");
        }

        [Test]
        public void Fr3_ANewerSkill_TakesTheMappedActionOfItsClientState()
        {
            // KO_JYUMONJIKIRI: beginMotionType = ST_ATTACK2 in skilleffectinfolist.lub (plan 1); ST_ATTACK2 maps to Attack2.
            SkillMotion motion = Db.Motion(_ref.SkillId("KO_JYUMONJIKIRI"), CasterKind.Player);
            Assert.AreEqual(SkillAction.Attack2, motion.Use, "use");
            Assert.AreEqual(MotionOrigin.ClientState, motion.Origin, "origin");
        }

        // SPEC-0015 FR-4 (PLAN-0015 4.4, D33): Procurar Pedras se abaixa no cast (PickUp sem congelar) e nao repete a pose no uso;
        // nenhuma outra linha com acao de cast deixa de congelar.
        [Test]
        public void Fr3_FindStone_CastsPickUpNotFrozen_AndIsTheOnlyUnfrozenCast()
        {
            SkillMotion stone = Db.Motion(_ref.SkillId("TF_PICKSTONE"), CasterKind.Player);
            Assert.AreEqual((SkillAction.PickUp, false, SkillAction.None), (stone.Cast, stone.CastFrozen, stone.Use));

            var unfrozen = _ref.Data.MotionRows.Where(r => r.Motion.Cast != SkillAction.None && !r.Motion.CastFrozen)
                .Select(r => r.SkillId + "/" + r.Caster).ToList();
            Assert.AreEqual(new[] { _ref.SkillId("TF_PICKSTONE") + "/" + CasterKind.Player }, unfrozen);
            foreach (SkillMotion d in _ref.Data.MotionDefaults)
                Assert.IsTrue(d.Cast == SkillAction.None || d.CastFrozen, "linha padrao com acao de cast fica congelada");
        }

        // ---- FR-4: effects ----

        [Test]
        public void Fr4_EfBash_IsId16()
        {
            Assert.That(Data.EffectNames.Any(n => n.Name == "EF_BASH" && n.Id == 16), Is.True, "EF_BASH = 16 in the name table");
            Assert.AreEqual(16, _ref.Client.EffectIds["EF_BASH"], "effectid.lub");
        }

        [Test]
        public void Fr4_EfBash_AndId16_GiveTheSameRow()
        {
            Assert.IsTrue(Db.TryGetEffect("EF_BASH", out EffectEntry byName));
            Assert.IsTrue(Db.TryGetEffect(16, out EffectEntry byId));
            Assert.AreEqual(byId.Id, byName.Id);
            Assert.AreEqual(byId.FirstPart, byName.FirstPart);
        }

        [Test]
        public void Fr4_WarpPortal321_EveryPartHasAnAsset()
        {
            Assert.IsTrue(Db.TryGetEffect(321, out EffectEntry entry), "id 321 has a row");
            Assert.That(entry.PartCount, Is.GreaterThan(0));
            Assert.That(Data.Report.Problems("effect part paths without an asset"), Is.Empty);
        }

        // SPEC-0006 FR-17 (D40): a fumaÃ§a das chaminÃ©s (44, EF_SMOKE) Ã© autorada; o 974 segue sem efeito
        [Test]
        public void Fr17_ChimneySmoke44_HasAnAuthoredRow_And974DoesNot()
        {
            Assert.IsTrue(Db.TryGetEffect(44, out EffectEntry entry), "id 44 has a row");
            Assert.AreEqual(1, entry.PartCount);
            // 150 ticks de 16 ms: sem duração a fumaça seria lançada uma vez só (MapEmitters relança pela duração)
            Assert.AreEqual(2400, Db.Parts(entry).ToArray()[0].DurationMs, "44 has the real duration of 150 ticks");
            Assert.IsFalse(Db.TryGetEffect(974, out _), "id 974 has no effect");
            Assert.That(Data.Report.Problems("effect part paths without an asset"), Is.Empty);
        }

        [Test]
        public void Fr4_TwoIds_ThatShareAnStr_ReferenceTheSamePath()
        {
            // twohand.str serves 130, 250 and 369 (the Two-Hand Quicken family).
            Assert.IsTrue(Db.TryGetEffect(130, out EffectEntry a), "id 130");
            Assert.IsTrue(Db.TryGetEffect(250, out EffectEntry b), "id 250");
            string pathA = Db.Parts(a).ToArray()[0].Asset, pathB = Db.Parts(b).ToArray()[0].Asset;
            Assert.AreEqual(pathA, pathB, "the same path");
            Assert.That(pathA, Does.EndWith(".str"));
        }

        [Test]
        public void Fr4_AnUnknownIdOrName_AnswersMissing()
        {
            Assert.IsFalse(Db.TryGetEffect(999999, out _), "unknown id");
            Assert.IsFalse(Db.TryGetEffect("EF_NO_SUCH_EFFECT", out _), "unknown name");
        }

        // PLAN-0014 4.9 "Cavalo-de-Pau" (FR-10): the authored 170 keeps the str with its old sound and adds the layered_parts part.
        [Test]
        public void Fr10_CartRevolution170_IsTheStrPlusTheLayeredPart()
        {
            Assert.IsTrue(Db.TryGetEffect(170, out EffectEntry entry), "id 170");
            EffectPart[] parts = Db.Parts(entry).ToArray();
            Assert.AreEqual(2, parts.Length, "the str and the procedural part");
            Assert.AreEqual(EffectPartKind.Str, parts[0].Kind);
            Assert.That(parts[0].Asset, Does.EndWith("texture/effect/cartrevolution.str"));
            Assert.That(parts[0].Wav, Does.EndWith("effect/ef_magnumbreak.wav"), "the sound of before");
            Assert.AreEqual(EffectPartKind.Procedural, parts[1].Kind);
            Assert.That(parts[1].Asset, Does.EndWith("texture/effect/_authored/layered_parts/170.proc"));
            Assert.That(parts[1].Wav, Is.Null.Or.Empty, "one sound only");
        }

        // PLAN-0014 4.9 "Ladrao" (FR-5, FR-10): the sand (310) and the stone (308) are authored rows drawn in code; Stone Fling
        // plays the 308 in one role only, the one that carries it from the caster to the target.
        [Test]
        public void Fr10_SandAndStone_AreTheirProceduralParts_AndStoneFlingHasOneStoneRole()
        {
            Assert.IsTrue(Db.TryGetEffect(310, out EffectEntry sand), "id 310");
            EffectPart[] sandParts = Db.Parts(sand).ToArray();
            Assert.AreEqual(1, sandParts.Length);
            Assert.AreEqual(EffectPartKind.Procedural, sandParts[0].Kind);
            Assert.That(sandParts[0].Asset, Does.EndWith("texture/effect/_authored/layered_parts/310.proc"));
            Assert.IsTrue(Db.TryGetEffect(308, out EffectEntry stone), "id 308");
            EffectPart[] stoneParts = Db.Parts(stone).ToArray();
            Assert.AreEqual(1, stoneParts.Length);
            Assert.AreEqual(EffectPartKind.Procedural, stoneParts[0].Kind);
            Assert.That(stoneParts[0].Asset, Does.EndWith("texture/effect/_authored/projectile/308.proc"));

            var refs = EffectRefs("TF_THROWSTONE");
            Assert.That(refs.Where(r => r.EffectId == 308).Select(r => r.Role), Is.EqualTo(new[] { SkillEffectRole.BeforeHit }), Describe(refs));
        }

        // PLAN-0014 D40, D41 (T17.4): as flechas da Chuva de Flechas são ids autorados da família projectile; 100001 na célula
        // e 100002 em cada alvo. AC_DOUBLE não as ganha (a flecha dele é da SPEC-0011).
        [Test]
        public void Fr4_Fr5_ArrowShower_ArrowsAreAuthoredIdsOnTheCellAndTheTarget()
        {
            foreach (var (id, key) in new[] { (100001, "100001.proc"), (100002, "100002.proc") })
            {
                Assert.IsTrue(Db.TryGetEffect(id, out EffectEntry entry), "id " + id);
                EffectPart[] parts = Db.Parts(entry).ToArray();
                Assert.AreEqual(1, parts.Length, "id " + id);
                Assert.AreEqual(EffectPartKind.Procedural, parts[0].Kind);
                Assert.That(parts[0].Asset, Does.EndWith("texture/effect/_authored/projectile/" + key));
            }

            var refs = EffectRefs("AC_SHOWER");
            Assert.That(refs.Where(r => r.Role == SkillEffectRole.Ground).Select(r => r.EffectId), Is.EqualTo(new[] { 100001 }), Describe(refs));
            Assert.That(refs.Where(r => r.Role == SkillEffectRole.ToTarget).Select(r => r.EffectId), Is.EqualTo(new[] { 100002 }), Describe(refs));
            Assert.That(refs.Where(r => r.Role == SkillEffectRole.Hit).Select(r => r.EffectId), Is.EqualTo(new[] { 0, 1 }), Describe(refs));

            var dbl = EffectRefs("AC_DOUBLE");
            Assert.That(dbl.Where(r => r.EffectId >= 100000), Is.Empty, Describe(dbl));
        }

        // ---- FR-5: skill to effect ----

        [Test]
        public void Fr5_MagnumBreak_CasterEffectIs17()
        {
            var refs = EffectRefs("SM_MAGNUM");
            Assert.That(refs.Where(r => r.Role == SkillEffectRole.Caster).Select(r => r.EffectId), Is.EqualTo(new[] { 17 }), Describe(refs));
        }

        [Test]
        public void Fr5_MagnumBreak_HasNoHitEffect()
        {
            // PLAN-0014 D35: o GIF mostra o alvo limpo; o Hit autorado none tira o 49 (que o effects.txt traria de volta).
            var refs = EffectRefs("SM_MAGNUM");
            Assert.That(refs.Where(r => r.Role == SkillEffectRole.Hit), Is.Empty, Describe(refs));
        }

        [Test]
        public void Fr5_StormGust_GroundEffectIs89()
        {
            var refs = EffectRefs("WZ_STORMGUST");
            Assert.That(refs.Where(r => r.Role == SkillEffectRole.Ground).Select(r => r.EffectId), Is.EqualTo(new[] { 89 }), Describe(refs));
        }

        [Test]
        public void Fr5_StormGust_HitEffectIs51()
        {
            var refs = EffectRefs("WZ_STORMGUST");
            Assert.That(refs.Where(r => r.Role == SkillEffectRole.Hit).Select(r => r.EffectId), Is.EqualTo(new[] { 51 }), Describe(refs));
        }

        [Test]
        public void Fr5_MagnumBreakAndStormGust_ResolveToTheirFr4Rows()
        {
            foreach (int id in new[] { 17, 49, 89, 51 })
                Assert.IsTrue(Db.TryGetEffect(id, out _), "effect id " + id + " has an FR-4 row");
        }

        [Test]
        public void Fr5_ANewerSkillRow_HoldsTheIdsOfItsEfNames_AndItsWavNames()
        {
            // The ids come from effectid.lub through the decoded names of skilleffectinfolist.lub, not from our CSVs.
            int id = _ref.SkillId("KO_JYUMONJIKIRI");
            RoSkillEffectInfo info = _ref.Client.EffectList.FirstOrDefault(r => r.SkillId == id);
            Assert.IsNotNull(info, "KO_JYUMONJIKIRI has a row in skilleffectinfolist.lub");

            Assert.AreEqual(SkillEffectAnswer.Found, Db.GetSkillEffects(id, out SkillEffectRow row));
            var refs = Db.Refs(row).ToArray();
            var expected = new List<(SkillEffectRole, int)>();
            void Add(string[] names, SkillEffectRole role)
            {
                foreach (string name in names ?? new string[0])
                    if (!string.IsNullOrEmpty(name)) expected.Add((role, _ref.Client.EffectIds[name]));
            }
            Add(info.Target, SkillEffectRole.Target); Add(info.Caster, SkillEffectRole.Caster); Add(info.ToTarget, SkillEffectRole.ToTarget);
            Add(info.Ground, SkillEffectRole.Ground); Add(info.Begin, SkillEffectRole.Casting);
            Assert.That(expected, Is.Not.Empty, "the client row names at least one effect");
            foreach (var (role, effectId) in expected)
                Assert.That(refs.Any(r => r.Role == role && r.EffectId == effectId), Is.True, role + " " + effectId + " in " + Describe(refs));
            Assert.AreEqual(info.WaveFileName ?? "", row.WaveName, "waveFileName");
            Assert.AreEqual(info.TargetWaveFileName ?? "", row.TargetWaveName, "targetWaveFileName");
            Assert.AreEqual(info.LaunchZcUseSkill, row.LaunchOnUseSkill, "LaunchZC_USE_SKILL");
        }

        [Test]
        public void Fr5_NoNpcSkillAndNoCoveredJobSkill_IsWithoutARowOrNone()
        {
            Assert.AreEqual(0, Data.Report.MissingInCovered, "the listing's count of skills without a row or none");

            var wanted = new HashSet<int>();
            foreach (RoCoveredJobRow covered in _ref.Authored.CoveredJobs)
                wanted.UnionWith(Db.SkillsOf(_ref.Job(covered.Job)).ToArray());
            foreach (SkillRecord skill in _ref.Data.Skills)
                if (skill.IdName != null && skill.IdName.StartsWith("NPC_", System.StringComparison.Ordinal)
                    && IsServerSkill(skill.IdName)) wanted.Add(skill.Id);

            Assert.That(wanted.Count, Is.GreaterThanOrEqualTo(452 + 100), "covered skills plus the server NPC_ skills");
            var missing = wanted.Where(s => Db.GetSkillEffects(s, out _) == SkillEffectAnswer.Missing)
                .Select(s => Db.TryGetSkill(s, out SkillRecord r) ? r.IdName : s.ToString()).ToArray();
            Assert.That(missing, Is.Empty, missing.Length + " without a row or none: " + string.Join(", ", missing.Take(30)));
        }

        [Test]
        public void Fr5_AThirdClassSkill_AnswersMissing()
        {
            int skill = _ref.SkillId("RK_RUNEMASTERY");   // Rune Knight: listed by no covered job, no row from any source
            foreach (RoCoveredJobRow covered in _ref.Authored.CoveredJobs)
                Assert.That(Db.SkillsOf(_ref.Job(covered.Job)).ToArray(), Has.No.Member(skill), covered.Job + " lists it");

            Assert.AreEqual(SkillEffectAnswer.Missing, Db.GetSkillEffects(skill, out _));
        }

        // ---- PLAN-0014 4.9 "Cavaleiro" (FR-2, FR-3, FR-4, FR-5; D44 a D48) ----

        static int[] Ids(SkillEffectRef[] refs, SkillEffectRole role) => refs.Where(r => r.Role == role).Select(r => r.EffectId).ToArray();

        [Test]
        public void Fr5_Pierce_NoHitOnEveryBlow_AndTheGoldHitOnTheFirst()
        {
            var refs = EffectRefs("KN_PIERCE");
            Assert.That(Ids(refs, SkillEffectRole.Hit), Is.Empty, Describe(refs));
            Assert.That(Ids(refs, SkillEffectRole.FirstHit), Is.EqualTo(new[] { 100003 }), Describe(refs) + " (D51: anel dourado)");
            Assert.That(Ids(refs, SkillEffectRole.Caster), Is.EqualTo(new[] { 148 }), Describe(refs));
        }

        [Test]
        public void Fr5_BrandishSpear_144OnlyOnUse_70WhenStruck_NoPerBlow_NameOnUse()
        {
            var refs = EffectRefs("KN_BRANDISHSPEAR");
            Assert.That(Ids(refs, SkillEffectRole.Casting), Is.Empty, Describe(refs));
            Assert.That(Ids(refs, SkillEffectRole.Target), Is.Empty, Describe(refs));
            Assert.That(Ids(refs, SkillEffectRole.FirstHit), Is.Empty, Describe(refs));
            Assert.That(Ids(refs, SkillEffectRole.Struck), Is.EqualTo(new[] { 70 }), Describe(refs) + " (D50: no pacote)");
            Assert.That(Ids(refs, SkillEffectRole.Caster), Is.EqualTo(new[] { 144 }), Describe(refs));

            int id = _ref.SkillId("KN_BRANDISHSPEAR");
            int at = System.Array.IndexOf(Data.PerBlow.ExceptSkills, id);
            Assert.That(at, Is.GreaterThanOrEqualTo(0), "Brandir Lança é exceção do por golpe");
            Assert.AreEqual(-1, Data.PerBlow.ExceptEffects[at], "sem efeito por golpe");
            Assert.IsTrue(_ref.Skill("KN_BRANDISHSPEAR").Flags.HasFlag(SkillFlags.NameOnUse));
        }

        // D46: as lanças são o 80 da família projectile, no ToTarget; nenhum Hit (o GIF não mostra nada no alvo).
        [Test]
        public void Fr4_Fr5_SpearBoomerang_SpearsAre80ToTarget_AndNoHit()
        {
            var refs = EffectRefs("KN_SPEARBOOMERANG");
            Assert.That(Ids(refs, SkillEffectRole.ToTarget), Is.EqualTo(new[] { 80 }), Describe(refs));
            Assert.That(Ids(refs, SkillEffectRole.Hit), Is.Empty, Describe(refs));
            Assert.That(Ids(refs, SkillEffectRole.Caster), Is.EqualTo(new[] { 151 }), Describe(refs));

            Assert.IsTrue(Db.TryGetEffect(80, out EffectEntry entry), "id 80");
            EffectPart[] parts = Db.Parts(entry).ToArray();
            Assert.AreEqual(EffectPartKind.Procedural, parts[0].Kind);
            Assert.That(parts[0].Asset, Does.EndWith("texture/effect/_authored/projectile/80.proc"));
            Assert.That(parts.Skip(1).Select(x => x.Kind + " " + x.DelayMs),
                Is.EqualTo(new[] { "Sound 0", "Sound 64", "Sound 128", "Sound 192" }));
            Assert.That(parts.Skip(1).All(x => x.Wav.EndsWith("ef_fireball.wav")), Is.True);
        }

        [Test]
        public void Fr5_SpearStab_HasTheGoldHit()
        {
            var refs = EffectRefs("KN_SPEARSTAB");
            Assert.That(Ids(refs, SkillEffectRole.Hit), Is.EqualTo(new[] { 100003 }), Describe(refs) + " (D51: anel dourado)");
            Assert.That(Ids(refs, SkillEffectRole.Caster), Is.EqualTo(new[] { 150 }), Describe(refs));
        }

        [Test]
        public void Fr5_AutoCounter_131OnlyWhenInterrupted()
        {
            var refs = EffectRefs("KN_AUTOCOUNTER");
            Assert.That(refs.Select(r => r.Role + "=" + r.EffectId), Is.EqualTo(new[] { "Interrupted=131" }), Describe(refs));
        }

        [Test]
        public void Fr5_BowlingBash_TheDefaultHitOnTheFirstBlow_NameOnUse_And149WithoutSound()
        {
            var refs = EffectRefs("KN_BOWLINGBASH");
            Assert.That(Ids(refs, SkillEffectRole.Hit), Is.Empty, Describe(refs));
            Assert.That(Ids(refs, SkillEffectRole.FirstHit), Is.EqualTo(new[] { 0 }), Describe(refs));
            Assert.That(Ids(refs, SkillEffectRole.Caster), Is.EqualTo(new[] { 149 }), Describe(refs));
            Assert.IsTrue(_ref.Skill("KN_BOWLINGBASH").Flags.HasFlag(SkillFlags.NameOnUse));

            // D48: sem a linha autorada, o 149 vem da importação (bowling.str), sem som.
            Assert.IsTrue(Db.TryGetEffect(149, out EffectEntry entry), "id 149");
            Assert.AreEqual(DataSource.Imported, entry.Source);
            EffectPart[] parts = Db.Parts(entry).ToArray();
            Assert.That(parts.Any(p => p.Kind == EffectPartKind.Str && p.Asset.EndsWith("texture/effect/bowling.str")), Is.True);
            Assert.That(parts.All(p => p.Cue == null && string.IsNullOrEmpty(p.Wav)), Is.True, "nenhum som");
        }

        [Test]
        public void Fr3_Fr5_ChargeAttack_UsesAttack_AndHit1Only()
        {
            var refs = EffectRefs("KN_CHARGEATK");
            Assert.That(Ids(refs, SkillEffectRole.Hit), Is.EqualTo(new[] { 1 }), Describe(refs) + " (D52: sem o golpe 0)");
            Assert.That(Ids(refs, SkillEffectRole.Casting), Is.Empty, Describe(refs));
            Assert.AreEqual(SkillAction.Attack, Db.Motion(_ref.SkillId("KN_CHARGEATK"), CasterKind.Player).Use);
        }

        [Test]
        public void Fr2_OnlyBrandishSpearAndBowlingBash_HaveNameOnUse()
        {
            var named = _ref.Data.Skills.Where(s => s.Flags.HasFlag(SkillFlags.NameOnUse)).Select(s => s.IdName).OrderBy(n => n).ToArray();
            Assert.That(named, Is.EqualTo(new[] { "KN_BOWLINGBASH", "KN_BRANDISHSPEAR" }));
        }

        // ---- FR-6: refusals ----

        [Test]
        public void Fr6_SpInsufficient_ReadsNotEnoughSp_InEnUs_AndHasATextInEveryOtherLanguage()
        {
            Assert.IsTrue(Db.TryGetRefusal(1, out SkillMessage message), "cause 1 (USESKILL_FAIL_SP_INSUFFICIENT)");
            Assert.AreEqual("MSI_USESKILL_FAIL_SP_INSUFFICIENT", message.Key);
            Assert.AreEqual("Not Enough SP", Db.Text(message, SkillLanguage.EnUs));
            Assert.AreEqual("Not Enough SP", Db.Text(message), "en-US is the default");
            Assert.That(message.Texts[(int)SkillLanguage.PtBr], Is.Not.Empty, "pt-BR text");
            Assert.That(message.Texts[(int)SkillLanguage.EsEs], Is.Not.Empty, "es-ES text");
        }

        // ---- FR-7: constants ----

        [Test]
        public void Fr7_EveryConstantKey_IsPresent_WithASource()
        {
            var keys = (SkillConstantKey[])System.Enum.GetValues(typeof(SkillConstantKey));
            foreach (SkillConstantKey key in keys)
            {
                SkillConstant constant = Db.Constant(key);
                Assert.AreEqual(key, constant.Key, key + " is present");
                Assert.That(System.Enum.IsDefined(typeof(DataSource), constant.Source), Is.True, key + " has a source");
                if (constant.Source == DataSource.Unknown)
                    Assert.IsTrue(constant.ToCheck, key + " is a placeholder and stays to check");
            }
            Assert.AreEqual(keys.Length, Data.Constants.Length, "no constant is missing or repeated");
        }

        [Test]
        public void Fr7_TheClientFacts_AreLeadValues()
        {
            Assert.AreEqual(200f, Db.Constant(SkillConstantKey.BeforeHitLeadMs).Number);
            Assert.AreEqual(400f, Db.Constant(SkillConstantKey.UseHoldMinMs).Number);
            Assert.AreEqual(1000f, Db.Constant(SkillConstantKey.AutoCounterStanceMs).Number);
            Assert.AreEqual(10f, Db.Constant(SkillConstantKey.TargetCursorAction).Number);
            foreach (var key in new[] { SkillConstantKey.BeforeHitLeadMs, SkillConstantKey.UseHoldMinMs,
                                        SkillConstantKey.AutoCounterStanceMs, SkillConstantKey.TargetCursorAction })
                Assert.AreEqual(DataSource.Lead, Db.Constant(key).Source, key.ToString());
        }

        // FR-7 (D45): a postura do Contra-Ataque fica armada 400 ms por nível, a duração do SC_AUTOCOUNTER no Hercules.
        [Test]
        public void Fr7_AutoCounterMsPerLevel_Is400_FromTheServer()
        {
            Assert.AreEqual(400f, Db.Constant(SkillConstantKey.AutoCounterMsPerLevel).Number);
            Assert.AreEqual(DataSource.Server, Db.Constant(SkillConstantKey.AutoCounterMsPerLevel).Source);
        }

        // ---- helpers ----

        RoSkillDataResult Data => _ref.Data;

        SkillEffectRef[] EffectRefs(string idName)
        {
            Assert.AreEqual(SkillEffectAnswer.Found, Db.GetSkillEffects(_ref.SkillId(idName), out SkillEffectRow row), idName + " has an effect row");
            return Db.Refs(row).ToArray();
        }

        static string Describe(IEnumerable<SkillEffectRef> refs) =>
            "refs: " + string.Join(", ", refs.Select(r => r.Role + (r.Level != 0 ? "@" + r.Level : "") + "=" + r.EffectId));

        bool IsServerSkill(string name)
        {
            // The server db defines these NPC_ skills (plan 1: 113); the db is read once per fixture.
            if (_server == null)
            {
                Assert.IsTrue(RoSkillDb.TryReadFile(_ref.SkillDbPath, out _server, out string reason), reason);
            }
            return _server.Skills.Any(s => s.Name == name);
        }

        RoSkillDb _server;

        // ---- SPEC-0019 (FR-1, FR-4, FR-9, FR-10): os dados reais do catalogo ----


        [Test]
        public void Fr4_FireBolt_ChoosesItsLevel_EndureAndWarpPortalDoNot()
        {
            Assert.IsTrue(_ref.Skill("MG_FIREBOLT").SeparateLevels, "Fire Bolt tem as setas");
            Assert.IsFalse(_ref.Skill("SM_ENDURE").SeparateLevels, "Endure nao");
            Assert.IsFalse(_ref.Skill("AL_WARP").SeparateLevels, "Warp Portal nao");
        }

        [Test]
        public void Fr9_SpCost_OfTheH9Samples_FromTheClient()
        {
            Assert.AreEqual(25, Db.SpCost(_ref.SkillId("AL_HEAL"), 5), "Curar nivel 5");
            Assert.AreEqual(-1, Db.SpCost(_ref.SkillId("AL_HEAL"), 0), "fora dos limites");
        }

        // Aba pela profundidade na cadeia Parent (plano 4.3, D11): 0-1 na aba 1, 2 ou mais na aba 2.
        [Test]
        public void Fr1_NoSlotCollision_InTheTabsOfEveryCoveredJob()
        {
            foreach (RoCoveredJobRow covered in _ref.Authored.CoveredJobs)
            {
                var usedSlots = new HashSet<(int Tab, int Slot)>();
                int depth = Depth(_ref.Job(covered.Job).Job), job = _ref.Job(covered.Job).Job;
                for (int guard = 0; guard < 16 && Db.TryGetJob(job, out JobRecord record); guard++)
                {
                    int tab = depth >= 2 ? 2 : 1;
                    var skills = Db.SkillsOf(record);
                    var slots = Db.SlotsOf(record);
                    for (int i = 0; i < skills.Count; i++)
                    {
                        int slot = slots.Array[slots.Offset + i];
                        if (slot < 0) continue;
                        Assert.IsTrue(usedSlots.Add((tab, slot)),
                            covered.Job + ": slot " + slot + " da aba " + tab + " repetido (job " + record.Name + ")");
                    }
                    job = record.Parent;
                    depth--;
                }
            }
        }

        int Depth(int job)
        {
            int depth = 0;
            while (Db.TryGetJob(job, out JobRecord record) && record.Parent >= 0 && depth < 16) { depth++; job = record.Parent; }
            return depth;
        }

        [Test]
        public void Fr10_IncreaseAgi_Level1_CastTimes_AreTheServersFixedVariableAfterCastAndCooldown()
        {
            var casts = Db.CastTimesOf(_ref.SkillId("AL_INCAGI"));
            Assert.That(casts.Count, Is.EqualTo(10), "um por nivel");
            var first = casts.Array[casts.Offset];
            Assert.AreEqual((200, 800, 1000, 0), (first.Fixed, first.Variable, first.AfterCast, first.Cooldown));
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Uninarok.SkillData
{
    // SPEC-0014 FR-2..FR-7, plan 4.2. Main thread only. The id dictionaries are built once in Create;
    // queries are dictionary reads and return structs or array segments (no allocation).
    // "Warn once per skill id" for Missing is SPEC-0015 behaviour, not done here.
    public sealed class SkillDatabase
    {
        static readonly SkillLanguage[] FallbackOrder = { SkillLanguage.EnUs, SkillLanguage.PtBr, SkillLanguage.EsEs, SkillLanguage.Ko };

        readonly SkillCatalogAsset _catalog;
        readonly SkillMotionAsset _motion;
        readonly EffectTableAsset _effects;
        readonly SkillEffectAsset _skillEffects;
        readonly SkillMessageAsset _messages;
        readonly SkillConstantsAsset _constants;

        readonly int[] _slots;
        readonly Dictionary<int, int> _skillIndex =new Dictionary<int, int>();
        readonly Dictionary<int, int> _jobIndex = new Dictionary<int, int>();
        readonly Dictionary<long, int> _motionIndex = new Dictionary<long, int>();
        readonly Dictionary<int, int> _effectRowIndex = new Dictionary<int, int>();
        readonly Dictionary<int, int> _effectIndex = new Dictionary<int, int>();
        readonly Dictionary<string, int> _effectByName = new Dictionary<string, int>(StringComparer.Ordinal);
        readonly Dictionary<int, int> _groundUnit = new Dictionary<int, int>();
        readonly Dictionary<int, int> _refusalIndex = new Dictionary<int, int>();
        readonly Dictionary<SkillConstantKey, int> _constantIndex = new Dictionary<SkillConstantKey, int>();

        // Handles of the six assets; default (invalid) when the database came from Create alone.
        AsyncOperationHandle<SkillCatalogAsset> _hCatalog;
        AsyncOperationHandle<SkillMotionAsset> _hMotions;
        AsyncOperationHandle<EffectTableAsset> _hEffects;
        AsyncOperationHandle<SkillEffectAsset> _hSkillEffects;
        AsyncOperationHandle<SkillMessageAsset> _hMessages;
        AsyncOperationHandle<SkillConstantsAsset> _hConstants;

        SkillDatabase(SkillCatalogAsset c, SkillMotionAsset m, EffectTableAsset e,
                      SkillEffectAsset s, SkillMessageAsset g, SkillConstantsAsset k)
        {
            _catalog = c; _motion = m; _effects = e; _skillEffects = s; _messages = g; _constants = k;

            for (int i = 0; i < c.Skills.Length; i++) _skillIndex[c.Skills[i].Id] = i;
            for (int i = 0; i < c.Jobs.Length; i++) _jobIndex[c.Jobs[i].Job] = i;
            for (int i = 0; i < m.Rows.Length; i++) _motionIndex[MotionKey(m.Rows[i].SkillId, m.Rows[i].Caster)] = i;
            for (int i = 0; i < e.Entries.Length; i++) _effectIndex[e.Entries[i].Id] = i;
            for (int i = 0; i < e.Names.Length; i++) _effectByName[e.Names[i].Name] = e.Names[i].Id;
            for (int i = 0; i < s.Rows.Length; i++) _effectRowIndex[s.Rows[i].SkillId] = i;
            for (int i = 0; i < s.GroundUnits.Length; i++) _groundUnit[s.GroundUnits[i].UnitType] = s.GroundUnits[i].EffectId;
            for (int i = 0; i < g.Messages.Length; i++) _refusalIndex[g.Messages[i].Cause] = i;
            for (int i = 0; i < k.Constants.Length; i++) _constantIndex[k.Constants[i].Key] = i;

            // Slots paralelos a SkillIdsByJob; nulo ou de outro tamanho conta como todo -1 (asset antigo).
            int ids = c.SkillIdsByJob?.Length ?? 0;
            if (c.SkillSlotsByJob != null && c.SkillSlotsByJob.Length == ids) _slots = c.SkillSlotsByJob;
            else
            {
                _slots = new int[ids];
                for (int i = 0; i < ids; i++) _slots[i] = -1;
            }
        }

        static long MotionKey(int skillId, CasterKind caster) => ((long)skillId << 8) | (byte)caster;

        // Loads the six assets by SkillDataKeys address; the returned handle completes with the database.
        // On any load failure the handle fails (its Result is null). Not exercised offline: it needs the built
        // Addressables groups. Call Release() on the result to release the six asset handles.
        public static AsyncOperationHandle<SkillDatabase> LoadAsync()
        {
            var hc = Addressables.LoadAssetAsync<SkillCatalogAsset>(SkillDataKeys.Catalog);
            var hm = Addressables.LoadAssetAsync<SkillMotionAsset>(SkillDataKeys.Motions);
            var he = Addressables.LoadAssetAsync<EffectTableAsset>(SkillDataKeys.Effects);
            var hs = Addressables.LoadAssetAsync<SkillEffectAsset>(SkillDataKeys.SkillEffects);
            var hg = Addressables.LoadAssetAsync<SkillMessageAsset>(SkillDataKeys.Messages);
            var hk = Addressables.LoadAssetAsync<SkillConstantsAsset>(SkillDataKeys.Constants);

            var all = new List<AsyncOperationHandle> { hc, hm, he, hs, hg, hk };
            var group = Addressables.ResourceManager.CreateGenericGroupOperation(all, true);

            return Addressables.ResourceManager.CreateChainOperation<SkillDatabase, IList<AsyncOperationHandle>>(group, done =>
            {
                if (done.Status != AsyncOperationStatus.Succeeded)
                {
                    return Addressables.ResourceManager.CreateCompletedOperation<SkillDatabase>(null, "SkillDatabase: loading the skill data assets failed.");
                }
                var db = Create(hc.Result, hm.Result, he.Result, hs.Result, hg.Result, hk.Result);
                db._hCatalog = hc; db._hMotions = hm; db._hEffects = he;
                db._hSkillEffects = hs; db._hMessages = hg; db._hConstants = hk;
                return Addressables.ResourceManager.CreateCompletedOperation(db, null);
            });
        }

        public static SkillDatabase Create(SkillCatalogAsset c, SkillMotionAsset m, EffectTableAsset e,
                                           SkillEffectAsset s, SkillMessageAsset g, SkillConstantsAsset k) => new SkillDatabase(c, m, e, s, g, k);

        // Releases the six asset handles and nothing else.
        public void Release()
        {
            if (_hCatalog.IsValid()) Addressables.Release(_hCatalog);
            if (_hMotions.IsValid()) Addressables.Release(_hMotions);
            if (_hEffects.IsValid()) Addressables.Release(_hEffects);
            if (_hSkillEffects.IsValid()) Addressables.Release(_hSkillEffects);
            if (_hMessages.IsValid()) Addressables.Release(_hMessages);
            if (_hConstants.IsValid()) Addressables.Release(_hConstants);
            _hCatalog = default; _hMotions = default; _hEffects = default;
            _hSkillEffects = default; _hMessages = default; _hConstants = default;
        }

        public bool TryGetSkill(int skillId, out SkillRecord skill)
        {
            if (_skillIndex.TryGetValue(skillId, out int i)) { skill = _catalog.Skills[i]; return true; }
            skill = default;
            return false;
        }

        // Preferred language, then EnUs, PtBr, EsEs, Ko (first non-empty), then the IdName. Unknown skill: "".
        public string DisplayName(int skillId, SkillLanguage preferred = SkillLanguage.EnUs)
        {
            if (!_skillIndex.TryGetValue(skillId, out int i)) return string.Empty;
            ref readonly SkillRecord skill = ref _catalog.Skills[i];
            string text = NameAt(skill.Names, (int)preferred);
            if (!string.IsNullOrEmpty(text)) return text;
            for (int n = 0; n < FallbackOrder.Length; n++)
            {
                text = NameAt(skill.Names, (int)FallbackOrder[n]);
                if (!string.IsNullOrEmpty(text)) return text;
            }
            return skill.IdName ?? string.Empty;
        }

        static string NameAt(string[] names, int language) =>
            names != null && language >= 0 && language < names.Length ? names[language] : null;

        public bool TryGetJob(int job, out JobRecord record)
        {
            if (_jobIndex.TryGetValue(job, out int i)) { record = _catalog.Jobs[i]; return true; }
            record = default;
            return false;
        }

        // The job's own list only; the parent's skills are not merged in.
        public ArraySegment<int> SkillsOf(in JobRecord record) =>
            new ArraySegment<int>(_catalog.SkillIdsByJob, record.FirstSkill, record.SkillCount);

        // SPEC-0019 plano 4.1 e 4.10. Asset antigo (arrays nulos ou curtos): respostas vazias, nada lança.
        // Pré-requisitos do registro, na ordem do arquivo; vazio sem dado.
        public ArraySegment<SkillPrerequisite> PrerequisitesOf(int skillId)
        {
            if (_catalog.Prerequisites != null && _skillIndex.TryGetValue(skillId, out int i))
            {
                ref readonly SkillRecord r = ref _catalog.Skills[i];
                if (Fits(r.FirstNeed, r.NeedCount, _catalog.Prerequisites.Length))
                    return new ArraySegment<SkillPrerequisite>(_catalog.Prerequisites, r.FirstNeed, r.NeedCount);
            }
            return default;
        }

        // SP do nível (1..SpCount); -1 sem dado ou nível fora da faixa.
        public int SpCost(int skillId, int level)
        {
            if (_catalog.SpAmounts != null && _skillIndex.TryGetValue(skillId, out int i))
            {
                ref readonly SkillRecord r = ref _catalog.Skills[i];
                if (level >= 1 && level <= r.SpCount && Fits(r.FirstSp, r.SpCount, _catalog.SpAmounts.Length))
                    return _catalog.SpAmounts[r.FirstSp + level - 1];
            }
            return -1;
        }

        // Paralelo a SkillsOf; -1 = sem slot.
        public ArraySegment<int> SlotsOf(in JobRecord record) =>
            new ArraySegment<int>(_slots, record.FirstSkill, record.SkillCount);

        // Tempos do servidor por nível (nível 1 primeiro); vazio sem dado.
        public ArraySegment<SkillCastTime> CastTimesOf(int skillId)
        {
            if (_catalog.CastTimes != null && _skillIndex.TryGetValue(skillId, out int i))
            {
                ref readonly SkillRecord r = ref _catalog.Skills[i];
                if (Fits(r.FirstCast, r.CastCount, _catalog.CastTimes.Length))
                    return new ArraySegment<SkillCastTime>(_catalog.CastTimes, r.FirstCast, r.CastCount);
            }
            return default;
        }

        static bool Fits(int first, int count, int length) => count > 0 && first >= 0 && first + count <= length;

        // The own (skill, caster) row if there is one, else the caster-kind default. Never fails.
        public SkillMotion Motion(int skillId, CasterKind caster)
        {
            if (_motionIndex.TryGetValue(MotionKey(skillId, caster), out int i)) return _motion.Rows[i].Motion;
            return _motion.Defaults[(int)caster];
        }

        public SkillEffectAnswer GetSkillEffects(int skillId, out SkillEffectRow row)
        {
            if (!_effectRowIndex.TryGetValue(skillId, out int i)) { row = default; return SkillEffectAnswer.Missing; }
            row = _skillEffects.Rows[i];
            return row.NoEffect ? SkillEffectAnswer.NoEffect : SkillEffectAnswer.Found;
        }

        public ArraySegment<SkillEffectRef> Refs(in SkillEffectRow row) =>
            new ArraySegment<SkillEffectRef>(_skillEffects.Refs, row.FirstRef, row.RefCount);

        public bool TryGetEffect(int effectId, out EffectEntry entry)
        {
            if (_effectIndex.TryGetValue(effectId, out int i)) { entry = _effects.Entries[i]; return true; }
            entry = default;
            return false;
        }

        public bool TryGetEffect(string efName, out EffectEntry entry)
        {
            if (efName != null && _effectByName.TryGetValue(efName, out int id)) return TryGetEffect(id, out entry);
            entry = default;
            return false;
        }

        public ArraySegment<EffectPart> Parts(in EffectEntry entry) =>
            new ArraySegment<EffectPart>(_effects.Parts, entry.FirstPart, entry.PartCount);

        // -1 when the unit type has no effect.
        public int GroundUnitEffect(int unitType) => _groundUnit.TryGetValue(unitType, out int id) ? id : -1;

        // SPEC-0014 D38: o tipo autorado `none` nao tem desenho (nem marcador); um tipo sem linha nao e oculto.
        public bool GroundUnitHidden(int unitType) => _groundUnit.TryGetValue(unitType, out int id) && id < 0;

        // Effect id for the element; -1 outside the table.
        public int CastAura(int element)
        {
            var table = _skillEffects.CastAuraByElement;
            return element >= 0 && element < table.Length ? table[element] : -1;
        }

        public int LockOnEffect => _skillEffects.LockOnEffect;
        public int CellMarkerEffect => _skillEffects.CellMarkerEffect;
        public PerBlowRule PerBlow => _skillEffects.PerBlow;

        public bool TryGetRefusal(int cause, out SkillMessage message)
        {
            if (_refusalIndex.TryGetValue(cause, out int i)) { message = _messages.Messages[i]; return true; }
            message = default;
            return false;
        }

        // The preferred language's text, else EnUs.
        public string Text(in SkillMessage message, SkillLanguage preferred = SkillLanguage.EnUs)
        {
            string text = NameAt(message.Texts, (int)preferred);
            if (!string.IsNullOrEmpty(text)) return text;
            return NameAt(message.Texts, (int)SkillLanguage.EnUs) ?? string.Empty;
        }

        // The constant by key; default (zero, Data source) when the asset has none.
        public SkillConstant Constant(SkillConstantKey key) =>
            _constantIndex.TryGetValue(key, out int i) ? _constants.Constants[i] : default;
    }
}

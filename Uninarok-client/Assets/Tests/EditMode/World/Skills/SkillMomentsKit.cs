using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.Audio.Testing;
using Uninarok.SkillData;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-10..FR-13 (PLAN-0015 6.1): efeitos e palco falsos e um construtor de catálogo de efeitos à mão.

    /// <summary>Uma chamada de <see cref="ISkillEffects.Start"/>, com o relógio de teste do instante.</summary>
    internal readonly struct EffectStart
    {
        public readonly string Asset;
        public readonly SkillPlace Place;
        public readonly EffectPart Part;
        public readonly bool Loop;
        public readonly int Token;
        public readonly uint At;

        public EffectStart(string asset, in SkillPlace place, in EffectPart part, bool loop, int token, uint at)
        {
            Asset = asset; Place = place; Part = part; Loop = loop; Token = token; At = at;
        }
    }

    internal sealed class FakeSkillEffects : ISkillEffects
    {
        public readonly List<EffectStart> Started = new List<EffectStart>();
        public readonly List<int> Stopped = new List<int>();
        /// <summary>O relógio do servidor do teste; o teste o põe antes de cada <c>Advance</c>.</summary>
        public uint Now;
        int _next = 1;

        // FR-16: programáveis pelo teste; vazios, nenhum efeito usa golpes nem dá tempo de chegada.
        public readonly HashSet<string> HitAssets = new HashSet<string>();
        /// <summary>Os assets cujo <see cref="Start"/> falha (token negativo).</summary>
        public readonly HashSet<string> FailAssets = new HashSet<string>();
        /// <summary>Segundos de chegada do objeto de cada golpe, por asset.</summary>
        public readonly Dictionary<string, float[]> Arrivals = new Dictionary<string, float[]>();

        public int Start(string asset, in SkillPlace place, in EffectPart part, bool loop)
        {
            int token = asset != null && FailAssets.Contains(asset) ? -1 : _next++;
            Started.Add(new EffectStart(asset, place, part, loop, token, Now));
            return token;
        }

        public void Stop(int token) => Stopped.Add(token);

        public readonly List<(int Token, float Seconds)> Sought = new List<(int, float)>();
        public void Seek(int token, float seconds) => Sought.Add((token, seconds));

        public bool UsesHits(string asset) => asset != null && HitAssets.Contains(asset);

        public bool TryGetHitTime(int token, int hit, out float seconds)
        {
            seconds = 0f;
            int i = token >= 0 ? Started.FindIndex(s => s.Token == token) : -1;
            if (i < 0 || !Arrivals.TryGetValue(Started[i].Asset, out var times) || (uint)hit >= (uint)times.Length) return false;
            seconds = times[hit];
            return true;
        }

        public List<EffectStart> Of(string asset) => Started.FindAll(s => s.Asset == asset);
    }

    internal sealed class FakeSkillStage : ISkillStage, IDisposable
    {
        readonly Dictionary<uint, Transform> _units = new Dictionary<uint, Transform>();
        readonly List<GameObject> _objects = new List<GameObject>();

        public Transform Place(uint id, Vector3 position)
        {
            if (!_units.TryGetValue(id, out var t))
            {
                var go = new GameObject("unit " + id);
                _objects.Add(go);
                _units[id] = t = go.transform;
            }
            t.position = position;
            return t;
        }

        public bool TryUnit(uint id, out Transform unit) => _units.TryGetValue(id, out unit);

        public bool TryUnitPosition(uint id, out Vector3 p)
        {
            if (_units.TryGetValue(id, out var t)) { p = t.position; return true; }
            p = default;
            return false;
        }

        public Vector3 Cell(int x, int y) => new Vector3(x, 0, y);

        public void Dispose()
        {
            foreach (var go in _objects) UnityEngine.Object.DestroyImmediate(go);
            _objects.Clear();
            _units.Clear();
        }
    }

    /// <summary>Um papel de uma skill: o efeito e, se não for 0, o nível em que vale.</summary>
    internal readonly struct RoleRef
    {
        public readonly SkillEffectRole Role;
        public readonly int Effect;
        public readonly byte Level;
        public RoleRef(SkillEffectRole role, int effect, byte level = 0) { Role = role; Effect = effect; Level = level; }
    }

    /// <summary>Monta um <see cref="SkillDatabase"/> com a tabela skill→efeito que o teste quer (PLAN-0015 6.1: <c>SkillDatabase.Create</c>).</summary>
    internal sealed class EffectDbBuilder
    {
        public const int FrameMs = 16;

        readonly List<EffectEntry> _entries = new List<EffectEntry>();
        readonly List<EffectPart> _parts = new List<EffectPart>();
        readonly SortedDictionary<int, (bool noEffect, List<RoleRef> refs)> _skills = new SortedDictionary<int, (bool, List<RoleRef>)>();
        readonly List<GroundUnitEffect> _ground = new List<GroundUnitEffect>();
        readonly int[] _aura = { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 };
        int _perBlow = -1, _lockOn = -1, _marker = -1;
        int[] _exceptSkills = new int[0];
        readonly List<SkillMessage> _messages = new List<SkillMessage>();
        readonly List<SkillMotionRow> _motions = new List<SkillMotionRow>();
        readonly SkillMotion[] _defaults = new SkillMotion[3];
        readonly List<SkillConstant> _constants = new List<SkillConstant> { new SkillConstant { Key = SkillConstantKey.BeforeHitLeadMs, Number = 200 } };
        readonly List<SkillSpec> _extra = new List<SkillSpec>();
        readonly Dictionary<int, SkillFlags> _flags = new Dictionary<int, SkillFlags>();

        public static EffectPart Part(string asset = "fx.str", SoundCue cue = null, int delay = 0, int duration = 0, bool loop = false,
                                      byte duplicates = 0, int interval = 0, bool attached = false, EffectPartKind kind = EffectPartKind.Str) =>
            new EffectPart
            {
                Kind = kind, Asset = asset, Cue = cue, DelayMs = delay, DurationMs = duration, Loop = loop,
                Duplicates = duplicates, DuplicateIntervalMs = interval, Attached = attached, Scale = 1f,
            };

        public EffectDbBuilder Effect(int id, params EffectPart[] parts)
        {
            _entries.Add(new EffectEntry { Id = id, Name = "EF_" + id, FirstPart = _parts.Count, PartCount = parts.Length, Source = DataSource.Data });
            _parts.AddRange(parts);
            return this;
        }

        public EffectDbBuilder Skill(int skillId, params RoleRef[] refs)
        {
            _skills[skillId] = (false, new List<RoleRef>(refs));
            return this;
        }

        public EffectDbBuilder SkillWithoutEffect(int skillId)
        {
            _skills[skillId] = (true, new List<RoleRef>());
            return this;
        }

        public EffectDbBuilder Ground(int unitType, int effectId) { _ground.Add(new GroundUnitEffect { UnitType = unitType, EffectId = effectId }); return this; }
        public EffectDbBuilder PerBlow(int effectId, params int[] exceptSkills) { _perBlow = effectId; _exceptSkills = exceptSkills; return this; }
        /// <summary>A mensagem de recusa da causa (SPEC-0014), só em inglês.</summary>
        public EffectDbBuilder Refusal(int cause, string text)
        {
            _messages.Add(new SkillMessage { Cause = cause, CauseName = "CAUSE_" + cause, Texts = new[] { text, "", "", "" } });
            return this;
        }

        public EffectDbBuilder Aura(int element, int effectId) { _aura[element] = effectId; return this; }
        public EffectDbBuilder LockOn(int effectId) { _lockOn = effectId; return this; }
        public EffectDbBuilder CellMarker(int effectId) { _marker = effectId; return this; }

        /// <summary>A linha de movimento (skill, lançador) do catálogo de teste (SPEC-0014 FR-3).</summary>
        public EffectDbBuilder Motion(int skillId, CasterKind caster, SkillMotion motion)
        {
            _motions.Add(new SkillMotionRow { SkillId = skillId, Caster = caster, Motion = motion });
            return this;
        }

        public EffectDbBuilder DefaultMotion(CasterKind caster, SkillMotion motion) { _defaults[(int)caster] = motion; return this; }
        public EffectDbBuilder Constant(SkillConstantKey key, float number) { _constants.RemoveAll(c => c.Key == key); _constants.Add(new SkillConstant { Key = key, Number = number }); return this; }
        /// <summary>Uma skill a mais no catálogo de teste, além das de <see cref="SkillTestKit.Catalog"/>.</summary>
        public EffectDbBuilder Extra(SkillSpec spec) { _extra.Add(spec); return this; }
        public EffectDbBuilder Flags(int skillId, SkillFlags flags) { _flags[skillId] = flags; return this; }

        static T Make<T>(Action<T> fill) where T : ScriptableObject
        {
            var a = ScriptableObject.CreateInstance<T>();
            fill(a);
            return a;
        }

        public SkillDatabase Build()
        {
            var skills = new List<SkillRecord>();
            var all = new List<SkillSpec>(SkillTestKit.Catalog);
            all.AddRange(_extra);
            foreach (var s in all)
                skills.Add(new SkillRecord { Id = s.Id, IdName = s.IdName, Names = new[] { s.IdName, "", "", "" }, Flags = _flags.TryGetValue(s.Id, out var f) ? f : s.Flags });
            skills.Sort((a, b) => a.Id.CompareTo(b.Id));
            _motions.Sort((a, b) => a.SkillId != b.SkillId ? a.SkillId.CompareTo(b.SkillId) : a.Caster.CompareTo(b.Caster));
            var entries = new List<EffectEntry>(_entries);
            entries.Sort((a, b) => a.Id.CompareTo(b.Id));
            var rows = new List<SkillEffectRow>();
            var refs = new List<SkillEffectRef>();
            foreach (var kv in _skills)
            {
                int first = refs.Count;
                foreach (var r in kv.Value.refs) refs.Add(new SkillEffectRef { Role = r.Role, Level = r.Level, EffectId = r.Effect, Given = "EF_" + r.Effect });
                rows.Add(new SkillEffectRow { SkillId = kv.Key, NoEffect = kv.Value.noEffect, FirstRef = first, RefCount = refs.Count - first, Source = DataSource.Data });
            }
            return SkillDatabase.Create(
                Make<SkillCatalogAsset>(c => { c.Skills = skills.ToArray(); c.Jobs = new JobRecord[0]; c.SkillIdsByJob = new int[0]; }),
                Make<SkillMotionAsset>(m => { m.Rows = _motions.ToArray(); m.Defaults = _defaults; }),
                Make<EffectTableAsset>(e => { e.Entries = entries.ToArray(); e.Parts = _parts.ToArray(); e.Names = new EffectNameId[0]; }),
                Make<SkillEffectAsset>(s =>
                {
                    s.Rows = rows.ToArray(); s.Refs = refs.ToArray(); s.GroundUnits = _ground.ToArray();
                    s.CastAuraByElement = _aura; s.LockOnEffect = _lockOn; s.CellMarkerEffect = _marker;
                    s.PerBlow = new PerBlowRule { DefaultEffect = _perBlow, ExceptSkills = _exceptSkills, ExceptEffects = new int[_exceptSkills.Length], DamageTypes = new byte[0] };
                }),
                Make<SkillMessageAsset>(g => g.Messages = _messages.ToArray()),
                Make<SkillConstantsAsset>(k => k.Constants = _constants.ToArray()));
        }
    }

    /// <summary>Os momentos sozinhos, com efeitos, palco e som falsos e o relógio do servidor em passos de um quadro (16 ms).</summary>
    internal sealed class MomentsRig : IDisposable
    {
        public readonly FakeSkillEffects Fx = new FakeSkillEffects();
        public readonly FakeSkillStage Stage = new FakeSkillStage();
        public readonly FakeSoundCentre Sound = new FakeSoundCentre();
        public readonly SkillSettings Settings = ScriptableObject.CreateInstance<SkillSettings>();
        public readonly SoundCategory Category = ScriptableObject.CreateInstance<SoundCategory>();
        public readonly SkillMoments Moments;
        public uint Now = 100_000;

        public MomentsRig(SkillDatabase db, int pendingParts = 4096, int activeParts = 2048, int groups = 1024)
        {
            Settings.EffectsCategory = Category;
            Moments = new SkillMoments(Settings, pendingParts, activeParts, groups);
            Moments.Use(db, Fx, Stage, Sound, Category);
        }

        public static SoundCue Cue(string name)
        {
            var cue = ScriptableObject.CreateInstance<SoundCue>();
            cue.name = name;
            return cue;
        }

        /// <summary>Avança o relógio em quadros de <see cref="EffectDbBuilder.FrameMs"/>, chamando <c>Advance</c> a cada um.</summary>
        public void Step(int ms)
        {
            for (int t = 0; t < ms; t += EffectDbBuilder.FrameMs)
            {
                Now += EffectDbBuilder.FrameMs;
                Fx.Now = Now;
                Moments.Advance(Now);
            }
        }

        public List<SoundCall> Plays() => Sound.Calls.FindAll(c => c.Kind == SoundCallKind.PlayAt || c.Kind == SoundCallKind.PlayOn);

        public void Dispose()
        {
            Stage.Dispose();
            UnityEngine.Object.DestroyImmediate(Settings);
            UnityEngine.Object.DestroyImmediate(Category);
        }
    }
}

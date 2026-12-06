using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Networking.Data;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.SkillData;

namespace Uninarok.World
{
    /// <summary>Um texto sobre uma unidade, por um tempo (PLAN-0015 4.4, 4.8): o nome da skill, a recusa.</summary>
    public readonly struct OverheadLabel
    {
        public readonly uint UnitId, Starts, Ends;
        public readonly string Text;

        public OverheadLabel(uint unitId, string text, uint starts, uint ends)
        {
            UnitId = unitId; Text = text; Starts = starts; Ends = ends;
        }
    }

    /// <summary>
    /// A linha do tempo das skills de todas as unidades à vista (SPEC-0015 FR-4 a FR-6, FR-13; PLAN-0015 4.4, 4.5). Esta parte: o
    /// cast e o movimento (virar, pose, barra, aura, lock-on, rótulo, fim e cancelamento, ganchos); o uso é de T4.4. Vetores fixos,
    /// nada se aloca por quadro (FR-15). Thread principal.
    /// </summary>
    public sealed class SkillTimeline
    {
        const string AutoCounterIdName = "KN_AUTOCOUNTER";
        // Valores de engenharia usados só quando o catálogo de constantes não os dá (a SPEC-0014 os tem como Lead/placeholder).
        const int FallbackAutoCounterMs = 1000, FallbackUseHoldMinMs = 400, FallbackNameMs = 3000;

        struct PendingEnd
        {
            public int Slot, Generation;
            public uint Ends;
        }

        readonly SkillSettings _settings;
        readonly int _slots;
        readonly SkillMoments _moments;
        readonly SkillCast[] _cast;
        readonly int[] _group;
        readonly PendingEnd[] _pending;
        readonly OverheadLabel[] _labels;
        readonly HashSet<int> _missingRows = new HashSet<int>();
        readonly Dictionary<int, string> _labelText = new Dictionary<int, string>();
        SkillEventHandler[] _listeners = new SkillEventHandler[4];
        int _listenerCount, _pendingCount, _labelCount;
        bool _advancing, _pendingWarned, _labelsWarned;

        WorldModel _model;
        SkillCasts _casts;
        CombatTimeline _combat;
        SkillDatabase _db;

        public SkillTimeline(SkillSettings settings, int slots, int pending = 2048)
        {
            _settings = settings;
            _slots = Mathf.Max(1, slots);
            _moments = new SkillMoments(settings);
            _cast = new SkillCast[_slots];
            _group = new int[_slots];
            for (int i = 0; i < _group.Length; i++) _group[i] = -1;
            _pending = new PendingEnd[Mathf.Max(1, pending)];
            _labels = new OverheadLabel[settings != null ? Mathf.Max(1, settings.LabelPool) : 32];
        }

        public void Use(WorldModel model, SkillUnits units, SkillCasts casts, CombatTimeline combat)
        {
            _model = model; Units = units; _casts = casts; _combat = combat;
        }

        public void UseData(SkillDatabase db, IJobRows jobs)
        {
            _db = db; Jobs = jobs;
        }

        /// <summary>As unidades de chão e as linhas de job que T4.4 usa.</summary>
        internal SkillUnits Units { get; private set; }
        internal IJobRows Jobs { get; private set; }

        public SkillMoments Moments => _moments;

        /// <summary>Ganchos (FR-13): síncronos, na ordem em que foram ligados; quem lança é registrado e os outros rodam.</summary>
        public event SkillEventHandler Event
        {
            add
            {
                if (value == null) return;
                if (_listenerCount == _listeners.Length) Array.Resize(ref _listeners, _listeners.Length * 2);
                _listeners[_listenerCount++] = value;
            }
            remove
            {
                for (int i = _listenerCount - 1; i >= 0; i--)
                {
                    if (_listeners[i] != value) continue;
                    Array.Copy(_listeners, i + 1, _listeners, i, _listenerCount - i - 1);
                    _listeners[--_listenerCount] = null;
                    return;
                }
            }
        }

        public ReadOnlySpan<OverheadLabel> Labels => new ReadOnlySpan<OverheadLabel>(_labels, 0, _labelCount);

        internal void Raise(in SkillEvent e)
        {
            int n = _listenerCount;
            for (int i = 0; i < n; i++)
            {
                try { _listeners[i](in e); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        // ---- escolha do movimento (FR-4; T4.4 a usa no uso) ----

        /// <summary>O tipo de lançador da unidade para a tabela de movimentos: jogador ou doram pelo job; o resto, como monstro.</summary>
        internal CasterKind CasterKindOf(uint unitId)
        {
            if (_model == null || !_model.TryGetSlot(unitId, out int slot)) return CasterKind.Player;
            ref readonly var e = ref _model[slot];
            return e.Kind == EntityKind.Player ? SkillRules.CasterKindOf(e.Kind, e.Look.Job) : CasterKind.Monster;
        }

        /// <summary>A linha de movimento da skill para o lançador: a própria, ou a padrão do tipo de lançador (nunca falha).</summary>
        internal SkillMotion MotionOf(uint casterId, int skillId) =>
            _db != null ? _db.Motion(skillId, CasterKindOf(casterId)) : default;

        /// <summary>A manutenção mínima da ação de uso, em ms (constante da SPEC-0014).</summary>
        internal int UseHoldMinMs
        {
            get
            {
                int n = _db != null ? (int)_db.Constant(SkillConstantKey.UseHoldMinMs).Number : 0;
                return n > 0 ? n : FallbackUseHoldMinMs;
            }
        }

        /// <summary>Até quando a ação de uso se mantém: <c>max(attackMT, UseHoldMinMs)</c> (FR-4).</summary>
        internal int UseHoldMs(int attackMt) => SkillRules.UseHoldMs(attackMt, UseHoldMinMs);

        int AutoCounterMs
        {
            get
            {
                int n = _db != null ? (int)_db.Constant(SkillConstantKey.AutoCounterStanceMs).Number : 0;
                return n > 0 ? n : FallbackAutoCounterMs;
            }
        }

        bool IsAutoCounter(int skillId) => _db != null && _db.TryGetSkill(skillId, out var r) && r.IdName == AutoCounterIdName;

        /// <summary>
        /// Começa os efeitos de um papel da tabela skill→efeito (FR-10). Sem linha da skill: nada, e uma linha info por id.
        /// Nível 0 da referência vale para todos os níveis; o nível n, só para ele. T4.4 usa o mesmo para os papéis do uso.
        /// </summary>
        internal void StartRoles(int skillId, int level, SkillEffectRole role, in SkillPlace place, uint startsAt, int group = -1, bool loop = false)
        {
            if (_db == null) return;
            var answer = _db.GetSkillEffects(skillId, out var row);
            if (answer == SkillEffectAnswer.Missing)
            {
                if (_missingRows.Add(skillId)) Debug.Log($"[Skills] skill {skillId} has no row in the skill-effect table; no effect is played");
                return;
            }
            if (answer == SkillEffectAnswer.NoEffect) return;
            var refs = _db.Refs(row);
            for (int i = 0; i < refs.Count; i++)
            {
                var r = refs.Array[refs.Offset + i];
                if (r.Role != role || (r.Level != 0 && r.Level != level)) continue;
                _moments.StartEffect(r.EffectId, place, startsAt, group, loop);
            }
        }

        // ---- cast (FR-4, FR-5) ----

        internal void OnCast(in SKILL_CAST p, uint now)
        {
            if (_model == null || _casts == null || !_model.TryGetSlot(p.SourceId, out int slot) || slot >= _slots) return;
            int skillId = p.SkillId;
            int castMs = (int)Math.Min(p.DelayMs, (uint)int.MaxValue);
            TurnToTarget(p.SourceId, slot, p.TargetId, p.X, p.Y);

            if (IsAutoCounter(skillId))
            {
                // A postura de Auto Counter: o uso mantido pelo tempo da SPEC-0014, sem barra, sem aura (FR-5).
                _combat?.StartSkillUse(slot, MotionOf(p.SourceId, skillId), now, 0, AutoCounterMs);
                return;
            }
            if (castMs <= 0) return;

            EndCast(slot, now, cancelled: true, ownLog: false); // um novo cast no slot substitui o anterior

            var flags = SkillFlags.None;
            if (_db != null && _db.TryGetSkill(skillId, out var record)) flags = record.Flags;

            var c = new SkillCast
            {
                CasterId = p.SourceId, TargetId = p.TargetId, SkillId = skillId, Level = 0, Element = (int)p.Element, CastMs = castMs,
                X = (short)p.X, Y = (short)p.Y, Starts = now, Ends = unchecked(now + (uint)castMs),
            };
            _casts.Begin(slot, c);
            c.Generation = _casts.Of(slot).Generation;
            _cast[slot] = c;
            Track(slot, c.Generation, c.Ends, now);

            if (_db != null && _combat != null)
            {
                var m = MotionOf(p.SourceId, skillId);
                _combat.StartCast(slot, m.Cast, now, castMs);
            }

            Raise(new SkillEvent(SkillEventKind.CastStart, now, p.SourceId, p.TargetId, 0, skillId, 0, castMs, c.Element, x: c.X, y: c.Y));
            StartCastEffects(slot, in c, flags, now);

            bool isPlayer = _model[slot].Kind == EntityKind.Player;
            if (isPlayer && (flags & SkillFlags.HideName) == 0) AddNameLabel(p.SourceId, skillId, now);
        }

        void TurnToTarget(uint casterId, int slot, uint targetId, int x, int y)
        {
            ref readonly var e = ref _model[slot];
            int tx, ty;
            if (targetId != 0 && targetId != casterId && _model.TryGetSlot(targetId, out int ts)) { tx = _model[ts].CellX; ty = _model[ts].CellY; }
            else if (targetId == 0 && (x != 0 || y != 0)) { tx = x; ty = y; }
            else return;
            if (tx == e.CellX && ty == e.CellY) return;
            _model.Turn(casterId, (UninarokDirection)OwnCharacter.DirectionTo(e.CellX, e.CellY, tx, ty), e.Head);
        }

        void StartCastEffects(int slot, in SkillCast c, SkillFlags flags, uint now)
        {
            if (_db == null) return;
            int group = _moments.BeginGroup();
            if (group < 0) return; // sem grupo, um laço não teria quem o terminasse
            _group[slot] = group;
            var caster = new SkillPlace(SkillPlaceKind.Unit, unitId: c.CasterId);
            StartRoles(c.SkillId, 0, SkillEffectRole.Casting, caster, now, group, true);
            if ((flags & SkillFlags.HideCastAura) == 0)
            {
                int aura = _db.CastAura(c.Element);
                if (aura >= 0) _moments.StartEffect(aura, caster, now, group, true);
            }
            if (c.TargetId != 0)
            {
                int lockOn = _db.LockOnEffect;
                if (lockOn >= 0 && c.TargetId != c.CasterId)
                    _moments.StartEffect(lockOn, new SkillPlace(SkillPlaceKind.Unit, unitId: c.TargetId), now, group, true);
            }
            else
            {
                int marker = _db.CellMarkerEffect;
                if (marker >= 0) _moments.StartEffect(marker, new SkillPlace(SkillPlaceKind.Cell, x: c.X, y: c.Y), now, group, true);
            }
        }

        // ---- fim (FR-6) ----

        internal void OnCancel(uint id, uint now)
        {
            if (_model == null || !_model.TryGetSlot(id, out int slot) || slot >= _slots) return;
            EndCast(slot, now, cancelled: true, ownLog: true);
        }

        /// <summary>
        /// Termina o cast da unidade: no tempo, no uso (<paramref name="cancelled"/> falso: <c>CastEnd</c> e <c>Release</c>) ou cancelado
        /// (<c>CastCancel</c>, sem <c>Release</c>). Falso se não havia cast. T4.4 o chama no uso, antes de <c>Used</c>.
        /// </summary>
        internal bool EndCast(int slot, uint now, bool cancelled, bool ownLog)
        {
            if ((uint)slot >= (uint)_slots || _cast[slot].Generation == 0) return false;
            var c = _cast[slot];
            int group = _group[slot];
            _cast[slot] = default;
            _group[slot] = -1;
            if (group >= 0) _moments.EndGroup(group);
            if (_casts != null && _casts.Of(slot).Generation == c.Generation) _casts.End(slot);
            if (cancelled) _combat?.StartSkillUse(slot, default, now, 0, 0); // sem ação de uso: a pose de cast acaba

            Raise(new SkillEvent(cancelled ? SkillEventKind.CastCancel : SkillEventKind.CastEnd, now, c.CasterId, c.TargetId, 0, c.SkillId,
                                 c.Level, c.CastMs, c.Element, x: c.X, y: c.Y));
            if (!cancelled)
                StartRoles(c.SkillId, c.Level, SkillEffectRole.Release, new SkillPlace(SkillPlaceKind.Unit, unitId: c.CasterId), now);
            else if (ownLog && _model != null && c.CasterId == _model.OwnId)
                Debug.Log($"[Skills] own cast of skill {c.SkillId} was cancelled");
            return true;
        }

        /// <summary>O cast da unidade de <paramref name="id"/> acabou pelo uso (T4.4).</summary>
        internal bool EndCastById(uint id, uint now, bool cancelled)
        {
            if (_model == null || !_model.TryGetSlot(id, out int slot)) return false;
            return EndCast(slot, now, cancelled, ownLog: cancelled);
        }

        void Track(int slot, int generation, uint ends, uint now)
        {
            if (_pendingCount == _pending.Length)
            {
                if (!_pendingWarned) { _pendingWarned = true; Debug.LogWarning("[Skills] the pending cast ends are full; the oldest cast is ended early"); }
                if (_advancing) return; // dentro do Advance: o novo não é seguido (raro)
                var oldest = _pending[0];
                Array.Copy(_pending, 1, _pending, 0, _pendingCount - 1);
                _pendingCount--;
                if (_cast[oldest.Slot].Generation == oldest.Generation) EndCast(oldest.Slot, now, cancelled: false, ownLog: false);
            }
            ref var p = ref _pending[_pendingCount++];
            p.Slot = slot; p.Generation = generation; p.Ends = ends;
        }

        static bool Reached(uint now, uint due) => (int)(now - due) >= 0;

        public void Advance(uint now)
        {
            if (_pendingCount < _pending.Length) _pendingWarned = false;
            _advancing = true;
            int w = 0;
            for (int r = 0; r < _pendingCount; r++)
            {
                var p = _pending[r];
                bool keep = true;
                if (_cast[p.Slot].Generation != p.Generation) keep = false; // já terminou por outro caminho ou foi substituído
                else if (_casts != null && (!_casts.Of(p.Slot).Active || _casts.Of(p.Slot).Generation != p.Generation))
                {
                    EndCast(p.Slot, now, cancelled: true, ownLog: false); // terminado por fora (recusa)
                    keep = false;
                }
                else if (Reached(now, p.Ends))
                {
                    EndCast(p.Slot, now, cancelled: false, ownLog: false);
                    keep = false;
                }
                if (keep) { if (w != r) _pending[w] = _pending[r]; w++; }
            }
            _pendingCount = w;
            _advancing = false;

            int lw = 0;
            for (int i = 0; i < _labelCount; i++)
            {
                if (Reached(now, _labels[i].Ends)) continue;
                if (lw != i) _labels[lw] = _labels[i];
                lw++;
            }
            for (int i = lw; i < _labelCount; i++) _labels[i] = default;
            _labelCount = lw;
            if (_labelCount < _labels.Length) _labelsWarned = false;

            _moments.Advance(now);
        }

        // ---- rótulos (FR-5) ----

        void AddNameLabel(uint unitId, int skillId, uint now)
        {
            if (!_labelText.TryGetValue(skillId, out string text))
            {
                string name = _db != null ? _db.DisplayName(skillId) : string.Empty;
                text = string.IsNullOrEmpty(name) ? null : name + " !!";
                _labelText[skillId] = text;
            }
            if (text == null) return;
            int seconds = _db != null ? (int)(_db.Constant(SkillConstantKey.SkillNameSeconds).Number * 1000f) : 0;
            AddLabel(unitId, text, now, seconds > 0 ? seconds : FallbackNameMs);
        }

        /// <summary>Um texto sobre a unidade por <paramref name="ms"/>; cheio, o mais antigo sai (um aviso por sessão).</summary>
        internal void AddLabel(uint unitId, string text, uint now, int ms)
        {
            if (_labelCount == _labels.Length)
            {
                if (!_labelsWarned) { _labelsWarned = true; Debug.LogWarning("[Skills] the overhead labels are full; the oldest is dropped"); }
                Array.Copy(_labels, 1, _labels, 0, _labelCount - 1);
                _labelCount--;
            }
            _labels[_labelCount++] = new OverheadLabel(unitId, text, now, unchecked(now + (uint)ms));
        }

        // ---- uso (T4.4) ----

        internal void OnDamage(in SKILL_DAMAGE p, uint now) => throw new NotImplementedException();
        internal void OnNoDamage(in SKILL_NO_DAMAGE p, uint now) => throw new NotImplementedException();
        internal void OnGround(in SKILL_GROUND p, uint now) => throw new NotImplementedException();
        internal void OnUnit(int index, bool appeared, in SkillUnit u, uint now) => throw new NotImplementedException();
        internal void OnRefused(in SKILL_REFUSED p, uint now) => throw new NotImplementedException();
        internal bool OnPositionJump(uint id, int x, int y, uint now) => throw new NotImplementedException();

        /// <summary>Esquece tudo sem anunciar (troca de mapa): efeitos, casts, rótulos.</summary>
        public void Clear()
        {
            _moments.Clear();
            Array.Clear(_cast, 0, _cast.Length);
            for (int i = 0; i < _group.Length; i++) _group[i] = -1;
            _pendingCount = 0;
            Array.Clear(_labels, 0, _labelCount);
            _labelCount = 0;
        }
    }
}

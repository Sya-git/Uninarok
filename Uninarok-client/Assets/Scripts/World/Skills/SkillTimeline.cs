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
    /// A linha do tempo das skills de todas as unidades à vista (SPEC-0015 FR-4 a FR-6, FR-13; PLAN-0015 4.4, 4.5). O cast e o
    /// movimento (virar, pose, barra, aura, lock-on, rótulo, fim e cancelamento) e o uso (golpe, sem dano, chão, unidades, pulo
    /// rápido, recusa), com os ganchos (FR-13). Vetores fixos, nada se aloca por quadro (FR-15). Thread principal.
    /// </summary>
    public sealed class SkillTimeline
    {
        const string AutoCounterIdName = "KN_AUTOCOUNTER";
        internal const int BasicSkill = 1; // NV_BASIC: passiva, só chega em recusa
        // Valores de engenharia usados só quando o catálogo de constantes não os dá (a SPEC-0014 os tem como Lead/placeholder).
        const int FallbackAutoCounterMs = 1000, FallbackUseHoldMinMs = 400, FallbackNameMs = 3000;

        // Quantos usos recentes se lembram para anunciar um só Used por lançador e startTime; quantas esperas de pulo rápido.
        const int UsedMemory = 16, ArmedMax = 8, MaxHitsPerPacket = 64, FallbackBeforeHitMs = 200;
        const int MaxHeldResults = 256, FallbackHitAlignWaitMs = 1000, FallbackMultiHitGapMs = 200, FallbackUsedMergeMs = 200;
        // O dano do pacote de abertura que o servidor manda antes de algumas skills de área (FR-8, D32).
        const int OpeningDamage = -30000;
        // Um uso anunciado: a chave pelo tick vale entre pacotes do mesmo tipo; At (o momento de chegada) junta um SKILL_DAMAGE e um
        // SKILL_NO_DAMAGE do mesmo uso (FR-10, D30). Paired: já juntou com o outro tipo e não junta de novo.
        struct UsedKey
        {
            public uint CasterId, Tick, At;
            public int SkillId;
            public bool Set, Damage, Paired;
        }

        // Um lançador de skill de pulo rápido: o próximo UNIT_SNAP/UNIT_SLIDE dele até Until vira deslize de Ms.
        struct FastArm
        {
            public uint Id, Until;
            public int Ms;
        }

        // Um SKILL_DAMAGE com partes que usam golpes, à espera dos momentos de chegada dos objetos (FR-16, D24).
        struct HeldResult
        {
            /// <summary>O token do golpe retido na CombatTimeline e o id de alinhamento nos SkillMoments.</summary>
            public int Token, Align;
            public uint CasterId, TargetId, Deadline;
            public int SkillId, Level, Hits, AttackMt, Damage;
        }

        // O último cast com tempo do slot (FR-5, D31): o uso da mesma skill logo depois não mostra o nome de novo.
        struct CastNamed
        {
            public uint CasterId, Ends;
            public int SkillId;
            public bool Set;
        }

        // A postura armada do Auto Counter (FR-10, D37): do SKILL_CAST até Until; o 0x01B9 nesse tempo é o contra-ataque.
        struct Stance
        {
            public uint CasterId, Starts, Until;
            public int SkillId, Level;
            public bool Set;
        }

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
        readonly CastNamed[] _castNamed;
        readonly Stance[] _stance;
        readonly PendingEnd[] _pending;
        readonly OverheadLabel[] _labels;
        readonly HashSet<int> _missingRows = new HashSet<int>();
        readonly Dictionary<int, string> _labelText = new Dictionary<int, string>();
        readonly Dictionary<int, string> _refusalText = new Dictionary<int, string>();
        readonly Dictionary<uint, int> _unitGroup = new Dictionary<uint, int>(512);
        readonly SkillEvent[] _hits;
        readonly UsedKey[] _used = new UsedKey[UsedMemory];
        readonly FastArm[] _armed = new FastArm[ArmedMax];
        readonly HeldResult[] _held = new HeldResult[MaxHeldResults];
        int _hitCount, _usedNext, _armedCount, _heldCount;
        // Nunca volta atrás, nem no Clear: um id de alinhamento não se repete entre resultados.
        int _lastAlign;
        bool _hitsWarned, _heldWarned;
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
            _castNamed = new CastNamed[_slots];
            _stance = new Stance[_slots];
            _pending = new PendingEnd[Mathf.Max(1, pending)];
            _labels = new OverheadLabel[settings != null ? Mathf.Max(1, settings.LabelPool) : 32];
            _hits = new SkillEvent[Mathf.Max(1, pending)];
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

        /// <summary><c>/skillfail</c> (SPEC-0022 FR-19): desligado, a recusa não põe o rótulo sobre o personagem.</summary>
        internal bool ShowRefusalLabel { get; set; } = true;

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

        // Quanto a postura fica armada por nível (SPEC-0014 FR-7, D37); 0 sem a constante.
        int AutoCounterMsPerLevel => _db != null ? Mathf.Max(0, (int)_db.Constant(SkillConstantKey.AutoCounterMsPerLevel).Number) : 0;

        bool IsAutoCounter(int skillId) => _db != null && _db.TryGetSkill(skillId, out var r) && r.IdName == AutoCounterIdName;

        /// <summary>
        /// Começa os efeitos de um papel da tabela skill→efeito (FR-10). Sem linha da skill: nada, e uma linha info por id.
        /// Nível 0 da referência vale para todos os níveis; o nível n, só para ele. T4.4 usa o mesmo para os papéis do uso.
        /// <paramref name="filter"/> escolhe as partes que começam (FR-16).
        /// </summary>
        internal void StartRoles(int skillId, int level, SkillEffectRole role, in SkillPlace place, uint startsAt, int group = -1, bool loop = false,
                                 SkillPartFilter filter = SkillPartFilter.All)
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
                _moments.StartEffect(r.EffectId, place, startsAt, group, loop, filter);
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
                // Armada até o nível chegar no 0x09CB; antes dele, pelo tempo da postura (D37).
                _stance[slot] = new Stance { CasterId = p.SourceId, SkillId = skillId, Starts = now, Until = unchecked(now + (uint)AutoCounterMs), Set = true };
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
            // NameOnUse (D38): o nome sai no uso, não aqui; sem a marca, o uso o mostra.
            bool nameOnUse = (flags & SkillFlags.NameOnUse) != 0;
            _castNamed[slot] = nameOnUse ? default : new CastNamed { CasterId = p.SourceId, SkillId = skillId, Ends = c.Ends, Set = true };
            Track(slot, c.Generation, c.Ends, now);

            if (_db != null && _combat != null)
            {
                var m = MotionOf(p.SourceId, skillId);
                _combat.StartCast(slot, m.Cast, now, castMs, m.CastFrozen); // D33: falso toca a ação uma vez e segura o último frame
            }

            Raise(new SkillEvent(SkillEventKind.CastStart, now, p.SourceId, p.TargetId, 0, skillId, 0, castMs, c.Element, x: c.X, y: c.Y));
            StartCastEffects(slot, in c, flags, now);

            bool isPlayer = _model[slot].Kind == EntityKind.Player;
            if (isPlayer && (flags & (SkillFlags.HideName | SkillFlags.NameOnUse)) == 0) AddNameLabel(p.SourceId, skillId, now);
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
            // Aura, lock-on e marcador ficam em laço até o fim do cast, qualquer que seja a parte.
            _group[slot] = group;
            var caster = new SkillPlace(SkillPlaceKind.Unit, unitId: c.CasterId, fromId: c.TargetId); // no chão o alvo é 0
            // Sem laço forçado (D29): cada parte toca uma vez, salvo a marcada Loop, que dura até o fim do cast (o grupo).
            StartRoles(c.SkillId, 0, SkillEffectRole.Casting, caster, now, group);
            if ((flags & SkillFlags.HideCastAura) == 0)
            {
                int aura = _db.CastAura(c.Element);
                if (aura >= 0) _moments.StartEffect(aura, caster, now, group, true);
            }
            if (c.TargetId != 0)
            {
                int lockOn = _db.LockOnEffect;
                if (lockOn >= 0 && c.TargetId != c.CasterId)
                    _moments.StartEffect(lockOn, new SkillPlace(SkillPlaceKind.Unit, unitId: c.TargetId, fromId: c.CasterId), now, group, true);
            }
            else
            {
                int marker = _db.CellMarkerEffect;
                if (marker >= 0) _moments.StartEffect(marker, new SkillPlace(SkillPlaceKind.Cell, fromId: c.CasterId, x: c.X, y: c.Y), now, group, true);
            }
        }

        // ---- fim (FR-6) ----

        /// <summary>
        /// O <c>0x01B9</c> (FR-6, FR-10; D37): com cast em curso, toca o <c>Interrupted</c> da skill do cast e o termina; sem cast e
        /// com a postura do Auto Counter armada, é o contra-ataque: toca o <c>Interrupted</c> da skill da postura e a desarma.
        /// </summary>
        internal void OnCancel(uint id, uint now)
        {
            if (_model == null || !_model.TryGetSlot(id, out int slot) || slot >= _slots) return;
            var onCaster = new SkillPlace(SkillPlaceKind.Unit, unitId: id);
            if (_cast[slot].Generation != 0)
            {
                StartRoles(_cast[slot].SkillId, _cast[slot].Level, SkillEffectRole.Interrupted, onCaster, now);
                EndCast(slot, now, cancelled: true, ownLog: true);
                return;
            }
            ref var stance = ref _stance[slot];
            if (!stance.Set || stance.CasterId != id) return;
            bool armed = (int)(now - stance.Until) <= 0;
            int skillId = stance.SkillId, level = stance.Level;
            stance = default;
            if (armed) StartRoles(skillId, level, SkillEffectRole.Interrupted, onCaster, now);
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
            if (cancelled)
            {
                _combat?.StartSkillUse(slot, default, now, 0, 0); // sem ação de uso: a pose de cast acaba
                _castNamed[slot] = default; // o uso seguinte, se vier, mostra o nome (D31)
            }

            Raise(new SkillEvent(cancelled ? SkillEventKind.CastCancel : SkillEventKind.CastEnd, now, c.CasterId, c.TargetId, 0, c.SkillId,
                                 c.Level, c.CastMs, c.Element, x: c.X, y: c.Y));
            if (!cancelled)
                StartRoles(c.SkillId, c.Level, SkillEffectRole.Release,
                           new SkillPlace(SkillPlaceKind.Unit, unitId: c.CasterId, fromId: c.TargetId), now);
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

            ResolveHeld(now); // antes de FireHits e dos momentos: o que já chegou sai neste quadro
            FireHits(now);
            int aw = 0;
            for (int i = 0; i < _armedCount; i++)
            {
                if ((int)(now - _armed[i].Until) <= 0)
                {
                    if (aw != i) _armed[aw] = _armed[i];
                    aw++;
                }
            }
            _armedCount = aw;

            _moments.Advance(now);
        }

        // ---- rótulos (FR-5) ----

        int NameLabelMs
        {
            get
            {
                int seconds = _db != null ? (int)(_db.Constant(SkillConstantKey.SkillNameSeconds).Number * 1000f) : 0;
                return seconds > 0 ? seconds : FallbackNameMs;
            }
        }

        void AddNameLabel(uint unitId, int skillId, uint now)
        {
            if (!_labelText.TryGetValue(skillId, out string text))
            {
                string name = _db != null ? _db.DisplayName(skillId) : string.Empty;
                text = string.IsNullOrEmpty(name) ? null : name + " !!";
                _labelText[skillId] = text;
            }
            if (text == null) return;
            AddLabel(unitId, text, now, NameLabelMs);
        }

        /// <summary>
        /// O nome da skill no uso (FR-5, D31): só de jogadores, sem <c>HideName</c>, e não quando um cast com tempo da mesma skill
        /// acabou há pouco (o nome já saiu no cast). Quem chama garante uma vez por uso.
        /// </summary>
        void AddUseNameLabel(uint casterId, int skillId, uint now)
        {
            if (_model == null || !_model.TryGetSlot(casterId, out int slot) || _model[slot].Kind != EntityKind.Player) return;
            if (slot < _slots)
            {
                ref var named = ref _castNamed[slot];
                bool fromCast = named.Set && named.CasterId == casterId && named.SkillId == skillId && (int)(now - named.Ends) <= NameLabelMs;
                if (named.Set && named.CasterId == casterId && named.SkillId == skillId) named = default;
                if (fromCast) return;
            }
            if (_db != null && _db.TryGetSkill(skillId, out var record) && (record.Flags & SkillFlags.HideName) != 0) return;
            AddNameLabel(casterId, skillId, now);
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

        // ---- uso (FR-6, FR-8 a FR-11, FR-13) ----

        int BeforeHitLeadMs
        {
            get
            {
                int n = _db != null ? (int)_db.Constant(SkillConstantKey.BeforeHitLeadMs).Number : 0;
                return n > 0 ? n : FallbackBeforeHitMs;
            }
        }

        /// <summary>
        /// O começo de todo uso: o cast do lançador acaba (<c>CastEnd</c> antes de <c>Used</c>, FR-6) e, na primeira vez por lançador,
        /// skill e <paramref name="tick"/>, anuncia <c>Used</c> e toca o papel <c>Caster</c>. Falso se já fora anunciado: o mesmo tipo de
        /// pacote com o mesmo tick, ou o outro tipo (<paramref name="damage"/>) a menos de <c>UsedMergeMs</c> (um uso, dois pacotes, D30).
        /// </summary>
        bool BeginUse(uint casterId, uint targetId, int skillId, int level, uint tick, uint now, int motionMs, SkillAction motionUsed,
                      bool damage, short hits = 1)
        {
            EndCastById(casterId, now, cancelled: false);
            int pair = -1;
            for (int i = 0; i < UsedMemory; i++)
            {
                ref readonly var k = ref _used[i];
                if (!k.Set || k.CasterId != casterId || k.SkillId != skillId) continue;
                if (k.Damage == damage)
                {
                    if (k.Tick == tick) return false;
                }
                else if (pair < 0 && !k.Paired && Math.Abs((int)(now - k.At)) <= UsedMergeMs) pair = i;
            }
            bool merged = pair >= 0;
            if (merged) _used[pair].Paired = true;
            // O pacote juntado também fica lembrado, para que os outros do mesmo tipo e tick (um por alvo) sigam a chave pelo tick.
            _used[_usedNext] = new UsedKey { CasterId = casterId, SkillId = skillId, Tick = tick, At = now, Set = true, Damage = damage, Paired = merged };
            _usedNext = (_usedNext + 1) % UsedMemory;
            if (merged) return false;
            // Um uso sem cast não chega com SKILL_CAST: o lançador se vira para o alvo aqui, como no cast (PLAN-0015 D41).
            if (_model.TryGetSlot(casterId, out int slot)) TurnToTarget(casterId, slot, targetId, 0, 0);
            Raise(new SkillEvent(SkillEventKind.Used, now, casterId, targetId, 0, skillId, level, motionMs: motionMs, motionUsed: motionUsed));
            StartRoles(skillId, level, SkillEffectRole.Caster, OnCaster(casterId, targetId, hits), now);
            AddUseNameLabel(casterId, skillId, now);
            return true;
        }

        int UsedMergeMs => _settings != null ? Mathf.Max(0, _settings.UsedMergeMs) : FallbackUsedMergeMs;

        // Um efeito no conjurador (FR-16): a outra ponta é o alvo do pacote; em si mesmo, nenhuma.
        static SkillPlace OnCaster(uint casterId, uint targetId, short hits) =>
            new SkillPlace(SkillPlaceKind.Unit, unitId: casterId, fromId: targetId != casterId ? targetId : 0, hits: hits);

        /// <summary>O movimento de uso do lançador, mantido por <c>max(attackMt, UseHoldMinMs)</c> (FR-4), e a espera de pulo rápido.</summary>
        void StartUseMotion(uint casterId, in SkillMotion m, uint now, int attackMs)
        {
            if (_combat != null && _model != null && _model.TryGetSlot(casterId, out int slot))
                _combat.StartSkillUse(slot, m, now, attackMs, UseHoldMs(attackMs));
            if (m.FastMove) Arm(casterId, now, UseHoldMs(attackMs));
        }

        internal void OnDamage(in SKILL_DAMAGE p, uint now)
        {
            if (_model == null) return;
            var m = MotionOf(p.SourceId, p.SkillId);
            int level = p.Level;
            if (p.Damage == OpeningDamage)
            {
                // A abertura (D32): anuncia o uso e faz o movimento; não é golpe, nem número, nem Hit, nem efeito de acerto.
                BeginUse(p.SourceId, p.TargetId, p.SkillId, level, p.Tick, now, p.AttackMt, m.Use, damage: true);
                StartUseMotion(p.SourceId, m, now, p.AttackMt);
                return;
            }
            // Contagem negativa (D39): o servidor só mostra os golpes, sem multiplicar o dano; vale o valor absoluto.
            int hits = Mathf.Clamp(Math.Abs((int)p.Count), 1, MaxHitsPerPacket);
            BeginUse(p.SourceId, p.TargetId, p.SkillId, level, p.Tick, now, p.AttackMt, m.Use, damage: true, (short)hits);

            // O golpe da skill é um golpe da SPEC-0011: número e dano no momento do acerto, multi-hit, miss e endure (D5).
            var blow = Blow.FromSkill(p, now);
            uint first = unchecked(now + (uint)Math.Max(0, p.AttackMt));

            // FR-16: com uma parte que usa golpes o resultado é retido; sem vaga, segue a temporização do servidor.
            int token = 0;
            bool hold = _combat != null && RolesUseHits(p.SkillId, level) && HasHeldRoom();
            uint deadline = unchecked(first + (uint)HitAlignWaitMs);
            if (hold) token = _combat.HoldSkillBlow(blow, m, UseHoldMs(p.AttackMt), deadline); // 0: já mostrado como AddSkillBlow
            else _combat?.AddSkillBlow(blow, m, UseHoldMs(p.AttackMt));
            if (m.FastMove) Arm(p.SourceId, now, UseHoldMs(p.AttackMt));

            // Retido, as partes por acerto que começam aqui são só as que usam golpes, uma vez, com todos eles.
            var filter = SkillPartFilter.All;
            int align = 0;
            if (token != 0)
            {
                filter = SkillPartFilter.HitsOnly;
                align = _lastAlign = _lastAlign == int.MaxValue ? 1 : _lastAlign + 1;
                _held[_heldCount++] = new HeldResult
                {
                    Token = token, Align = align, CasterId = p.SourceId, TargetId = p.TargetId, Deadline = deadline, SkillId = p.SkillId,
                    Level = level, Hits = hits, AttackMt = p.AttackMt, Damage = p.Damage,
                };
            }

            // Golpe recebido (PLAN-0015 D40): no alvo, no pacote, uma vez por resultado, sem esperar o acerto nem o alinhamento.
            StartRoles(p.SkillId, level, SkillEffectRole.Struck,
                       new SkillPlace(SkillPlaceKind.Unit, unitId: p.TargetId, fromId: p.SourceId, hits: (short)hits), now);

            var target = new SkillPlace(SkillPlaceKind.Unit, unitId: p.TargetId, fromId: p.SourceId, hits: (short)hits, align: align);
            StartRoles(p.SkillId, level, SkillEffectRole.ToTarget,
                       new SkillPlace(SkillPlaceKind.Travel, unitId: p.TargetId, fromId: p.SourceId, launches: now, arrives: first,
                                      hits: (short)hits, align: align), now, filter: filter);
            if (token != 0)
            {
                // O projétil comum e o som de lançamento saem no pacote, sem esperar a chegada dos objetos (D27).
                StartRoles(p.SkillId, level, SkillEffectRole.ToTarget,
                           new SkillPlace(SkillPlaceKind.Travel, unitId: p.TargetId, fromId: p.SourceId, launches: now, arrives: first,
                                          hits: (short)hits), now, filter: SkillPartFilter.NoHits);
                StartHitRoles(p.SkillId, level, target, first, now, filter, firstHit: true);
            }
            else
            {
                int gap = MultiHitGapMs;
                for (int i = 0; i < hits; i++)
                {
                    uint at = unchecked(first + (uint)(i * gap));
                    StartHitRoles(p.SkillId, level, target, at, now, filter, firstHit: i == 0);
                    AddHit(new SkillEvent(SkillEventKind.Hit, at, p.SourceId, p.TargetId, 0, p.SkillId, level, motionMs: p.AttackMt,
                                          damage: p.Damage, hits: (short)hits, hitIndex: (short)i));
                }
            }
            PerBlowEffect(p.SkillId, OnCaster(p.SourceId, p.TargetId, (short)hits), now);
        }

        int MultiHitGapMs => _combat != null ? _combat.MultiHitGapMs : FallbackMultiHitGapMs;

        int HitAlignWaitMs => _settings != null ? Mathf.Max(0, _settings.HitAlignWaitMs) : FallbackHitAlignWaitMs;

        // Os papéis de um acerto no momento "at": BeforeHit com a antecedência (nunca antes de agora), Target e Hit; no acerto 0
        // do resultado, também FirstHit (D36).
        void StartHitRoles(int skillId, int level, in SkillPlace place, uint at, uint now, SkillPartFilter filter, bool firstHit)
        {
            uint before = unchecked(at - (uint)BeforeHitLeadMs);
            if ((int)(before - now) < 0) before = now;
            StartRoles(skillId, level, SkillEffectRole.BeforeHit, place, before, filter: filter);
            StartRoles(skillId, level, SkillEffectRole.Target, place, at, filter: filter);
            StartRoles(skillId, level, SkillEffectRole.Hit, place, at, filter: filter);
            if (firstHit) StartRoles(skillId, level, SkillEffectRole.FirstHit, place, at, filter: filter);
        }

        // ---- resultados retidos (FR-16, D24) ----

        // Algum papel do resultado (ToTarget, BeforeHit, Target, Hit, FirstHit) tem uma parte que usa golpes.
        bool RolesUseHits(int skillId, int level)
        {
            if (_db == null) return false;
            var answer = _db.GetSkillEffects(skillId, out var row);
            if (answer == SkillEffectAnswer.Missing || answer == SkillEffectAnswer.NoEffect) return false;
            var refs = _db.Refs(row);
            for (int i = 0; i < refs.Count; i++)
            {
                var r = refs.Array[refs.Offset + i];
                if (r.Level != 0 && r.Level != level) continue;
                if (r.Role != SkillEffectRole.ToTarget && r.Role != SkillEffectRole.BeforeHit && r.Role != SkillEffectRole.Target
                    && r.Role != SkillEffectRole.Hit && r.Role != SkillEffectRole.FirstHit) continue;
                if (_moments.UsesHits(r.EffectId)) return true;
            }
            return false;
        }

        bool HasHeldRoom()
        {
            if (_heldCount < _held.Length) return true;
            if (!_heldWarned) { _heldWarned = true; Debug.LogWarning("[Skills] the held results are full; the newest use the server timing"); }
            return false;
        }

        // Solta os resultados cujos momentos já se sabem, falharam ou passaram do prazo.
        void ResolveHeld(uint now)
        {
            if (_heldCount == 0) return;
            Span<uint> moments = stackalloc uint[MaxHitsPerPacket];
            int w = 0;
            for (int r = 0; r < _heldCount; r++)
            {
                var h = _held[r];
                var times = moments.Slice(0, h.Hits);
                var answer = _moments.HitTimes(h.Align, times);
                if (answer == SkillHitTimes.Waiting && !Reached(now, h.Deadline))
                {
                    if (w != r) _held[w] = h;
                    w++;
                    continue;
                }
                if (answer != SkillHitTimes.Ready) times.Clear(); // nenhum golpe tem tempo próprio
                Release(in h, times, now);
            }
            _heldCount = w;
        }

        // Completa os momentos (0 = sem tempo próprio, D26; nunca antes de agora nem fora de ordem) e mostra o resultado neles.
        void Release(in HeldResult h, Span<uint> moments, uint now)
        {
            int gap = MultiHitGapMs;
            uint previous = now;
            for (int i = 0; i < moments.Length; i++)
            {
                uint at = moments[i];
                if (at == 0) at = i == 0 ? now : unchecked(previous + (uint)gap);
                if ((int)(at - previous) < 0) at = previous;
                moments[i] = previous = at;
            }
            _combat?.ReleaseSkillBlow(h.Token, moments);

            var target = new SkillPlace(SkillPlaceKind.Unit, unitId: h.TargetId, fromId: h.CasterId, hits: (short)h.Hits);
            for (int i = 0; i < moments.Length; i++)
            {
                StartHitRoles(h.SkillId, h.Level, target, moments[i], now, SkillPartFilter.NoHits, firstHit: i == 0);
                AddHit(new SkillEvent(SkillEventKind.Hit, moments[i], h.CasterId, h.TargetId, 0, h.SkillId, h.Level, motionMs: h.AttackMt,
                                      damage: h.Damage, hits: (short)h.Hits, hitIndex: (short)i));
            }
            _moments.Forget(h.Align);
        }

        /// <summary>O efeito por golpe do lançador, a cada pacote de dano (FR-10); a skill da exceção toca o que a regra manda, ou nada.</summary>
        void PerBlowEffect(int skillId, in SkillPlace place, uint now)
        {
            if (_db == null || _db.GetSkillEffects(skillId, out _) == SkillEffectAnswer.Missing) return;
            var rule = _db.PerBlow;
            int effect = rule.DefaultEffect;
            var except = rule.ExceptSkills;
            if (except != null)
            {
                for (int i = 0; i < except.Length; i++)
                {
                    if (except[i] != skillId) continue;
                    effect = rule.ExceptEffects != null && i < rule.ExceptEffects.Length ? rule.ExceptEffects[i] : -1;
                    break;
                }
            }
            if (effect >= 0) _moments.StartEffect(effect, place, now);
        }

        /// <summary>
        /// Uma skill sem dano (FR-8): movimento e efeitos; o resultado 1 confirma o uso. Só uma skill com a flag <c>HealAmount</c>
        /// (SPEC-0014) mostra o número de cura: nela o campo <c>level</c> do pacote é a quantidade curada (D16, R3).
        /// </summary>
        internal void OnNoDamage(in SKILL_NO_DAMAGE p, uint now)
        {
            if (_model == null || p.Result != 1) return;
            var m = MotionOf(p.SourceId, p.SkillId);
            int level = p.Level;
            BeginUse(p.SourceId, p.TargetId, p.SkillId, level, now, now, 0, m.Use, damage: false);
            StartUseMotion(p.SourceId, m, now, 0);
            ArmStanceLevel(p.SourceId, p.SkillId, level);
            uint on = p.TargetId != 0 ? p.TargetId : p.SourceId;
            StartRoles(p.SkillId, level, SkillEffectRole.Success, new SkillPlace(SkillPlaceKind.Unit, unitId: on, fromId: p.SourceId), now);
            if (_db != null && _db.TryGetSkill(p.SkillId, out var record) && (record.Flags & SkillFlags.HealAmount) != 0)
                _combat?.AddHeal(on, level, now);
        }

        // O 0x09CB da postura traz o nível: armada AutoCounterMsPerLevel × nível desde o SKILL_CAST (D37).
        void ArmStanceLevel(uint casterId, int skillId, int level)
        {
            if (!_model.TryGetSlot(casterId, out int slot) || slot >= _slots) return;
            ref var stance = ref _stance[slot];
            if (!stance.Set || stance.CasterId != casterId || stance.SkillId != skillId) return;
            stance.Level = level;
            int ms = AutoCounterMsPerLevel * Mathf.Max(0, level);
            if (ms > 0) stance.Until = unchecked(stance.Starts + (uint)ms);
        }

        internal void OnGround(in SKILL_GROUND p, uint now)
        {
            if (_model == null) return;
            var m = MotionOf(p.SourceId, p.SkillId);
            int level = p.Level;
            // Só GroundUsed (e CastEnd antes): uma skill de chão não tem Used (FR-13).
            EndCastById(p.SourceId, now, cancelled: false);
            Raise(new SkillEvent(SkillEventKind.GroundUsed, now, p.SourceId, 0, 0, p.SkillId, level, x: p.X, y: p.Y, motionUsed: m.Use));
            AddUseNameLabel(p.SourceId, p.SkillId, now);
            StartUseMotion(p.SourceId, m, now, 0);
            StartRoles(p.SkillId, level, SkillEffectRole.Caster, OnCaster(p.SourceId, 0, 1), now);
            StartRoles(p.SkillId, level, SkillEffectRole.Ground, new SkillPlace(SkillPlaceKind.Cell, fromId: p.SourceId, x: p.X, y: p.Y), now);
        }

        /// <summary>
        /// Uma unidade de chão chega, é atualizada ou sai (FR-11): visível com efeito do tipo toca o efeito no modo de unidade na célula
        /// (D34: a parte com duração recomeça, a `Once` toca uma vez, as outras em laço); sem efeito
        /// fica o marcador da vista; escondida ou removida termina o efeito. Anuncia <c>UnitAppeared</c> uma vez e <c>UnitRemoved</c>.
        /// </summary>
        internal void OnUnit(int index, bool appeared, in SkillUnit u, uint now)
        {
            bool known = _unitGroup.TryGetValue(u.Id, out int oldGroup);
            if (known && oldGroup >= 0) _moments.EndGroup(oldGroup);
            if (appeared && u.Visible)
            {
                int group = -1;
                // O tipo sem desenho (GroundUnitHidden, D35) dá -1: nada toca, e o marcador da vista também o pula.
                int effect = _db != null ? _db.GroundUnitEffect(u.UnitType) : -1;
                if (effect >= 0)
                {
                    group = _moments.BeginGroup();
                    if (group >= 0) _moments.StartEffect(effect, new SkillPlace(SkillPlaceKind.Cell, fromId: u.CreatorId, x: u.X, y: u.Y), now, group, unit: true);
                }
                _unitGroup[u.Id] = group;
                if (!known)
                    Raise(new SkillEvent(SkillEventKind.UnitAppeared, now, u.CreatorId, 0, u.Id, 0, u.Level, unitType: u.UnitType, x: u.X, y: u.Y));
                return;
            }
            if (!known) return;
            _unitGroup.Remove(u.Id);
            Raise(new SkillEvent(SkillEventKind.UnitRemoved, now, u.CreatorId, 0, u.Id, 0, u.Level, unitType: u.UnitType, x: u.X, y: u.Y));
        }

        /// <summary>
        /// A skill do próprio personagem foi recusada (FR-9): o cast acaba cancelado, o gancho avisa e o texto da tabela de recusas
        /// (ou o genérico) aparece sobre o personagem (D17). A linha info é de <see cref="OwnSkillUse"/>. A skill 1 é a recusa de
        /// emote, sentar ou sala (SPEC-0022 FR-15): só o gancho avisa.
        /// </summary>
        internal void OnRefused(in SKILL_REFUSED p, uint now)
        {
            uint own = _model != null ? _model.OwnId : 0;
            bool basic = p.SkillId == BasicSkill;
            if (!basic && own != 0 && _model.TryGetSlot(own, out int slot)) EndCast(slot, now, cancelled: true, ownLog: false);
            Raise(new SkillEvent(SkillEventKind.Refused, now, own, 0, 0, p.SkillId, cause: p.Cause, btype: p.BType));
            if (!basic && own != 0 && ShowRefusalLabel) AddLabel(own, RefusalText(p.Cause), now, NameLabelMs);
        }

        /// <summary>O texto da recusa na tabela do catálogo, ou o genérico.</summary>
        internal string RefusalText(int cause)
        {
            if (_refusalText.TryGetValue(cause, out string text)) return text;
            if (_db != null && _db.TryGetRefusal(cause, out var message)) text = _db.Text(message);
            if (string.IsNullOrEmpty(text)) text = $"skill failed (cause {cause})";
            _refusalText[cause] = text;
            return text;
        }

        // ---- pulo rápido (S13, FR-8) ----

        void Arm(uint id, uint now, int ms)
        {
            int window = _settings != null ? _settings.FastMoveWindowMs : 1000;
            int at = -1;
            for (int i = 0; i < _armedCount; i++)
                if (_armed[i].Id == id) { at = i; break; }
            if (at < 0)
            {
                if (_armedCount == _armed.Length)
                {
                    Array.Copy(_armed, 1, _armed, 0, _armedCount - 1);
                    _armedCount--;
                }
                at = _armedCount++;
            }
            _armed[at] = new FastArm { Id = id, Until = unchecked(now + (uint)window), Ms = ms };
        }

        /// <summary>
        /// Um <c>UNIT_SNAP</c> ou <c>UNIT_SLIDE</c> de <paramref name="id"/>: de um lançador de pulo rápido dentro da janela, vira
        /// deslize pelo tempo do uso (verdadeiro, o modelo já foi movido); senão é um pulo (knock-back), tratado por quem chama.
        /// </summary>
        internal bool OnPositionJump(uint id, int x, int y, uint now)
        {
            if (_model == null) return false;
            for (int i = 0; i < _armedCount; i++)
            {
                if (_armed[i].Id != id) continue;
                var a = _armed[i];
                Array.Copy(_armed, i + 1, _armed, i, _armedCount - i - 1);
                _armedCount--;
                if ((int)(now - a.Until) > 0) return false;
                _model.Glide(id, x, y, now, a.Ms);
                return true;
            }
            return false;
        }

        // ---- acertos (FR-13) ----

        void AddHit(in SkillEvent e)
        {
            if (_hitCount == _hits.Length)
            {
                if (!_hitsWarned) { _hitsWarned = true; Debug.LogWarning("[Skills] the pending hits are full; the oldest is dropped"); }
                Array.Copy(_hits, 1, _hits, 0, _hitCount - 1);
                _hitCount--;
            }
            _hits[_hitCount++] = e;
        }

        // Anuncia os acertos que chegaram, na ordem em que foram pedidos.
        void FireHits(uint now)
        {
            if (_hitCount < _hits.Length) _hitsWarned = false;
            int n = _hitCount, w = 0;
            for (int r = 0; r < n; r++)
            {
                if (!Reached(now, _hits[r].At))
                {
                    if (w != r) _hits[w] = _hits[r];
                    w++;
                    continue;
                }
                var e = _hits[r];
                Raise(in e);
            }
            if (_hitCount > n) // um ouvinte pediu mais acertos durante o anúncio
            {
                Array.Copy(_hits, n, _hits, w, _hitCount - n);
                w += _hitCount - n;
            }
            for (int i = w; i < _hitCount; i++) _hits[i] = default;
            _hitCount = w;
        }

        /// <summary>Esquece tudo sem anunciar (troca de mapa): efeitos, casts, rótulos.</summary>
        public void Clear()
        {
            _moments.Clear();
            Array.Clear(_cast, 0, _cast.Length);
            Array.Clear(_castNamed, 0, _castNamed.Length);
            Array.Clear(_stance, 0, _stance.Length);
            for (int i = 0; i < _group.Length; i++) _group[i] = -1;
            _pendingCount = 0;
            Array.Clear(_labels, 0, _labelCount);
            _labelCount = 0;
            Array.Clear(_hits, 0, _hitCount);
            _hitCount = 0;
            Array.Clear(_used, 0, _used.Length);
            _usedNext = 0;
            _armedCount = 0;
            _heldCount = 0; // os golpes e os registros deles saem com a CombatTimeline e os SkillMoments
            _unitGroup.Clear();
        }
    }
}

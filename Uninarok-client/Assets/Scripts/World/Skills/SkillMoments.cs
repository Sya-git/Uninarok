using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.SkillData;

namespace Uninarok.World
{
    // Efeitos e sons dos momentos de uma skill (SPEC-0015 FR-10, FR-11, FR-15; PLAN-0015 4.6). Arrays fixos; nada de List,
    // closure ou string em Advance. Thread principal.

    public enum SkillPlaceKind : byte { Unit, Cell, Travel, Point }

    /// <summary>Onde um efeito toca: numa unidade, numa célula, ou viajando de uma unidade a outra (PLAN-0015 4.6).</summary>
    public readonly struct SkillPlace
    {
        public readonly SkillPlaceKind Kind;
        public readonly uint UnitId, FromId, Launches, Arrives;
        public readonly short X, Y;
        /// <summary>Golpes do resultado do servidor (FR-16); menor que 1 vale 1.</summary>
        public readonly short Hits;
        /// <summary>Diferente de 0: o id de alinhamento do resultado retido (só vale para partes que usam golpes).</summary>
        public readonly int Align;
        /// <summary>Só para <see cref="SkillPlaceKind.Point"/>: o ponto no mundo (Unity) onde o efeito toca (D36).</summary>
        public readonly Vector3 Position;

        /// <summary>Um ponto do mundo com a altura dele (efeitos do RSW, PLAN-0006 4.16, D36); sem unidade nem célula.</summary>
        public static SkillPlace Point(Vector3 position) => new SkillPlace(position);

        SkillPlace(Vector3 position)
        {
            Kind = SkillPlaceKind.Point; UnitId = 0; FromId = 0; Launches = 0; Arrives = 0; X = 0; Y = 0;
            Hits = 1; Align = 0; Position = position;
        }

        public SkillPlace(SkillPlaceKind kind, uint unitId = 0, uint fromId = 0, uint launches = 0, uint arrives = 0, short x = 0, short y = 0,
                          short hits = 1, int align = 0)
        {
            Kind = kind; UnitId = unitId; FromId = fromId; Launches = launches; Arrives = arrives; X = x; Y = y;
            Hits = hits > 1 ? hits : (short)1; Align = align; Position = default;
        }
    }

    /// <summary>O jogador de efeitos visto pelos momentos (SPEC-0012 por trás); devolve um token que <see cref="Stop"/> aceita (negativo: não começou).</summary>
    public interface ISkillEffects
    {
        int Start(string asset, in SkillPlace place, in EffectPart part, bool loop);
        void Stop(int token);
        /// <summary>Põe o efeito na idade <paramref name="seconds"/> (um efeito que já vinha tocando).</summary>
        void Seek(int token, float seconds);
        /// <summary>O efeito tem um objeto por golpe (FR-16); responde sem carregar o asset.</summary>
        bool UsesHits(string asset);
        /// <summary>Segundos de efeito, desde o <see cref="Start"/>, em que o objeto do golpe <paramref name="hit"/> (base 0) chega.</summary>
        bool TryGetHitTime(int token, int hit, out float seconds);
    }

    /// <summary>Quais partes de um efeito começam (FR-16): todas, só as que usam golpes ou só as outras.</summary>
    public enum SkillPartFilter : byte { All, HitsOnly, NoHits }

    /// <summary>A resposta sobre os momentos de chegada de um resultado retido (FR-16).</summary>
    public enum SkillHitTimes : byte { Waiting, Ready, Failed }

    /// <summary>O palco: onde estão as unidades e as células.</summary>
    public interface ISkillStage
    {
        bool TryUnit(uint id, out Transform unit);
        bool TryUnitPosition(uint id, out Vector3 p);
        Vector3 Cell(int x, int y);
    }

    /// <summary>
    /// Agenda as partes dos efeitos pelo relógio do servidor. Uma parte espera (<c>Pending</c>) até o seu momento, começa no
    /// <see cref="ISkillEffects"/> e, se for laço, fica <c>Active</c> até o grupo acabar ou a duração passar. O som é de uma
    /// vez só, na primeira cópia, e nunca é parado por <see cref="EndGroup"/>.
    /// </summary>
    public sealed class SkillMoments
    {
        struct Pending
        {
            public uint Due;
            public int Group;
            public bool Loop;
            /// <summary>Modo de unidade (D34): a cópia fica em <c>Active</c> até a sua duração ou o <see cref="EndGroup"/>.</summary>
            public bool Track;
            /// <summary>Diferente de 0: o período de recomeço do modo de unidade, em ms; <c>CycleDue</c> é o início do ciclo atual.</summary>
            public uint Period, CycleDue;
            /// <summary>O ciclo já recomeçou ao menos uma vez: o som não se repete.</summary>
            public bool Restarted;
            /// <summary>Parte pedida como já tocando: uma cópia atrasada começa na idade que teria.</summary>
            public bool Warm;
            public byte Copy, Copies;
            /// <summary>O alinhamento que a parte ainda pode registrar; 0 depois de <see cref="Forget"/>.</summary>
            public int Align;
            public EffectPart Part;
            public SkillPlace Place;
        }

        struct Active
        {
            public int Token, Group;
            public bool HasEnd;
            public uint EndsAt;
        }

        /// <summary>A parte que dá os momentos de chegada de um resultado retido (FR-16); token negativo: não começou.</summary>
        struct HitRecord
        {
            public int Align, Token;
            public uint StartedAt;
            public short Hits;
        }

        const int HitRecords = 512;
        // Um tick da referência (16 ms): o período de recomeço mínimo do modo de unidade (D34).
        const int MinRestartMs = 16;
        const int GroupSlotBits = 16, GroupSlotMask = (1 << GroupSlotBits) - 1, GroupGenMask = 0x7FFF;

        readonly SkillSettings _settings;
        readonly Pending[] _pending;
        readonly Active[] _active;
        readonly int[] _groupGen;
        readonly bool[] _groupAlive;
        readonly int[] _groupFree;
        readonly HashSet<int> _missing = new HashSet<int>();
        readonly HitRecord[] _hits = new HitRecord[HitRecords];
        // Os alinhamentos que não couberam no registro (respondem Failed); cheio, o mais antigo sai.
        readonly int[] _hitsDropped = new int[HitRecords];
        int _hitCount, _droppedNext;
        int _pendingCount, _activeCount, _freeCount;
        bool _pendingWarned, _activeWarned, _groupsWarned;

        SkillDatabase _db;
        ISkillEffects _effects;
        ISkillStage _stage;
        ISoundCentre _sounds;
        SoundCategory _category;

        public SkillMoments(SkillSettings s, int pendingParts = 4096, int activeParts = 2048, int groups = 1024)
        {
            _settings = s;
            _pending = new Pending[Mathf.Max(1, pendingParts)];
            _active = new Active[Mathf.Max(1, activeParts)];
            int g = Mathf.Clamp(groups, 1, GroupSlotMask);
            _groupGen = new int[g];
            _groupAlive = new bool[g];
            _groupFree = new int[g];
            ResetGroups();
        }

        /// <summary><c>/effect</c> (SPEC-0022 FR-19): desligado, nenhum efeito é pedido, o som segue e o tempo dos golpes responde <see cref="SkillHitTimes.Failed"/>.</summary>
        public bool EffectsEnabled { get; set; } = true;

        public void Use(SkillDatabase db, ISkillEffects effects, ISkillStage stage, ISoundCentre sounds, SoundCategory category)
        {
            _db = db; _effects = effects; _stage = stage; _sounds = sounds; _category = category;
        }

        void ResetGroups()
        {
            _freeCount = 0;
            for (int i = _groupFree.Length - 1; i >= 0; i--)
            {
                _groupAlive[i] = false;
                _groupFree[_freeCount++] = i;
            }
        }

        /// <summary>Abre um grupo; -1 se não há mais (um aviso), e então os efeitos ficam sem grupo.</summary>
        public int BeginGroup()
        {
            if (_freeCount == 0)
            {
                if (!_groupsWarned) { _groupsWarned = true; Debug.LogWarning("[Skills] no free effect groups; the new group is dropped"); }
                return -1;
            }
            int slot = _groupFree[--_freeCount];
            _groupAlive[slot] = true;
            return (_groupGen[slot] << GroupSlotBits) | slot;
        }

        bool IsAlive(int group)
        {
            if (group < 0) return false;
            int slot = group & GroupSlotMask;
            return slot < _groupAlive.Length && _groupAlive[slot] && _groupGen[slot] == (group >> GroupSlotBits);
        }

        /// <summary>Pede o efeito para o momento <paramref name="startsAt"/> (relógio do servidor), com todas as suas partes.</summary>
        /// <remarks>
        /// <paramref name="unit"/> é o modo de unidade de chão (FR-11, D34), no lugar de <paramref name="loop"/>: a parte com
        /// <c>DurationMs</c> toca uma vez e recomeça a cada <c>DurationMs − UnitRestartLeadMs</c> (no mínimo um tick), cada cópia
        /// acabando na sua duração; a parte <c>Once</c> toca uma vez, sem recomeço; as demais em laço. O <see cref="EndGroup"/> para
        /// tudo, cópias em curso incluídas.
        /// </remarks>
        public void StartEffect(int effectId, in SkillPlace place, uint startsAt, int group = -1, bool loop = false,
                                SkillPartFilter filter = SkillPartFilter.All, bool unit = false, bool warm = false)
        {
            if (_db == null || _effects == null) return;
            if (group >= 0 && !IsAlive(group)) return; // o grupo já acabou
            if (!_db.TryGetEffect(effectId, out var entry))
            {
                if (_missing.Add(effectId)) Debug.Log($"[Skills] effect {effectId} is not in the effect table; nothing is played");
                return;
            }
            var parts = _db.Parts(entry);
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts.Array[parts.Offset + i];
                if (filter != SkillPartFilter.All && PartUsesHits(in part) != (filter == SkillPartFilter.HitsOnly)) continue;
                if (_pendingCount == _pending.Length)
                {
                    if (!_pendingWarned)
                    {
                        _pendingWarned = true;
                        Debug.LogWarning("[Skills] the pending effect parts are full; the newest are dropped");
                    }
                    return;
                }
                // Laço só quando quem chama pede, ou a parte é laço e alguém o termina (grupo ou duração).
                bool looping = loop || (part.Loop && (group >= 0 || part.DurationMs > 0));
                uint period = 0;
                if (unit)
                {
                    looping = !part.Once && part.DurationMs <= 0;
                    if (!part.Once && part.DurationMs > 0)
                        period = (uint)Mathf.Max(MinRestartMs, part.DurationMs - (_settings != null ? _settings.UnitRestartLeadMs : 0));
                }
                ref var p = ref _pending[_pendingCount++];
                p.Due = startsAt + (uint)Mathf.Max(0, part.DelayMs);
                // Já vinha tocando: as cópias começam no passado e a primeira fica (cópias − 1) × intervalo mais velha.
                p.Warm = warm;
                if (warm && part.Duplicates > 1) p.Due -= (uint)((part.Duplicates - 1) * Mathf.Max(1, part.DuplicateIntervalMs));
                p.CycleDue = p.Due;
                p.Period = period;
                p.Track = unit;
                p.Restarted = false;
                p.Group = group;
                p.Loop = looping;
                p.Copy = 0;
                p.Copies = part.Duplicates > 1 ? part.Duplicates : (byte)1;
                p.Part = part;
                p.Place = place;
                p.Align = place.Align;
            }
        }

        /// <summary>Alguma parte do efeito usa golpes (FR-16).</summary>
        public bool UsesHits(int effectId)
        {
            if (_db == null || _effects == null || !_db.TryGetEffect(effectId, out var entry)) return false;
            var parts = _db.Parts(entry);
            for (int i = 0; i < parts.Count; i++)
                if (PartUsesHits(in parts.Array[parts.Offset + i])) return true;
            return false;
        }

        // Uma parte de som não tem asset de efeito (R16).
        bool PartUsesHits(in EffectPart part) => part.Kind != EffectPartKind.Sound && _effects != null && _effects.UsesHits(part.Asset);

        /// <summary>Os momentos (relógio do servidor) de chegada dos objetos do resultado <paramref name="align"/> (FR-16).</summary>
        /// <remarks>Um golpe sem tempo próprio fica com 0 em <paramref name="into"/> (D26).</remarks>
        public SkillHitTimes HitTimes(int align, Span<uint> into)
        {
            if (align == 0) return SkillHitTimes.Waiting;
            int i = FindRecord(align);
            if (i < 0) return Array.IndexOf(_hitsDropped, align) >= 0 ? SkillHitTimes.Failed : SkillHitTimes.Waiting;
            ref var record = ref _hits[i];
            if (record.Token < 0) return SkillHitTimes.Failed;
            if (!_effects.TryGetHitTime(record.Token, 0, out float seconds)) return SkillHitTimes.Waiting;
            for (int hit = 0; hit < into.Length; hit++)
            {
                bool known = hit == 0 || (hit < record.Hits && _effects.TryGetHitTime(record.Token, hit, out seconds));
                into[hit] = known ? record.StartedAt + (uint)Mathf.Max(0, Mathf.RoundToInt(seconds * 1000f)) : 0u;
            }
            return SkillHitTimes.Ready;
        }

        /// <summary>Esquece o registro do resultado <paramref name="align"/> (FR-16).</summary>
        public void Forget(int align)
        {
            if (align == 0) return;
            int i = FindRecord(align);
            if (i >= 0) _hits[i] = _hits[--_hitCount];
            int dropped = Array.IndexOf(_hitsDropped, align);
            if (dropped >= 0) _hitsDropped[dropped] = 0;
            // Uma parte que ainda não começou não pode registrar depois: ninguém liberaria o registro.
            for (int p = 0; p < _pendingCount; p++)
                if (_pending[p].Align == align) _pending[p].Align = 0;
        }

        int FindRecord(int align)
        {
            for (int i = 0; i < _hitCount; i++)
                if (_hits[i].Align == align) return i;
            return -1;
        }

        // Vale a primeira parte registrada do resultado.
        void Record(in Pending p, int token, uint now)
        {
            if (FindRecord(p.Align) >= 0 || Array.IndexOf(_hitsDropped, p.Align) >= 0) return;
            if (_hitCount == _hits.Length)
            {
                _hitsDropped[_droppedNext] = p.Align;
                _droppedNext = (_droppedNext + 1) % _hitsDropped.Length;
                return;
            }
            _hits[_hitCount++] = new HitRecord { Align = p.Align, Token = token, StartedAt = now, Hits = p.Place.Hits };
        }

        /// <summary>Acaba o grupo: cancela as partes que não começaram e para os laços; os sons seguem.</summary>
        public void EndGroup(int group)
        {
            if (!IsAlive(group)) return;
            int w = 0;
            for (int r = 0; r < _pendingCount; r++)
            {
                if (_pending[r].Group == group) continue;
                if (w != r) _pending[w] = _pending[r];
                w++;
            }
            _pendingCount = w;
            for (int i = _activeCount - 1; i >= 0; i--)
                if (_active[i].Group == group) StopActive(i);
            int slot = group & GroupSlotMask;
            _groupAlive[slot] = false;
            _groupGen[slot] = (_groupGen[slot] + 1) & GroupGenMask;
            _groupFree[_freeCount++] = slot;
        }

        void StopActive(int i)
        {
            _effects.Stop(_active[i].Token);
            _active[i] = _active[--_activeCount];
        }

        static bool Reached(uint now, uint due) => (int)(now - due) >= 0;

        public void Advance(uint now)
        {
            if (_effects == null) return;
            if (_pendingCount < _pending.Length) _pendingWarned = false;
            if (_activeCount < _active.Length) _activeWarned = false;

            for (int i = _activeCount - 1; i >= 0; i--)
                if (_active[i].HasEnd && Reached(now, _active[i].EndsAt)) StopActive(i);

            int w = 0, n = _pendingCount;
            for (int r = 0; r < n; r++)
            {
                if (!Reached(now, _pending[r].Due))
                {
                    if (w != r) _pending[w] = _pending[r];
                    w++;
                    continue;
                }
                ref var p = ref _pending[r];
                bool more = true;
                while (more && Reached(now, p.Due))
                {
                    StartCopy(ref p, now);
                    p.Copy++;
                    if (p.Copy < p.Copies) p.Due += (uint)Mathf.Max(1, p.Part.DuplicateIntervalMs);
                    else if (p.Period > 0)
                    {
                        // Recomeço do modo de unidade (D34): um ciclo por Advance; atrasado demais, o ciclo perdido é pulado.
                        p.CycleDue += p.Period;
                        if (Reached(now, p.CycleDue + p.Period)) p.CycleDue = now;
                        p.Due = p.CycleDue;
                        p.Copy = 0;
                        p.Restarted = true;
                        break;
                    }
                    else more = false;
                }
                if (more)
                {
                    if (w != r) _pending[w] = _pending[r];
                    w++;
                }
            }
            _pendingCount = w;
        }

        void StartCopy(ref Pending p, uint now)
        {
            bool sound = p.Part.Kind == EffectPartKind.Sound; // só o cue: o efeito nunca é pedido (R16)
            bool tracked = p.Loop || p.Track;
            if (!sound && tracked && _activeCount == _active.Length)
            {
                if (!_activeWarned) { _activeWarned = true; Debug.LogWarning("[Skills] the active looping effects are full; the newest is dropped"); }
                return;
            }
            int late = p.Warm ? Mathf.Max(0, (int)(now - p.Due)) : 0;
            bool over = late > 0 && p.Part.DurationMs > 0 && late >= p.Part.DurationMs;
            int token = sound || over || !EffectsEnabled ? -1 : _effects.Start(p.Part.Asset, p.Place, p.Part, p.Loop);
            if (late > 0 && token >= 0) _effects.Seek(token, late * 0.001f);
            if (p.Copy == 0 && p.Align != 0 && PartUsesHits(in p.Part)) Record(in p, token, now);
            if (p.Copy == 0 && !p.Restarted && p.Part.Cue != null && _sounds != null) PlaySound(in p);
            if (tracked && token >= 0)
            {
                ref var a = ref _active[_activeCount++];
                a.Token = token;
                a.Group = p.Group;
                a.HasEnd = p.Part.DurationMs > 0;
                a.EndsAt = now + (uint)Mathf.Max(0, p.Part.DurationMs - late);
            }
        }

        void PlaySound(in Pending p)
        {
            var category = _category != null ? _category : (_settings != null ? _settings.EffectsCategory : null);
            var cue = p.Part.Cue;
            switch (p.Place.Kind)
            {
                case SkillPlaceKind.Cell:
                    _sounds.PlayAt(cue, _stage.Cell(p.Place.X, p.Place.Y), category);
                    break;
                case SkillPlaceKind.Point:
                    _sounds.PlayAt(cue, p.Place.Position, category);
                    break;
                case SkillPlaceKind.Travel:
                    if (_stage.TryUnitPosition(p.Place.FromId, out var from)) _sounds.PlayAt(cue, from, category);
                    break;
                default:
                    if (p.Part.Attached && _stage.TryUnit(p.Place.UnitId, out var unit)) _sounds.PlayOn(cue, unit, category);
                    else if (_stage.TryUnitPosition(p.Place.UnitId, out var at)) _sounds.PlayAt(cue, at, category);
                    break;
            }
        }

        /// <summary>Para todos os laços e esquece tudo o que esperava (troca de mapa).</summary>
        public void Clear()
        {
            while (_activeCount > 0) StopActive(_activeCount - 1);
            _pendingCount = 0;
            _hitCount = _droppedNext = 0;
            Array.Clear(_hitsDropped, 0, _hitsDropped.Length);
            for (int i = 0; i < _groupGen.Length; i++) _groupGen[i] = (_groupGen[i] + 1) & GroupGenMask;
            ResetGroups();
            _pendingWarned = _activeWarned = _groupsWarned = false;
        }
    }
}

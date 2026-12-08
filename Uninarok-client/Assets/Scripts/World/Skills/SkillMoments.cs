using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.SkillData;

namespace Uninarok.World
{
    // Efeitos e sons dos momentos de uma skill (SPEC-0015 FR-10, FR-11, FR-15; PLAN-0015 4.6). Arrays fixos; nada de List,
    // closure ou string em Advance. Thread principal.

    public enum SkillPlaceKind : byte { Unit, Cell, Travel }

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

        public SkillPlace(SkillPlaceKind kind, uint unitId = 0, uint fromId = 0, uint launches = 0, uint arrives = 0, short x = 0, short y = 0,
                          short hits = 1, int align = 0)
        {
            Kind = kind; UnitId = unitId; FromId = fromId; Launches = launches; Arrives = arrives; X = x; Y = y;
            Hits = hits > 1 ? hits : (short)1; Align = align;
        }
    }

    /// <summary>O jogador de efeitos visto pelos momentos (SPEC-0012 por trás); devolve um token que <see cref="Stop"/> aceita (negativo: não começou).</summary>
    public interface ISkillEffects
    {
        int Start(string asset, in SkillPlace place, in EffectPart part, bool loop);
        void Stop(int token);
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
            public byte Copy, Copies;
            public EffectPart Part;
            public SkillPlace Place;
        }

        struct Active
        {
            public int Token, Group;
            public bool HasEnd;
            public uint EndsAt;
        }

        const int GroupSlotBits = 16, GroupSlotMask = (1 << GroupSlotBits) - 1, GroupGenMask = 0x7FFF;

        readonly SkillSettings _settings;
        readonly Pending[] _pending;
        readonly Active[] _active;
        readonly int[] _groupGen;
        readonly bool[] _groupAlive;
        readonly int[] _groupFree;
        readonly HashSet<int> _missing = new HashSet<int>();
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
        public void StartEffect(int effectId, in SkillPlace place, uint startsAt, int group = -1, bool loop = false,
                                SkillPartFilter filter = SkillPartFilter.All)
        {
            if (filter != SkillPartFilter.All) throw new NotImplementedException(); // T8.3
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
                ref var p = ref _pending[_pendingCount++];
                p.Due = startsAt + (uint)Mathf.Max(0, part.DelayMs);
                p.Group = group;
                p.Loop = looping;
                p.Copy = 0;
                p.Copies = part.Duplicates > 1 ? part.Duplicates : (byte)1;
                p.Part = part;
                p.Place = place;
            }
        }

        /// <summary>Alguma parte do efeito usa golpes (FR-16).</summary>
        public bool UsesHits(int effectId) => throw new NotImplementedException(); // T8.3

        /// <summary>Os momentos (relógio do servidor) de chegada dos objetos do resultado <paramref name="align"/> (FR-16).</summary>
        public SkillHitTimes HitTimes(int align, Span<uint> into) => throw new NotImplementedException(); // T8.3

        /// <summary>Esquece o registro do resultado <paramref name="align"/> (FR-16).</summary>
        public void Forget(int align) => throw new NotImplementedException(); // T8.3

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
            if (p.Loop && _activeCount == _active.Length)
            {
                if (!_activeWarned) { _activeWarned = true; Debug.LogWarning("[Skills] the active looping effects are full; the newest is dropped"); }
                return;
            }
            int token = _effects.Start(p.Part.Asset, p.Place, p.Part, p.Loop);
            if (p.Copy == 0 && p.Part.Cue != null && _sounds != null) PlaySound(in p);
            if (p.Loop && token >= 0)
            {
                ref var a = ref _active[_activeCount++];
                a.Token = token;
                a.Group = p.Group;
                a.HasEnd = p.Part.DurationMs > 0;
                a.EndsAt = now + (uint)Mathf.Max(0, p.Part.DurationMs);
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
            for (int i = 0; i < _groupGen.Length; i++) _groupGen[i] = (_groupGen[i] + 1) & GroupGenMask;
            ResetGroups();
            _pendingWarned = _activeWarned = _groupsWarned = false;
        }
    }
}

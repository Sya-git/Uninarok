using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Effects;
using Uninarok.SkillData;

namespace Uninarok.World.View
{
    /// <summary>
    /// O jogador de efeitos de skills (SPEC-0015 FR-10, FR-15; PLAN-0015 4.6, D6): só a API da SPEC-0012 (<c>Play</c>, <c>PlayOn</c>,
    /// <c>Stop</c>). O trajeto e a fixação com altura usam carriers (transforms vazios em pool, criados no construtor) que o
    /// <see cref="Advance"/> move; o efeito toca com <c>PlayOn(carrier)</c>. A posição de um efeito só muda por <c>Play</c>,
    /// <c>PlayOn</c> e <c>Stop</c>.
    /// <para>Modo contexto (FR-16, PLAN-0015 4.11, D23): as partes <c>Procedural</c>, <c>Part</c>, <c>Ring</c>, <c>Spr</c> e <c>Shake</c>
    /// se posicionam pelos próprios dados; recebem âncora, outra ponta e golpes por <c>EffectContext</c>, sem carrier, sem lerp e sem
    /// <c>HeightOffset</c>. O slot do token continua, para <c>Stop</c> e <c>TryGetHitTime</c>.</para>
    /// Escala e direção não são aplicadas (R7 padrão: a SPEC-0012 não tem <c>SetPose</c>): cada asset que
    /// as tenha aparece uma vez em nível info (a parte não carrega o id do efeito, a chave é o asset). Pool cheio: descarta o mais
    /// novo com um aviso. Nada aloca em <see cref="Advance"/>. Thread principal.
    /// </summary>
    public sealed class SkillEffectPlayer : ISkillEffects, IDisposable
    {
        enum Mode : byte { Plain, Follow, Travel }

        struct Slot
        {
            public bool Used;
            public int Gen;
            public Mode Mode;
            public EffectHandle Handle;
            public uint FromId, ToId, Launches, Arrives;
            public float Height;
            public Vector3 From, To;
        }

        const int GenMask = 0x7FFF;

        readonly ISkillStage _stage;
        readonly Transform[] _carriers;
        readonly Slot[] _slots;
        readonly int[] _free;
        readonly HashSet<string> _poseNoted = new HashSet<string>();
        readonly HashSet<string> _heightNoted = new HashSet<string>();
        int _freeCount;
        bool _fullWarned;

        public SkillEffectPlayer(Transform root, ISkillStage stage, int carriers = 256)
        {
            _stage = stage ?? throw new ArgumentNullException(nameof(stage));
            int n = Mathf.Clamp(carriers, 1, 65535);
            _carriers = new Transform[n];
            _slots = new Slot[n];
            _free = new int[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Skill Carrier") { hideFlags = HideFlags.HideInHierarchy };
                if (root != null) go.transform.SetParent(root, false);
                _carriers[i] = go.transform;
                _free[i] = n - 1 - i;
            }
            _freeCount = n;
        }

        /// <summary>Efeitos em andamento.</summary>
        public int ActiveCount => _slots.Length - _freeCount;

        /// <summary>Carriers livres (testes).</summary>
        internal int FreeCarriers => _freeCount;

        /// <summary>O carrier de um token (testes); nulo se o token não vale mais.</summary>
        internal Transform CarrierOf(int token) => TryResolve(token, out int slot) ? _carriers[slot] : null;

        internal bool IsActive(int token) => TryResolve(token, out int slot) && EffectSystem.IsActive(_slots[slot].Handle);

        bool TryResolve(int token, out int slot)
        {
            slot = token & 0xFFFF;
            return token >= 0 && slot < _slots.Length && _slots[slot].Used && _slots[slot].Gen == (token >> 16);
        }

        public int Start(string asset, in SkillPlace place, in EffectPart part, bool loop)
        {
            if (string.IsNullOrEmpty(asset)) return -1;
            NotePose(asset, in part);
            if (_freeCount == 0)
            {
                if (!_fullWarned) { _fullWarned = true; Debug.LogWarning("[Skills] no free effect carriers; the newest effect is dropped"); }
                return -1;
            }
            int slot = _free[--_freeCount];
            ref var s = ref _slots[slot];
            var carrier = _carriers[slot];
            int gen = s.Gen;
            s = default;
            s.Gen = gen;
            s.Height = part.HeightOffset;
            var up = new Vector3(0f, part.HeightOffset, 0f);
            EffectHandle h;

            if (UsesContext(part.Kind)) h = PlayInContext(asset, in place, in part, loop);
            else switch (place.Kind)
            {
                case SkillPlaceKind.Cell:
                    h = EffectSystem.Play(asset, _stage.Cell(place.X, place.Y) + up, loop);
                    break;
                case SkillPlaceKind.Point:
                    h = EffectSystem.Play(asset, place.Position + up, loop);
                    break;
                case SkillPlaceKind.Travel:
                {
                    if (!_stage.TryUnitPosition(place.FromId, out var from)) { Give(slot); return -1; }
                    if (!_stage.TryUnitPosition(place.UnitId, out var to)) to = from;
                    s.Mode = Mode.Travel;
                    s.FromId = place.FromId; s.ToId = place.UnitId; s.Launches = place.Launches; s.Arrives = place.Arrives;
                    s.From = from; s.To = to;
                    carrier.position = from + up;
                    h = EffectSystem.PlayOn(asset, carrier, loop);
                    break;
                }
                default:
                {
                    if (!_stage.TryUnitPosition(place.UnitId, out var at)) { Give(slot); return -1; }
                    if (part.Attached && part.HeightOffset == 0f && _stage.TryUnit(place.UnitId, out var unit))
                        h = EffectSystem.PlayOn(asset, unit, loop);
                    else if (part.Attached)
                    {
                        s.Mode = Mode.Follow;
                        s.ToId = place.UnitId;
                        carrier.position = at + up;
                        h = EffectSystem.PlayOn(asset, carrier, loop);
                    }
                    else h = EffectSystem.Play(asset, at + up, loop);
                    break;
                }
            }

            if (!h.IsValid) { Give(slot); return -1; }
            s.Used = true;
            s.Handle = h;
            return (s.Gen << 16) | slot;
        }

        // O modo sai do tipo da parte, nunca da skill (D23).
        static bool UsesContext(EffectPartKind kind) =>
            kind == EffectPartKind.Procedural || kind == EffectPartKind.Part || kind == EffectPartKind.Ring ||
            kind == EffectPartKind.Spr || kind == EffectPartKind.Shake;

        EffectHandle PlayInContext(string asset, in SkillPlace place, in EffectPart part, bool loop)
        {
            if (part.HeightOffset != 0f && _heightNoted.Add(asset))
                Debug.Log($"[Skills] effect {asset}: height offset {part.HeightOffset} is not added (the effect places itself by its own data)");
            var anchor = place.Kind == SkillPlaceKind.Cell
                ? EffectEnd.At(_stage.Cell(place.X, place.Y))
                : place.Kind == SkillPlaceKind.Point
                    ? EffectEnd.At(place.Position)
                    : EffectEnd.Entity(place.UnitId);
            var other = place.FromId != 0 ? EffectEnd.Entity(place.FromId) : default;
            return EffectSystem.Play(asset, new EffectContext(anchor, other, place.Hits), loop);
        }

        void NotePose(string asset, in EffectPart part)
        {
            bool scaled = part.Scale != 0f && !Mathf.Approximately(part.Scale, 1f);
            if (!scaled && part.Direction == EffectDirection.None) return;
            if (_poseNoted.Add(asset))
                Debug.Log($"[Skills] effect {asset}: scale {part.Scale} and direction {part.Direction} are not applied (the effect system has no pose)");
        }

        void Give(int slot)
        {
            _slots[slot].Used = false;
            _slots[slot].Gen = (_slots[slot].Gen + 1) & GenMask;
            _free[_freeCount++] = slot;
        }

        public bool UsesHits(string asset) => EffectSystem.UsesHits(asset);

        public bool TryGetHitTime(int token, int hit, out float seconds)
        {
            seconds = 0f;
            return TryResolve(token, out int slot) && EffectSystem.TryGetHitTime(_slots[slot].Handle, hit, out seconds);
        }

        public void Seek(int token, float seconds)
        {
            if (TryResolve(token, out int slot)) EffectSystem.Seek(_slots[slot].Handle, seconds);
        }

        public void Stop(int token)
        {
            if (!TryResolve(token, out int slot)) return;
            EffectSystem.Stop(_slots[slot].Handle);
            Give(slot);
        }

        /// <summary>Move os carriers pelo relógio do servidor e devolve ao pool os efeitos que acabaram.</summary>
        public void Advance(uint now)
        {
            if (_freeCount > 0) _fullWarned = false;
            for (int i = 0; i < _slots.Length; i++)
            {
                ref var s = ref _slots[i];
                if (!s.Used) continue;
                if (!EffectSystem.IsActive(s.Handle)) { Give(i); continue; }
                if (s.Mode == Mode.Follow)
                {
                    if (_stage.TryUnitPosition(s.ToId, out var p)) _carriers[i].position = p + new Vector3(0f, s.Height, 0f);
                }
                else if (s.Mode == Mode.Travel)
                {
                    bool launched = (int)(now - s.Launches) >= 0;
                    if (!launched && _stage.TryUnitPosition(s.FromId, out var f)) s.From = f;
                    if (_stage.TryUnitPosition(s.ToId, out var t)) s.To = t;
                    float u = 1f;
                    if (!launched) u = 0f;
                    else if ((int)(now - s.Arrives) < 0)
                    {
                        float span = (int)(s.Arrives - s.Launches);
                        u = span > 0f ? Mathf.Clamp01((int)(now - s.Launches) / span) : 1f;
                    }
                    _carriers[i].position = Vector3.LerpUnclamped(s.From, s.To, u) + new Vector3(0f, s.Height, 0f);
                }
            }
        }

        public void Dispose()
        {
            for (int i = 0; i < _slots.Length; i++)
                if (_slots[i].Used) EffectSystem.Stop(_slots[i].Handle);
            for (int i = 0; i < _carriers.Length; i++)
                if (_carriers[i] != null) UnityEngine.Object.Destroy(_carriers[i].gameObject);
            Array.Clear(_slots, 0, _slots.Length);
            _freeCount = 0;
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using Uninarok.Networking.Packets.In.Map;
using Uninarok.SkillData;

namespace Uninarok.World
{
    /// <summary>
    /// As skills do personagem próprio, da sessão, mantidas entre mapas (SPEC-0015 FR-1, FR-9; PLAN-0015 4.2). O catálogo pode
    /// faltar (nulo): sem ele não há aviso por id nem Free Cast. Os vetores nascem no construtor e só crescem se o servidor der
    /// mais skills do que cabem; fora isso nada se aloca (FR-15). Thread principal.
    /// </summary>
    public sealed class OwnSkills
    {
        const string FreeCastIdName = "SA_FREECAST"; // D12
        const int InitialSkills = 128, InitialCooldowns = 32;

        SkillDatabase _db;
        OwnSkill[] _items = new OwnSkill[InitialSkills];
        int _count;
        int[] _cooldownIds = new int[InitialCooldowns];
        uint[] _cooldownUntil = new uint[InitialCooldowns];
        int _cooldowns;
        readonly HashSet<int> _warned = new HashSet<int>();

        internal OwnSkills(SkillDatabase db) => _db = db;

        /// <summary>O catálogo ligado por <see cref="Use"/>; nulo sem ele.</summary>
        internal SkillDatabase Database => _db;

        public int Count => _count;

        /// <summary>Verdadeiro desde o primeiro SKILL_LIST (o do <c>connect_new</c>, H2); falso depois de <c>Reset</c> (SPEC-0019 FR-4).</summary>
        public bool ListReceived { get; private set; }

        /// <summary>Muda a cada edição da lista, nunca por delays.</summary>
        public int Version { get; private set; }

        public ref readonly OwnSkill this[int i]
        {
            get
            {
                if ((uint)i >= (uint)_count) throw new ArgumentOutOfRangeException(nameof(i));
                return ref _items[i];
            }
        }

        public bool TryGet(int skillId, out OwnSkill s)
        {
            int i = IndexOf(skillId);
            if (i >= 0) { s = _items[i]; return true; }
            s = default;
            return false;
        }

        /// <summary>O tick do servidor em que acaba o delay pós-cast; 0: sem delay (D10).</summary>
        public uint DelayUntil { get; private set; }

        /// <summary>O tick em que acaba o cooldown da skill; falso se o servidor não deu um. Quem usa compara com o agora.</summary>
        public bool TryGetCooldown(int skillId, out uint until)
        {
            for (int i = 0; i < _cooldowns; i++)
                if (_cooldownIds[i] == skillId) { until = _cooldownUntil[i]; return true; }
            until = 0;
            return false;
        }

        /// <summary>Free Cast (<c>SA_FREECAST</c>) aprendida; sem catálogo, nunca (D12).</summary>
        public bool HasFreeCast { get; private set; }

        /// <summary>Liga o catálogo (depois de <c>UseSkills</c>); relê o que já foi dado.</summary>
        internal void Use(SkillDatabase db)
        {
            _db = db;
            for (int i = 0; i < _count; i++) WarnIfUnknown(_items[i].Id);
            Refresh();
        }

        // SKILL_LIST substitui a lista toda (o Hercules a corta em 8192 bytes: o resto vem em SKILL_ADD e SKILL_UPDATE).
        internal void Replace(in SKILL_LIST p)
        {
            var entries = p.Skills;
            int n = entries?.Length ?? 0;
            _count = 0;
            ListReceived = true;
            if (n > _items.Length) _items = new OwnSkill[Math.Max(n, _items.Length * 2)];
            for (int i = 0; i < n; i++)
            {
                ref readonly var e = ref entries[i];
                _items[_count++] = new OwnSkill(e.Id, e.Level, e.Sp, e.Range, e.Inf, e.UpFlag != 0);
                WarnIfUnknown(e.Id);
            }
            Refresh();
        }

        internal void Upsert(in OwnSkill s)
        {
            int i = IndexOf(s.Id);
            if (i >= 0) _items[i] = s;
            else
            {
                if (_count == _items.Length) Array.Resize(ref _items, _items.Length * 2);
                _items[_count++] = s;
                WarnIfUnknown(s.Id);
            }
            Refresh();
        }

        // O nível muda; o inf fica (o pacote não o traz). Uma skill desconhecida entra (sem inf: passiva até o servidor dar o inf).
        internal void SetLevel(in SKILL_LEVEL_UP p)
        {
            int i = IndexOf(p.Id);
            int inf = i >= 0 ? _items[i].Inf : 0;
            Upsert(new OwnSkill(p.Id, p.Level, p.Sp, p.Range, inf, p.UpFlag != 0));
        }

        internal void Remove(int skillId)
        {
            int i = IndexOf(skillId);
            if (i < 0) return;
            _count--;
            Array.Copy(_items, i + 1, _items, i, _count - i);
            _items[_count] = default;
            Refresh();
        }

        internal void SetDelay(uint until) => DelayUntil = until;

        internal void SetCooldown(int skillId, uint until)
        {
            for (int i = 0; i < _cooldowns; i++)
            {
                if (_cooldownIds[i] != skillId) continue;
                _cooldownUntil[i] = until;
                return;
            }
            if (_cooldowns == _cooldownIds.Length)
            {
                Array.Resize(ref _cooldownIds, _cooldowns * 2);
                Array.Resize(ref _cooldownUntil, _cooldowns * 2);
            }
            _cooldownIds[_cooldowns] = skillId;
            _cooldownUntil[_cooldowns++] = until;
        }

        /// <summary>Personagem novo ou login (S1): lista, delay e cooldowns somem. Os avisos por id recomeçam.</summary>
        internal void Reset()
        {
            Array.Clear(_items, 0, _count);
            _count = 0;
            _cooldowns = 0;
            DelayUntil = 0;
            ListReceived = false;
            _warned.Clear();
            Refresh();
        }

        int IndexOf(int skillId)
        {
            for (int i = 0; i < _count; i++)
                if (_items[i].Id == skillId) return i;
            return -1;
        }

        // A lista mudou: a versão sobe e o Free Cast é relido do catálogo.
        void Refresh()
        {
            Version++;
            bool free = false;
            if (_db != null)
            {
                for (int i = 0; i < _count && !free; i++)
                    free = _db.TryGetSkill(_items[i].Id, out var rec) && string.Equals(rec.IdName, FreeCastIdName, StringComparison.Ordinal);
            }
            HasFreeCast = free;
        }

        // FR-1: o id fora do catálogo aparece pelo id, com um único aviso por id (a única alocação fora da lista).
        void WarnIfUnknown(int skillId)
        {
            if (_db == null || _db.TryGetSkill(skillId, out _) || !_warned.Add(skillId)) return;
            Debug.LogWarning($"[Skills] skill {skillId} is not in the catalogue; it is shown by its id");
        }
    }
}

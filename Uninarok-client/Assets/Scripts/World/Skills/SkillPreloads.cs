using System.Collections.Generic;
using Uninarok.Audio;
using Uninarok.SkillData;

namespace Uninarok.World
{
    /// <summary>
    /// Pede à SPEC-0013 os sons dos efeitos das skills antes de precisarem deles (SPEC-0015 FR-12; PLAN-0015 4.7). O pedido
    /// próprio cobre as skills do personagem, o efeito por golpe e os efeitos de unidades de chão (D15); o início do cast de
    /// outra unidade pede só o que ainda falta, uma vez por skill por mapa. Tudo em <see cref="PreloadScope.Map"/>: a troca
    /// de mapa só faz este objeto esquecer os handles.
    /// </summary>
    public sealed class SkillPreloads
    {
        // Os tipos de unidade de chão do protocolo cabem num byte; o catálogo só se consulta por tipo.
        const int GroundUnitTypes = 256;

        readonly ISoundCentre _centre;
        readonly List<SoundCue> _list;
        readonly HashSet<SoundCue> _held;
        readonly HashSet<int> _requestedCasts = new HashSet<int>();
        SkillDatabase _db;
        PreloadHandle _own;
        int _version;
        bool _mapActive;

        public SkillPreloads(ISoundCentre centre, int capacity = 512)
        {
            _centre = centre;
            _list = new List<SoundCue>(capacity);
            _held = new HashSet<SoundCue>();
        }

        public void UseData(SkillDatabase db) => _db = db;

        public void OnMapBegun(OwnSkills own)
        {
            _mapActive = true;
            _own = default;
            _held.Clear();
            _requestedCasts.Clear();
            RequestOwn(own);
        }

        public void OnSkillsChanged(OwnSkills own)
        {
            if (!_mapActive || own == null || own.Version == _version) return;
            var old = _own;
            RequestOwn(own);
            if (old.IsValid) _centre.Release(old); // o novo já está pedido: o que os dois têm não descarrega
        }

        public void OnCastStart(int skillId)
        {
            if (!_mapActive || _db == null || !_requestedCasts.Add(skillId)) return;
            _list.Clear();
            AddSkillCues(skillId, _held, _list);
            if (_list.Count == 0) return;
            for (int i = 0; i < _list.Count; i++) _held.Add(_list[i]);
            _centre.Preload(_list, PreloadScope.Map); // o escopo do mapa o libera
        }

        /// <summary>A SPEC-0013 libera o escopo Map; aqui só se esquece.</summary>
        public void OnMapEnded()
        {
            _mapActive = false;
            _own = default;
            _held.Clear();
            _requestedCasts.Clear();
        }

        void RequestOwn(OwnSkills own)
        {
            _version = own != null ? own.Version : 0;
            _own = default;
            if (_db == null) return;
            _list.Clear();
            if (own != null)
                for (int i = 0; i < own.Count; i++) AddSkillCues(own[i].Id, null, _list);
            AddEffectCues(_db.PerBlow.DefaultEffect, null, _list);
            for (int type = 0; type < GroundUnitTypes; type++)
            {
                int effect = _db.GroundUnitEffect(type);
                if (effect >= 0) AddEffectCues(effect, null, _list);
            }
            if (_list.Count == 0) return;
            for (int i = 0; i < _list.Count; i++) _held.Add(_list[i]);
            _own = _centre.Preload(_list, PreloadScope.Map);
        }

        void AddSkillCues(int skillId, HashSet<SoundCue> skip, List<SoundCue> into)
        {
            if (_db.GetSkillEffects(skillId, out var row) != SkillEffectAnswer.Found) return;
            var refs = _db.Refs(row);
            for (int i = 0; i < refs.Count; i++)
                AddEffectCues(refs.Array[refs.Offset + i].EffectId, skip, into);
        }

        // skip (pode ser nulo): cues já mantidos, que não entram; a lista também não repete.
        void AddEffectCues(int effectId, HashSet<SoundCue> skip, List<SoundCue> into)
        {
            if (effectId < 0 || !_db.TryGetEffect(effectId, out var entry)) return;
            var parts = _db.Parts(entry);
            for (int i = 0; i < parts.Count; i++)
            {
                var cue = parts.Array[parts.Offset + i].Cue;
                if (cue == null || (skip != null && skip.Contains(cue)) || into.Contains(cue)) continue;
                into.Add(cue);
            }
        }
    }
}

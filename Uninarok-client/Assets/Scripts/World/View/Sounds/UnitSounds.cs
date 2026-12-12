using System;
using System.Collections.Generic;
using Uninarok.Audio;
using Uninarok.Sprites;
using Uninarok.Units;

namespace Uninarok.World.View
{
    /// <summary>
    /// Os sons das unidades (SPEC-0017 FR-1, FR-3, FR-5, FR-6; PLAN-0017 4.3): os eventos <c>.wav</c> das animações, o preload
    /// por mapa e os sons de acerto e de golpe de mão vazia. Só na thread principal; nada aloca depois do preload.
    /// </summary>
    public sealed class UnitSounds
    {
        readonly ISoundCentre _centre;
        readonly SoundCategory _category;
        readonly WeaponHitSounds _hits;
        // As animações já pedidas neste mapa; a lista de cues é reaproveitada entre pedidos (o centro a copia).
        readonly HashSet<SpriteAnimation> _preloaded = new HashSet<SpriteAnimation>();
        readonly List<SoundCue> _cues = new List<SoundCue>();

        public UnitSounds(ISoundCentre centre, SoundCategory category, WeaponHitSounds hits)
        {
            _centre = centre ?? throw new ArgumentNullException(nameof(centre));
            _category = category;
            _hits = hits;
        }

        /// <summary>Toca na unidade o som nomeado pelo quadro; <c>atk</c> e wav ausente ficam em silêncio.</summary>
        public void OnFrameEvent(UnitView view, string name)
        {
            if (TryResolveWav(name, out var cue)) _centre.PlayOn(cue, view.transform, _category);
        }

        /// <summary>Pede no escopo do mapa os sons das partes carregadas, uma vez por animação; ninguém espera a carga.</summary>
        public void Preload(UnitView view)
        {
            for (int i = 0; i < UnitParts.SlotCount; i++)
            {
                var animation = view.AnimationOf((PartSlot)i);
                if (animation == null || !_preloaded.Add(animation)) continue;
                var events = animation.Events;
                for (int e = 0; e < events.Length; e++)
                    if (TryResolveWav(events[e], out var cue)) _cues.Add(cue);
            }
            if (_cues.Count == 0) return;
            _centre.Preload(_cues, PreloadScope.Map);
            _cues.Clear();
        }

        /// <summary>Esquece o que foi pedido; a liberação é do <c>EndMapScope</c> do centro.</summary>
        public void ForgetPreloads() => _preloaded.Clear();

        /// <summary>O som de acerto da linha <paramref name="hit"/> da tabela, no alvo (FR-5).</summary>
        public void PlayHit(UnitView target, int hit)
        {
            if (_hits != null) Play(_hits.Of(hit), target);
        }

        /// <summary>O som do golpe de mão vazia, no atacante (FR-6).</summary>
        public void PlayBareSwing(UnitView attacker)
        {
            if (_hits != null) Play(_hits.BareSwing.Sound, attacker);
        }

        void Play(SoundCue cue, UnitView view)
        {
            if (cue != null && view != null) _centre.PlayOn(cue, view.transform, _category);
        }

        bool TryResolveWav(string name, out SoundCue cue)
        {
            cue = null;
            return name != null && name.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) && _centre.TryResolve(name, out cue);
        }
    }
}

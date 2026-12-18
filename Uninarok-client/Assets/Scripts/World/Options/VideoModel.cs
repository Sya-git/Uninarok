using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.World
{
    // SPEC-0024 FR-11, FR-13, plan 4.5: resolução e tela cheia com prazo de confirmação.
    // Lógica pura: o tempo entra por Tick (não escalado) e a tela por IScreenDriver.
    public sealed class VideoModel
    {
        readonly IScreenDriver _screen;
        readonly IVideoPrefs _prefs;
        readonly float _confirmSeconds;

        // O que está aplicado de fato (e que a janela compara com a escolha).
        int _appliedIndex;
        bool _appliedFullscreen;

        // A anterior, guardada no Apply para o Revert.
        Vector2Int _previousSize;
        bool _previousFullscreen;
        float _remaining;

        public VideoModel(IScreenDriver screen, IVideoPrefs prefs, float confirmSeconds = 15f)
        {
            _screen = screen;
            _prefs = prefs;
            _confirmSeconds = confirmSeconds;
            _appliedIndex = IndexOf(screen.Current);
            _appliedFullscreen = screen.Fullscreen;
            Selected = _appliedIndex;
            Fullscreen = _appliedFullscreen;
        }

        public IReadOnlyList<Vector2Int> Resolutions => _screen.Resolutions;
        public int Selected { get; private set; }
        public bool Fullscreen { get; private set; }
        public bool Dirty => Selected != _appliedIndex || Fullscreen != _appliedFullscreen;
        public bool Waiting { get; private set; }
        public float Remaining => Waiting ? _remaining : 0f;

        public void Select(int index)
        {
            if (index >= 0 && index < Resolutions.Count) Selected = index;
        }

        public void SetFullscreen(bool on) => Fullscreen = on;

        // Guarda a anterior (só na primeira aplicação enquanto espera), aplica e começa o prazo.
        public void Apply()
        {
            if (Selected < 0 || Selected >= Resolutions.Count) return;
            if (!Waiting)
            {
                _previousSize = _screen.Current;
                _previousFullscreen = _screen.Fullscreen;
            }
            _screen.Apply(Resolutions[Selected], Fullscreen);
            _appliedIndex = Selected;
            _appliedFullscreen = Fullscreen;
            Waiting = true;
            _remaining = _confirmSeconds;
        }

        // Grava nas prefs e encerra o prazo.
        public void Keep()
        {
            if (!Waiting) return;
            _prefs.Size = Resolutions[_appliedIndex];
            _prefs.Fullscreen = _appliedFullscreen;
            Waiting = false;
        }

        // Reaplica a anterior, sem gravar.
        public void Revert()
        {
            if (!Waiting) return;
            Waiting = false;
            _screen.Apply(_previousSize, _previousFullscreen);
            _appliedIndex = IndexOf(_previousSize);
            _appliedFullscreen = _previousFullscreen;
            Selected = _appliedIndex;
            Fullscreen = _appliedFullscreen;
        }

        // true quando o prazo acabou e reverteu.
        public bool Tick(float unscaledDeltaTime)
        {
            if (!Waiting) return false;
            _remaining -= unscaledDeltaTime;
            if (_remaining > 0f) return false;
            Revert();
            return true;
        }

        // Padrão: a maior resolução (a do monitor) em tela cheia, como escolha da janela (o Aplicar confirma).
        public void RestoreDefaults()
        {
            if (Resolutions.Count > 0) Selected = Resolutions.Count - 1;
            Fullscreen = true;
        }

        // No arranque: aplica as prefs, sem prazo.
        public void ApplySaved()
        {
            if (!_prefs.HasValue) return;
            _screen.Apply(_prefs.Size, _prefs.Fullscreen);
            _appliedIndex = IndexOf(_prefs.Size);
            _appliedFullscreen = _prefs.Fullscreen;
            Selected = _appliedIndex;
            Fullscreen = _appliedFullscreen;
            Waiting = false;
        }

        // Índice da resolução igual; se não houver, a mais próxima em área.
        int IndexOf(Vector2Int size)
        {
            var list = Resolutions;
            int best = 0;
            long bestDiff = long.MaxValue;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] == size) return i;
                long diff = System.Math.Abs((long)list[i].x * list[i].y - (long)size.x * size.y);
                if (diff < bestDiff) { bestDiff = diff; best = i; }
            }
            return best;
        }
    }
}

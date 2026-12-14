using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Uninarok.SkillData;
using Uninarok.UI;

namespace Uninarok.World.UI
{
    /// <summary>
    /// A janela de descrição de uma skill e a "Informação de Conjuração" (SPEC-0019 FR-10; PLAN-0019 4.10, D31, D33). Duas
    /// <see cref="UiWindow"/> da base, uma instância de cada, criadas e registradas no gerenciador na construção (o binder só a
    /// constrói na primeira abertura). Thread principal. Alocar ao abrir e ao trocar de skill é aceito (ação do jogador).
    /// </summary>
    public sealed class SkillDescriptionWindow : IDisposable
    {
        public const string WindowId = "skill.description", CastWindowId = "skill.cast";

        readonly UiWindowManager _windows;
        readonly SkillDescriptions _texts;
        readonly SkillDatabase _db;
        readonly Func<int, string> _names;

        readonly UiWindow _window;
        readonly Label _title;
        readonly Button _clock;
        readonly ScrollView _scroll;
        readonly List<Label> _lines = new List<Label>(32);

        readonly UiWindow _cast;
        readonly Label _castName;
        readonly VisualElement _castRows;
        readonly List<Label[]> _castCells = new List<Label[]>(16);

        UiWindow _owner;
        int _skillId;

        /// <param name="windows">gerenciador onde as duas janelas são registradas (o do <c>UiRoot</c>)</param>
        /// <param name="position">posição inicial da janela de descrição, em pixels de painel</param>
        /// <param name="castPosition">posição inicial da janela de conjuração</param>
        public SkillDescriptionWindow(UiWindowManager windows, UiSkin skin, StyleSheet style, SkillDescriptions texts, SkillDatabase db,
            Func<int, string> names, Vector2 position, Vector2 castPosition)
        {
            _windows = windows ?? throw new ArgumentNullException(nameof(windows));
            _texts = texts ?? new SkillDescriptions(null);
            _db = db;
            _names = names ?? throw new ArgumentNullException(nameof(names));

            _window = new UiWindow(WindowId, string.Empty, skin);
            _window.AddToClassList("skill-desc");
            if (style != null) _window.styleSheets.Add(style);
            _title = _window.Q<Label>("window-title");

            // Relógio na barra de título, antes do fechar (ao lado do minimizar, que aqui fica escondido).
            _clock = new Button(OpenCast) { name = "skill-desc-clock", text = "@", focusable = false };
            _clock.AddToClassList("ui-window__button");
            _clock.AddToClassList("skill-desc__clock");
            _window.Q("window-title-bar").Insert(1, _clock);

            _scroll = new ScrollView(ScrollViewMode.Vertical) { name = "skill-desc-scroll" };
            _scroll.AddToClassList("skill-desc__scroll");
            _scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _window.Content.Add(_scroll);
            _windows.Add(_window, position);

            _cast = new UiWindow(CastWindowId, "Informação de Conjuração", skin);
            _cast.AddToClassList("skill-cast");
            if (style != null) _cast.styleSheets.Add(style);
            _castName = new Label { name = "skill-cast-name" };
            _castName.AddToClassList("skill-cast__name");
            _cast.Content.Add(_castName);
            _castRows = new VisualElement { name = "skill-cast-rows" };
            _cast.Content.Add(_castRows);
            AddCastRow("Nv.", "Conjuração (Fixa, Variável)", "Espera (Pós, Recarga)").AddToClassList("skill-cast__header");
            _windows.Add(_cast, castPosition);

            _windows.Closed += OnClosed;
        }

        /// <summary>A skill mostrada; 0 com a janela nunca aberta.</summary>
        public int SkillId => _skillId;

        public bool IsOpen => _window.IsOpen;

        // ---- para os testes ----

        internal UiWindow Window => _window;
        internal UiWindow CastWindow => _cast;
        internal string TitleText => _title.text;
        internal VisualElement ClockButton => _clock;
        internal int LineCount => ShownLines();
        internal string LineText(int index) => _lines[index].text;
        // Linhas da tabela, sem o cabeçalho: "Nv. N | fixa / variável | pós / recarga" dos textos das três colunas.
        internal int CastRowCount => _castCells.Count - 1;
        internal string CastRowText(int index)
        {
            Label[] cells = _castCells[index + 1];
            return cells[0].text + " | " + cells[1].text + " | " + cells[2].text;
        }

        /// <summary>
        /// Abre, ou troca o conteúdo se já está aberta. <paramref name="owner"/> é a janela que a abriu: se ela fecha, esta fecha
        /// junto; nulo (aberta pela barra, SPEC-0020) não fecha com ninguém.
        /// </summary>
        public void Show(int skillId, UiWindow owner)
        {
            _owner = owner;
            _skillId = skillId;
            _title.text = _names(skillId);

            ArraySegment<string> lines = _texts.LinesOf(skillId);
            while (_lines.Count < lines.Count)
            {
                var label = new Label { enableRichText = true };
                label.AddToClassList("skill-desc__line");
                _lines.Add(label);
                _scroll.contentContainer.Add(label);
            }
            for (int i = 0; i < _lines.Count; i++)
            {
                bool used = i < lines.Count;
                if (used) _lines[i].text = Decode(lines.Array[lines.Offset + i]);
                _lines[i].style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
            }
            _scroll.scrollOffset = Vector2.zero;

            bool hasCast = CastTimes().Count > 0;
            _clock.SetEnabled(hasCast);
            if (_cast.IsOpen)
            {
                if (hasCast) FillCast();
                else _windows.Close(_cast);
            }
            _windows.Open(_window);
        }

        // O importador escapa "<" como "&lt;" (PLAN-0019 4.10), mas o rich text do UI Toolkit não decodifica entidades e mostraria o texto
        // escrito. Troca por um "<" dentro de noparse, que não abre tag (nem junto de um "b>" que venha depois). Só ao abrir ou trocar.
        internal static string Decode(string line) => line.Contains("&lt;") ? line.Replace("&lt;", "<noparse><</noparse>") : line;

        /// <summary>Fecha a descrição e, com ela, a de conjuração.</summary>
        public void Close() => _windows.Close(_window);

        public void Dispose() => _windows.Closed -= OnClosed;

        // ---- janela de conjuração ----

        ArraySegment<SkillCastTime> CastTimes() => _db != null ? _db.CastTimesOf(_skillId) : default;

        void OpenCast()
        {
            if (CastTimes().Count == 0) return;
            FillCast();
            _windows.Open(_cast);
        }

        void FillCast()
        {
            _castName.text = _names(_skillId);
            ArraySegment<SkillCastTime> times = CastTimes();
            while (_castCells.Count - 1 < times.Count) AddCastRow(string.Empty, string.Empty, string.Empty);
            for (int i = 1; i < _castCells.Count; i++)
            {
                bool used = i - 1 < times.Count;
                _castCells[i][0].parent.style.display = used ? DisplayStyle.Flex : DisplayStyle.None;
                if (!used) continue;
                SkillCastTime t = times.Array[times.Offset + i - 1];
                _castCells[i][0].text = "Nv. " + i;
                _castCells[i][1].text = Seconds(t.Fixed) + " / " + Seconds(t.Variable);
                _castCells[i][2].text = Seconds(t.AfterCast) + " / " + Seconds(t.Cooldown);
            }
        }

        VisualElement AddCastRow(string level, string cast, string wait)
        {
            var row = new VisualElement();
            row.AddToClassList("skill-cast__row");
            var cells = new Label[3];
            string[] texts = { level, cast, wait };
            for (int c = 0; c < 3; c++)
            {
                cells[c] = new Label(texts[c]);
                cells[c].AddToClassList("skill-cast__cell");
                cells[c].AddToClassList("skill-cast__cell--" + c);
                row.Add(cells[c]);
            }
            _castCells.Add(cells);
            _castRows.Add(row);
            return row;
        }

        /// <summary>Milissegundos em segundos, até duas casas, ponto decimal e "s": 200 → "0.2s", 0 → "0s", 1000 → "1s".</summary>
        internal static string Seconds(int ms)
        {
            int centi = (Math.Max(ms, 0) + 5) / 10;
            int whole = centi / 100, frac = centi % 100;
            if (frac == 0) return whole + "s";
            if (frac % 10 == 0) return whole + "." + frac / 10 + "s";
            return whole + "." + (frac < 10 ? "0" : string.Empty) + frac + "s";
        }

        // ---- fechamento ----

        int ShownLines()
        {
            int n = 0;
            for (int i = 0; i < _lines.Count; i++)
                if (_lines[i].style.display == DisplayStyle.Flex) n++;
            return n;
        }

        // A de descrição fecha: a de conjuração fecha com ela. O dono fecha: a de descrição fecha.
        void OnClosed(UiWindow closed)
        {
            if (ReferenceEquals(closed, _window)) _windows.Close(_cast);
            else if (_owner != null && ReferenceEquals(closed, _owner)) Close();
        }
    }
}

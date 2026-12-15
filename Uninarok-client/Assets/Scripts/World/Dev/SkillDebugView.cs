using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Uninarok.World.View;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// O que o cliente sabe das skills (SPEC-0015 FR-14; PLAN-0015 4.10): F7 mostra as skills próprias, a skill armada, o cast e o
    /// bloqueio de andar, os delays, os últimos 20 eventos de skill como chegaram (com os valores dos pacotes), as recusas e as
    /// unidades de skill à vista. O texto é refeito quatro vezes por segundo; os eventos entram em um anel fixo, sem alocar.
    /// Somente dev (o assembly só existe sob UNITY_EDITOR || DEVELOPMENT_BUILD).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class SkillDebugView : MonoBehaviour
    {
        const float RefreshSeconds = 0.25f;
        internal const int EventCount = 20;
        internal const int RefusalCount = 5;
        internal const int MaxSkills = 12;
        internal const int MaxUnits = 10;

        readonly StringBuilder _builder = new StringBuilder(4096);
        readonly SkillEvent[] _events = new SkillEvent[EventCount];
        readonly SkillEvent[] _refusals = new SkillEvent[RefusalCount];
        int _eventTotal, _refusalTotal;

        GameObject _canvas;
        Text _label;
        WorldBootstrap _world;
        WorldSession _fixed, _bound;
        float _refreshAt;
        bool _shown;

        public bool Shown
        {
            get => _shown;
            set
            {
                _shown = value;
                _refreshAt = 0f;
                if (_canvas != null) _canvas.SetActive(value);
            }
        }

        /// <summary>Eventos recebidos desde que a sessão foi ligada.</summary>
        internal int EventTotal => _eventTotal;

        internal void Use(WorldBootstrap world) => _world = world;

        /// <summary>Uma sessão própria, sem bootstrap (testes).</summary>
        internal void Use(WorldSession session) => _fixed = session;

        void Update()
        {
            Bind(_fixed != null ? _fixed : _world != null ? _world.Session : null);
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.ctrlKey.isPressed && keyboard.shiftKey.isPressed && keyboard.f7Key.wasPressedThisFrame) Shown = !Shown;
            if (!Shown || Time.unscaledTime < _refreshAt) return;
            _refreshAt = Time.unscaledTime + RefreshSeconds;
            Refresh();
        }

        // O anel enche com o HUD aberto ou não, para a luta já estar ali quando ele abrir.
        internal void Bind(WorldSession session)
        {
            if (session == _bound) return;
            if (_bound != null) _bound.SkillEvent -= OnEvent;
            _bound = session;
            _eventTotal = _refusalTotal = 0;
            if (session != null) session.SkillEvent += OnEvent;
        }

        void OnEvent(in SkillEvent e)
        {
            _events[_eventTotal++ % EventCount] = e;
            if (e.Kind == SkillEventKind.Refused) _refusals[_refusalTotal++ % RefusalCount] = e;
        }

        internal void Refresh()
        {
            string text = Text();
            EnsureCanvas();
            _label.text = text;
        }

        /// <summary>A leitura inteira.</summary>
        internal string Text()
        {
            _builder.Clear();
            if (_bound == null) _builder.Append("no session");
            else Write(_builder, _bound);
            return _builder.ToString();
        }

        void Write(StringBuilder b, WorldSession session)
        {
            uint now = session.Clock.Now;
            var skills = session.Skills;
            var use = session.SkillUse;
            var casts = session.Casts;

            b.Append("skills ").Append(skills.Count);
            if (skills.HasFreeCast) b.Append("  free cast");
            b.Append('\n');
            int listed = Mathf.Min(skills.Count, MaxSkills);
            for (int i = 0; i < listed; i++)
            {
                ref readonly var s = ref skills[i];
                b.Append("  ").Append(s.Id).Append(" lv ").Append(s.Level).Append("  sp ").Append(s.Sp).Append("  range ").Append(s.Range)
                 .Append("  inf ").Append(s.Inf).Append(' ').Append(s.Target);
                if (skills.TryGetCooldown(s.Id, out uint until) && Left(until, now) > 0) b.Append("  cooldown ").Append(Left(until, now)).Append(" ms");
                b.Append('\n');
            }
            if (skills.Count > listed) b.Append("  ...\n");

            b.Append("use ").Append(use.State);
            if (use.ArmedSkill != 0) b.Append("  armed ").Append(use.ArmedSkill).Append(" lv ").Append(use.ArmedLevel).Append(' ').Append(use.ArmedTarget);
            b.Append('\n');

            int active = 0;
            for (int i = 0; i < casts.Capacity; i++) if (casts.Of(i).Active) active++;
            b.Append("cast own ").Append(casts.OwnCasting(now) ? "casting" : "no").Append("  walk ").Append(use.WalkLocked(now) ? "locked" : "free")
             .Append("  casts active ").Append(active).Append('\n');
            b.Append("delay ").Append(Left(skills.DelayUntil, now) > 0 ? Left(skills.DelayUntil, now) + " ms left" : "none").Append('\n');

            var units = session.SkillUnits;
            b.Append("units ").Append(units.Count).Append('\n');
            int shownUnits = Mathf.Min(units.Count, MaxUnits);
            for (int i = 0; i < shownUnits; i++)
            {
                ref readonly var u = ref units[i];
                b.Append("  ").Append(u.Id).Append(" type ").Append(u.UnitType).Append(" lv ").Append(u.Level).Append(" by ").Append(u.CreatorId)
                 .Append(" cell ").Append(u.X).Append(',').Append(u.Y).Append(" radius ").Append(u.Radius);
                if (!u.Visible) b.Append(" hidden");
                b.Append('\n');
            }
            if (units.Count > shownUnits) b.Append("  ...\n");

            int refusals = Mathf.Min(_refusalTotal, RefusalCount);
            b.Append("refusals ").Append(_refusalTotal).Append('\n');
            for (int i = 0; i < refusals; i++)
            {
                ref readonly var r = ref _refusals[(_refusalTotal - refusals + i) % RefusalCount];
                b.Append("  ").Append(r.At).Append("  skill ").Append(r.SkillId).Append("  cause ").Append(r.Cause).Append('\n');
            }

            int shown = Mathf.Min(_eventTotal, EventCount);
            b.Append("events ").Append(_eventTotal).Append(" (last ").Append(shown).Append(")\n");
            for (int i = 0; i < shown; i++) WriteEvent(b, _events[(_eventTotal - shown + i) % EventCount]);
        }

        // Mais velho primeiro, como chegaram. Os valores dos pacotes, por tipo de evento.
        internal static void WriteEvent(StringBuilder b, in SkillEvent e)
        {
            b.Append(e.At).Append("  ").Append(e.Kind);
            switch (e.Kind)
            {
                case SkillEventKind.CastStart:
                    b.Append("  ").Append(e.CasterId).Append(" > ").Append(e.TargetId).Append("  skill ").Append(e.SkillId).Append("  cast ").Append(e.CastMs)
                     .Append(" ms  element ").Append(e.Element).Append("  cell ").Append(e.X).Append(',').Append(e.Y);
                    break;
                case SkillEventKind.CastEnd:
                case SkillEventKind.CastCancel:
                    b.Append("  ").Append(e.CasterId).Append(" > ").Append(e.TargetId).Append("  skill ").Append(e.SkillId);
                    break;
                case SkillEventKind.Used:
                    b.Append("  ").Append(e.CasterId).Append(" > ").Append(e.TargetId).Append("  skill ").Append(e.SkillId).Append(" lv ").Append(e.Level)
                     .Append("  motion ").Append(e.MotionMs).Append(" ms ").Append(e.MotionUsed);
                    break;
                case SkillEventKind.Hit:
                    b.Append("  ").Append(e.CasterId).Append(" > ").Append(e.TargetId).Append("  skill ").Append(e.SkillId).Append(" lv ").Append(e.Level)
                     .Append("  dmg ").Append(e.Damage).Append("  hit ").Append(e.HitIndex + 1).Append('/').Append(e.Hits).Append("  attackMT ").Append(e.MotionMs);
                    break;
                case SkillEventKind.GroundUsed:
                    b.Append("  ").Append(e.CasterId).Append("  skill ").Append(e.SkillId).Append(" lv ").Append(e.Level).Append("  cell ").Append(e.X).Append(',').Append(e.Y);
                    break;
                case SkillEventKind.UnitAppeared:
                case SkillEventKind.UnitRemoved:
                    b.Append("  unit ").Append(e.UnitId).Append("  type ").Append(e.UnitType).Append(" lv ").Append(e.Level).Append("  by ").Append(e.CasterId)
                     .Append("  cell ").Append(e.X).Append(',').Append(e.Y);
                    break;
                default:
                    b.Append("  ").Append(e.CasterId).Append("  skill ").Append(e.SkillId).Append("  cause ").Append(e.Cause);
                    break;
            }
            b.Append('\n');
        }

        // Milissegundos que faltam até o tick; 0 se já passou (tick do servidor, volta do contador).
        static int Left(uint until, uint now)
        {
            if (until == 0) return 0;
            int d = unchecked((int)(until - now));
            return d > 0 ? d : 0;
        }

        void EnsureCanvas()
        {
            if (_canvas != null) return;
            _canvas = new GameObject("Skill Debug View");
            _canvas.transform.SetParent(transform, false);
            var canvas = _canvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var panel = new GameObject("Panel");
            panel.transform.SetParent(_canvas.transform, false);
            var back = panel.AddComponent<Image>();
            back.color = new Color(0f, 0f, 0f, 0.6f);
            back.raycastTarget = false;
            var group = panel.AddComponent<VerticalLayoutGroup>();
            group.padding = new RectOffset(8, 8, 6, 6);
            var fit = panel.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);   // topo, ao centro: F9 à esquerda, F10 à direita
            rect.anchoredPosition = new Vector2(0f, -10f);
            var text = new GameObject("Text");
            text.transform.SetParent(panel.transform, false);
            _label = text.AddComponent<Text>();
            _label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _label.fontSize = 13;
            _label.color = Color.white;
            _label.raycastTarget = false;
            _canvas.SetActive(_shown);
        }

        void OnDestroy() => Bind(null);
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;
using Uninarok.Catalog;
using Uninarok.Networking.Client;
using Uninarok.Networking.Packets.Out.Map;
using Uninarok.SkillData;
using Uninarok.World.View;

namespace Uninarok.World.Dev
{
    /// <summary>
    /// A janela dev de skills (uGUI), aberta por <c>/skills</c> (SPEC-0015 FR-3, PLAN-0015 4.10, D18, D19). Lista as skills do job
    /// do personagem e as dos jobs-pai: ícone, nome, nível aprendido, SP, alcance e tipo; "Learn" (<c>@skpoint 1</c> e
    /// <c>UPGRADE_SKILL</c>, só se o servidor deixa subir) e "Use" com a escolha do nível (1 até o aprendido); o resultado fica na
    /// linha. As linhas são refeitas quando <see cref="OwnSkills.Version"/> ou o job mudam. Somente dev (guarda do assembly).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class SkillDevWindow : MonoBehaviour
    {
        internal const int MaxRows = 64;
        const int RowHeight = 26;
        static readonly Color Back = new Color(0f, 0f, 0f, 0.75f);
        static readonly Color ButtonBack = new Color(0.25f, 0.25f, 0.3f, 1f);

        sealed class RowView
        {
            public GameObject Root;
            public Image Icon;
            public Text Info, Level, Result;
            public Button Learn, Use, Down, Up;
            public int Skill, Chosen;
        }

        readonly SkillDevRow[] _rows = new SkillDevRow[MaxRows];
        readonly List<RowView> _views = new List<RowView>(MaxRows);
        readonly List<AsyncOperationHandle<Sprite>> _icons = new List<AsyncOperationHandle<Sprite>>();

        WorldBootstrap _world;
        INetworkClient _client;
        SkillDevActions _actions;
        WorldSession _actionsFor;
        SpriteCatalog _sprites;
        AsyncOperationHandle<SpriteCatalog> _spritesLoad;
        bool _spritesRequested;
        GameObject _canvas;
        Transform _content;
        Text _title;
        Font _font;
        int _version = -1, _job = -1, _count;
        bool _shown;

        public bool Shown => _shown;

        internal void Use(WorldBootstrap world, INetworkClient client)
        {
            _world = world;
            _client = client;
        }

        /// <summary>Abre ou fecha a janela (<c>/skills</c>).</summary>
        public void Toggle()
        {
            _shown = !_shown;
            if (_shown)
            {
                EnsureCanvas();
                RequestIcons();
                _version = -1; // refaz ao abrir
            }
            if (_canvas != null) _canvas.SetActive(_shown);
        }

        void Update()
        {
            if (!_shown) return;
            var session = _world != null ? _world.Session : null;
            if (session == null || _world.SkillDb == null)
            {
                _title.text = "no skills";
                return;
            }
            int job = OwnJob(session);
            if (session.Skills.Version == _version && job == _job) return;
            _version = session.Skills.Version;
            _job = job;
            Rebuild(session, job);
        }

        static int OwnJob(WorldSession session) =>
            session.Own.TryGet(out var model, out int slot) ? model[slot].Look.Job : -1;

        SkillDevActions ActionsFor(WorldSession session)
        {
            if (_actions != null && _actionsFor == session) return _actions;
            _actionsFor = session;
            _actions = new SkillDevActions(session.SkillUse, session.Own.Command,
                id => _client != null && _client.Send(new UPGRADE_SKILL(id)));
            return _actions;
        }

        void Rebuild(WorldSession session, int job)
        {
            ReleaseIcons();
            _count = SkillDevRows.Build(_world.SkillDb, job, session.Skills, _rows);
            _title.text = $"skills (job {job}): {_count}";
            for (int i = 0; i < _count; i++)
            {
                if (i == _views.Count) _views.Add(NewRow(i));
                var v = _views[i];
                v.Root.SetActive(true);
                Fill(v, _rows[i], session);
            }
            for (int i = _count; i < _views.Count; i++) _views[i].Root.SetActive(false);
        }

        void Fill(RowView v, in SkillDevRow row, WorldSession session)
        {
            v.Skill = row.SkillId;
            v.Chosen = row.Learned;
            v.Result.text = string.Empty;
            string name = _world.SkillDb.DisplayName(row.SkillId);
            v.Info.text = row.Learned > 0
                ? $"{name} ({row.SkillId})  sp {row.Sp}  range {row.Range}  {row.Target}"
                : $"{name} ({row.SkillId})  not learned";
            v.Level.text = $"{row.Learned}";
            v.Learn.interactable = row.CanLearn;
            v.Use.interactable = row.Learned > 0;
            v.Down.interactable = v.Up.interactable = row.Learned > 0;
            v.Level.text = row.Learned > 0 ? $"{v.Chosen}/{row.Learned}" : "0";
            v.Icon.sprite = null;
            v.Icon.enabled = false;
            LoadIcon(v, row.SkillId);
        }

        void RequestIcons()
        {
            if (_spritesRequested) return;
            _spritesRequested = true;
            _spritesLoad = SpriteCatalog.LoadAsync(SpriteCatalogCategory.SkillIcons);
            _spritesLoad.Completed += h =>
            {
                if (this == null) return;
                if (h.Status == AsyncOperationStatus.Succeeded) _sprites = h.Result;
                else Debug.LogWarning("[SkillDev] no skill icons: " + h.OperationException?.Message);
                _version = -1; // refaz com os ícones
            };
        }

        void LoadIcon(RowView v, int skillId)
        {
            if (_sprites == null || !_sprites.TryGetSkillIcon(skillId, out var icon) || !icon.HasStill) return;
            var handle = icon.LoadStill();
            _icons.Add(handle);
            handle.Completed += h =>
            {
                if (this == null || h.Status != AsyncOperationStatus.Succeeded || v.Skill != skillId) return;
                v.Icon.sprite = h.Result;
                v.Icon.enabled = true;
            };
        }

        void ReleaseIcons()
        {
            for (int i = 0; i < _icons.Count; i++)
                if (_icons[i].IsValid()) UnityEngine.AddressableAssets.Addressables.Release(_icons[i]);
            _icons.Clear();
        }

        void OnLearn(RowView v)
        {
            var session = _world.Session;
            if (session == null || !FindRow(v.Skill, out var row)) return;
            v.Result.text = ActionsFor(session).Learn(row) ? "learn sent" : "learn not sent";
        }

        void OnUse(RowView v)
        {
            var session = _world.Session;
            if (session == null || !FindRow(v.Skill, out var row)) return;
            v.Result.text = ActionsFor(session).Use(row, v.Chosen).ToString();
        }

        void OnLevel(RowView v, int delta)
        {
            if (!FindRow(v.Skill, out var row) || row.Learned <= 0) return;
            v.Chosen = Mathf.Clamp(v.Chosen + delta, 1, row.Learned);
            v.Level.text = $"{v.Chosen}/{row.Learned}";
        }

        bool FindRow(int skillId, out SkillDevRow row)
        {
            for (int i = 0; i < _count; i++)
                if (_rows[i].SkillId == skillId)
                {
                    row = _rows[i];
                    return true;
                }
            row = default;
            return false;
        }

        // ---- uGUI, feita em código como as outras views dev ----

        void EnsureCanvas()
        {
            if (_canvas != null) return;
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("Skill Dev EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _canvas = new GameObject("Skill Dev Window");
            _canvas.transform.SetParent(transform, false);
            var canvas = _canvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1001;
            _canvas.AddComponent<GraphicRaycaster>();

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(_canvas.transform, false);
            panel.GetComponent<Image>().color = Back;
            var rect = (RectTransform)panel.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(10f, -10f);
            rect.sizeDelta = new Vector2(760f, 420f);
            var column = panel.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(6, 6, 6, 6);
            column.spacing = 4;
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            _title = NewText(panel.transform, "Title", 14, TextAnchor.MiddleLeft);
            _title.gameObject.AddComponent<LayoutElement>().preferredHeight = 20;

            var scroll = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(RectMask2D));
            scroll.transform.SetParent(panel.transform, false);
            scroll.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.03f);
            scroll.AddComponent<LayoutElement>().flexibleHeight = 1f;
            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(scroll.transform, false);
            var crect = (RectTransform)content.transform;
            crect.anchorMin = new Vector2(0f, 1f);
            crect.anchorMax = new Vector2(1f, 1f);
            crect.pivot = new Vector2(0.5f, 1f);
            crect.sizeDelta = Vector2.zero;
            var cgroup = content.GetComponent<VerticalLayoutGroup>();
            cgroup.spacing = 2;
            cgroup.childControlWidth = cgroup.childControlHeight = true;
            cgroup.childForceExpandWidth = true;
            cgroup.childForceExpandHeight = false;
            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = scroll.GetComponent<ScrollRect>();
            sr.content = crect;
            sr.viewport = (RectTransform)scroll.transform;
            sr.horizontal = false;
            sr.scrollSensitivity = 20f;
            _content = content.transform;
            _canvas.SetActive(_shown);
        }

        RowView NewRow(int index)
        {
            var v = new RowView();
            v.Root = new GameObject("Row " + index, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            v.Root.transform.SetParent(_content, false);
            var group = v.Root.GetComponent<HorizontalLayoutGroup>();
            group.spacing = 4;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
            v.Root.AddComponent<LayoutElement>().preferredHeight = RowHeight;

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(v.Root.transform, false);
            v.Icon = icon.GetComponent<Image>();
            v.Icon.preserveAspect = true;
            v.Icon.raycastTarget = false;
            v.Icon.enabled = false;
            var iconSize = icon.AddComponent<LayoutElement>();
            iconSize.preferredWidth = iconSize.preferredHeight = 24;

            v.Info = NewText(v.Root.transform, "Info", 13, TextAnchor.MiddleLeft);
            v.Info.gameObject.AddComponent<LayoutElement>().preferredWidth = 300;
            v.Learn = NewButton(v.Root.transform, "Learn", 56, () => OnLearn(v));
            v.Down = NewButton(v.Root.transform, "-", 22, () => OnLevel(v, -1));
            v.Level = NewText(v.Root.transform, "Level", 13, TextAnchor.MiddleCenter);
            v.Level.gameObject.AddComponent<LayoutElement>().preferredWidth = 44;
            v.Up = NewButton(v.Root.transform, "+", 22, () => OnLevel(v, 1));
            v.Use = NewButton(v.Root.transform, "Use", 44, () => OnUse(v));
            v.Result = NewText(v.Root.transform, "Result", 13, TextAnchor.MiddleLeft);
            v.Result.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            return v;
        }

        Text NewText(Transform parent, string name, int size, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = _font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        Button NewButton(Transform parent, string label, int width, Action click)
        {
            var go = new GameObject(label + " Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = ButtonBack;
            go.AddComponent<LayoutElement>().preferredWidth = width;
            var button = go.GetComponent<Button>();
            button.onClick.AddListener(() => click());
            var text = NewText(go.transform, "Label", 13, TextAnchor.MiddleCenter);
            text.text = label;
            var r = (RectTransform)text.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return button;
        }

        void OnDestroy()
        {
            ReleaseIcons();
            if (_spritesRequested && _spritesLoad.IsValid()) _sprites?.Release();
        }
    }
}

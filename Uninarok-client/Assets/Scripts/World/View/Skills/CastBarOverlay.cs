using System;
using UnityEngine;
using UnityEngine.Rendering;
using Uninarok.SkillData;

namespace Uninarok.World.View
{
    /// <summary>
    /// As barras de cast sobre a cabeça dos lançadores (SPEC-0015 FR-5, FR-15; PLAN-0015 4.8, D8): um <see cref="QuadMesh"/> de
    /// capacidade fixa (moldura, fundo e preenchimento por barra), em pixels de tela inteiros como as barras de HP, desenhado com o
    /// shader do overlay depois do <c>CombatOverlay</c>. O preenchimento é <c>(agora − Starts) / CastMs</c>, linear; tamanho, borda,
    /// cores e altura vêm das constantes da SPEC-0014 lidas a cada quadro, então mudar o CSV muda a barra sem código. Uma skill com
    /// <c>HideCastBar</c> não tem barra. Nada se aloca por quadro.
    /// </summary>
    [DefaultExecutionOrder(955)]
    [DisallowMultipleComponent]
    public sealed class CastBarOverlay : MonoBehaviour
    {
        // Usados só se o catálogo de constantes não traz a constante (os mesmos placeholders da SPEC-0014).
        const int FallbackWidth = 60, FallbackHeight = 6, FallbackBorder = 1, FallbackOverHead = 16;
        static readonly Color32 FallbackFill = new Color32(0x40, 0xC0, 0x40, 0xFF);
        static readonly Color32 FallbackBack = new Color32(0x20, 0x20, 0x20, 0xC0);
        static readonly Color32 FallbackBorderColour = new Color32(0, 0, 0, 0xFF);

        WorldSession _session;
        // Sem sessão (testes): estes.
        WorldModel _model;
        SkillCasts _casts;
        Func<uint> _nowSource;
        SkillDatabase _db;
        UnitHead _head;
        QuadMesh _mesh;
        Material _material;
        int _bars = 64;

        /// <summary>Barras desenhadas no último quadro.</summary>
        internal int DrawnBars { get; private set; }

        internal QuadMesh Mesh => _mesh;

        WorldModel Model => _session != null ? _session.Model : _model;
        SkillCasts Casts => _session != null ? _session.Casts : _casts;
        uint Now => _session != null ? _session.Clock.Now : _nowSource != null ? _nowSource() : 0;

        /// <summary>Com a sessão: o modelo, os casts e o relógio vêm dela. <paramref name="shader"/> é o do overlay (nulo: nada é desenhado na tela).</summary>
        public void Use(WorldSession session, SkillDatabase db, UnitHead head, Shader shader, int bars = 64)
        {
            _session = session;
            Setup(db, head, shader, bars);
        }

        /// <summary>Sem sessão (testes): um modelo, casts e um relógio próprios.</summary>
        internal void Use(WorldModel model, SkillCasts casts, Func<uint> now, SkillDatabase db, UnitHead head, Shader shader, int bars = 64)
        {
            _session = null;
            _model = model;
            _casts = casts;
            _nowSource = now;
            Setup(db, head, shader, bars);
        }

        void Setup(SkillDatabase db, UnitHead head, Shader shader, int bars)
        {
            Clear();
            _db = db;
            _head = head;
            _bars = Mathf.Max(1, bars);
            if (_mesh == null || _mesh.Capacity != _bars * 3)
            {
                _mesh?.Dispose();
                _mesh = new QuadMesh("Skill Cast Bars", _bars * 3);
            }
            if (_material != null) Destroy(_material);
            _material = shader != null
                ? new Material(shader) { name = "Skill Cast Bars", mainTexture = Texture2D.whiteTexture, hideFlags = HideFlags.DontSave }
                : null;
        }

        /// <summary>Não desenha nada até o próximo quadro com casts (troca de mapa).</summary>
        public void Clear()
        {
            _mesh?.Begin();
            _mesh?.End();
            DrawnBars = 0;
        }

        void LateUpdate()
        {
            if (_mesh == null) return;
            Draw(Units.UnitSystem.Camera != null ? Units.UnitSystem.Camera : Camera.main);
            if (_material == null || _mesh.Count == 0) return;
            var p = new RenderParams(_material) { layer = gameObject.layer, shadowCastingMode = ShadowCastingMode.Off };
            Graphics.RenderMesh(p, _mesh.Mesh, 0, Matrix4x4.identity);
        }

        /// <summary>Escreve a malha para esta câmera (a cada quadro; os testes a chamam direto).</summary>
        internal void Draw(Camera camera)
        {
            if (_mesh == null) return;
            _mesh.Begin();
            DrawnBars = 0;
            var model = Model;
            var casts = Casts;
            if (model != null && casts != null && camera != null && _head != null)
            {
                int width = Size(SkillConstantKey.CastBarWidth, FallbackWidth);
                int height = Size(SkillConstantKey.CastBarHeight, FallbackHeight);
                int border = Mathf.Max(0, Number(SkillConstantKey.CastBarBorder, FallbackBorder));
                int over = Number(SkillConstantKey.CastBarOverHead, FallbackOverHead);
                var fill = Colour(SkillConstantKey.CastBarFill, FallbackFill);
                var back = Colour(SkillConstantKey.CastBarBack, FallbackBack);
                var frame = Colour(SkillConstantKey.CastBarBorderColour, FallbackBorderColour);
                uint now = Now;
                for (int slot = 0; slot < model.SlotLimit && DrawnBars < _bars; slot++)
                {
                    ref readonly var c = ref casts.Of(slot);
                    if (!c.Active || c.CastMs <= 0) continue;
                    ref readonly var e = ref model[slot];
                    if (e.Id == 0 || e.Id != c.CasterId) continue;
                    if (_db != null && _db.TryGetSkill(c.SkillId, out var record) && (record.Flags & SkillFlags.HideCastBar) != 0) continue;
                    if (!_head(e.Id, camera, out var head)) continue;
                    var p = camera.WorldToScreenPoint(head);
                    if (p.z <= camera.nearClipPlane) continue;
                    float share = Mathf.Clamp01(ServerClock.Diff(now, c.Starts) / (float)c.CastMs);
                    float left = Mathf.Round(p.x) - Mathf.Floor(width * 0.5f), bottom = Mathf.Round(p.y) + over;
                    ScreenRect(camera, left, bottom, width, height, frame);
                    float innerW = Mathf.Max(0f, width - 2 * border), innerH = Mathf.Max(0f, height - 2 * border);
                    ScreenRect(camera, left + border, bottom + border, innerW, innerH, back);
                    float filled = Mathf.Round(innerW * share);
                    if (filled > 0f) ScreenRect(camera, left + border, bottom + border, filled, innerH, fill);
                    DrawnBars++;
                }
            }
            _mesh.End();
        }

        // Sem banco: o padrão. Com banco, o valor do catálogo (a largura e a altura nunca valem zero: caem no padrão).
        int Number(SkillConstantKey key, int fallback) => _db != null ? Mathf.RoundToInt(_db.Constant(key).Number) : fallback;

        int Size(SkillConstantKey key, int fallback)
        {
            int n = Number(key, fallback);
            return n > 0 ? n : fallback;
        }

        Color32 Colour(SkillConstantKey key, Color32 fallback)
        {
            if (_db == null) return fallback;
            var k = _db.Constant(key);
            return k.Colour.a == 0 ? fallback : k.Colour;
        }

        void ScreenRect(Camera camera, float x, float y, float width, float height, Color32 colour)
        {
            float z = camera.nearClipPlane + 0.01f;
            var a = camera.ScreenToWorldPoint(new Vector3(x, y, z));
            var b = camera.ScreenToWorldPoint(new Vector3(x + width, y, z));
            var c = camera.ScreenToWorldPoint(new Vector3(x + width, y + height, z));
            var d = camera.ScreenToWorldPoint(new Vector3(x, y + height, z));
            _mesh.Quad(a, b, c, d, new Rect(0f, 0f, 1f, 1f), colour);
        }

        void OnDestroy()
        {
            _mesh?.Dispose();
            if (_material != null) Destroy(_material);
        }
    }
}

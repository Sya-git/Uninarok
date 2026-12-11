using System;
using UnityEngine;
using Uninarok.SkillData;

namespace Uninarok.World.View
{
    /// <summary>
    /// Os marcadores das unidades de chão sem efeito no catálogo (SPEC-0015 FR-11; PLAN-0015 D8): um quad plano por unidade visível
    /// cujo tipo não tem linha (o tipo `none`, <c>GroundUnitHidden</c>, não tem marcador: D35), na cor <c>UnitPlaceholderColour</c>, num <see cref="QuadMesh"/> de capacidade fixa. Desenho (escolha de
    /// projeto): <see cref="Refresh"/> lê <see cref="SkillUnits"/> e refaz o mesmo mesh a cada chamada (poucas centenas de quads no
    /// máximo), sem depender de eventos do timeline, que só anuncia a unidade. Sem alocação depois do construtor. Thread principal.
    /// </summary>
    public sealed class SkillUnitMarkers : IDisposable
    {
        const float Lift = 0.05f;

        readonly QuadMesh _mesh;
        readonly GameObject _go;
        readonly Material _material;
        readonly Color32 _colour;
        readonly ISkillStage _stage;
        SkillUnits _units;
        SkillDatabase _db;

        /// <param name="material">O material que desenha cor de vértice (o shader do overlay); o marcador não o destrói.</param>
        public SkillUnitMarkers(Transform root, Material material, SkillSettings settings, ISkillStage stage, int capacity = 512)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            _stage = stage ?? throw new ArgumentNullException(nameof(stage));
            _material = material;
            _colour = settings.UnitPlaceholderColour;
            _mesh = new QuadMesh("Skill Unit Markers", capacity);
            _go = new GameObject("Skill Unit Markers") { hideFlags = HideFlags.HideInHierarchy };
            if (root != null) _go.transform.SetParent(root, false);
            _go.AddComponent<MeshFilter>().sharedMesh = _mesh.Mesh;
            var r = _go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        public void Use(SkillUnits units, SkillDatabase db) { _units = units; _db = db; }

        /// <summary>Quads desenhados no último <see cref="Refresh"/>.</summary>
        public int Count => _mesh.Count;

        public void Refresh()
        {
            _mesh.Begin();
            if (_units != null)
            {
                float half = Mathf.Abs(_stage.Cell(1, 0).x - _stage.Cell(0, 0).x) * 0.5f;
                if (half <= 0f) half = 0.5f;
                var uv = new Rect(0f, 0f, 1f, 1f);
                for (int i = 0; i < _units.Count; i++)
                {
                    ref readonly var u = ref _units[i];
                    if (!u.Visible) continue;
                    if (_db != null && _db.GroundUnitEffect(u.UnitType) >= 0) continue; // tem efeito: ele desenha
                    if (_db != null && _db.GroundUnitHidden(u.UnitType)) continue;     // tipo sem desenho (D35): nem marcador
                    var c = _stage.Cell(u.X, u.Y);
                    c.y += Lift;
                    var a = new Vector3(c.x - half, c.y, c.z - half);
                    var b = new Vector3(c.x + half, c.y, c.z - half);
                    var cc = new Vector3(c.x + half, c.y, c.z + half);
                    var d = new Vector3(c.x - half, c.y, c.z + half);
                    if (!_mesh.Quad(a, d, cc, b, uv, _colour)) break;
                }
            }
            _mesh.End();
        }

        public void Dispose()
        {
            if (_go != null) UnityEngine.Object.Destroy(_go);
            _mesh.Dispose();
        }
    }
}

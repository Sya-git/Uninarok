using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Uninarok.Map;
using Uninarok.Sprites;
using Uninarok.SkillData;
using Uninarok.World.View;
using static Uninarok.World.Tests.EffectDbBuilder;
using MouseCursor = Uninarok.World.View.MouseCursor;

namespace Uninarok.World.Tests
{
    // SPEC-0015 FR-2, FR-5 (PLAN-0015 4.8, T5.2): a ação de cursor qualquer, o cursor da skill armada e o marcador de célula, e o
    // roteamento puro do clique armado.
    public class SkillCursorTests
    {
        const int Target = 10, Marker = 5;

        GameObject _go;
        MouseCursor _mouse;
        CellCursor _cell;
        MapData _map;
        MomentsRig _r;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Skill Cursor");
            _mouse = _go.AddComponent<MouseCursor>();
            _cell = _go.AddComponent<CellCursor>();
            const int n = 200;
            _map = ScriptableObject.CreateInstance<MapData>();
            _map.Assign("flat", n, n * 2, 0.5f, Vector2.zero, 1f, false, new float[n * n * 2 * 4], new byte[n * n * 2], new byte[n * n * 2], new byte[n * n * 2]);
            _cell.Map = _map;
            _r = new MomentsRig(new EffectDbBuilder().Effect(Marker, Part("marker.str")).CellMarker(Marker).Build());
        }

        [TearDown]
        public void TearDown()
        {
            _r.Dispose();
            Object.DestroyImmediate(_map);
            Object.DestroyImmediate(_go);
        }

        SkillCursor Make(int action = Target, int marker = Marker) => new SkillCursor(_mouse, _cell, _r.Moments, () => _r.Now, action, marker);

        [Test]
        public void MouseCursor_ShowAction_AnyAction()
        {
            Assert.AreEqual(0, _mouse.ActiveAction);
            _mouse.ShowAction(Target);
            Assert.AreEqual(Target, _mouse.ActiveAction, "uma ação fora do enum MouseCursorKind");
            _mouse.Kind = MouseCursorKind.NoWalk;
            Assert.AreEqual(Target, _mouse.ActiveAction, "o Kind segue escrito mas a ação pedida vale");
            _mouse.ShowAction(40);
            Assert.AreEqual(40, _mouse.ActiveAction, "qualquer número");
            _mouse.ShowAction(-1);
            Assert.AreEqual((int)MouseCursorKind.NoWalk, _mouse.ActiveAction, "-1 restaura o Kind");

            var animation = AssetDatabase.LoadAssetAtPath<SpriteAnimation>("Assets/Art/Imported/sprite/cursors.asset");
            if (animation == null) return; // sem os cursores convertidos só a ação é checada
            var shown = new System.Collections.Generic.List<Texture2D>();
            _mouse.Animation = animation;
            _mouse.Apply = (texture, _, _) => shown.Add(texture);
            _mouse.ShowAction(Target);
            _mouse.Step(10.0);
            Assert.AreEqual(1, shown.Count, "a ação de alvo desenhou um quadro");
            _mouse.ShowAction(-1);
            _mouse.Step(10.5);
            Assert.AreEqual(2, shown.Count);
            Assert.AreNotSame(shown[0], shown[1], "outra ação, outra imagem");
            _mouse.Apply = (_, _, _) => { };
        }

        [Test]
        public void SkillCursor_ArmedShowsTargetActionThenRestores()
        {
            var c = Make();
            c.Update(SkillUseState.Idle, SkillTarget.Passive, true, 3, 3);
            Assert.AreEqual(0, _mouse.ActiveAction);
            c.Update(SkillUseState.Armed, SkillTarget.Unit, true, 3, 3);
            Assert.AreEqual((true, Target), (c.Armed, _mouse.ActiveAction));
            _cell.Show(3, 3);
            c.Update(SkillUseState.Armed, SkillTarget.Unit, true, 3, 3);
            Assert.IsTrue(_cell.Visible, "numa skill de unidade o cursor de célula fica como está");
            Assert.IsFalse(c.MarkerShown, "e sem marcador");
            c.Update(SkillUseState.Approaching, SkillTarget.Unit, true, 3, 3);
            Assert.AreEqual((false, 0), (c.Armed, _mouse.ActiveAction), "usada ou cancelada: volta");
            c.Update(SkillUseState.Armed, SkillTarget.Unit, true, 3, 3);
            c.Update(SkillUseState.Idle, SkillTarget.Passive, true, 3, 3);
            Assert.AreEqual(0, _mouse.ActiveAction);
        }

        [Test]
        public void SkillCursor_GroundMarkerFollowsCell()
        {
            var c = Make();
            _cell.Show(7, 9);
            c.Update(SkillUseState.Armed, SkillTarget.Ground, true, 7, 9);
            Assert.IsFalse(_cell.Visible, "o cursor de célula some");
            Assert.AreEqual((true, 7, 9), (c.MarkerShown, c.MarkerX, c.MarkerY));
            _r.Step(32);
            Assert.AreEqual(1, _r.Fx.Started.Count);
            var first = _r.Fx.Started[0];
            Assert.AreEqual(("marker.str", SkillPlaceKind.Cell, 7, 9, true), (first.Asset, first.Place.Kind, (int)first.Place.X, (int)first.Place.Y, first.Loop));

            c.Update(SkillUseState.Armed, SkillTarget.Ground, true, 7, 9);
            _r.Step(32);
            Assert.AreEqual(1, _r.Fx.Started.Count, "a mesma célula não pede outro");
            Assert.AreEqual(0, _r.Fx.Stopped.Count);

            c.Update(SkillUseState.Armed, SkillTarget.Ground, true, 8, 9);
            Assert.AreEqual(new[] { first.Token }, _r.Fx.Stopped.ToArray(), "a célula mudou: o marcador velho para");
            _r.Step(32);
            Assert.AreEqual(2, _r.Fx.Started.Count);
            Assert.AreEqual((8, 9), ((int)_r.Fx.Started[1].Place.X, (int)_r.Fx.Started[1].Place.Y));

            c.Update(SkillUseState.Armed, SkillTarget.Ground, false, 8, 9);
            Assert.AreEqual((false, 2), (c.MarkerShown, _r.Fx.Stopped.Count), "fora do mapa: sem marcador");
            c.Update(SkillUseState.Armed, SkillTarget.Ground, true, 9, 9);
            _r.Step(32);
            c.Update(SkillUseState.Idle, SkillTarget.Passive, true, 9, 9);
            Assert.AreEqual((false, 3, 0), (c.MarkerShown, _r.Fx.Stopped.Count, _mouse.ActiveAction), "desarmada: marcador e cursor somem");
        }

        [Test]
        public void SkillCursor_WithoutMarkerEffect_OnlyHidesTheCell()
        {
            var c = Make(marker: -1);
            _cell.Show(7, 9);
            c.Update(SkillUseState.Armed, SkillTarget.Ground, true, 7, 9);
            Assert.IsFalse(_cell.Visible);
            _r.Step(32);
            Assert.AreEqual(0, _r.Fx.Started.Count);
        }

        [Test]
        public void OwnInput_RouteArmed_UsesTheTargetUnderTheMouse_AndCancelWins()
        {
            const uint unit = 77;
            Assert.AreEqual(OwnInput.ArmedAction.UseUnit, OwnInput.RouteArmed(SkillTarget.Unit, true, false, true, unit));
            Assert.AreEqual(OwnInput.ArmedAction.None, OwnInput.RouteArmed(SkillTarget.Unit, true, false, true, 0), "chão com skill de unidade: nada, e não anda");
            Assert.AreEqual(OwnInput.ArmedAction.UseCell, OwnInput.RouteArmed(SkillTarget.Ground, true, false, true, 0));
            Assert.AreEqual(OwnInput.ArmedAction.UseCell, OwnInput.RouteArmed(SkillTarget.Ground, true, false, true, unit), "chão armado usa a célula");
            Assert.AreEqual(OwnInput.ArmedAction.None, OwnInput.RouteArmed(SkillTarget.Ground, true, false, false, 0), "fora do mapa");
            Assert.AreEqual(OwnInput.ArmedAction.None, OwnInput.RouteArmed(SkillTarget.Ground, false, false, true, 0), "sem clique");
            Assert.AreEqual(OwnInput.ArmedAction.Cancel, OwnInput.RouteArmed(SkillTarget.Ground, true, true, true, 0));
        }
    }
}

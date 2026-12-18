using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Uninarok.CameraRig;
using Uninarok.Map;
using Uninarok.Units;

namespace Uninarok.World.View
{
    /// <summary>
    /// The player's mouse and keys for the own character (SPEC-0010 FR-9, FR-11, FR-13, FR-19; PLAN-0010 4.11) from the
    /// <c>World</c> action map: the left button walks, held it keeps asking, with shift it turns; Insert sits and stands. It only
    /// reads input, picks the cell and calls <see cref="OwnCharacter"/>. The camera has the right button and the wheel.
    /// SPEC-0011 FR-2, FR-8, FR-10 (PLAN-0011 4.10): a press on a monster attacks it (continuous with ctrl, <c>/noctrl</c>, or
    /// when held for <c>HoldAttackMs</c>), a press on an item picks it up; while the own character is dead nothing is sent.
    /// SPEC-0021 FR-5, FR-16 (PLAN-0021 4.4): o aperto sobre um monstro, item ou NPC age no alvo e nunca anda; sobre jogador,
    /// próprio personagem, companheiro, pet ou portal valem as regras do chão. O <see cref="HoverTarget"/> vale mesmo morto.
    /// SPEC-0021 FR-1, FR-2 (PLAN-0021 4.5): é o único que escreve <c>Kind</c>, <c>OverUi</c> e <c>PlayOnce</c> do
    /// <see cref="MouseCursor"/>, a cada frame: rotação da câmera, interface ou fora da janela, alvo, célula não andável, botão
    /// apertado; a skill armada vem do <see cref="SkillCursor"/> e a precedência entre as duas é a do <see cref="MouseCursor"/>.
    /// SPEC-0015 FR-2, FR-7 (PLAN-0015 4.8): with a unit or ground skill armed the left button uses it (<c>UseOnUnit</c>,
    /// <c>UseOnCell</c>) and never walks, turns or attacks; the right button released where it was pressed, or Esc (read by the
    /// <c>UiWorldBinder</c>, which calls <see cref="TryCancelArmedSkill"/>), cancels it.
    /// SPEC-0022 FR-36 (PLAN-0022 4.11): o botão direito solto sem arrasto sobre outro jogador levanta
    /// <see cref="PlayerContextRequested"/>; arrastar continua só girando a câmera.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwnInput : MonoBehaviour
    {
        public const string MapName = "World";

        public WorldBootstrap World;
        public CellCursor Cursor;
        public MouseCursor Mouse;
        /// <summary><c>WorldInputActions</c>.</summary>
        public InputActionAsset Actions;
        /// <summary>A entrada da câmera, ligada na cena: o arrasto de rotação muda o cursor (SPEC-0021; PLAN-0021 4.5).</summary>
        public RoCameraInput CameraInput;

        /// <summary>O botão apertado sobre um NPC, com o id dele (SPEC-0021 FR-16; PLAN-0021 4.4).</summary>
        public event Action<uint> NpcPressed;

        /// <summary>
        /// O menu de outro jogador foi pedido: a unidade sob o ponteiro no aperto e o ponteiro da soltura, em pixels de tela
        /// (SPEC-0022 FR-36; PLAN-0022 4.11).
        /// </summary>
        public event Action<uint, Vector2> PlayerContextRequested;

        /// <summary>O alvo sob o ponteiro; 0: nenhum (PLAN-0021 4.4).</summary>
        public uint HoverTarget { get; private set; }

        InputActionMap _actions;
        InputAction _walk, _turnModifier, _position, _attackModifier, _skillCancel;
        Vector2 _cancelFrom;
        bool _cancelBlocked;
        // O clique direito em andamento sobre um jogador; 0: nenhum, ou já virou arrasto.
        uint _contextTarget;
        Vector2 _contextFrom;
        CellPicker _picker;
        readonly UnitPicker _units = new UnitPicker();

        // A press that began on a monster: it never walks; held long enough it attacks without end.
        bool _onMonster;
        uint _pressedTarget;
        double _pressedAt;

        bool _holding;
        double _askedAt;
        int _askedX, _askedY;

        /// <summary>Off while something else has the keyboard (a text field): nothing is sent and no cell is marked.</summary>
        public bool InputEnabled { get; set; } = true;

        /// <summary>When it returns true, the mouse belongs to something else (a panel under the pointer).</summary>
        public Func<Vector2, bool> Blocked { get; set; }

        internal Func<OwnCharacter> Own { get; set; }
        internal Func<OwnCombat> Combat { get; set; }
        internal Func<OwnSkillUse> SkillUse { get; set; }
        internal Func<bool> CameraRotating { get; set; }

        /// <summary>
        /// As teclas remapeáveis (SPEC-0024 FR-16): a ação Sit. Sem ela vale a do <see cref="WorldBootstrap.Keys"/>; sem as duas
        /// ninguém senta pelo teclado.
        /// </summary>
        internal KeyBindings Keys { get; set; }

        /// <summary>The cursor of an armed skill (SPEC-0015 FR-2); null: none.</summary>
        public SkillCursor SkillCursor { get; set; }

        /// <summary>The pixels the right button may move between press and release and still count as a click.</summary>
        const float ClickSlopPx = 4f;

        /// <summary>What an armed skill does with this frame's input (PLAN-0015 4.8).</summary>
        internal enum ArmedAction : byte { None, UseUnit, UseCell, Cancel }

        /// <summary>
        /// The armed skill's routing, pure: cancel wins; a press uses a unit skill on the unit under the mouse and a ground skill on
        /// the cell under it; anything else does nothing (and the press never walks).
        /// </summary>
        internal static ArmedAction RouteArmed(SkillTarget target, bool pressed, bool cancel, bool over, uint unit)
        {
            if (cancel) return ArmedAction.Cancel;
            if (!pressed) return ArmedAction.None;
            if (target == SkillTarget.Unit && unit != 0) return ArmedAction.UseUnit;
            if (target == SkillTarget.Ground && over) return ArmedAction.UseCell;
            return ArmedAction.None;
        }

        void OnEnable()
        {
            Bind();
            if (World == null) return;
            World.MapChanged += OnMapChanged;
            OnMapChanged(World.Map);
        }

        void OnDisable()
        {
            if (World != null) World.MapChanged -= OnMapChanged;
            OnMapChanged(null);
            Unbind();
        }

        internal void Bind()
        {
            Own ??= () => World != null && World.Session != null ? World.Session.Own : null;
            Combat ??= () => World != null && World.Session != null ? World.Session.Combat : null;
            SkillUse ??= () => World != null && World.Session != null ? World.Session.SkillUse : null;
            CameraRotating ??= () => CameraInput != null && CameraInput.Rotating;
            _actions = Actions != null ? Actions.FindActionMap(MapName) : null;
            if (_actions == null) return;
            _walk = _actions.FindAction("Walk", true);
            _turnModifier = _actions.FindAction("TurnModifier", true);
            _position = _actions.FindAction("Position", true);
            _attackModifier = _actions.FindAction("AttackModifier", true);
            _skillCancel = _actions.FindAction("SkillCancel", true);
            _actions.Enable();
        }

        internal void Unbind()
        {
            _actions?.Disable();
            _actions = null;
        }

        internal void OnMapChanged(MapData map)
        {
            _picker = map != null ? new CellPicker(map) : null;
            if (Cursor != null) Cursor.Map = map;
            _holding = false;
            _onMonster = false;
            HoverTarget = _contextTarget = 0;
        }

        void Update()
        {
            bool over = TryHover(out int x, out int y, out uint unit);
            Step(Time.unscaledTimeAsDouble, over, x, y, unit);
        }

        bool TryHover(out int x, out int y, out uint unit)
        {
            x = y = -1;
            unit = 0;
            if (_actions == null || _picker == null || !InputEnabled) return false;
            var camera = ViewCamera();
            if (camera == null) return false;
            var position = _position.ReadValue<Vector2>();
            if (!camera.pixelRect.Contains(position) || IsBlocked(position)) return false;
            bool over = _picker.TryPick(camera.ScreenPointToRay(position), out x, out y);
            if (World != null && World.Session != null && World.Settings != null
                && _units.TryPick(World.Presenter, World.Session.Model, camera, position, over ? x : -1, over ? y : -1,
                    ModeOf(SkillUse?.Invoke(), World.Session.Skills), World.Settings.UnitClickAreaPx, World.Settings.ItemClickAreaPx,
                    out var target))
                unit = target.Id;
            return over;
        }

        static Camera ViewCamera() => UnitSystem.Camera != null ? UnitSystem.Camera : Camera.main;

        /// <summary>Para que o ponteiro mira, conforme a skill armada (SPEC-0021 FR-4, FR-6; PLAN-0021 4.3).</summary>
        internal static AimMode ModeOf(OwnSkillUse use, OwnSkills skills)
        {
            if (use == null || use.State != SkillUseState.Armed) return AimMode.Walk;
            if (use.ArmedTarget == SkillTarget.Ground) return AimMode.GroundSkill;
            return skills.TryGet(use.ArmedSkill, out var s) && s.IsSupport ? AimMode.Support : AimMode.Offensive;
        }

        /// <summary>
        /// One frame: the cell under the mouse (if any), the unit or item under it (0: none; PLAN-0011 4.10) and the actions.
        /// </summary>
        internal void Step(double now, bool over, int x, int y, uint unit = 0)
        {
            var own = Own?.Invoke();
            if (_actions == null || own == null || !InputEnabled || !own.TryGet(out var model, out _))
            {
                _holding = _onMonster = false;
                HoverTarget = _contextTarget = 0;
                ShowMouse(false, false, TargetKind.None);
                Mark(false, false, x, y, TargetKind.None);
                return;
            }
            // Antes do bloqueio por morte: o alvo sob o ponteiro continua valendo para quem está morto (PLAN-0021 4.4).
            var kind = KindAt(model, unit);
            HoverTarget = kind != TargetKind.None ? unit : 0;
            // Também antes: morto, sentado ou em sala o menu do jogador abre (PLAN-0022 4.11).
            StepPlayerContext(kind);
            // FR-8: while dead nothing is sent; the camera and the dev tools keep working.
            if (!own.CanAct)
            {
                _holding = _onMonster = false;
                // O cursor continua mostrando o que está sob o ponteiro; a célula não é marcada (PLAN-0021 4.4).
                ShowMouse(over, over && model.Grid.IsPassable(x, y), kind);
                Mark(false, false, x, y, TargetKind.None);
                return;
            }

            var combat = Combat?.Invoke();

            var keys = Keys ?? (World != null ? World.Keys : null);
            if (keys != null && keys.WasPressed(KeyActions.Sit)) own.ToggleSit();

            var skill = SkillUse?.Invoke();
            if (skill != null && skill.State == SkillUseState.Armed)
            {
                _holding = _onMonster = false;
                StepArmed(skill, over, x, y, unit, model.Grid.IsPassable(x, y), kind);
                return;
            }
            else if (_skillCancel.WasPressedThisFrame()) PressCancel(_position.ReadValue<Vector2>());

            if (_walk.WasPressedThisFrame())
            {
                _holding = _onMonster = false;
                // Com Shift só gira, nunca age no alvo; sem célula não há para onde girar.
                if (_turnModifier.IsPressed())
                {
                    if (over) own.TurnTowards(x, y);
                }
                else if (TargetRules.TakesPress(kind)) PressTarget(kind, unit, now, combat);
                else if (over)
                {
                    _holding = true;
                    Ask(own, now, x, y);
                }
            }
            else if (!_walk.IsPressed()) _holding = _onMonster = false;
            else if (_onMonster)
            {
                // Held on a monster: after HoldAttackMs the attack goes on without end. Letting go does not stop it (T0.3). In range
                // the single blow often came back already and ended the single attack: that one too (D38); another action did not.
                if (combat != null && (now - _pressedAt) * 1000.0 >= HoldAttackMs)
                {
                    _onMonster = false;
                    bool ours = combat.TargetId == _pressedTarget || combat.SingleDoneTarget == _pressedTarget;
                    if (ours && !combat.Continuous) combat.Attack(_pressedTarget, true);
                }
            }
            else if (_holding && over && (x != _askedX || y != _askedY || (now - _askedAt) * 1000.0 >= RepeatMs) && !own.IsWalkingTo(x, y)) Ask(own, now, x, y);

            bool walkable = over && model.Grid.IsPassable(x, y);
            ShowMouse(over, walkable, kind);
            Mark(over, walkable, x, y, kind);
        }

        static TargetKind KindAt(WorldModel model, uint unit)
        {
            if (unit == 0 || !model.TryGetSlot(unit, out int slot)) return TargetKind.None;
            ref readonly var e = ref model[slot];
            return TargetRules.KindOf(e, model.OwnId, !e.IsItem && EntityLookMapping.IsInvisible(e.Look));
        }

        // FR-16: o alvo é o do aperto; _holding fica falso, então segurar e mover o mouse não anda nem troca o alvo.
        void PressTarget(TargetKind kind, uint unit, double now, OwnCombat combat)
        {
            switch (kind)
            {
                case TargetKind.Monster:
                    if (combat == null) return;
                    _onMonster = true;
                    _pressedTarget = unit;
                    _pressedAt = now;
                    combat.Attack(unit, _attackModifier.IsPressed());
                    break;
                case TargetKind.Item:
                    if (Mouse != null) Mouse.PlayOnce(MouseCursorKind.Pick); // FR-12
                    combat?.PickUp(unit);
                    break;
                case TargetKind.Npc:
                    NpcPressed?.Invoke(unit);
                    break;
            }
        }

        // SPEC-0022 FR-36: o alvo é o do aperto. Afastar-se mais que ClickSlopPx em qualquer frame já é arrasto, mesmo voltando
        // ao ponto, porque a câmera girou. Com skill armada o botão direito só a desarma.
        void StepPlayerContext(TargetKind kind)
        {
            var pointer = _position.ReadValue<Vector2>();
            if (_skillCancel.WasPressedThisFrame())
            {
                bool armed = SkillUse?.Invoke()?.State == SkillUseState.Armed;
                _contextTarget = kind == TargetKind.Player && !armed && !IsBlocked(pointer) ? HoverTarget : 0;
                _contextFrom = pointer;
            }
            if (_contextTarget == 0) return;
            if ((pointer - _contextFrom).sqrMagnitude > ClickSlopPx * ClickSlopPx) _contextTarget = 0;
            else if (_skillCancel.WasReleasedThisFrame())
            {
                uint target = _contextTarget;
                _contextTarget = 0;
                if (!IsBlocked(pointer)) PlayerContextRequested?.Invoke(target, pointer);
            }
        }

        // SPEC-0018 FR-3: o Esc desarma a skill; false quando não há nenhuma armada.
        public bool TryCancelArmedSkill()
        {
            var skill = SkillUse?.Invoke();
            if (skill == null || skill.State != SkillUseState.Armed) return false;
            skill.Cancel();
            return true;
        }

        // An armed skill owns the mouse: the press uses it, the other button drops it; nothing walks, turns or attacks. A use
        // the rules refuse (a cast or delay on the ground, a wrong target) leaves it armed and changes nothing.
        void StepArmed(OwnSkillUse skill, bool over, int x, int y, uint unit, bool walkable, TargetKind kind)
        {
            bool cancel = false;
            var pointer = _position.ReadValue<Vector2>();
            if (_skillCancel.WasPressedThisFrame()) PressCancel(pointer);
            // SPEC-0018 FR-6: o botão direito sobre a interface, ao apertar ou ao soltar, não desarma.
            if (_skillCancel.WasReleasedThisFrame() && !_cancelBlocked && !IsBlocked(pointer)
                && (pointer - _cancelFrom).sqrMagnitude <= ClickSlopPx * ClickSlopPx) cancel = true;

            switch (RouteArmed(skill.ArmedTarget, _walk.WasPressedThisFrame(), cancel, over, unit))
            {
                case ArmedAction.UseUnit: skill.UseOnUnit(unit, _turnModifier.IsPressed()); break;
                case ArmedAction.UseCell: skill.UseOnCell(x, y); break;
                case ArmedAction.Cancel: skill.Cancel(); break;
            }
            ShowMouse(over, over && walkable, kind);
            Mark(over, over && walkable, x, y, kind);
        }

        bool IsBlocked(Vector2 pointer) => Blocked != null && Blocked(pointer);

        // A cada frame, inclusive nos que não enviam nada (SPEC-0021 FR-1, FR-2; PLAN-0021 4.5). A skill armada e o PlayOnce em
        // curso cobrem o Kind dentro do próprio MouseCursor.
        void ShowMouse(bool over, bool walkable, TargetKind kind)
        {
            if (Mouse == null) return;
            bool overUi = IsPointerOverUiOrOutside();
            Mouse.OverUi = overUi;
            if (CameraRotating?.Invoke() == true) Mouse.Kind = MouseCursorKind.Rotate;
            else if (overUi) Mouse.Kind = MouseCursorKind.Default;
            else Mouse.Kind = CursorFor(over, walkable, kind);
        }

        // Jogador, próprio, companheiro e pet não têm cursor de alvo: valem as regras do chão.
        static MouseCursorKind CursorFor(bool over, bool walkable, TargetKind kind)
        {
            switch (kind)
            {
                case TargetKind.Monster: return MouseCursorKind.Attack;
                case TargetKind.Npc: return MouseCursorKind.Talk;
                case TargetKind.Item: return MouseCursorKind.Pick;
                case TargetKind.Portal: return MouseCursorKind.Door;
            }
            // Apertar o botão no chão não muda o cursor, como no cliente original.
            return over && !walkable ? MouseCursorKind.NoWalk : MouseCursorKind.Default;
        }

        bool IsPointerOverUiOrOutside()
        {
            if (_actions == null) return false;
            var pointer = _position.ReadValue<Vector2>();
            var camera = ViewCamera();
            var window = camera != null ? camera.pixelRect : new Rect(0f, 0f, Screen.width, Screen.height);
            return !window.Contains(pointer) || IsBlocked(pointer);
        }

        void PressCancel(Vector2 pointer)
        {
            _cancelFrom = pointer;
            _cancelBlocked = IsBlocked(pointer);
        }

        int RepeatMs => World != null && World.Settings != null ? World.Settings.HoldRepeatMs : 500;
        int HoldAttackMs => World != null && World.Combat != null ? World.Combat.HoldAttackMs : 300;

        void Ask(OwnCharacter own, double now, int x, int y)
        {
            _askedAt = now;
            _askedX = x;
            _askedY = y;
            own.RequestWalk(x, y);
        }

        // PLAN-0021 4.5: a célula é marcada quando andável e o alvo não toma o aperto (monstro, item ou NPC).
        void Mark(bool over, bool walkable, int x, int y, TargetKind kind)
        {
            if (Cursor != null)
            {
                if (over && walkable && !TargetRules.TakesPress(kind)) Cursor.Show(x, y);
                else Cursor.Hide();
            }
            if (SkillCursor != null)
            {
                var use = SkillUse?.Invoke();
                SkillCursor.Update(use != null ? use.State : SkillUseState.Idle, use != null ? use.ArmedTarget : SkillTarget.Passive, over, x, y);
            }
        }
    }
}

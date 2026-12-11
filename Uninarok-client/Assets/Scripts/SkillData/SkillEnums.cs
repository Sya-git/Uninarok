using System;

namespace Uninarok.SkillData
{
    // SPEC-0014 FR-2..FR-7, plan 4.1.
    public enum DataSource : byte { Data, Server, Lead, Unknown, Imported }
    public enum SkillLanguage : byte { EnUs, PtBr, EsEs, Ko }
    [Flags] public enum SkillFlags : byte { None = 0, HideName = 1, HideCastBar = 2, HideCastAura = 4, Guild = 8, FreeCastNormal = 16, FreeCastReduced = 32, HealAmount = 64, NameOnUse = 128 }

    public enum CasterKind : byte { Player, Doram, Monster }
    public enum SkillAction : byte { None, Skill, Attack, Attack1, Attack2, Attack3, PickUp, Idle, Standby }
    public enum MotionOrigin : byte { Authored, ClientState, Default }

    public enum EffectPartKind : byte { Str, Sprite, Quad, Cylinder, Model, Procedural, Part, Ring, Spr, Shake, Sound }
    public enum EffectDirection : byte { None, CasterFacing, TowardTarget }

    // FirstHit e Interrupted (SPEC-0014 D44, D45) e Struck (D50: no alvo, quando o pacote de dano chega) ficam no fim: os
    // assets guardam o valor numérico.
    public enum SkillEffectRole : byte { Caster, Target, ToTarget, Ground, Casting, Hit, BeforeHit, Release, Success, FirstHit, Interrupted, Struck }

    public enum SkillConstantKey : byte { CastBarWidth, CastBarHeight, CastBarBorder, CastBarFill, CastBarBack, CastBarBorderColour, CastBarOverHead, SkillNameSeconds, BeforeHitLeadMs, UseHoldMinMs, AutoCounterStanceMs, TargetCursorAction, AutoCounterMsPerLevel }

    public enum SkillEffectAnswer : byte { Found, NoEffect, Missing }
}

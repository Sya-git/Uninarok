using System;
using UnityEngine;
using Uninarok.Audio;
using Uninarok.SkillData;

namespace Uninarok.World
{
    // stub de T4.1, substituído em T4.2 (PLAN-0015 4.6). Tudo lança NotImplementedException.

    public enum SkillPlaceKind : byte { Unit, Cell, Travel }

    /// <summary>Onde um efeito toca: numa unidade, numa célula, ou viajando de uma unidade a outra (PLAN-0015 4.6).</summary>
    public readonly struct SkillPlace
    {
        public readonly SkillPlaceKind Kind;
        public readonly uint UnitId, FromId, Launches, Arrives;
        public readonly short X, Y;

        public SkillPlace(SkillPlaceKind kind, uint unitId = 0, uint fromId = 0, uint launches = 0, uint arrives = 0, short x = 0, short y = 0)
        {
            Kind = kind; UnitId = unitId; FromId = fromId; Launches = launches; Arrives = arrives; X = x; Y = y;
        }
    }

    /// <summary>O jogador de efeitos visto pelos momentos (SPEC-0012 por trás); devolve um token que <see cref="Stop"/> aceita.</summary>
    public interface ISkillEffects
    {
        int Start(string asset, in SkillPlace place, in EffectPart part, bool loop);
        void Stop(int token);
    }

    /// <summary>O palco: onde estão as unidades e as células.</summary>
    public interface ISkillStage
    {
        bool TryUnit(uint id, out Transform unit);
        bool TryUnitPosition(uint id, out Vector3 p);
        Vector3 Cell(int x, int y);
    }

    public sealed class SkillMoments
    {
        public SkillMoments(SkillSettings s, int pendingParts = 4096, int activeParts = 2048, int groups = 1024) => throw new NotImplementedException();

        public void Use(SkillDatabase db, ISkillEffects effects, ISkillStage stage, ISoundCentre sounds, SoundCategory category) => throw new NotImplementedException();
        public int BeginGroup() => throw new NotImplementedException();
        public void StartEffect(int effectId, in SkillPlace place, uint startsAt, int group = -1, bool loop = false) => throw new NotImplementedException();
        public void EndGroup(int group) => throw new NotImplementedException();
        public void Advance(uint now) => throw new NotImplementedException();
        public void Clear() => throw new NotImplementedException();
    }
}

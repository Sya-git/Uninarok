using System;
using System.Collections.Generic;

namespace Uninarok.RoImport.Core.Skills
{
    /// <summary>Uma skill de um job em <c>skill_tree.conf</c>: nível máximo e pré-requisitos (por nome, SPEC-0019 4.1).</summary>
    public sealed class RoServerTreeSkill
    {
        public string Job;
        public string Skill;
        public int MaxLevel;
        public (string Skill, int Level)[] Needs = Array.Empty<(string Skill, int Level)>();
    }

    /// <summary>
    /// O <c>skill_tree.conf</c> do servidor, só para a listagem de conferência (SPEC-0019 4.1, D9). Stub da T1.1: lido na T1.6.
    /// </summary>
    public sealed class RoSkillTreeDb
    {
        public IReadOnlyList<RoServerTreeSkill> Skills { get; } = Array.Empty<RoServerTreeSkill>();

        public static bool TryRead(string text, out RoSkillTreeDb db, out string reason) =>
            throw new NotImplementedException("T1.6");

        public static bool TryReadFile(string path, out RoSkillTreeDb db, out string reason) =>
            throw new NotImplementedException("T1.6");
    }
}

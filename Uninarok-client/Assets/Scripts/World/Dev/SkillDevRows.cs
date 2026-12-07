using Uninarok.SkillData;

namespace Uninarok.World.Dev
{
    /// <summary>Uma linha da janela dev de skills (SPEC-0015 FR-3, PLAN-0015 4.10).</summary>
    public struct SkillDevRow
    {
        public int SkillId, Learned, Sp, Range;
        public SkillTarget Target;
        /// <summary>O servidor deixa subir a skill (<see cref="OwnSkill.Upgradable"/>, D19).</summary>
        public bool CanLearn;
    }

    /// <summary>
    /// As linhas da janela dev: as skills do job e as da cadeia <c>Parent</c> (D18), com nível 0 para as não aprendidas.
    /// </summary>
    public static class SkillDevRows
    {
        const int MaxChain = 16; // guarda contra uma cadeia circular no catálogo

        /// <summary>Preenche <paramref name="rows"/> (até o seu tamanho) e devolve quantas linhas pôs. Job desconhecido: 0.</summary>
        public static int Build(SkillDatabase db, int job, OwnSkills own, SkillDevRow[] rows)
        {
            if (db == null || own == null || rows == null) return 0;
            int count = 0;
            int current = job;
            for (int depth = 0; depth < MaxChain && count < rows.Length; depth++)
            {
                if (!db.TryGetJob(current, out var record)) break;
                var ids = db.SkillsOf(record);
                for (int i = 0; i < ids.Count && count < rows.Length; i++)
                {
                    int id = ids.Array[ids.Offset + i];
                    if (Listed(rows, count, id)) continue;
                    rows[count++] = RowOf(id, own);
                }
                if (record.Parent < 0) break;
                current = record.Parent;
            }
            return count;
        }

        static bool Listed(SkillDevRow[] rows, int count, int id)
        {
            for (int i = 0; i < count; i++)
                if (rows[i].SkillId == id) return true;
            return false;
        }

        static SkillDevRow RowOf(int id, OwnSkills own)
        {
            if (!own.TryGet(id, out var s) || s.Level <= 0) return new SkillDevRow { SkillId = id };
            return new SkillDevRow { SkillId = id, Learned = s.Level, Sp = s.Sp, Range = s.Range, Target = s.Target, CanLearn = s.Upgradable };
        }
    }
}

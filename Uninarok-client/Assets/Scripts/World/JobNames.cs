using System;
using Uninarok.ClientData;
using Uninarok.Networking.Data;

namespace Uninarok.World
{
    /// <summary>Nome da classe do personagem, pela msgstringtable (SPEC-0025 FR-3, FR-4; PLAN-0025 4.2).</summary>
    public static class JobNames
    {
        // O nome da classe está na msgstringtable; o cliente original liga a classe ao id no próprio executável, e a ligação é
        // repetida aqui.
        /// <summary>Id sem mapeamento ou sem a tabela: o identificador do PlayerJob.</summary>
        public static string Of(short job, bool female, ClientMessageTable table)
        {
            int id = MessageId(job, female);
            if (id > 0 && table != null && table.TryGet(id, out string name)) return name;

            string identifier = ((PlayerJob)job).ToString();
            return identifier.StartsWith("JOB_", StringComparison.Ordinal) ? identifier.Substring(4) : identifier;
        }

        static int MessageId(int job, bool female)
        {
            // Variações montadas usam o nome da classe.
            if (job == (int)PlayerJob.JOB_KNIGHT2) job = (int)PlayerJob.JOB_KNIGHT;
            else if (job == (int)PlayerJob.JOB_CRUSADER2) job = (int)PlayerJob.JOB_CRUSADER;
            else if (job == 4014) job = 4008;
            else if (job == 4022) job = 4015;
            // A 3ª classe transcendente tem o nome da normal.
            else if (job >= 4060 && job <= 4065) job -= 6;
            else if (job >= 4073 && job <= 4079) job -= 7;

            if (job >= 0 && job <= 12) return (female ? 874 : 861) + job;
            if (job == 20) return 969;
            if (job >= 14 && job <= 19) return (female && job <= 18 ? 964 : 958) + job - 14;
            if (job >= 4001 && job <= 4007) return (female ? 977 : 970) + job - 4001;
            if (job >= 4008 && job <= 4013) return (female ? 990 : 984) + job - 4008;
            if (job >= 4015 && job <= 4019) return (female ? 1002 : 996) + job - 4015;
            if (job >= 4054 && job <= 4059) return 1648 + job - 4054;
            if (job >= 4066 && job <= 4072) return 1654 + job - 4066;
            switch (job)
            {
                case 23: return female ? 1116 : 1115;
                case 24: return 1683;
                case 25: return 1684;
                case 4020: return 1001;
                case 4021: return 1007;
                case 4046: return female ? 1118 : 1117;
                case 4047:
                case 4048: return female ? 1120 : 1119;
                case 4049: return female ? 1122 : 1121;
                case 4218: return 3019;
                default: return 0;
            }
        }
    }
}

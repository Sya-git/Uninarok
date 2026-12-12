using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.Audio
{
    // SPEC-0017 FR-4, FR-6, plano 4.4: sons de acerto por tipo de arma, editáveis no inspector.
    public sealed class WeaponHitSounds : ScriptableObject
    {
        public const int None = -1, NonPlayer = -2, Types = 31;   // tipos 0..30; 0 = mão nua

        [Serializable]
        public struct Row
        {
            public string Name;          // "WEAPONTYPE_SWORD": rótulo no inspector
            public SoundCue Sound;       // o que toca; editável
            public SoundCue Imported;    // o que a última importação trouxe
        }

        public Row[] Rows = new Row[Types];    // índice = tipo
        public SoundCue NonPlayerSound;        // vazia; o importador não toca nela
        public Row BareSwing;                  // golpe de mão vazia (FR-6)

        // Devolve null quando não há som (silêncio): None, fora da tabela ou linha vazia.
        public SoundCue Of(int hit)
        {
            SoundCue cue = null;
            if (hit == NonPlayer) cue = NonPlayerSound;
            else if (Rows != null && hit >= 0 && hit < Rows.Length) cue = Rows[hit].Sound;
            return cue != null ? cue : null;
        }

        // As cues não nulas, para o preload de sessão. Aloca: não chamar por frame.
        public IReadOnlyList<SoundCue> Cues()
        {
            var cues = new List<SoundCue>();
            if (Rows != null)
                for (int i = 0; i < Rows.Length; i++)
                    Add(cues, Rows[i].Sound);
            Add(cues, BareSwing.Sound);
            Add(cues, NonPlayerSound);
            return cues;
        }

        public void Import(int type, string name, SoundCue fresh)
        {
            if (type < 0 || type >= Types) return;
            if (Rows == null || Rows.Length < Types) Array.Resize(ref Rows, Types);
            Rows[type].Name = name;
            Apply(ref Rows[type], fresh);
        }

        public void ImportBareSwing(SoundCue fresh) => Apply(ref BareSwing, fresh);

        // Só a linha não editada (Sound igual a Imported) recebe o som novo (plano D4).
        static void Apply(ref Row row, SoundCue fresh)
        {
            if (row.Sound == row.Imported) row.Sound = fresh;
            row.Imported = fresh;
        }

        static void Add(List<SoundCue> cues, SoundCue cue)
        {
            if (cue != null) cues.Add(cue);
        }
    }
}

using UnityEngine;

namespace Uninarok.World.UI
{
    /// <summary>
    /// Os valores dos nomes dos alvos e do aviso de coleta (SPEC-0021 FR-10, FR-13; PLAN-0021 4.7). Cores e posições são
    /// <b>Lead</b>: o dono as confere no jogo contra o cliente original.
    /// </summary>
    [CreateAssetMenu(menuName = "Uninarok/Target UI Settings", fileName = "TargetUiSettings")]
    public sealed class TargetUiSettings : ScriptableObject
    {
        public Color Player = Color.white;
        public Color Monster = new Color32(0xFF, 0xC6, 0xC6, 0xFF);
        public Color Npc = new Color32(0x94, 0xBD, 0xF7, 0xFF);
        public Color Item = new Color32(0xFF, 0xEF, 0x94, 0xFF);
        public Color Gm = new Color32(0xFF, 0xFF, 0x00, 0xFF);

        /// <summary>Ids de conta mostrados com a cor de GM.</summary>
        public int[] GmAccountIds = new int[0];

        /// <summary>
        /// Do ponto dos pés ao topo do nome, em pixels de painel; x para a direita, y para baixo. O nome fica centrado em x.
        /// </summary>
        public Vector2 UnitNameOffset = new Vector2(0f, 6f);
        public Vector2 ItemNameOffset = new Vector2(0f, 6f);

        /// <summary>Quanto tempo o aviso de coleta fica na tela.</summary>
        public float NoticeSeconds = 5f;
    }
}

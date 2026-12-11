using UnityEngine;
using Uninarok.Audio;

namespace Uninarok.World
{
    /// <summary>
    /// Os valores de engenharia de skills (PLAN-0015 4.9; todo valor por skill vem de <c>SkillDatabase</c>).
    /// <c>Settings/World/SkillSettings.asset</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "Uninarok/Skill Settings", fileName = "SkillSettings")]
    public sealed class SkillSettings : ScriptableObject
    {
        [Header("Uso próprio (4.3)")]
        [Tooltip("No máximo um pedido de caminhada em direção ao alvo a cada tanto, em ms.")]
        [Min(50)] public int ApproachRepeatMs = 200;
        [Tooltip("Sem resposta do servidor a um pedido de uso por tanto, em ms, o pedido é repetido.")]
        [Min(50)] public int ReplyWatchMs = 600;
        [Tooltip("Quantas vezes o pedido é repetido antes de desistir.")]
        [Min(0)] public int ReplyRetries = 2;

        [Header("Movimento do lançador (4.5)")]
        [Tooltip("Um movimento de outra origem dentro desta janela, em ms, vale como pulo rápido.")]
        [Min(0)] public int FastMoveWindowMs = 1000;

        [Header("Vista (4.7, 4.8)")]
        [Tooltip("Rótulos de nome de skill simultâneos.")]
        [Min(1)] public int LabelPool = 32;
        [Tooltip("Barras de cast simultâneas.")]
        [Min(1)] public int CastBars = 64;

        [Header("Som e unidades (4.6, 4.9)")]
        [Tooltip("A categoria dos sons de efeitos de skills.")]
        public SoundCategory EffectsCategory;
        [Tooltip("A cor da unidade de skill de chão sem efeito no catálogo.")]
        public Color UnitPlaceholderColour = new Color(1f, 0.5f, 0.1f, 0.5f);
        [Tooltip("Numa unidade de chão, a parte com duração recomeça tanto antes de acabar, em ms (8 ticks da referência, D34).")]
        [Min(0)] public int UnitRestartLeadMs = 128;

        [Header("Golpes alinhados (FR-16, 4.11)")]
        [Tooltip("Prazo, em ms, para o efeito dar os momentos de chegada dos golpes retidos; passado, volta à temporização do servidor.")]
        [Min(0)] public int HitAlignWaitMs = 1000;

        [Header("Um uso, dois pacotes (FR-10, 4.4)")]
        [Tooltip("Um SKILL_NO_DAMAGE e um SKILL_DAMAGE do mesmo lançador e skill a menos de tanto, em ms, um do outro são o mesmo uso.")]
        [Min(0)] public int UsedMergeMs = 200;
    }
}

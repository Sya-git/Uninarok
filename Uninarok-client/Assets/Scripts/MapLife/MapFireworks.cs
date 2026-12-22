using System;
using System.Collections.Generic;

namespace Uninarok.MapLife
{
    /// <summary>
    /// Fogos de artifício do clima (efeitos 297, 299 e 301; plano §4.18, FR-24). O servidor manda os três ao <c>@fireworks</c>;
    /// cada pedido toca de novo. O efeito em si é da tabela da SPEC-0014 e toca por <c>SkillMoments.StartEffect(id, SkillPlace(Unit, personagem))</c>;
    /// como <c>Uninarok.MapLife</c> não referencia o mundo, quem liga (T17.10) entrega dois delegates: <c>hasEffect</c> (o id está na
    /// tabela?) e <c>play</c> (toca o efeito no personagem). Id fora da tabela: um aviso por id. Thread principal.
    /// </summary>
    public sealed class MapFireworks
    {
        readonly Func<int, bool> hasEffect;
        readonly Action<int, uint> play;
        readonly Action<string> warn;
        readonly HashSet<int> warned = new HashSet<int>();

        /// <param name="hasEffect">Diz se o id está na tabela de efeitos.</param>
        /// <param name="play">Toca o efeito do id sobre a unidade (id do personagem).</param>
        /// <param name="warn">Recebe o aviso (padrão: <c>Debug.LogWarning</c>).</param>
        public MapFireworks(Func<int, bool> hasEffect, Action<int, uint> play, Action<string> warn = null)
        {
            this.hasEffect = hasEffect ?? throw new ArgumentNullException(nameof(hasEffect));
            this.play = play ?? throw new ArgumentNullException(nameof(play));
            this.warn = warn ?? UnityEngine.Debug.LogWarning;
        }

        /// <summary>Toca o fogo <paramref name="effectId"/> sobre o personagem. Falso (e um aviso, uma vez por id) se o id não está na tabela.</summary>
        public bool Play(int effectId, uint characterId)
        {
            if (!hasEffect(effectId))
            {
                if (warned.Add(effectId))
                    warn($"[MapFireworks] Fogo de artifício {effectId} não está na tabela de efeitos; nada toca.");
                return false;
            }
            play(effectId, characterId);
            return true;
        }

        /// <summary>Esquece os avisos já dados (troca de mapa).</summary>
        public void Reset() => warned.Clear();
    }
}

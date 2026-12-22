using UnityEngine;

namespace Uninarok.MapLife
{
    /// <summary>
    /// O que <see cref="MapEmitters"/> precisa da tabela de efeitos e do <c>SkillMoments</c> (SPEC-0014 e SPEC-0015) para tocar os
    /// efeitos do RSW (PLAN-0006 4.16). <c>Uninarok.MapLife</c> não referencia o mundo; quem liga (o <c>MapLifeBinder</c>) implementa.
    /// Thread principal.
    /// </summary>
    public interface IMapEffectPlayer
    {
        /// <summary>O id de preset está na tabela de efeitos.</summary>
        bool Has(int preset);

        /// <summary>
        /// Duração do efeito em ms, desde o disparo, quando todas as partes acabam sozinhas; zero ou menos quando alguma parte só acaba
        /// com o grupo (laço sem duração): esse efeito é disparado uma vez e não é relançado (não empilha).
        /// </summary>
        int DurationMs(int preset);

        /// <summary>Abre o grupo dos efeitos do mapa; negativo se não há grupo livre.</summary>
        int BeginGroup();

        /// <summary>Acaba o grupo: para os laços e cancela o que ainda não começou.</summary>
        void EndGroup(int group);

        /// <summary>Toca o efeito <paramref name="preset"/> em laço no ponto <paramref name="position"/>, no relógio <paramref name="now"/> (ms), no grupo.</summary>
        void Play(int preset, Vector3 position, int group, uint now);
    }
}

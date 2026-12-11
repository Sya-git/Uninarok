using System.Collections.Generic;

namespace Uninarok.World
{
    /// <summary>
    /// Onde o nível escolhido de cada skill (FR-4) é lembrado, por personagem (PLAN-0019 4.3, D14). O modelo da janela não conhece
    /// <c>PlayerPrefs</c>: quem liga a janela entrega a implementação (<c>PlayerPrefsSkillLevelStore</c>, em <c>Uninarok.World.UI</c>).
    /// </summary>
    public interface ISkillLevelStore
    {
        /// <summary>Preenche <paramref name="levels"/> (skill → nível escolhido) com o que foi gravado para o personagem; limpa antes. Sem dado: fica vazio.</summary>
        void Load(int characterId, Dictionary<int, int> levels);

        /// <summary>Grava o mapa inteiro (skill → nível escolhido) do personagem.</summary>
        void Save(int characterId, Dictionary<int, int> levels);
    }
}

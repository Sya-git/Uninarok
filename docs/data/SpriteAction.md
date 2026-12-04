# SpriteAction

- **Kind:** Enums compartilhados (tipos de animação de um sprite), um por família de sprite
- **Namespace:** `Uninarok.Units` (`PcAnimation`, `MonsterAnimation`, SPEC-0009; a SPEC-0007 endereça as animações por número)
- **Underlying type:** `byte`
- **Source of the values:** os próprios arquivos ACT, lidos via GRF (levantamento em [act-reference.md](../specs/0007-spr-act-pal-sprites/act-reference.md) §1). Os nomes de jogador seguem o visualizador de referência do dono (lista do Act Editor); os nomes de monstro são confirmados pelos eventos de som de `몬스터/poring.act` (walk carrega `poring_move.wav`, attack `poring_attack.wav`, hurt `poring_damage.wav`, die `poring_die.wav`).
- **Description:** O número de animação de uma ação ACT. Para um sprite direcional, **índice da ação = animação × 8 + direção**, sendo a direção a direção do sprite, 0 = frente, sentido horário ([UninarokPosition](UninarokPosition.md), não o valor da rede); para um sprite não direcional (item no chão, emote) o índice da ação é a animação. Os arquivos podem ter menos animações do que a família define; uma animação ausente não é um erro (a SPEC-0007 FR-5 diz o que é mostrado no lugar).

## PcAnimation (corpos de jogador, cabeças, acessórios de cabeça, vestimentas, armas, escudos)

104 ações = 13 animações × 8 direções em quase todo arquivo.

| Name | Value | First action index | Description |
|---|---:|---:|---|
| `Idle` | `0` | 0 | Em pé. |
| `Walk` | `1` | 8 | Caminhando. A ação 8 é caminhar de frente. |
| `Sit` | `2` | 16 | Sentado. |
| `PickUp` | `3` | 24 | Pegando um item. |
| `Standby` | `4` | 32 | Postura de prontidão após ser atingido ou em combate ("After Hit"). |
| `Attack1` | `5` | 40 | Ataque (padrão). |
| `Hurt` | `6` | 48 | Recebendo dano ("Hit"). |
| `Freeze1` | `7` | 56 | Pose congelada 1 (um quadro). |
| `Dead` | `8` | 64 | Deitado, morto. |
| `Freeze2` | `9` | 72 | Pose congelada 2 (um quadro; as cabeças usam uma imagem para as 8 direções). |
| `Attack2` | `10` | 80 | Ataque sem arma. |
| `Attack3` | `11` | 88 | Ataque com arma. |
| `Cast` | `12` | 96 | Conjurando uma magia. |

## MonsterAnimation (monstros, a maioria dos NPCs com mais de uma animação, homúnculos, mercenários)

| Name | Value | First action index | Description |
|---|---:|---:|---|
| `Idle` | `0` | 0 | Em pé. |
| `Walk` | `1` | 8 | Movendo-se. |
| `Attack` | `2` | 16 | Ataque. |
| `Hurt` | `3` | 24 | Recebendo dano. |
| `Die` | `4` | 32 | Morrendo; mantém o último quadro. |
| `Extra5`… | `5`+ | 40+ | Presente em arquivos com 48, 56, 64 ou 72 ações (ataques ou skills extras). O significado por arquivo ainda não é conhecido. |

## Sprites de animação única

| Family | Actions | Meaning |
|---|---|---|
| NPC (maioria) | 8 | `Idle` em 8 direções. |
| Item no chão | 1 | Uma animação, sem direção. |
| Emote (`이팩트/emotion`) | 98 | Uma ação por emote; índice da ação = id do emote (`ET_*` de `emotionlist.lub`). Candidato. |

## Notes

- Contagens de ações encontradas (conjunto de dados inteiro, por amostragem): jogadores 104 (um corpo tem 112); monstros 40, 64, 8, 48, 56, 72, 10, 16, 1; NPCs 8, 40, 48, 16, 10; homúnculos 64, 56.
- Um arquivo cuja contagem de ações não é múltiplo de 8 (1, 10, 41, 47 …) é tratado como não direcional, a menos que o plan decida o contrário.
- Consumidores: a importação de sprites (SPEC-0007) e as specs posteriores de exibição de personagem, monstro e NPC.

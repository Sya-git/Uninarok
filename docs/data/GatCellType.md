# GatCellType

- **Kind:** Enums compartilhados (`MapCellType`, `MapCellFlags`)
- **Namespace:** `Uninarok.Map` (assembly de runtime `Uninarok.Map`)
- **Underlying type:** `byte`
- **Source of the values:** o servidor de mapas Hercules, `map_gat2cell` em `src/map/map.cpp` (a árvore do Hercules neste repositório), que transforma o tipo de terreno de 32 bits do arquivo GAT nas flags de célula contra as quais o servidor verifica movimento e ataques. Os nomes são os do servidor: suas flags de célula `walkable`, `shootable` e `water` (`struct mapcell`), e suas verificações de célula e comentários para os tipos (chão caminhável, parede `CELL_CHKWALL`, água caminhável `CELL_CHKWATER`, penhasco `CELL_CHKCLIFF`). Os tipos 2, 4 e 6 não têm nome no servidor ("???") e são chamados `Type2`, `Type4`, `Type6`. Decidido pelo dono na SPEC-0005 (plan D2, 2026-11-18).
- **Description:** O tipo de terreno de uma célula GAT como armazenado no asset de dados do mapa, e as flags derivadas dele. O valor GAT bruto é um número de 32 bits. Os valores 0 a 6 são os tipos abaixo; qualquer outro valor (a célula ausente `-1`, um valor acima de 6, ou um valor com o bit 31 ligado, que o GRF chama de `Weird0` a `Weird9` e o documento do formato chama de flag de água do GAT 1.3) é "não reconhecido" no servidor e não recebe flag.

## MapCellType

| Name | Value | Walkable | Shootable | Water | Description |
|---|---:|:---:|:---:|:---:|---|
| `Walkable` | `0` | sim | sim | não | Chão caminhável. |
| `Wall` | `1` | não | não | não | Parede: nem caminhada nem ataques passam. |
| `Type2` | `2` | sim | sim | não | Sem nome no servidor; comporta-se como chão caminhável. |
| `Water` | `3` | sim | sim | sim | Água caminhável. |
| `Type4` | `4` | sim | sim | não | Sem nome no servidor; comporta-se como chão caminhável. |
| `Cliff` | `5` | não | sim | não | Penhasco ou vão: não caminhável, ataques e magias passam por cima (snipable). |
| `Type6` | `6` | sim | sim | não | Sem nome no servidor; comporta-se como chão caminhável. |
| `Other` | `255` | não | não | não | Qualquer outro valor bruto; o byte baixo do valor bruto é mantido no byte bruto da célula, e o mapa reporta `GatUnknownType` uma vez com os valores e uma contagem. |

## MapCellFlags (armazenadas por célula)

| Flag | Bit | Description |
|---|---:|---|
| `Walkable` | 0 | O `walkable` do servidor: um personagem pode ficar na célula e se mover por ela. |
| `Shootable` | 1 | O `shootable` do servidor: ataques à distância e magias passam sobre a célula. |
| `Water` | 2 | O `water` do servidor: a célula é água (tipo `Water`). |

## Notes

- A tabela é exatamente `map_gat2cell` e é fixada pelos `RoGatRulesTests` da SPEC-0005. Se a tabela do servidor mudar, este arquivo, `RoGatRules` e os testes mudam juntos.
- O servidor também marca uma célula `Walkable` (tipo 0) como água quando sua primeira altura está abaixo do nível da água do mapa vindo do RSW (`map_readgat`). Essa regra precisa do RSW e pertence à SPEC-0006.
- Os mapas de referência (prontera, izlude, prt_fild08, todos GAT 1.2) usam apenas os tipos 0, 1 e 5.
- Consumidores: `MapData` (SPEC-0005), os gizmos dos dados do mapa e as regras de movimento da jogabilidade.

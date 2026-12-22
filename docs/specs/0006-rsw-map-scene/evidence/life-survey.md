# Levantamento de vida do mapa

Evidência de planejamento da revisão de 2026-12-20 (PLAN-0006 §4.11, T12.1). Este arquivo recebe depois o relatório de
`Tools/Ragnarok/Reports/Map Life Survey…` (T12.11); por ora só registra a água por zonas do GND.

## Água do GND: membros do GRF (T12.1)

`GRF.FileFormats.GndFormat.Gnd.Water` (`GRF.FileFormats.RswFormat.WaterData`):

| Membro do GRF | Campo de `RoGndWater` |
|---|---|
| `WaterSplitWidth` | `SplitWidth` |
| `WaterSplitHeight` | `SplitHeight` |
| `Zones` (`List<RswWater>`), na ordem do arquivo | `Zones` |
| `RswWater.Level` | `RoGndWaterZone.Level` |
| `RswWater.Type` | `Type` |
| `RswWater.WaveHeight` | `WaveHeight` |
| `RswWater.WaveSpeed` | `WaveSpeed` |
| `RswWater.WavePitch` | `WavePitch` |
| `RswWater.TextureCycling` | `TextureCycling` |

Para o GND 1.7 o GRF não devolve nulo: devolve um bloco 1x1 sem zonas. O reader só copia a água quando a versão é 1.8 ou maior; no 1.7, `RoGnd.Water` fica nulo.

## Valores lidos dos GRFs (2026-12-20)

| Mapa | GND | Divisão | Zonas | Nível | Tipo | Altura | Velocidade | Pitch | Período |
|---|---|---|---|---|---|---|---|---|---|
| icecastle | 1.9 | 3 x 9 | 27 | 20, 7, 3, -34, -71, -105 (por zona, abaixo) | 10 | 1 | 1 | 50 | 3 |
| jor_back3 | 1.9 | 8 x 8 | 64 | -28 (63 zonas) e 100 (zona 49) | 10 | 0,5 | 2 | 50 | 3 |
| 1@iwp | 1.9 | 1 x 1 | 1 | 10 | 10 | 1 | 1 | 2 | 3 |
| bl_grass | 1.8 | 1 x 1 | 1 | 18 | 0 | 1 | 2 | 50 | 3 |

Níveis por zona, na ordem do arquivo (os demais campos são iguais em todas as zonas do mapa):

- icecastle (27): 20 x9, 7, 7, 20, 7, 7, 20, 20, 3, 20, 20, -34, 20, 20, -71, 20, 20, -105, 20.
- jor_back3 (64): -28 em 63 zonas e 100 na zona de índice 49.

Nota: a primeira versão desta tabela vinha de uma listagem parcial (só as 12 primeiras zonas) e dava 2 níveis em icecastle e 1 em jor_back3; os valores acima são os completos.

Os testes `RoGndWaterReaderTests` (T12.2, ativos desde a T12.3) conferem estes valores e a cópia contra o próprio GRF.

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

`Gnd.Water` é nulo no GND 1.7.

## Valores lidos dos GRFs (2026-12-20)

| Mapa | GND | Divisão | Zonas | Nível | Tipo | Altura | Velocidade | Pitch | Período |
|---|---|---|---|---|---|---|---|---|---|
| icecastle | 1.9 | 3 x 9 | 27 | 20 e 7 | 10 | 1 | 1 | 50 | 3 |
| jor_back3 | 1.9 | 8 x 8 | 64 | -28 | 10 | 0,5 | 2 | 50 | 3 |
| 1@iwp | 1.9 | 1 x 1 | 1 | 10 | 10 | 1 | 1 | 2 | 3 |
| bl_grass | 1.8 | 1 x 1 | 1 | 18 | 0 | 1 | 2 | 50 | 3 |

Os testes `RoGndWaterReaderTests` (T12.2, ignorados até a T12.3) conferem estes valores e a cópia contra o próprio GRF.

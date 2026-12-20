# Medição da água parada no Profiler (SPEC-0006 FR-31)

Data: 2026-12-20. Teste: `Assets/Tests/PlayMode/World/Water/WaterIdleAllocationPlayTests.cs` (PlayMode, editor, Windows).

## Método
- Carrega a cena do mapa, desliga as câmeras da cena e põe uma câmera própria sobre o bounds do renderer de `Water`, renderizando em RenderTexture 1920x1080 (vsync desligado durante o teste).
- 20 quadros de aquecimento; depois 8 blocos de 30 quadros alternando `Water` ligado e desligado (4 blocos por condição, 120 quadros medidos por condição; os 2 quadros após cada troca são descartados). A alternância faz o ruído do editor cair nas duas condições.
- `ProfilerRecorder` "GC Allocated In Frame" (Memory). Critério: mediana por quadro com água <= sem água.
- Controle: uma alocação deliberada de 64 KiB num quadro é vista (base 24.901 B, com alocação 90.5 KB).
- Registro, sem limite: "Main Thread" (Internal) e "GPU Frame Time" (Render).

## Resultado
| Mapa | Quads da malha de água | GC mediana B/quadro com / sem | GC média com / sem | GPU ms com / sem (amostras) |
|---|---|---|---|---|
| izlude | 13.839 | 24.677 / 24.677 | 24.734 / 25.252 | 1,68 / 1,39 (6/8) |
| prontera | 477 | 24.677 / 24.677 | 24.736 / 24.730 | 6,45 / 5,93 (6/8) |
| prt_fild08 | 2.504 | 24.677 / 24.677 | 24.736 / 24.731 | 8,56 / 1,02 (13/8) |

A água parada não adiciona alocação por quadro: a mediana é idêntica com e sem. Os 24,7 KB por quadro são fundo do editor (iguais nas duas condições); picos isolados de ~87 KB apareceram uma vez, em quadro sem água.

## Limitações
- GPU: o "GPU Frame Time" do editor devolve poucas amostras válidas (6 a 13 de 120 quadros), então os ms são indicativos, não comparáveis com rigor; em prt_fild08 a diferença (8,6 contra 1,0 ms) vem de poucas amostras. Sem orçamento na spec; só registro.
- "Main Thread" ficou preso a ~16,6 ms (o editor limita o quadro), então não diz nada sobre custo de CPU.
- Os quads acima são os da malha de água, os mesmos 13.839, 477 e 2.504 da conversão (índices ÷ 6). Mapa maior que izlude, iz_dun02 (31.044 cubos), não foi medido: não está convertido.

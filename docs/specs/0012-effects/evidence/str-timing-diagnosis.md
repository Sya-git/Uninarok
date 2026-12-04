# Diagnóstico de timing de STR: hasty_fire_in_the_hole_7x7.str (bug do owner, preview T8)

Relato do owner: (A) nossa reprodução é quase 2x mais rápida que o GRF Editor, (B) mostramos 69 frames onde o GRF mostra 70.

## Medições

Fonte: a gravação do owner (10,118 s, 1904x928), reproduzida no navegador embutido; painel "Str preview" do GRF Editor, em loop. O brilho do painel de preview foi amostrado por frame de vídeo para achar os inícios de ciclo; o contador "Frame: n / N" foi lido em dois momentos.

| Grandeza | GRF Editor (vídeo) | Nosso (EffectAsset importado, plano 4.2) |
|---|---|---|
| fps do header / contagem de frames (asset) | n/a | 60 / 70 (17 camadas) |
| Texto do contador | "Frame: n / 70", base 0, último mostrado 69 (lido em +1,50 s do ciclo: 69) | rótulo do preview "frame n/69" (denominador = último índice de um loop, EffectPreviewMath.LastFrame) |
| Inícios de ciclo no vídeo | 5,184 s, 6,684 s, 8,185 s | n/a |
| Um ciclo | 1,500 s (dois ciclos consecutivos idênticos a 1 ms) | 70 / 60 = 1,1667 s (Length = EffectSampler.Length) |
| Taxa | 70 frames / 1,5 s = 46,7 frames por segundo | 60 frames por segundo (frame = Age x fps, StrPart.Tick) |
| Contador em +0,75 s dentro de um ciclo | 36 | 45 |
| Primeiro pico visível (brilho) | +0,12 s | +0,09 s (mesmo keyframe, 5,6 frames a 60 fps) |

Razão ciclo GRF / nosso = 1,29, não 2.

## Achados

- (A) A hipótese "fps / 2" é rejeitada: daria 70 / 30 = 2,33 s por ciclo; o vídeo mostra 1,5 s. A taxa do GRF (46,7 por segundo, cerca de 21,4 ms por frame) não é uma função simples do fps 60 do header (nem fator 2 nem 1). Parece ser o timer de preview do próprio GRF Editor (um tick nominal de 20 ms mais overhead), mas o vídeo não consegue provar isso; só um arquivo foi gravado. Nossos 1,167 s são exatamente a regra do plano (FrameCount / Fps, D29) e somos 1,29x mais rápidos que o GRF, o que pode dar a sensação de "quase 2x".
- (B) A faixa de índices de frame é a mesma: ambos mostram 0..69 em loop. O GRF imprime o denominador como a contagem de frames do header (70), nós imprimimos o último índice (69, loop) como denominador. É uma diferença de rótulo; nenhum frame é descartado (nosso asset tem FrameCount 70, Length 70/60 s).
- A taxa do cliente real é desconhecida aqui (nenhuma evidência do cliente foi lida); o timer do GRF Editor não é evidência da taxa do cliente.

## Decisão necessária (nenhum código alterado)

Mudar a taxa de reprodução mudaria o plano 4.2 / D29 (duração = FrameCount / Fps) e o significado de "taxa de frames" em FR-3 / FR-4, então fica para o owner. Opções:

1. Manter o fps do header (atual). Corresponde aos dados do próprio arquivo; 1,29x mais rápido que o preview do GRF Editor.
2. Adicionar um fator de velocidade de STR em EffectSettings (por exemplo 46,7 / 60 = 0,78) para igualar a aparência do GRF Editor. Uma constante tirada de um timer de preview, não do arquivo; não recomendado a menos que se mostre que a taxa do cliente coincide.
3. Apenas rótulo: mostrar "n / FrameCount" como o GRF (denominador de um loop 70 em vez de 69), sem mudança de timing.

## Medição na janela real (T8.7)

`RoEffectPreviewWindow` aberta e com foco, `hasty_fire_in_the_hole_7x7.str` em loop a velocidade 1, `Age` amostrado a cada `EditorApplication.update` por 4,0 s de tempo real (cerca de 67 updates por segundo): o loop fechou em 1,150 s, 2,321 s, 3,491 s de tempo real, então um ciclo é 1,170 s de tempo real para 1,1667 s de tempo do modelo. Taxa de 1,00 segundo de modelo por segundo real (60 frames por segundo real). Sem tick duplo nem velocidade dobrada: a janela dá tick uma vez por `OnUpdate`. O "quase 2x" é o preview do GRF Editor ser mais lento (1,5 s por ciclo), não a nossa janela ser rápida. Código de timing inalterado. O rótulo do scrubber agora diz `frame n / FrameCount` (opção 3 acima).

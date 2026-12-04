# Spike T0.3: ordem de desenho e custo de submeshes (SPEC-0012 FR-3, FR-9; plano §4.5, D4, R3)

**Resultado:** a ordem dos submeshes **se manteve** em todos os casos, nas duas ordens, com o SRP Batcher ligado e desligado. Sob a carga do FR-9, o design de submeshes custa cerca de **2,0 ms** por frame acima de uma linha de base vazia, e o fallback de renderer por camada custa cerca de **10,1 ms** (editor, números abaixo). D4 se mantém: a ordem dos submeshes é o design, e o fallback não é necessário. O fallback seria cerca de 5x mais caro de qualquer forma.

## Configuração

| | |
|---|---|
| Unity | 6000.7.0b7, URP 17.7.0, renderer `PC_RPAsset`, espaço de cor linear, vSync 0 |
| Gráficos | Direct3D 12, NVIDIA GeForce RTX 4060 Ti; CPU Intel Core i5-14600KF |
| Onde | **Editor, modo de edição** (não é build, não é play mode), conduzido via Unity-MCP `script-execute`. Uma câmera desabilitada renderiza com `Camera.Render()` em uma RenderTexture. O culling mask da câmera é só a layer 31. |
| Conteúdo descartável | Compilado em memória por `script-execute`: shader criado com `ShaderUtil.CreateShaderAsset`, todos os objetos `HideFlags.HideAndDontSave`, destruídos no final. Nada foi escrito em `Assets/`. Depois: 0 objetos restantes, 0 shaders restantes, cena não suja. |
| Shader | Substituto de `Uninarok/RoEffect` (plano §4.5): URP unlit `UniversalForward`, fila Transparent (3000), `Blend [_SrcBlend] [_DstBlend]`, `ZWrite Off`, `Cull Off`, `ZTest LEqual`, cor de vértice × textura, CBUFFER `UnityPerMaterial` (compatível com SRP Batcher), keyword `_FACING_CAMERA` (expansão de billboard ao longo dos eixos right e up da câmera a partir da origem do objeto). |
| Mesh | Layout do plano §4.5: vértice de 24 bytes, um `Mesh` por instância, um submesh por camada em ordem, índices de 16 bits, `SetVertexBufferData` a partir de um `NativeArray` com `DontValidateIndices \| DontRecalculateBounds \| DontNotifyMeshUsers \| DontResetBoneBounds`, bounds definidos uma vez, `Renderer.SetSharedMaterials`. Sem sombras, sem light probes nem reflection probes. |
| Fallback | Plano D4: um `MeshRenderer` filho (mesh próprio de 4 vértices ou cilindro) por camada, `sortingOrder` = índice da camada, um `SortingGroup` em cada raiz de instância. |

## 1. Ordem de desenho (R3)

Duas ou mais camadas preenchem os mesmos pixels, um submesh por camada. Cada camada tem seu próprio material. A cor vem da textura do material, não da cor de vértice, então uma reordenação por material ou estado não poderia passar despercebida. Os materiais são criados em ordem fixa: vermelho primeiro, então seu instance id é menor. A "ordem A" lista os materiais na ordem de criação e a "ordem B" os inverte. Se o pipeline ordenasse por id de material ou estado, uma das duas ordens falharia. O pixel central de uma RenderTexture linear 64×64 é lido de volta e comparado com a cor esperada (tolerância ±2 de 255).

| Caso | SRP Batcher ligado | SRP Batcher desligado |
|---|---|---|
| 2 camadas, alpha 1, ordem A (vermelho, verde): verde por cima | manteve | manteve |
| 2 camadas, alpha 1, ordem B (verde, vermelho): vermelho por cima | manteve | manteve |
| 2 camadas, alpha 0,5, ordem A: esperado (64,128,0) | manteve | manteve |
| 2 camadas, alpha 0,5, ordem B: esperado (128,64,0) | manteve | manteve |
| Blend misto: alpha vermelho, depois verde aditivo (SrcAlpha/One) = amarelo | manteve | manteve |
| Blend misto: verde aditivo, depois alpha vermelho = vermelho | manteve | manteve |
| Variante `_FACING_CAMERA`, ordem A | manteve | manteve |
| Variante `_FACING_CAMERA`, ordem B | manteve | manteve |
| 12 camadas (12 materiais, variantes de keyword misturadas): ordem de criação, invertida, 4 permutações aleatórias; o último submesh fica por cima | manteve (6/6) | manteve (6/6) |
| Duas instâncias em profundidades diferentes, perto sobre longe, ambas as ordens de criação | manteve (2/2) | manteve (2/2) |
| Fallback (renderers por camada + SortingGroup), ordem A e ordem B | manteve (2/2) | manteve (2/2) |

Total: **36 de 36 mantiveram, 0 falharam.** Os casos de meio alpha batem com a aritmética exata de blend para cada ordem, então as camadas foram desenhadas na ordem dos submeshes, e não apenas com a camada certa por cima. Dentro de um mesmo renderer, o URP desenha os submeshes de um mesh transparente em ordem de índice. O material, seu instance id, a variante de keyword e o estado de blend não os reordenam. A ordenação de trás para frente por renderer entre instâncias continua valendo.

## 2. Custo sob a carga do FR-9

**Carga** (a mesma para os dois designs): 300 efeitos em uma grade de 20 × 15, 2 unidades de distância, todos à vista.
- 180 efeitos tipo STR com 12 camadas voltadas para a câmera cada (a média da pesquisa é 8,5 camadas por arquivo: 25.598 camadas em 2.995 arquivos).
- 60 efeitos de cilindro autorados: 2 tiras de cilindro com 16 lados (34 vértices cada) e 1 quad de chão.
- 60 efeitos de quad autorados: 2 quads voltados para a câmera.

Isso dá 2.460 partes no total. 100 efeitos estão em transforms móveis: a cada três efeitos, uma mistura de todos os tipos, movida a cada frame. Os vértices de cada parte são reescritos e enviados a cada frame (pior caso). Os materiais são 8 texturas (alpha radial 64×64) × (alpha, aditivo) × (objeto, facing) = 32. O aditivo é usado em cerca de um quarto das partes. A câmera é perspectiva, FOV 50, em (0, 18, −18) olhando para (0, 0, 14). Cada medição roda 30 frames de aquecimento e depois tira a média de **300 frames**.

**Colunas:**
- **Update**: o trabalho de C# por frame: mover transforms, escrever vértices (um substituto do sampler) e `SetVertexBufferData`. *Write* é apenas a parte de escrita de vértices.
- **Render()**: o tempo de CPU de `Camera.Render()`.
- **Frame, pipelined**: o tempo real dos 300 frames mais uma sincronização de GPU no final, dividido por 300. É a vazão por frame e o número a comparar.
- **Frame, sync each**: um `AsyncGPUReadback.WaitForCompletion` de 1 pixel a cada frame. Mede latência: é dominado pela latência do readback no editor, não depende da resolução e é mantido só por completude.

A sincronização de GPU é a única medida de GPU. Não existe contador de GPU profiler para renders manuais de câmera.

### Alvo 1920×1080

| Design | Renderers | Update ms (write) | Render() ms | **Frame ms, pipelined** | Acima da linha de base | Frame ms, sync each | Alocação gerenciada no update |
|---|---|---|---|---|---|---|---|
| Linha de base (sem efeitos) | 0 | 0 | 1,449 | **1,764** | n/a | 1,992 | 0 B |
| Submesh (design do plano) | 300 | 2,245 (1,060) | 1,482 | **3,758** | **+1,99** | 8,976 | 0 B |
| Submesh + `Mesh.MarkDynamic` | 300 | 2,244 (1,052) | 1,455 | **3,772** | +2,01 | 8,699 | 0 B |
| Fallback (renderers por camada + SortingGroup) | 2.460 | 6,803 (1,196) | 5,018 | **11,901** | **+10,14** | 18,053 | 0 B |

### Alvo 480×270 (mesma carga, para separar o custo de preenchimento)

| Design | Update ms (write) | Render() ms | **Frame ms, pipelined** | Acima da linha de base | Frame ms, sync each |
|---|---|---|---|---|---|
| Linha de base | 0 | 0,737 | **1,184** | n/a | 2,284 |
| Submesh | 2,356 (1,120) | 1,624 | **4,007** | +2,82 | 10,496 |
| Submesh + MarkDynamic | 2,282 (1,069) | 1,554 | **3,954** | +2,77 | 8,029 |
| Fallback | 5,914 (1,202) | 5,116 | **11,159** | +9,98 | 18,002 |

Uma execução anterior com a mesma carga e o mesmo código, antes de a coluna pipelined ser adicionada (a sincronização era feita só por frame), deu o mesmo quadro: update de submesh 2,3 ms + Render() 1,5 ms, e update de fallback 7,3 ms + Render() 4,7 ms, tanto em 1920×1080 quanto em 480×270.

## Leitura

- **Ordem:** a ordem dos submeshes se mantém, então o design do plano (D4) está confirmado e o fallback de D4 não é necessário. Nenhuma mudança no plano.
- **Custo, submesh vs fallback:** o fallback é cerca de 5x mais caro. Precisa de 2.460 renderers em vez de 300: `Render()` custa 3,4× mais (culling e ordenação de 8× os renderers), e os uploads custam cerca de 4,7× mais (2.460 chamadas de `SetVertexBufferData` em vez de 300). O fill rate não é o limite em nenhum dos designs: o custo quase não muda de 1080p para 270p.
- **Frente ao guia de 1 ms do FR-9** (um guia, não aprovado/reprovado): o design de submeshes mede cerca de 2 ms acima da linha de base no **editor**, sob uma mistura de pior caso em que toda parte muda a cada frame.
  - Cerca de 1,0 ms disso é a escrita de vértices, um substituto de `EffectSampler`. No editor isso roda em Mono JIT com as verificações de segurança de `NativeArray` ligadas.
  - Cerca de 1,2 ms são os 300 uploads (cerca de 4 µs cada).
  - `Render()` acrescenta só cerca de 0,03 ms sobre a linha de base em 1080p.
  - Um build de desenvolvimento ou release remove as verificações de segurança e o overhead do editor. T10.9 (captura do Profiler pelo owner em um build) é onde se obtém o número real.
- **`Mesh.MarkDynamic`:** nenhuma diferença mensurável em D3D12 (dentro do ruído). Não há razão para adicioná-lo.
- **GC:** 0 B de alocação gerenciada por frame no caminho de update nos dois designs, o que é consistente com FR-9. A verificação do frame inteiro é T9.3.

## Observação para T5.3 (`EffectMeshWriter`), não é mudança de plano

O Unity exige os atributos de vértice na ordem do enum `VertexAttribute` dentro de um stream: Position, …, Color, …, TexCoord0. Assim, o `EffectVertex` de 24 bytes deve ser organizado como **float3 position, Color32 color, float2 uv**, que é o layout usado aqui. O plano §4.5 lista os membros como "float3 position, float2 uv, `Color32`". Essa lista não define a ordem dos bytes, mas um struct declarado nessa ordem não corresponderia a um layout válido de `SetVertexBufferParams`.

# PLAN-0012: Efeitos

| Implements | [spec.md](spec.md) (SPEC-0012, approved) | Status | Implemented | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

> Este arquivo define o **como**. Os IDs de requisito (`FR-n`) referem-se ao `spec.md`. As regras compartilhadas de importação (caminhos, fonte, writer, ledger, relatório, lote, menu, placeholders) estão no [PLAN-0002](../0002-ro-import-foundation/plan.md); o padrão de um asset por arquivo, `SpriteActor`/`SpriteSystem` e o padrão de preview estão no [PLAN-0007](../0007-spr-act-pal-sprites/plan.md); os sprites de efeito por nome estão no [PLAN-0008](../0008-sprite-catalog/plan.md) (`SpriteCatalog.TryGetEffect`); os modelos estão no [PLAN-0003](../0003-rsm-models/plan.md) (`RoImport.Model`); a orientação da câmera e o palco de preview do composer estão no [PLAN-0009](../0009-unit-display/plan.md); a linha de comando de dev e a conexão das ferramentas de dev estão no [PLAN-0010](../0010-world-session/plan.md) §4.12. Os fatos do formato STR, a semântica de amostragem, os códigos de blend, a escala e as regras das entradas autorais (amostragem de quad e cylinder, §4.2) estão documentados em **[str-reference.md](str-reference.md)** (escrito em T0.1, normativo para o seu tema, atualizado no mesmo commit do código que descreve). Os parâmetros das linhas `part`, `ring` e `spr` (FR-12, FR-13) têm como referência normativa **[effect-parameters.md](effect-parameters.md)**: significado, unidade e padrão de cada parâmetro; as regras de combinação que o importador aplica (§4.13) são acrescentadas a ele no mesmo commit do parser.

## 1. Restrições e premissas

Atende FR-1, FR-2, FR-3, FR-4, FR-7, FR-9, FR-10 (restrições nas quais todas as seções se apoiam).

- **Nenhum pacote novo e nenhuma biblioteca de terceiros.** Todo tipo de efeito é desenhado pela nossa própria família de players com um único shader URP escrito à mão: STR (D3, D15) e os tipos autorais quad, cylinder e procedural (D5, FR-4, FR-7), sobre o mesmo escritor de malha, os mesmos materiais e pools; sem sistema de partículas, sem VFX Graph, sem compute shader (decisão do dono 2026-11-24, spec FR-4 e §6), de modo que os efeitos rodam em todo alvo URP em que o cliente roda, `Mobile_RPAsset` incluído. `Packages/manifest.json` não muda; o carregamento é por Addressables (já usado pelo PLAN-0008/0009); o arquivo STR é lido pela **biblioteca GRF** existente (`GRF.dll`, namespace `GRF.FileFormats.StrFormat`: `Str`, `StrHeader`, `StrLayer`, `KeyFrame`, `TextureNames`, `Fps`, `MaxKeyFrame`, `Layers`, `KeyFrames`, auxiliares de interpolação; nomes vistos nos metadados da DLL, membros confirmados em T0.1). Como o PLAN-0002 §1 exige, o código do importador nunca faz parse de bytes de arquivo; a única exceção, como o PLAN-0007 D11/D14(f) fez para SPR, é uma checagem de cabeçalho dos primeiros 8 bytes (magic e versão) para distinguir uma versão não suportada de um arquivo corrompido.
- **Fatos do STR verificados em bytes reais** (`sprite/이팩트/jong_mini.str`, lido em 2026-11-24): magic `STRM`, versão `0x94`, taxa de quadros 60, contagem de quadros 100, depois a contagem de camadas e 16 bytes reservados; cada camada lista seus nomes de textura em slots fixos de 128 bytes (`jong0001.bmp` … `jong0014.bmp`, `freeze_ice_part.bmp`), depois seus keyframes. **Fatos da referência (lead)** (roBrowserLegacy, usados como fatos, nada copiado): keyframe = frame, tipo (0 base, 1 delta por quadro), posição (2 floats), uv (8), cantos xy (8: quatro x depois quatro y), aniframe, anitype (0..4), delay, ângulo (1024 unidades por volta), cor (4 floats, 0..255), blend de origem e de destino (códigos de blend do Direct3D), mtpreset; somente a versão `0x94`; canvas de 640 de largura, centro da arte (320, 320) na posição do efeito, meia célula mais abaixo; 35 pixels STR por célula; billboard esférico; o fragmento descarta o preto puro. Todo valor da referência vai para dados (§4.6 `EffectSettings`, str-reference.md) e é marcado como duvidoso até que T0.1/T7 o confirmem. A regra de interpolação de keyframes derivada da referência é **aceita pelo dono** (FR-3, D17); T0.1 ainda a compara com a interpolação própria do GRF e o dono confirma o resultado visualmente.
- **Estado dos dados de trabalho (Glob, 2026-11-24).** O dono extraiu os arquivos de efeito: 2.995 `.str` em `texture/effect/` (311 na raiz) mais `sprite/이팩트/jong_mini.str`; 21.757 arquivos de imagem em `texture/effect/`; 168 sprites de efeito já importados pelo SPEC-0007/0008 em `Art/Imported/sprite/이팩트/`; 179 arquivos em `luafiles514/lua files/effecttool/` (tabelas de ferramenta por mapa e seus wavs). A verificação do FR-1 dá as contagens autoritativas (§4.9). O modelo da armadilha da lista obrigatória, `model/외부소품/트랩01.rsm`, está presente (`Assets/Editor/GRF Resources~/data/model/외부소품/트랩01.rsm`). Existem texturas em várias pastas com um mesmo nome (`freeze_ice_part.bmp` em 28 pastas) e com duas extensões (`pok1.bmp` e `pok1.tga`, `met_ball.bmp` e `.tga`); conforme a spec (FR-2, §6) as duas extensões são **texturas diferentes**, ambas importadas, e uma busca por nome simples prefere `.tga` (§4.3, D7, D16).
- **Busca de textura verificada em dois arquivos**: `texture/effect/new_splash/new_splash.str` encontra `splash_00…19.bmp` na própria pasta; `sprite/이팩트/jong_mini.str` encontra `jong0001.bmp` e `freeze_ice_part.bmp` apenas em `texture/effect/` (ordem do FR-2: pasta própria, depois a raiz).
- **Portal de warp (FR-7)**: nenhum STR nos dados nomeia um warp; o efeito da referência para o NPC de warp (`EF_WARPZONE2` em `src/DB/Effects/EffectTable.js` do roBrowserLegacy) são duas partes `CYLINDER` em `texture/effect/ring_blue.tga` e um quad texturizado voltado para a câmera (seu tipo de parte `3D`) em `texture/effect/pok1.tga`, ambos presentes. Portanto os arquivos do portal de warp são três **entradas autorais** (dois `.cylinder`, um `.quad`) desenhadas pelo nosso próprio player (FR-4, FR-7, §4.7); nenhum código procedural é necessário para elas.
- **Tipos autorais, fatos da referência** (roBrowserLegacy `src/Renderer/Effects/Cylinder.js` e `Cylinder.vs`, `ThreeDEffect.js`, `src/Renderer/SpriteRenderer.js`; lidos em 2026-11-24, só fatos, nada copiado; todo valor vai para os dados do `EffectAsset`, marcado como duvidoso, §4.2, §4.7):
  - *Cylinder*: um tubo aberto (sem tampas) de 20 lados por padrão, anel inferior na altura 0 e anel superior em `height`, raio inferior e superior em células ao redor da posição do efeito; textura u = índice do lado / lados × uma repetição horizontal (1 por padrão), v = 1 embaixo e 0 em cima. Ao longo de uma duração (t normalizado ∈ [0, 1]) o modo de animação 3 do warp escala os dois raios por (1 − t) e a altura linearmente até o máximo em t = 0,5 e de volta a 0 em t = 1; `fade` eleva o alfa de 0 a `alphaMax` no primeiro quarto e o reduz a 0 no último quarto; `rotate` o gira em torno do eixo vertical; cor rgb; com teste de profundidade, sem escrita de profundidade.
  - *Quad voltado para a câmera* (tipo `3D`): um billboard de tamanho `size` em pixels de sprite (35 por célula, como STR e sprites), cor rgb, alfa `alphaMax` com `fadeIn` no primeiro quarto e `fadeOut` no último; posição movida linearmente ao longo de t de um deslocamento inicial a um final, cada um sorteado em uma caixa uma vez por execução (D19) (brilho do warp: x e y iniciais em ±3 células, z 0; x e y finais 0, z em 0..4 células); ângulo constante ou linear de `angle` a `toAngle`.
  - *Blend*: ambos desenham com fator de origem SrcAlpha e fator de destino escolhido por `blendMode` a partir da tabela própria da referência (1 Zero, 2 One, 3 SrcColor, 4 OneMinusSrcColor, 5 DstColor, …), de modo que o `blendMode: 2` do warp é SrcAlpha / One (aditivo). Essa tabela difere dos códigos D3D do STR; os assets autorais guardam códigos D3D (SrcAlpha = 5, One = 2) para a única tabela `EffectBlend` (§4.5), convertidos à mão quando a entrada é criada.
  - *Tempo*: duração em milissegundos, reiniciada enquanto `repeat`; as duplicatas e seus atrasos são dados por parte do SPEC-0014 (não são daqui).
- Unity 6000.7.0b7, URP 17.7, somente a thread principal para toda chamada Unity (importação, reprodução, preview). Coordenadas: 1 cubo = 1 u, 1 célula GAT = 0,5 u (`RoUnits`); pixels STR → unidades por `EffectSettings.PixelsPerCell` (referência 35, portanto 1/70 u por pixel, a mesma razão dos 70 PPU dos sprites).
- O código somente de dev fica no assembly `Uninarok.World.Dev` existente (`defineConstraints: UNITY_EDITOR || DEVELOPMENT_BUILD`) ou em assemblies somente de editor; nada do FR-8/FR-11 está em `Uninarok.Effects`.
- **Revisão 2026-12-07 (FR-12, FR-13, FR-14; atende também FR-4 e FR-9).** Fatos usados, todos pistas e não o cliente original:
  - *rustnarok-client* (MIT / Apache-2.0, cópia local em `Tools/refs/rustnarok-client`, commit `5f860af`; só leitura, nada copiado, valores marcados "a verificar"): `effects.txt` (linhas `part <id> <2D|3D> <params>`, `ring <id> <params>`, `spr <id> <sprite> <segue 1/0> <params>`, `func <id> quake <atraso ms> <duração ms>`); `src/fx/effects.rs` (`Floating::new` e `Ring::new`: precedência dos parâmetros de posição, tamanho, ângulo, alpha; `quads`: cada cópia é um billboard com **pivô próprio no mundo** e cantos 2D, um raio (`circlePattern`) parte do centro; `Ring::mesh`: animações 1 a 5, fade em quartos, giro de 0,25° por ms, ângulos X, Y, Z, arco parcial com uv esticado; `quake`: sinal alternado por frame, amplitude (1,0; 0,24; 0,2) unidades RO mais ruído, um tremor novo só estende o fim); `src/fx/prims/balls.rs` (Fire Ball: 4 bolas do sprite `이팩트/fireball`, lançadas nos ticks 20, 24, 28, 32, 20 ticks de voo, da posição do conjurador ao nascer até a do alvo ao nascer, girada pelo rumo menos o giro da câmera); `src/fx/prims/bolts.rs` (Fire Bolt / Cold Bolt: uma flecha por golpe, a 1ª no tick 12 e a cada 10, até 50, duas faixas cruzadas caindo do alto até os pés do alvo **seguido**, 6 texturas trocadas por tick, anel plano ao pousar, faíscas do sprite `particle4` a cada 4 ticks); `src/fx/world_fx/heal.rs` (cura 312 e 320: faixas de 2 passadas × 21 segmentos em volta da unidade com onda e esmaecimento por tick, mais brilhos `pok1` / `pok3` que sobem; 5 texturas). O rustnarok **não desenha** linhas com `toSrc`/`fromSrc` (não passa o conjurador); o significado delas vem da coluna `B` da referência.
  - Um tick de procedural é 16 ms (`EffectSettings.ProcedureTickSeconds`, pista, a verificar); todo procedural é **função pura** da idade quantizada em ticks, da semente e das posições das entidades, como o resto do player (D19), de modo que seek, passo para trás e testes valem para ele.
  - Nenhum pacote novo; `[SerializeReference]` (Unity) guarda os parâmetros por família de procedural (D45). Nada novo em tempo de execução lê o `effects.txt`: ele só é lido pelo importador da SPEC-0014 (FR-11 dela), que usa o parser desta spec (§4.13).

## 2. Arquitetura

Atende FR-1 a FR-14 (a parte da revisão de 2026-12-07 está no fim desta seção).

```mermaid
flowchart TB
  subgraph IMP["Tempo de importação (editor, Uninarok.RoImport.*)"]
    SRC["dados de trabalho<br/>texture/effect/**.str, *.bmp/.tga<br/>sprite/이팩트/*.act"] --> RD["RoStrReader (adaptador do GRF)"]
    RD --> STR["RoStr (puro)"]
    STR --> CMP["RoStrCompiler (puro)"]
    RULES["effect-textures.json<br/>(regras de color key)"] --> ETX
    STR -- "nomes de textura" --> LK["RoEffectTextureLookup<br/>pasta própria, depois texture/effect/"]
    LK --> ETX["RoEffectTextureConverter<br/>(categoria effecttexture)"]
    CMP --> CNV["RoStrConverter (categoria effect)"]
    ETX --> CNV
    CNV --> EA["EffectAsset (um por STR)"]
    ACT["sprites de efeito importados (SPEC-0007/0008)"] --> SPE["RoEffectSpriteEntryConverter"] --> EA2["EffectAsset (tipo Sprite)"]
    AUTH["Data/Effects/Authored/**.asset<br/>(quad, cylinder, procedural: valores e curvas;<br/>modelo → prefab RSM)"] --> IDX
    EA --> IDX["RoEffectCatalogIndexConverter"]
    EA2 --> IDX
    IDX --> CI["EffectCatalogIndex (caminho → referência do asset)"]
    CHK["RoEffectDataCheck (somente leitura)"] -.-> SRC
    CHK -.-> CI
  end

  subgraph RUN["Tempo de execução (Uninarok.Effects)"]
    CI --> CAT["EffectCatalog<br/>(IEffectAssetSource: Addressables / AssetDatabase)"]
    CAT --> RT["EffectRuntime<br/>(pools, instâncias, materiais)"]
    API["EffectSystem.Play / PlayAtCell / PlayOn / Stop / StopAll"] --> RT
    RT -- "por quadro: EffectSampler (STR) ou<br/>AuthoredSampler (quad, cylinder), puro → EffectMeshWriter" --> MESH["uma malha dinâmica por instância,<br/>submalha por camada ou parte autoral, Uninarok/RoEffect"]
    RT --> SPA["SpriteActor (tipo Sprite)"]
    RT --> MDL["instância de prefab de modelo (tipo Model)"]
    CLK["relógio do player: age += dt × TimeScale × velocidade da instância<br/>(todo tipo)"] -.-> RT
  end

  DEV["World.Dev: /effect, lista F11 (dev guard)"] --> API
  PRV["RoEffectPreviewWindow (somente editor)<br/>EffectRuntime próprio em uma cena de preview"] --> RT
```

Fluxo de dados de `/effect texture/effect/firewall.str 150 180 loop`:

1. `EffectPath.Normalize` fornece a chave canônica; `EffectCatalog.TryResolve` encontra a entrada do índice (O(1)); desconhecida → instância placeholder e um único aviso (§4.4).
2. `EffectRuntime.Play` pega uma instância do pool, registra o local (centro da célula a partir de `MapData.CellCenter`), a flag de loop e o instante de início; se o asset ainda não está carregado, a instância espera o carregamento do catálogo (Addressables) e então começa.
3. A cada `LateUpdate` (ordem 950): para cada instância ativa, age += Δt × `TimeScale` do runtime × a velocidade da instância (o multiplicador de velocidade de reprodução do FR-4, padrão 1, §4.5), frame = age × fps (fracionário); `EffectSampler` amostra cada camada; `EffectMeshWriter` escreve 4 vértices por camada no `NativeArray` pré-alocado da instância, envia uma única vez, e troca o material de uma submalha apenas quando seu (textura, blend) mudou. O shader expande os cantos ao longo dos eixos direito e para cima da câmera.
4. Uma instância de disparo único cujo quadro passa de sua contagem de quadros volta ao pool; uma em loop dá a volta.

Para uma entrada autoral (`/effect texture/effect/_authored/warp_portal/ring_outer.cylinder 150 180 loop`) os passos 1, 2 e 4 são os mesmos e o mesmo relógio corre; no passo 3 a posição no ciclo t = (age mod `Length`) / `Length` vai para o `AuthoredSampler`, que avalia as curvas e valores da entrada (raios, altura, alfa, rotação para um cylinder; posição, tamanho, alfa, ângulo para um quad) e o writer emite a faixa do cylinder ou o quad no mesmo tipo de malha de pool com o mesmo shader e materiais (§4.5).

**Revisão 2026-12-07: contexto, partes por dados, procedurais por família, tremor (FR-12, FR-13, FR-14).**

```mermaid
flowchart TB
  subgraph IMP14["Importação da SPEC-0014 (FR-11 dela, editor)"]
    TXT["Tools/refs/rustnarok-client/src/fx/effects.txt"] --> PRS["RoEffectRowParser (SPEC-0012, puro)"]
    PRS --> BLD["RoEffectRowAssets.Build (SPEC-0012)"]
    BLD --> EAR["EffectAsset Kind Part / Ring / Spr / Shake<br/>texture/effect/_imported/&lt;id&gt;/&lt;n&gt;.&lt;tipo&gt;"]
  end
  AUTH2["Data/Effects/Authored/.../*.proc<br/>(AuthoredData.Procedure + Params por família)"]
  EAR --> IDX2["EffectCatalogIndex (+ UsesHits)"]
  AUTH2 --> IDX2

  subgraph RUN2["Uninarok.Effects (tempo de execução)"]
    CTX["EffectContext<br/>âncora, outra ponta, golpes, semente"] --> RT2["EffectRuntime.Play(ref, ctx, loop)"]
    ENT["IEffectEntities (posição por id)"] --> RT2
    VIEW["EffectView (eixos e giro da câmera)"] --> RT2
    RT2 -- "por tick: resolve as pontas (agora, ao nascer, perdida)" --> PARTS
    subgraph PARTS["partes"]
      ROW["EffectRowPart: cópias por EffectRowSampler (part, ring, spr)"]
      PROC["AuthoredPart Procedural: IEffectProcedure da família"]
      SHK["ShakePart: dispara o impulso"]
    end
    ROW --> SPAN["EffectDrawSpan: Billboard, WorldQuad, Sprite"]
    PROC --> SPAN
    SPAN --> MESH2["EffectMeshWriter: lotes (textura, blend, facing, ZTest, fila)<br/>vértice com pivô de billboard"]
    SHK --> SO["CinemachineImpulseManager"]
  end
  SO --> BR["CinemachineImpulseListener na CinemachineCamera"]
  W15["SPEC-0015 SkillEffectPlayer (FR-16 dela)"] --> CTX
  DEV2["/effect on= other= hits= (dev guard)"] --> CTX
  PRV2["Preview: dois marcadores de entidade, âncora, outra ponta, golpes"] --> CTX
```

Fluxo de `EffectSystem.Play("texture/effect/_authored/fire_ball/fire_ball.proc", new EffectContext(EffectEnd.Entity(alvo), EffectEnd.Entity(conjurador), hits: 1))`:

1. Como antes, a key resolve no catálogo e a instância sai do pool; ela guarda as duas pontas do contexto (sem outra ponta, a outra é a âncora; golpes < 1 vira 1; sem semente, a semente do D19).
2. A cada tick, antes das partes, o runtime resolve cada ponta: entidade → `IEffectEntities.TryGetPosition`, transform → sua posição, célula ou ponto → fixo. A posição ao nascer da instância é guardada no primeiro tick vinculado; uma entidade que sai de vista mantém a última posição conhecida e marca a ponta como perdida (FR-13). O objeto da instância fica na âncora atual.
3. A parte desenha: uma parte por dados (`Part`, `Ring`, `Spr`) amostra cada cópia viva com o `EffectRowSampler` (a cópia usa a âncora atual com `attachedEntity`, senão a capturada ao nascer da cópia; um trajeto captura as duas pontas ao nascer da cópia); um procedural recebe a moldura (`EffectProcedureFrame`: idade, ciclo, golpes, semente, pontas agora e ao nascer, vista) e escreve billboards, quads de mundo e quadros de sprite por um `EffectDrawSpan`; uma parte de tremor só dispara seu impulso no atraso.
4. Fim e loop seguem o relógio único (D14, D29); o comprimento de uma parte por dados ou procedural vem dos seus dados e dos golpes (§4.13, §4.14).

## 3. Assemblies e layout de arquivos

Atende FR-2, FR-4, FR-5, FR-7, FR-8, FR-10, FR-11 (e FR-12, FR-13, FR-14 na tabela da revisão abaixo).

| Assembly | Caminho | Referências | Conteúdo |
|---|---|---|---|
| `Uninarok.Effects` (novo, runtime, todas as plataformas) | `Assets/Scripts/Effects/` | `Uninarok.Sprites`, `Uninarok.SpriteCatalog`, `Uninarok.Map`, `Unity.Addressables`, `Unity.ResourceManager` (nenhuma API de VFX, partículas ou compute é usada, verificado por `RoArchitectureTests`) | `Data/EffectAsset.cs`, `Data/AuthoredData.cs`, `Data/EffectCatalogIndex.cs`, `Data/EffectSettings.cs`; `Catalog/EffectPath.cs`, `EffectRef.cs`, `EffectCatalog.cs`, `IEffectAssetSource.cs`, `AddressablesEffectSource.cs`; `Playback/EffectSampler.cs`, `AuthoredSampler.cs`, `EffectRandom.cs`, `EffectBlend.cs`, `EffectVertex.cs`, `EffectHandle.cs`, `EffectRuntime.cs`, `EffectInstance.cs` (também carrega `CellX`, `CellY` para uma colocação em célula e `UnknownKey` para o placeholder), `EffectDebugInfo.cs` (o registro somente leitura por instância que a lista F11 mostra), `EffectSpriteAnimations.cs` (busca de sprite com um `Resolver` substituível), `EffectMeshWriter.cs`, `EffectMaterials.cs`, `EffectProcedures.cs`, `EffectSystem.cs`, `EffectSystemDriver.cs`, e as partes `StrPart`, `AuthoredPart`, `SpritePart`, `ModelPart`, `PlaceholderPart` (também em `Playback/`). `AssemblyInfo.cs` concede `InternalsVisibleTo` a `Uninarok.Effects.PlayTests`, `Uninarok.World.Tests` (`EffectHandle` para os testes de bookkeeping do `/effect`), `Uninarok.World.PlayTests` (`ResetForTests`) e `Uninarok.Effects.Editor` (o preview lê o comprimento e a taxa de quadros de uma instância) |
| — (assets de runtime) | `Assets/Shaders/Effects/RoEffect.shader`; `Assets/Settings/Effects/EffectSettings.asset`; `Assets/Data/Effects/Authored/<catalog key>.asset` | — | shader `Uninarok/RoEffect` (§4.5, todo tipo desenhado por malha: STR, quad, cylinder, procedural); escala, pivô, placeholder, referência do shader, taxa de quadros autoral (§4.6); entradas autorais (§4.7), um `EffectAsset` por chave de catálogo no caminho que espelha sua chave (`Data/Effects/Authored/texture/effect/_authored/warp_portal/ring_outer.cylinder.asset`), valores e curvas dentro do asset; tudo feito à mão, nunca em `Art/Imported` |
| `Uninarok.RoImport.Core` (alterado) | `Assets/Editor/RoImport/Core/Formats/RoStrReader.cs`; `Core/Effects/` | + `Uninarok.Effects` (como D13 do PLAN-0007) | `RoStr`, `RoStrCompiler`, `RoEffectTextureLookup`, `RoEffectKeyRules`, `RoEffectDataCheck`; `Core/Imaging/RoColorKey.cs` ganha uma sobrecarga de conjunto de chaves |
| `Uninarok.RoImport.Editor` (alterado) | `Assets/Editor/RoImport/Editor/Effects/` | + `Uninarok.Effects` | `RoStrConverter`, `RoEffectTextureConverter`, `RoEffectSpriteEntryConverter`, `RoEffectCatalogIndexConverter`, `RoEffectFolderImport` (percurso de pastas e busca de textura compartilhados pelo menu e pelos testes), `RoEffectOutputPaths`, `RoEffectMenu`; `RoJobKind` ganha `Effect`, `EffectSprites`, `EffectIndex`; `RoCatalogAddressables.Ensure` ganha o grupo `effects` |
| — (dados das regras de importação) | `Assets/Editor/RoImport/Rules/effect-textures.json` | — | regras de color key (§4.3), somente editor |
| `Uninarok.Effects.Editor` (novo, `includePlatforms: [Editor]`) | `Assets/Scripts/Effects/Editor/` | Effects, Sprites, SpriteCatalog, `Uninarok.RoImport.Core`, `Uninarok.RoImport.Editor`, `Unity.Addressables` (D34: apenas porque a API do `SpriteCatalog` que ele recebe expõe tipos do Addressables; nenhuma chamada ao Addressables é feita; DLLs do GRF não referenciadas) | `RoEffectPreviewWindow`, `EffectPreviewController` (estado de play, pause, seek, step, loop), `EffectPreviewMath` (órbita e enquadramento), `EffectPreviewStage`, `AssetDatabaseEffectSource`, `EffectBrowse` e `EffectBrowseSource` (lista, árvore, filtro; índice ou varredura, D36), `EffectInspectorModel` e `EffectInspectorPanel` (a seção Inspect), `EffectEvidence` (Save image e Save check report), `EffectAssetEditor` (inspector com "Open preview"); `AssemblyInfo.cs` |
| `Uninarok.World.Dev` (alterado, dev guard por `defineConstraints`) | `Assets/Scripts/World/Dev/` | + `Uninarok.Effects`, `Uninarok.Units` | `EffectDevCommands.cs` (`/effect`), `EffectCommand.cs` (parse do comando), `EffectDebugView.cs` (lista F11); `WorldDevTools.Attach` os adiciona. O asmdef também referencia `Uninarok.SpriteCatalog`, `Unity.Addressables` e `Unity.ResourceManager` (D31) |
| Tests | `Assets/Tests/EditMode/RoImport/Effects/` (em `Uninarok.RoImport.Tests`), `Assets/Tests/EditMode/Effects/` (novo `Uninarok.Effects.Tests`; referencia `Uninarok.Effects`, `Uninarok.Effects.Editor`, `Uninarok.RoImport.Core`: os testes de preview e inspector precisam do assembly de editor, as fixtures STR do núcleo do importador), `Assets/Tests/PlayMode/Effects/` (novo `Uninarok.Effects.PlayTests`; referencia Effects, Map, Sprites, SpriteCatalog, Addressables, ResourceManager, Addressables.Editor, mais `Uninarok.Units` e `Uninarok.Networking` para os testes de unidade andando e de `/effect`), `Assets/Tests/EditMode/World/` (parse de comandos; `Uninarok.World.Tests` referencia `Uninarok.Effects`), `Assets/Tests/PlayMode/World/` (`Uninarok.World.PlayTests` referencia `Uninarok.Effects`) | — | §6; `RoArchitectureTests` fixa os conjuntos de referência do Effects |

**Revisão 2026-12-07 (FR-12, FR-13, FR-14): arquivos novos e alterados.** Nenhum assembly novo, nenhuma referência nova em `Uninarok.Effects` (já referencia `Uninarok.Sprites`, de onde vem `SpriteAnimation`).

| Assembly | Arquivos |
|---|---|
| `Uninarok.Effects` | novos: `Data/EffectRowData.cs` (`EffectRowData`, `EffectRange`, `EffectAxis`, enums, §4.13), `Data/EffectShakeData.cs`, `Data/EffectProcedureParams.cs` (base abstrata e as classes de parâmetros por família, §4.14), `Playback/EffectContext.cs` (`EffectEnd`, `EffectContext`, `IEffectEntities`, `EffectView`, §4.12), `Playback/EffectRowSampler.cs`, `Playback/EffectRowPart.cs`, `Playback/ShakePart.cs` (o asmdef passa a referenciar `Unity.Cinemachine`), `Playback/EffectDrawSpan.cs` (substitui `EffectQuadSpan`), `Playback/EffectSpriteQuads.cs` (camadas de um quadro de sprite como quads), `Playback/Procedures/ProjectileProcedure.cs`, `FallPerHitProcedure.cs`, `RisingBandsProcedure.cs`; alterados: `EffectAsset` (campos `Row`, `Shake`; `EffectKind` ganha `Part`, `Ring`, `Spr`, `Shake` no fim), `AuthoredData` (`Params`), `EffectProcedures` (registro com as famílias), `EffectInstance` (pontas), `EffectRuntime` (`Play(ref, ctx)`, `Entities`, `View`, `TryGetHitTime`), `EffectSystem` (mesmos), `EffectVertex` e `EffectMeshWriter` (pivô, lotes), `EffectMaterials` (ZTest e fila na chave), `AuthoredPart` (procedural pela nova interface), `EffectCatalog`/`EffectCatalogIndex` (`UsesHits`), `EffectSettings` (tick de procedural, tremor, filas) |
| — (assets de runtime) | `Assets/Shaders/Effects/RoEffect.shader` (pivô do billboard em `TEXCOORD1`, `ZTest [_ZTest]`); entradas procedurais autoradas `Data/Effects/Authored/texture/effect/_authored/fire_ball/fire_ball.proc.asset`, `…/fire_bolt/fire_bolt.proc.asset`, `…/heal/heal_312.proc.asset`, `…/heal/heal_320.proc.asset` (§4.14) |
| `Uninarok.RoImport.Core` | novos em `Core/Effects/`: `RoEffectRow.cs`, `RoEffectRowParser.cs` (puro, §4.13) |
| `Uninarok.RoImport.Editor` | novo em `Editor/Effects/`: `RoEffectRowAssets.cs` (monta o `EffectAsset` em memória e resolve texturas por `RoImportContext.EffectTexture`); `RoEffectCatalogIndexConverter` preenche `UsesHits` (versão de regras +1) |
| `Uninarok.Effects.Editor` | `EffectPreviewStage` (dois marcadores de entidade, `IEffectEntities` do preview, indicador de tremor ativo), `RoEffectPreviewWindow` (âncora, outra ponta, golpes, marcador andando, tocar uma pasta), `EffectInspectorModel`/`Panel` (parâmetros de linha, não tratados, parâmetros de procedural) |
| `Uninarok.World.View` | novos: `View/Effects/PresenterEffectEntities.cs` (`IEffectEntities` e `IEffectFacings` sobre `WorldPresenter.ViewOf`); `WorldBootstrap` define `EffectSystem.Entities` ao carregar o mapa |
| `Uninarok.CameraRig` | `RoCameraRig` (e o `RoCameraRig.prefab`) acrescentam `CinemachineImpulseListener` à `CinemachineCamera` (§4.15) |
| `Uninarok.World.Dev` | `EffectCommand` (opções `on=`, `other=`, `hits=`), `EffectDevCommands`; `docs/devtools-commands.md` no mesmo commit |
| Tests | novos em `Assets/Tests/EditMode/Effects/` e `Assets/Tests/EditMode/RoImport/Effects/` (§6) |

Saídas (raízes do PLAN-0002 §4.5; `Art/Imported/effect/` entra nos caminhos gerados reservados):

| Saída | Caminho | Dono |
|---|---|---|
| Asset STR | `Art/Imported/effect/<canonical path>.asset`, extensão mantida: `…/effect/texture/effect/firewall.str.asset` | ledger `effect` |
| Textura de efeito | `Art/Imported/effect/<canonical path>.png`, extensão mantida: `…/effect/texture/effect/pok1.tga.png` (D7) | ledger `effecttexture` |
| Entrada de sprite | `Art/Imported/effect/sprite/이팩트/<name>.act.asset` | ledger `effect` |
| Índice do catálogo | `Art/Imported/effect/_index.asset` | entrada do ledger `effect/_index` |
| Parte por dados (FR-12) | `Art/Imported/effect/texture/effect/_imported/<id>/<n>.<part\|ring\|spr\|shake>.asset` | escrito pelo importador da SPEC-0014 (FR-11 dela) com `RoEffectRowAssets` (§4.13); ledger dela |
| Doc de referência | `docs/specs/0012-effects/str-reference.md`; evidências em `docs/specs/0012-effects/evidence/` | escrito à mão |

Addressables: um grupo `effects` com entradas de pasta `Assets/Art/Imported/effect` e `Assets/Data/Effects` (endereço = caminho do projeto, como D13 do PLAN-0008); texturas e prefabs entram como dependências.

## 4. Contratos dos componentes

### 4.1 Adaptador STR e dados: `RoStrReader`, `RoStr`

Atende FR-2, FR-10.

```csharp
public sealed class RoStr
{
    public int Version; public float Fps; public int FrameCount;          // cabeçalho: versão, fps, max key
    public IReadOnlyList<RoStrLayer> Layers;                               // ordem do arquivo
}
public sealed class RoStrLayer { public IReadOnlyList<string> TextureNames; public IReadOnlyList<RoStrKey> Keys; }  // nomes como armazenados (CP949 decodificado)
public readonly struct RoStrKey
{
    public readonly int Frame, Type;                                       // Type 0 base, 1 delta
    public readonly Vector2 Position;
    public readonly Vector2 Uv0, Uv1, Uv2, Uv3;                            // ordem fixada por T0.1
    public readonly Vector2 Xy0, Xy1, Xy2, Xy3;                            // canto i = (x[i], y[i]); pixels, y para baixo
    public readonly float AniFrame; public readonly int AniType; public readonly float Delay;
    public readonly float Angle;                                           // unidades brutas do arquivo
    public readonly Vector4 Color;                                         // bruto, 0..255
    public readonly int SrcBlend, DstBlend, MtPreset;                      // códigos brutos
}
public static class RoStrReader
{
    public static bool TryReadVersion(byte[] bytes, out int version);      // versão a partir do StrHeader do GRF (o GRF o constrói; sem parse de bytes brutos aqui)
    public static bool TryRead(RoPath path, byte[] bytes, out RoStr str, out string reason);   // nunca lança exceção
    public static bool TryRead(RoPath path, byte[] bytes, out RoStr str, out RoIssueCode code, out string reason);   // igual, com CorruptFile ou UnsupportedStrVersion (D24)
}
```

- Mapeamento do GRF (T0.1, registrado em str-reference.md como uma tabela, como o PLAN-0007 §4.1): qual membro do GRF guarda cada campo, ordem de uv e xy, unidades do ângulo, faixa da cor, codificação dos nomes de textura, se a API de interpolação do GRF coincide com a semântica da referência (§4.2), as versões presentes em todo o conjunto de dados, e se os códigos de blend de uma camada variam entre suas keys. Os valores ficam brutos; as regras ficam no sampler e nas settings.
- Entrada inválida: magic errado ou truncado → `CorruptFile` com a mensagem do GRF; magic certo mas versão não suportada → `UnsupportedStrVersion` (novo `RoIssueCode`). Ambos são uma única issue e nenhuma saída; o lote continua.

### 4.2 Asset de efeito e sampler: `EffectAsset`, `RoStrCompiler`, `EffectSampler`

Atende FR-2, FR-3, FR-4, FR-5.

```csharp
namespace Uninarok.Effects
{
    public enum EffectKind : byte { Str, Sprite, Quad, Cylinder, Model, Procedural }
    public enum EffectFacing : byte { Camera, Ground }

    public sealed class EffectAsset : ScriptableObject
    {
        public string Path;                 // chave canônica do catálogo (§4.4)
        public EffectKind Kind;
        public float Fps; public int FrameCount;                 // duração = FrameCount / Fps segundos
        public LayerData[] Layers;
        public KeyData[] Keys;                                   // plano, por camada (STR)
        public string[] TextureNames;                            // plano, por camada, como o arquivo os nomeia
        public Texture2D[] Textures;                             // paralelo a TextureNames; o placeholder onde faltar
        public AuthoredData Authored;                            // Quad / Cylinder / Procedural: nossos próprios dados autorais (FR-4)
        public float Length;                                     // tipos autorais e Model: segundos de um ciclo na velocidade 1
        public string SpriteName; public int SpriteAction;       // tipo Sprite: nome do SPEC-0008, ação
        public GameObject Model;                                 // tipo Model: prefab do SPEC-0003
        public string[] Doubtful;                                // "campo: motivo (referência / não verificado)", somente autoral

        [Serializable] public struct LayerData { public int FirstKey, KeyCount, FirstTexture, TextureCount; }
        [Serializable] public struct KeyData                                  // o que o arquivo guarda, bruto; blend por key (FR-2)
        {
            public int Frame; public byte Type, AniType, SrcBlend, DstBlend; public int MtPreset;
            public Vector2 Position, Uv0, Uv1, Uv2, Uv3, Xy0, Xy1, Xy2, Xy3;
            public float AniFrame, Delay, Angle; public Vector4 Color;
        }
    }

    // Data/AuthoredData.cs: valores que nenhum arquivo guarda, dos dados do cliente e das referências (FR-4, FR-5); curvas sobre t ∈ [0, 1] de um ciclo
    [Serializable] public sealed class AuthoredData
    {
        public EffectFacing Facing;                              // Quad: Camera ou Ground; Cylinder: sempre Ground (espaço do objeto)
        public int Texture = -1;                                 // índice em EffectAsset.Textures; -1 ou ausente → textura placeholder
        public byte SrcBlend = 5, DstBlend = 6;                  // códigos D3D, a única tabela EffectBlend (referência SrcAlpha/One → 5/2, §1)
        public Color Tint = Color.white; public float MaxAlpha = 1f;
        public AnimationCurve Alpha;                             // × MaxAlpha; null = constante 1
        public float AlphaFloor;                                 // o alfa a da textura é desenhado como (a − f) / (1 − f), limitado a 0..1; 0 = como está (D39)
        public AnimationCurve Rotation;                          // graus (quad: no seu plano; cylinder: em torno do eixo vertical); null = 0
        // Quad
        public float SizePixels = 35f;                           // pixels STR, → unidades por EffectSettings.PixelsPerCell
        public AnimationCurve SizeScale;                         // null = 1
        public Vector3 StartMin, StartMax, EndMin, EndMax;       // caixa de deslocamento em células (x, y no chão, z para cima), sorteada uma vez por execução (D19)
        public AnimationCurve Motion;                            // 0 = deslocamento inicial, 1 = deslocamento final; null = linear
        // Cylinder
        public float BottomRadius, TopRadius, Height;            // células
        public int Sides = 20; public float RepeatU = 1f;        // padrões da referência
        public AnimationCurve RadiusScale, HeightScale;          // × os dois raios, × altura; null = 1
        // Procedural
        public string Procedure;                                 // nome em EffectProcedures; null ou desconhecido → placeholder, um aviso (D20)
    }

    public struct QuadSample { public Vector2 C0, C1, C2, C3, Uv0, Uv1, Uv2, Uv3, Position; public float AngleDegrees; public Color Color; public int Texture; public byte Src, Dst; }
    public struct AuthoredQuadSample { public Vector3 Offset; public float Size, AngleDegrees; public Color Color; }   // Offset em unidades
    public struct CylinderSample { public float Bottom, Top, Height, AngleDegrees; public Color Color; }               // unidades

    public static class EffectSampler                                        // STR; puro, sem alocação
    {
        public static bool Sample(EffectAsset asset, EffectSettings settings, int layer, float frame, ref int cursor, out QuadSample q);  // false = camada oculta neste quadro (D23)
        public static float Length(EffectAsset asset);                       // FrameCount / Fps
    }
    public static class AuthoredSampler                                      // Quad, Cylinder; puro, sem alocação
    {
        public static void SampleQuad(AuthoredData d, EffectSettings s, float t, uint seed, out AuthoredQuadSample q);
        public static void SampleCylinder(AuthoredData d, EffectSettings s, float t, out CylinderSample c);
    }
    public static class EffectRandom { public static float Range(uint seed, int channel, float min, float max); }   // hash da seed da instância, sem estado; uma vez por execução (D19)
    public interface IEffectProcedure { int MaxQuads { get; } void Write(AuthoredData d, float t, uint seed, int cycle, ref EffectQuadSpan quads); }
    public static class EffectProcedures { public static bool TryGet(string name, out IEffectProcedure p); }   // registro vazio nesta spec (D20)
}
```

- **Sem som, sem dados de reprodução** no asset (FR-2, FR-5): nenhum campo de atraso inicial, duplicata, wav/som, anexo ou id no nível do asset (são dados autorais de mapeamento de outra spec); um teste de reflexão confere os campos do tipo. **`KeyData.Delay` permanece**: é o próprio atraso de animação por key do arquivo STR (usado pelo anitype 2, essencial para o tempo correto), importado do arquivo como está, e o teste de reflexão o permite explicitamente.
- **Compiler** (`RoStrCompiler.Compile(RoStr) → RoCompiledStr` com os arrays `LayerData`/`KeyData` de runtime, padrão D13): achata as camadas, mantém toda key na ordem do arquivo ordenada por frame (estável), mantém os nomes de textura. Nenhum valor é convertido.
- **Semântica de amostragem** (referência, aceita pelo dono, D17; fixada por testes e por str-reference.md; T0.1 a confere contra a própria API de interpolação do GRF, que vira o oráculo offline se concordarem, e qualquer diferença é reportada ao dono, que decide a partir das imagens de preview): no frame fracionário f, a key base é a última key de tipo 0 com `Frame ≤ f`; nenhuma → oculta. Se a próxima key é de tipo 1 no mesmo frame, valores = base + delta × (f − base.Frame) para posição, uv, cantos, ângulo, cor; aniframe pelo anitype da key delta (0 → manter o aniframe da key base, 1 → base + delta.aniframe × d, 2 → min(base + delay × d, n − 1), 3 → wrap módulo n, 4 → reverso, com wrap positivo; 5, 6 e desconhecidos → manter o aniframe da key base e um aviso por efeito, nunca por quadro; o `delay` é sempre o da key **base**, e um valor não finito é lido como 0); caso contrário os valores da key base são mantidos. Oculta depois da última key quando nenhuma key delta a carrega adiante. Blend = os códigos da key base. Ângulo → graus por `EffectSettings.AngleUnitsPerTurn` (referência 1024, passado como `settings`, D23), cor / 255. A duração é contagem de quadros / fps e o último quadro é contagem de quadros − 1 (decisões O1 a O5 do dono em 2026-11-25, str-reference.md §8; as fórmulas do str-reference.md §6 aplicadas ao `RoStr` são o oráculo de `EffectSamplerReferenceTests`). `QuadSample.Texture` é o índice em `EffectAsset.Textures` (o `FirstTexture` da camada + o quadro de textura truncado para baixo, limitado às texturas da camada), −1 quando a camada não tem nenhuma.
- **`cursor`** guarda em cache o índice da key base por instância e camada, de modo que a amostragem é O(1) amortizado; um seek o reinicia (a amostragem continua uma função pura do quadro, o que o scrubber do preview precisa).
- **Tipos autorais** (Quad, Cylinder, Procedural, FR-4) são amostrados pelo `AuthoredSampler`, não pelo `EffectSampler`. Tudo que os molda são dados no `EffectAsset`: os valores que nenhum arquivo guarda (textura, blend, tint, alfa máximo, tamanho, raios, altura, lados, caixas de deslocamento, `Length` do ciclo) e o movimento ao longo de um ciclo como `AnimationCurve`s (alfa, rotação, tamanho, movimento, escala de raio e de altura), editados no inspector (D5). Assim "mudar a duração ou a textura de um asset muda o que toca sem mudança de código" (FR-5) vale também para entradas autorais, e não há um segundo tipo de asset para manter em sincronia com a entrada.
- **Regras de amostragem autoral** (puras, fixadas por `AuthoredSamplerTests`, escritas na seção de entrada autoral do str-reference.md): t ∈ [0, 1] é a posição no ciclo; uma curva nula é seu valor neutro (1 para escalas e alfa, 0 para rotação, linear para movimento); cor = `Tint` com alfa = `MaxAlpha` × `Alpha(t)`, limitado a [0, 1]. Quad: deslocamento = lerp(início, fim, `Motion(t)`) com início e fim sorteados em suas caixas por `EffectRandom` apenas a partir da seed da instância (uma vez por execução, o mesmo em todo ciclo), células → unidades por `RoUnits` (x, y no plano do chão, z para cima); tamanho = `SizePixels` × `SizeScale(t)` / `PixelsPerCell` células; ângulo = `Rotation(t)`. Cylinder: base = `BottomRadius` × `RadiusScale(t)`, topo = `TopRadius` × `RadiusScale(t)`, altura = `Height` × `HeightScale(t)`, ângulo = `Rotation(t)`, tudo células → unidades. Os modos de animação numerados do cylinder da referência e seus quartos de fade não são código: cada entrada autoral os carrega como keys de curva (os do warp em §4.7), de modo que um visual novo é uma curva nova, não um modo novo.
- Entradas **Procedural** nomeiam um procedimento C# (`AuthoredData.Procedure`) registrado em `EffectProcedures`; um procedimento escreve quads pelo mesmo writer (`EffectQuadSpan`, §4.5) a partir dos dados da entrada, de t, da seed e do ciclo. A lista obrigatória não precisa de nenhum, então o registro está vazio nesta spec e toda entrada procedural toca o placeholder com um aviso (FR-4, D20). **Substituído pela revisão de 2026-12-07 (FR-13):** o limite da lista obrigatória cai; `IEffectProcedure` e `EffectQuadSpan` são trocados pelo contrato do §4.14 (procedurais por família, com entidades, golpes e mais de uma textura), e o registro ganha as famílias do §4.14. Um nome desconhecido continua tocando o placeholder com um aviso.
- **Tipos novos da revisão 2026-12-07** (FR-12, FR-14), acrescentados **no fim** de `EffectKind` para não mudar os valores serializados dos assets existentes: `Part = 6`, `Ring = 7`, `Spr = 8`, `Shake = 9`. `EffectAsset` ganha `public EffectRowData Row;` (Part, Ring, Spr; §4.13) e `public EffectShakeData Shake;` (§4.15); `AuthoredData` ganha `[SerializeReference] public EffectProcedureParams Params;` (§4.14). O teste de reflexão continua proibindo atraso inicial, duplicata, wav e anexo **no nível do asset**; o tempo e as cópias de uma linha `part`/`ring`/`spr` são conteúdo da própria linha e vivem aninhados em `Row` (D42).

### 4.3 Texturas de efeito: `RoEffectTextureLookup`, `RoEffectKeyRules`, `RoEffectTextureConverter`

Atende FR-1, FR-2.

```csharp
public static class RoEffectTextureLookup                       // somente em tempo de importação
{
    public static RoPath EffectRoot { get; }                    // propriedade estática: "texture/effect"
    public static string[] BareNamePreference { get; }          // propriedade estática: { ".tga", ".bmp" }, FR-2: só pelo nome, .tga primeiro
    public static bool TryResolve(IRoSource src, RoPath str, string name, RoReport report, out RoPath texture);   // pasta própria, depois EffectRoot; uma falha emite aviso no report (D25)
}
public enum RoEffectKey : byte { None, Pink, Black, PinkAndBlack }
public sealed class RoEffectKeyRules                            // carregado de Rules/effect-textures.json
{
    public RoEffectKey DefaultOpaque;                          // BMP, TGA de 24 bits, JPG
    public RoEffectKey DefaultWithAlpha;                       // TGA de 32 bits, PNG com alfa (None pelo PLAN-0002 D17)
    public byte PinkTolerance = 10, BlackTolerance;            // por canal
    public (RoPath Path, RoEffectKey Key)[] Overrides;         // por textura
    public RoEffectKey For(RoPath texture, bool sourceHadAlpha);
    public RoKeySet KeySetFor(RoPath texture, bool sourceHadAlpha);   // For + as duas tolerâncias (D26)
    public static RoEffectKeyRules FromJson(string json);             // nomes de key como strings; nome desconhecido ou caminho inválido: FormatException (D26)
}
public readonly struct RoKeySet { public readonly RoEffectKey Key; public readonly byte PinkTolerance, BlackTolerance; public RoKeySet(RoEffectKey key, byte pinkTolerance, byte blackTolerance); }   // D26
public static class RoColorKey { public static RoTextureAlpha Apply(RoImage image, RoKeySet keys); }   // sobrecarga nova; o Apply antigo não muda. Rosa (255,0,255), preto (0,0,0), cada um dentro da sua tolerância por canal; aplica a key independentemente de SourceHadAlpha
// RoImportContext ganha: RoResult<Texture2D> EffectTexture(RoPath path, string referrer);   memoizado por execução
```

- A ordem da **busca** é a do FR-2: pasta própria, depois `texture/effect/`. Um nome **com** extensão resolve exatamente para esse arquivo (`pok1.bmp` nunca encontra `pok1.tga`); um nome **sem** extensão tenta `.tga` e depois `.bmp` na pasta própria, depois o mesmo na raiz (de modo que um `.bmp` da pasta própria ainda vence um `.tga` da raiz: ordem de pastas primeiro, preferência de extensão dentro de uma pasta; registrado em str-reference.md, D16). Um nome não encontrado em nenhuma das pastas gera `TextureMissing` uma vez por (textura, STR) com o STR como referrer, e o placeholder (`RoPlaceholders.MissingTexture`) é armazenado no slot de `Textures` do asset, mantendo sua entrada em `TextureNames`.
- **Convertida uma vez, compartilhada**: uma saída por caminho de origem resolvido (ledger `effecttexture`, memoizada por execução); todo STR que nomeia esse caminho referencia a mesma textura. Cópias de conteúdo idêntico em outras pastas continuam texturas separadas (R6).
- **Categoria própria, extensão mantida** (D7, FR-2): as texturas de efeito não passam por `RoTextureConverter`, de modo que as texturas de mundo mantêm sua regra do SPEC-0002 (uma textura por nome, `.bmp` preferido, PLAN-0002 D19), e para esta categoria `pok1.bmp` / `pok1.tga` são duas texturas diferentes, ambas importadas, sem aviso `OutputCollision`. As duas regras diferem de propósito: a spec define a regra de efeitos somente para esta categoria.
- **Color key (FR-2, dados em um só lugar)**: `effect-textures.json` guarda os padrões, as tolerâncias e as sobrescritas por textura; a key aplicada é escrita no `userData` do importer (`alpha=…;key=…`), de modo que o preview a mostra e uma mudança de regras reconverte apenas as texturas cuja key mudou (o converter compara a key armazenada com `RoEffectKeyRules.For`). Bleed como no PLAN-0002 §4.4. Os valores padrão vêm de **T0.2** (levantamento dos dados: cor de fundo de cada textura de efeito contra os blends das camadas que a usam), decididos pelo dono; se T0.2 achar que a regra segue o blend da camada e não a textura, as regras ganham uma entrada `ByBlend` calculada pelo passo de índice a partir dos usuários da textura, com um aviso onde os usuários discordarem (D6, R2).
- Configurações de importação: tipo Default, sRGB, alfa é transparência, mipmaps ligados, bilinear, **clamp**, compressão normal, não potência de dois mantido.

### 4.4 Catálogo: `EffectPath`, `EffectCatalogIndex`, `EffectCatalog`, índice e entradas de sprite

Atende FR-1, FR-4, FR-5, FR-6.

```csharp
public static class EffectPath
{
    public static bool TryNormalize(string raw, out string key);   // normalização leve própria de runtime (abaixo, D21); sem referência a RoPath
    public static readonly string[] Prefixes = { "", "texture/effect/", "texture/", "sprite/" };   // formas relativas que os dados do cliente usam
}
public sealed class EffectCatalogIndex : ScriptableObject { public string[] Keys; public EffectAssetRef[] Assets; public bool[] SourceMissing; }   // ordenado por key
[Serializable] public struct EffectAssetRef { public string Guid; }                                   // chave do Addressables = GUID, como o PLAN-0008
public interface IEffectAssetSource { void Load(EffectAssetRef r, Action<EffectAsset> done); void Release(EffectAssetRef r); }
public sealed class EffectCatalog
{
    public static AsyncOperationHandle<EffectCatalog> LoadAsync();          // índice via Addressables (jogo)
    public static EffectCatalog Create(EffectCatalogIndex index, IEffectAssetSource source);   // editor, testes
    public bool TryResolve(string path, out EffectRef entry);               // O(1) após a primeira chamada para essa string
    public void Release();
}
public readonly struct EffectRef { public readonly int Index; }
```

- **Normalização de runtime** (`EffectPath.TryNormalize`, D21): `RoPath` (`Assets/Editor/RoImport/Core/Paths/RoPath.cs`) é normalização de tempo de importação e código de editor, que `Uninarok.Effects` não pode referenciar (§3). Portanto `EffectPath` faz sua própria normalização leve: `'\'` → `'/'`, barras repetidas colapsadas, espaços em branco removidos, separadores iniciais removidos, minúsculas invariantes, e os prefixos iniciais conhecidos removidos (`data/`); a raiz de toda key é a pasta para a qual os arquivos de efeito são extraídos (a raiz dos dados de trabalho para efeitos), de modo que as keys são relativas a ela, como são os caminhos canônicos do RoPath. Entrada vazia, segmentos `.`/`..` ou letra de unidade → false. O código de importação pode chamar `RoPath` e obtém a mesma key; `EffectPathAgreementTests` (§6) afirma que ambos dão a mesma string em um conjunto de amostras fixado (caixa, barras invertidas, prefixo `data\`, separadores iniciais, nomes coreanos `sprite/이팩트/…`, pastas profundas).
- **Key** = o caminho completo canônico (`texture/effect/firewall.str`, `sprite/이팩트/fireball.act`, `texture/effect/_authored/warp_portal/ring_outer.cylinder`). Uma busca tenta o caminho bruto normalizado e depois cada prefixo em ordem, de modo que `effect/firewall.str`, `FIREWALL.STR` e `data\texture\effect\firewall.str` chegam a uma só entrada (FR-5). A primeira string bruta de cada busca é guardada em cache (`Dictionary<string, int>`, ordinal), de modo que tocar repetidamente não aloca nada (FR-9).
- **Passo de índice** (`RoEffectCatalogIndexConverter`, último job de uma importação de efeitos, também em seu próprio item de menu): varre `Art/Imported/effect/**` e `Data/Effects/Authored/**` atrás de `EffectAsset`s; uma key por asset; dois assets com uma key → aviso `EffectKeyDuplicate`, vence o caminho de asset primeiro na ordem ordinal; `SourceMissing[i]` = o arquivo de origem do asset sumiu dos dados de trabalho (apenas assets gerados; as keys sob `texture/effect/_imported/`, das linhas importadas pela SPEC-0014 FR-11, não têm arquivo de origem, como as autoradas, e ficam sempre falsas: os órfãos delas são removidos pelo ledger `effectrow`). O índice não repete nenhum conteúdo de efeito (FR-5): apenas keys e referências. Reescrito somente quando muda.
- **Entradas autorais no mesmo espaço de keys** (FR-4, FR-5): um `EffectAsset` autoral carrega sua key em `Path` (as keys autorais ficam em `texture/effect/_authored/…`, com o tipo da parte como extensão: `.quad`, `.cylinder`, `.proc`; os modelos mantêm seu caminho de arquivo, `model/…/*.rsm`); é armazenado em `Data/Effects/Authored/<key>.asset`, e o passo de índice avisa (família `EffectKeyDuplicate`, código `EffectKeyPathMismatch`) quando o local do arquivo e `Path` discordam. Uma entrada autoral é autocontida (valores e curvas no asset); as entradas compartilham apenas texturas convertidas (os dois cylinders do warp referenciam `texture/effect/ring_blue.tga`).
- **Entradas de sprite** (`RoEffectSpriteEntryConverter`): um pequeno `EffectAsset` (Kind `Sprite`, `SpriteName` = o nome de efeito do SPEC-0008, `SpriteAction` 0) por ACT em `sprite/이팩트/`; ele referencia o sprite por nome e não importa nada (FR-4).
- **Caminho desconhecido, origem ausente, tipo não construído**: tocar mostra a parte placeholder e registra um aviso por key por sessão (`HashSet<string>` das keys avisadas; alocação apenas no primeiro aviso).
- **Revisão 2026-12-07 (FR-13, D47):** `EffectCatalogIndex` ganha `public bool[] UsesHits;` (paralelo a `Keys`, preenchido pelo passo de índice a partir do asset, §4.14) e `EffectCatalog` ganha `public bool UsesHits(string path);` (O(1), sem carregar) e `public int CollectFolder(string folderPrefix, List<EffectRef> into);` (todas as entradas sob uma pasta, ordem ordinal; usado só pelo preview e pelo `/effect` de pasta, aloca apenas a lista do chamador). Um índice antigo sem o array responde false. `EffectCatalog.KeyOf(EffectRef)` é público (D56): devolve o caminho de uma entrada listada (`null` fora do índice), para o `/effect <pasta>/` tocar cada uma por `EffectSystem.Play(path, ctx, loop)`.

### 4.5 Player: `EffectRuntime`, `EffectSystem`, partes, malha, shader

Atende FR-3, FR-4, FR-6, FR-7, FR-9.

```csharp
public readonly struct EffectHandle { public readonly int Slot, Generation; public bool IsValid { get; } }
public enum EffectPlace : byte { Point, Cell, Unit }

public sealed class EffectRuntime                       // um por mundo: o do jogo (EffectSystem) ou o de um preview
{
    public EffectRuntime(EffectCatalog catalog, EffectSettings settings, Transform root, int capacity = 512);
    public float TimeScale { get; set; }                 // runtime inteiro: velocidade do preview, pausa (0); padrão 1
    public void SetSpeed(EffectHandle h, float speed);   // multiplicador de velocidade de reprodução do FR-4 de um efeito, qualquer tipo; padrão 1, limitado a ≥ 0
    public float SpeedOf(EffectHandle h);
    public EffectHandle Play(EffectRef effect, Vector3 point, bool loop = false);
    public EffectHandle PlayOn(EffectRef effect, Transform unit, bool loop = false);   // segue a posição, não a rotação
    public EffectHandle PlayAtCell(EffectRef effect, MapData map, int x, int y, bool loop = false);   // MapData.CellCenter
    public void Stop(EffectHandle h); public void StopAll();
    public bool IsActive(EffectHandle h); public int ActiveCount { get; }
    public void Seek(EffectHandle h, float seconds);     // preview: quadro exato, cursores reiniciados
    public float FrameOf(EffectHandle h);
    public void Tick(float deltaSeconds);
}
public static class EffectSystem                         // [AutoStaticsCleanup]; o runtime do jogo, conduzido por um EffectSystemDriver oculto
{
    public static EffectCatalog Catalog { get; set; }
    public static EffectHandle Play(string path, Vector3 point, bool loop = false);   // + PlayOn, PlayAtCell, SetSpeed, Stop, StopAll, IsActive, ActiveCount
}
public ref struct EffectQuadSpan { public void Quad(in AuthoredQuadSample q, EffectFacing facing, int texture, byte src, byte dst); }   // visão do writer para procedimentos (D20)
```

- **Relógio do player** (FR-4, FR-6, D14): toda instância, seja qual for seu tipo, mantém `Age` em segundos de efeito: a cada tick `Age += Δt × TimeScale × Speed`. Tudo deriva de `Age`: o quadro STR (`Age × Fps`), a posição t no ciclo autoral, o passo do sprite (`SpriteActor.Step(Δt × TimeScale × Speed)`), o fim do modelo, o fim do placeholder. Assim a velocidade 2 reduz à metade o tempo real de um ciclo para todo tipo, e `Seek` define `Age` diretamente (exato, sem simulação). O multiplicador é por instância (definido pelo chamador, pelo controle de velocidade do preview, pelos testes), não um campo do asset, de modo que os assets STR guardam só o que o arquivo guarda (FR-2).
- **Parts** (§3): `StrPart` escreve 4 vértices por camada; `AuthoredPart` (Quad, Cylinder, Procedural) escreve seu quad, faixa de cylinder ou quads de procedimento (abaixo); `SpritePart` conduz um `SpriteActor` de pool (SPEC-0007) com a animação encontrada por `SpriteCatalog.TryGetEffect` (jogo) ou `RoCatalogLookupWindow.LoadInEditor` (preview), avançado por `SpriteActor.Step` a partir do tick do runtime, de modo que pausa, seek e velocidade valem para ele também (PLAN-0007 D15); `ModelPart` instancia o prefab uma vez por slot de pool; `PlaceholderPart` é um quad voltado para a câmera com `EffectSettings.PlaceholderTexture`, com duração `PlaceholderSeconds` (ou em loop). O tipo `Procedural` desenha por meio de um `IEffectProcedure` registrado; nenhum é embutido neste plano (a lista obrigatória não precisa de nenhum), então uma entrada procedural toca o placeholder com um aviso (FR-4, D20).
- **`AuthoredPart`** (FR-4, FR-6, FR-7, FR-9): irmã do `StrPart` na mesma família; mesmo objeto de instância de pool, writer de malha, shader, materiais e relógio. A cada tick: t = (`Age` mod `Length`) / `Length` (em loop) ou `Age` / `Length` limitado (disparo único), índice do ciclo = ⌊`Age` / `Length`⌋; então
  - *Quad*: `AuthoredSampler.SampleQuad` → 4 vértices, centrados na posição do efeito mais o deslocamento, cantos ± tamanho / 2 rotacionados pelo ângulo; voltado para a câmera com a keyword `_FACING_CAMERA` (expandido no shader como as camadas STR), voltado para o chão plano em xz; uv o retângulo inteiro.
  - *Cylinder*: `AuthoredSampler.SampleCylinder` → `(Sides + 1) × 2` vértices (anel inferior em y 0, anel superior em `Height`, raio por anel, rotacionado em torno de y pelo ângulo), u = i / `Sides` × `RepeatU`, v 1 embaixo e 0 em cima (fatos da referência §1), espaço do objeto, `Cull Off` para o interior aparecer; wrap de textura repeat apenas quando `RepeatU` > 1: as texturas de efeito convertidas são clamp (§4.3), então o material dessa entrada habilita a keyword de shader `_UV_REPEAT`, que amostra por um sampler state repeat embutido (o wrap faz parte da chave do material).
  - *Procedural*: o procedimento escreve até `MaxQuads` quads por `EffectQuadSpan`.
  - Index buffers: o quad e cada contagem de lados do cylinder têm um layout de índices fixo (função pura da contagem de lados, D28), escrito na malha da instância com `SetIndexBufferData` a partir de um `NativeArray<ushort>` pré-alocado quando a instância é vinculada ao asset no início (sem alocação após o warm-up), não a cada quadro.
  - Cada entrada autoral é uma submalha com um material (textura, blend, facing, wrap); os valores aleatórios vêm de `EffectRandom` somente com a seed da instância (o slot e a geração do handle misturados por hash com a key), de modo que são sorteados uma vez por execução: um brilho em loop repete o mesmo caminho a cada ciclo, e um seek ou um teste vê a mesma imagem para o mesmo tempo (D19).
- **Mesh** (`EffectMeshWriter`): por instância de pool um `GameObject` (`MeshFilter`, `MeshRenderer`, sem sombras, sem light probes) com uma `Mesh` de formato de vértice fixo (`EffectVertex`: float3 position em 0, `Color32` em 12, float2 uv em 16; 24 bytes, na ordem de `VertexAttribute`, D28), uma submalha por camada STR na ordem do arquivo ou por parte autoral, um `NativeArray<EffectVertex>` pré-alocado dimensionado para a maior contagem de vértices vista (4 por camada STR, uma faixa de cylinder, os quads de um procedimento; cresce apenas no warm-up), enviado com `SetVertexBufferData` e `MeshUpdateFlags` que pulam a validação e os bounds (bounds definidos uma vez a partir do asset). Uma camada oculta escreve um quad de área zero. Os materiais passam por `Renderer.SetSharedMaterials(List<Material>)` com uma lista reutilizada, **somente quando o (textura, blend, facing) de uma camada mudou**; o blend vem da key base atual de cada camada, de modo que uma camada cujas keys mudam o blend troca o material da sua submalha naquela key (FR-2, FR-3). A ordem das camadas dentro de uma instância depende da ordem das submalhas (T0.3 confere a ordem **e mede** seu custo; um renderer por camada é evitado e é apenas um fallback se T0.3 mostrar que a ordem de submalhas falha e medir o fallback dentro do FR-9, D4).
- **Posicionamento STR**: canto = rotate(Xy_i, ângulo) + (Position − `Pivot`), em pixels com y para baixo, × `1 / (PixelsPerCell / GatCell)` → unidades, y invertido, depois rebaixado por `VerticalBaseCells × GatCell`; `Pivot`, `PixelsPerCell`, `VerticalBaseCells`, `AngleUnitsPerTurn` são dados de `EffectSettings` (FR-3 "escala do mundo definida como dado em um só lugar").
- **Shader `Uninarok/RoEffect`** (escrito à mão, commitado): URP unlit, fila transparente, `Blend [_SrcBlend] [_DstBlend]`, `ZWrite Off`, `Cull Off`, `ZTest LEqual`, cor do vértice × textura, compatível com SRP Batcher (sem property blocks). Keywords `_FACING_CAMERA` e `_UV_REPEAT` (cylinders autorais, §4.5 acima). `_FACING_CAMERA`: o x, y do vértice é expandido ao longo dos eixos direito e para cima da câmera a partir da origem do objeto (billboard esférico, como a rotação completa de câmera das unidades, PLAN-0009 §4.6); sem ela a malha é desenhada no espaço do objeto (quads de chão, cylinders, planos em xz). Um bias de profundidade em clip-space `_DepthBias` em direção à câmera (como `Uninarok/RoSprite` D7 do PLAN-0009) evita que billboards que tocam o chão sejam cortados; valor em `EffectSettings`. `_AlphaFloor` (padrão 0, definido por `EffectMaterials` a partir de `AuthoredData.AlphaFloor`, parte da chave do material) remapeia o alfa amostrado da textura para `saturate((a − f) / (1 − f))` antes do cutoff e do blend (D39).
- **Blend** (`EffectBlend.ToUnity(byte code)`): códigos Direct3D 1 Zero, 2 One, 3 SrcColor, 4 OneMinusSrcColor, 5 SrcAlpha, 6 OneMinusSrcAlpha, 7 DESTALPHA → One, 8 INVDESTALPHA → Zero, 9 DstColor, 10 OneMinusDstColor, 11 SRCALPHASAT → Zero (o alfa de destino é a constante 1, como no backbuffer sem alfa do cliente; o shader mantém o alfa do alvo, D33); qualquer outro código → SrcAlpha/OneMinusSrcAlpha com um aviso por asset (fato de formato, uma tabela fixada por um teste, str-reference.md).
- **Materiais** (`EffectMaterials`): um material por (textura, src, dst, facing, wrap), compartilhado por camadas STR e partes autorais, criado no primeiro uso e mantido (alocação apenas no warm-up); o shader vem de `EffectSettings.Shader` (uma referência serializada, de modo que os builds o incluem).
- **Revisão 2026-12-07 (FR-12, FR-13; D41, D44):**
  - *Pivô por vértice.* `EffectVertex` passa a float3 position, `Color32`, float2 uv, **float3 pivot** (`TEXCOORD1`; 36 bytes, ordem de `VertexAttribute`). Com `_FACING_CAMERA` o shader faz `positionWS = TransformObjectToWorld(pivot) + right × x + up × y`; sem a keyword o pivô é ignorado. Camadas STR, quads e cylinders autorais escrevem pivô 0, então desenham como hoje; cópias de partes por dados e billboards de procedurais escrevem cada uma seu pivô (posição da cópia relativa ao objeto da instância). `EffectMeshWriter.WriteQuad` ganha uma sobrecarga com `in Vector3 pivot`; a antiga escreve 0.
  - *Lotes.* `EffectMeshWriter.AddQuads(n)` continua; uma parte por dados ou procedural declara vários lotes (um por textura, blend, facing e opções), cada um uma submalha de quads de capacidade fixa; quads não escritos num frame ficam ocultos (`HideQuad`). O limite de 65.535 vértices do D28 vale para a soma; acima dele o bind falha e toca o placeholder.
  - *Chave do material.* Ganha `ZTest` (`LEqual`, ou `Always` para `overlay`/`onTop`) e uma fila (`3000 + clamp(zIndex, −50, 50)`; `renderBeforeEntities` usa `EffectSettings.BeforeEntitiesQueue`, padrão 2990, a verificar contra a fila dos sprites de unidade). O shader troca `ZTest LEqual` por `ZTest [_ZTest]` (padrão `LEqual`, nenhuma mudança para os materiais existentes).
  - *Contexto.* `Play(EffectRef, Vector3)`, `PlayOn(EffectRef, Transform)` e `PlayAtCell(...)` continuam com o mesmo comportamento e passam a ser atalhos de `Play(EffectRef, in EffectContext, bool)` (âncora ponto, transform ou célula, sem outra ponta, 1 golpe) (§4.12).
- **Duração e loop** (FR-3, FR-6): tudo no relógio único (`Age`, segundos de efeito): um disparo único termina quando `Age` ≥ `FrameCount / Fps` (STR), ≥ `Length` (tipos autorais e modelo) ou ≥ a duração da ação (sprite), de modo que seu tempo real é essa duração / velocidade; um loop dá a volta (quadro STR módulo `FrameCount`, t autoral módulo 1 com um novo índice de ciclo). **Stop** (FR-6 "de imediato") devolve a instância ao pool na mesma chamada; nada dela é desenhado no quadro seguinte.
- **Pool** (FR-9): slots de instância, malhas, arrays nativos de vértices e índices, sprite actors e instâncias de modelo são colocados em pool pelo runtime; `Stop` os devolve; nenhum `Instantiate`/`Destroy`/`AddComponent` após o warm-up para um tipo e tamanho já vistos.
- **0 B por quadro, como se sustenta e como se verifica** (FR-9): o caminho C# por quadro é `Tick` sobre um array de slots pré-alocado (sem LINQ, sem closures, sem boxing, sem montagem de strings; avisos apenas na primeira ocorrência); `AnimationCurve.Evaluate` e `EffectRandom` não alocam nada; os envios saem de arrays nativos. Verificado por `EffectAllocationTests`: `ProfilerRecorder` em `GC.Alloc` (thread principal) sobre o **quadro inteiro do player** (não só `Tick`, de modo que os callbacks do renderer contam), comparado com uma linha de base da mesma cena sem efeitos (a diferença deve ser 0 B), sob a mistura do FR-9 incluindo cylinders e quads autorais, e durante 1.000 inícios e paradas após o warm-up; mais a captura do Profiler do dono salva como evidência, com o tempo de quadro.

### 4.6 Configurações: `EffectSettings`

Atende FR-3, FR-4, FR-11.

```csharp
[CreateAssetMenu] public sealed class EffectSettings : ScriptableObject
{
    public Shader Shader;                       // Uninarok/RoEffect
    public float PixelsPerCell = 35f;           // referência; duvidoso até a checagem do dono em T7
    public Vector2 Pivot = new Vector2(320, 320);
    public float VerticalBaseCells = 0.5f;      // referência
    public float AngleUnitsPerTurn = 1024f;     // referência, T0.1
    public float DepthBias = 0.5f;
    public Texture2D PlaceholderTexture; public float PlaceholderSeconds = 1f;
    public float AuthoredFrameRate = 60f;       // passo de quadro do preview e número de quadro para entradas autorais (referência: tick do cliente 1/60 s) (FR-11)
    // Revisão 2026-12-07 (FR-12, FR-13, FR-14); todos pistas, a verificar
    public float ProcedureTickSeconds = 0.016f; // tick dos procedurais e das linhas spr em ticks (rustnarok TICK 16 ms)
    public float RoUnitsPerCell = 5f;           // unidades de mundo do rustnarok por célula (CELL), para converter as constantes de procedural
    public NoiseSettings ShakeSignal;           // sinal do Cinemachine, só posição (asset nosso, a partir do preset "6D Shake"); a força é a amplitude dele (D55)
    public int ShakeChannel = 1;
    public int BeforeEntitiesQueue = 2990;      // fila de renderBeforeEntities
    public int MaxRowCopies = 999;              // teto de cópias; duplicate=-1 usa os golpes do contexto (D46)
}
```

O asset em `Assets/Settings/Effects/EffectSettings.asset` é o lugar único para os valores de escala e de orientação; todo valor vindo de uma referência carrega um tooltip nomeando sua fonte e permanece listado em str-reference.md até ser confirmado.

### 4.7 Lista obrigatória e entradas autorais

Atende FR-4, FR-5, FR-7.

| Tipo de parte | Key do catálogo | Fonte | Notas |
|---|---|---|---|
| STR | `texture/effect/firewall.str` | dados | também é um arquivo de referência |
| SPR/ACT | `sprite/이팩트/fireball.act` | importação SPEC-0007/0008 | entrada de sprite (§4.4) |
| Quad texturizado | `texture/effect/_authored/warp_portal/sparkle.quad` | autoral, textura `texture/effect/pok1.tga` | parte do portal de warp; voltado para a câmera, `SizePixels` 50, tint (0.9, 1, 0.9), `MaxAlpha` 1, curva `Alpha` 0 → 1 em t 0..0.25, 1 até 0.75, → 0 em 1 (fade in e out da referência); caixa inicial x, y ∈ [−3, 3] células, z 0; caixa final x, y 0, z ∈ [0, 4] células; `Motion` linear; `Rotation` nenhuma; `Length` 1 s; blend SrcAlpha / One (5 / 2) (valores da referência, duvidosos); `AlphaFloor` 0.1 (não é valor da referência, D39) |
| Cylinder | `texture/effect/_authored/warp_portal/ring_outer.cylinder` | autoral, textura `texture/effect/ring_blue.tga` | parte do portal de warp; `BottomRadius` 2, `TopRadius` 3.3, `Height` 1.1 (células), `Sides` 20, `RepeatU` 1, tint (0.5, 0.5, 1), `MaxAlpha` 0.4 com a mesma curva de fade do brilho; `RadiusScale` 1 → 0 linear ao longo do ciclo e `HeightScale` 0 → 1 em t 0.5 → 0 em 1 (o modo de animação 3 da referência como keys de curva); `Rotation` nenhuma; `Length` 4 s; blend SrcAlpha / One (5 / 2) (valores da referência, duvidosos) |
| Cylinder | `texture/effect/_authored/warp_portal/ring_inner.cylinder` | mesma textura | `BottomRadius` 1.9, `TopRadius` 3.2, no mais como acima |
| Model | `model/외부소품/트랩01.rsm` | autoral, prefab de `RoImport.Model` | o único efeito de modelo da referência (`ef_trap_01`); presente nos dados de trabalho; `Length` autoral (duvidoso) |

- Os **arquivos do portal de warp** (FR-7) são as três entradas `_authored/warp_portal/*` sobre duas texturas compartilhadas. A referência toca cada parte várias vezes com atrasos (duplicatas 4 a cada 1 s para os anéis, 5 a cada 0,3 s para o brilho); duplicatas e atrasos são dados por parte do SPEC-0014, então aqui cada uma toca sozinha, em loop, como diz o FR-7. As flags `zIndex`, `renderBeforeEntities` e `attachedEntity` da referência são dados de ordem de desenho e de posicionamento, não modelados aqui: listados em `Doubtful` e julgados pelo dono a partir das imagens (R8).
- Texturas autorais: uma entrada autoral nomeia suas texturas em `TextureNames` (caminhos completos de textura de efeito, `texture/effect/ring_blue.tga`); a importação de efeitos (§4.10) também converte toda textura que uma entrada autoral nomeia (mesma categoria `effecttexture` e mesma saída, §4.3), e o slot `Textures` da entrada referencia essa saída; `AuthoredAssetTests` confere que nome e referência concordam.
- Cada entrada autoral são nossos próprios dados (um `EffectAsset` editado no inspector, curvas incluídas), revisados como código; nada do código da referência é copiado, apenas seus valores, cada um listado em `Doubtful` com sua fonte.
- **Conjunto STR de referência** (FR-2, FR-3, FR-11): `texture/effect/firewall.str`, `cross.str`, `angelus.str`, `cure.str`, `freeze.str`, `bs_refinesuccess.str`, `dust.str` (todos em `texture/effect/`), `texture/effect/new_splash/new_splash.str` (texturas na própria pasta), `texture/effect/mineffect/new_earthgrave/new_earthgrave_bottom/new_earthgrave_bottom.str` (pasta profunda), `sprite/이팩트/jong_mini.str` (texturas apenas na raiz). T0.1 registra suas contagens; um arquivo que o GRF rejeita é substituído e a mudança anotada em §8.
- Os assets autorais são dados feitos à mão (não gerados): cada valor que nenhum arquivo guarda vem dos dados do cliente onde existe (nomes de textura, tabelas do effecttool) ou da referência, e é listado em `Doubtful` com sua fonte. São revisados como código.

### 4.8 Ferramentas de dev: `/effect`, lista de efeitos

Atende FR-6, FR-7, FR-8.

- `EffectDevCommands.Register(DevCommandLine line, WorldBootstrap world)` adiciona `AddWithArguments("/effect", …)`. O parse é uma função pura `EffectCommand.TryParse(string args, out EffectCommand cmd, out string error)` (tipos `PlayOnSelf`, `PlayAtCell`, `Stop`), test-first. O argumento inteiro `stop` (sem distinção de caixa, sem aspas, nada mais) é `Stop`; um caminho literalmente chamado `stop` deve vir entre aspas (nenhum arquivo de efeito do cliente tem esse nome). Caso contrário o parse corre a partir do fim, porque os caminhos contêm espaços (`blast mine.str`, `fire dragon.str`): um último token `loop` define o loop; depois dois inteiros finais são uma célula; o resto, aparado, é o caminho; aspas em volta do caminho são permitidas. Formas: `/effect <path> [loop]` → `PlayOn(transform da própria unidade)` (`world.Presenter.ViewOf(ownId)`), `/effect <path> <x> <y> [loop]` → `PlayAtCell(world.Map, x, y)`, `/effect stop` → para todo efeito que as dev tools iniciaram (FR-8). Mensagens: caminho desconhecido, sem mapa, sem personagem, "playing <key>", "stopped <n>".
- As dev tools mantêm os handles que iniciaram em uma lista pré-alocada; `stop` chama `EffectSystem.Stop` em cada um e a esvazia (as dev tools são o único player nesta spec, então equivale a `StopAll`, mas permanece limitado aos próprios handles para quando o SPEC-0015 também tocar efeitos).
- No primeiro uso carrega `EffectCatalog.LoadAsync()` e define `EffectSystem.Catalog`; o próprio jogo nunca carrega efeitos nesta spec, então um build de release não tem nenhum caminho de código de efeitos.
- Troca de mapa: as dev tools chamam `EffectSystem.StopAll()` quando o bootstrap carrega outro mapa (efeitos em células do mapa antigo flutuariam).
- `EffectDebugView` (F11, mesmo padrão de canvas do `WorldDebugView`, texto reconstruído 4 vezes por segundo): por key de efeito ativo, local (ponto, célula x y ou nome da unidade), contagem de partes (camadas), idade em segundos. Ele lê `EffectSystem.FillDebug(List<EffectDebugInfo>)`, que é compilado apenas sob `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. `EffectDebugInfo` ganha também a outra ponta e os golpes (`bool HasOther`, `EffectPlace OtherPlace`, `Vector3 OtherPosition`, `int OtherCellX`, `OtherCellY`, `string OtherUnitName`, `int Hits`); a linha omite a outra ponta e os golpes quando não informados (D56).
- Os dois arquivos estão em `Uninarok.World.Dev` (dev guard em nível de assembly).
- **Revisão 2026-12-07 (FR-13; test-first):** sintaxe `/effect <path> [<x> <y>] [on=<unidade>] [other=<unidade ou x,y>] [hits=<n>] [loop]` (já listada como planned em `docs/devtools-commands.md`, que passa a implemented no mesmo commit). `<unidade>` é `self` (o personagem próprio) ou o id de servidor de uma unidade à vista; `other=x,y` é uma célula. As opções `chave=valor` são tiradas do fim antes de `loop`/célula (a ordem entre elas é livre; uma opção repetida ou desconhecida é erro). Sem `on=`: a âncora é a célula dada ou o personagem próprio, como hoje. `EffectCommand` ganha `Anchor`, `Other` (`EffectCommandEnd`: `None`, `Self`, `Unit(id)`, `Cell(x, y)`) e `Hits` (padrão 1, 1 a 999). O comando monta um `EffectContext` com `EffectEnd.Entity(id)` (o personagem próprio pelo seu id) e chama `EffectSystem.Play(path, ctx, loop)`; um id que não está à vista dá a mensagem "unit <id> not in sight" e não toca nada. Um caminho que termina em `/` toca todo asset do catálogo sob essa pasta com o mesmo contexto (os assets de um id importado ficam numa pasta, §4.13), contados na mensagem. A lista F11 mostra também âncora, outra ponta e golpes.

### 4.9 Checagem de dados: `RoEffectDataCheck`

Atende FR-1, FR-5.

```csharp
public sealed class RoEffectDataReport
{
    public int Str, Textures, SprAct, ToolTables;                    // presentes nos dados de trabalho
    public IReadOnlyList<(string File, string Referrer)> Missing;     // ordenado ordinalmente por (File, Referrer), cada File uma vez (primeiro referrer nomeado)
    public IReadOnlyList<(string Key, bool Present)> WarpPortal;      // as três keys do portal de warp, mostradas só em ToText
    public string ToText();                                           // determinístico
}
public static class RoEffectDataCheck
{
    public static RoEffectDataReport Run(IRoSource source, EffectCatalogIndex index, Func<EffectAssetRef, EffectAsset> load, IEnumerable<EffectAsset> authored = null);
}
```

- Contagens: `.str` em qualquer lugar; imagens em `texture/effect/`; `.spr` + `.act` em `sprite/이팩트/`; `.lub` em `luafiles514/lua files/effecttool/`. Apenas `IRoSource.Enumerate` é usado.
- Assets examinados: todo asset que o índice lista (carregado por `load`; o menu passa um carregador AssetDatabase-por-GUID, os testes um dicionário em código) mais `authored` (assets ainda fora do índice; pode ser nulo), cada um uma vez (deduplicado por `Path`). A checagem nunca abre bytes de arquivo RO; apenas consulta `IRoSource.TryGetFile` / `Enumerate`.
- Ausentes (`File`, `Referrer`; `Referrer` é o `Path`/key do asset, salvo indicação):
  - Tipo STR: cada entrada de `TextureNames` não resolvida por `RoEffectTextureLookup.TryResolve(source, RoPath(asset.Path), name, null, out _)` (`File` = o nome como o STR o armazena); e um STR cujo arquivo de origem sumiu (`!source.TryGetFile(Path)`; `File` = `Path`, `Referrer` = `(index)`), calculado a partir da origem, não de `index.SourceMissing`.
  - Quad / Cylinder / Procedural: cada entrada de `TextureNames` não resolvida pela mesma busca relativa à raiz `texture/effect` (`File` = o nome). Sem arquivo de origem, portanto sem checagem de origem.
  - Um nome de textura que contém `/` ou `\` é um caminho de origem completo (as entradas autorais escrevem `texture/effect/pok1.tga`; o importador toma esse nome como está): conta como presente quando `TryGetFile` encontra esse caminho, e caso contrário cai na busca acima e é reportado se ausente (D35, T6.10). Isso vale para todo tipo acima.
  - Tipo Sprite: `sprite/이팩트/<SpriteName>.act` e `.spr` devem existir, senão `File` = esse caminho relativo.
  - Tipo Model: `Path` (o `model/...rsm`) deve existir, senão `File` = `Path`.
  - Cada `File` aparece uma vez, com o primeiro referrer em ordem ordinal.
- Portal de warp: `WarpPortal` tem as keys `texture/effect/_authored/warp_portal/sparkle.quad`, `ring_outer.cylinder`, `ring_inner.cylinder` (nessa ordem); `Present` = a key é encontrada entre os assets examinados e todas as suas texturas resolveram. `ToText` as mostra como `warp portal <key>: present|missing`; `Missing` continua sendo a lista única.
- `ToText`: sem timestamps, cultura invariante, fins de linha `
` line ends; ordem: contagens, ausentes, portal de warp.
- Somente leitura: abre arquivos por `IRoSource` e GRF, não escreve nada; o menu `Tools/Ragnarok/Effects/Check Effect Data` registra o texto no log, e um botão separado na janela de preview ("Save check report") o escreve em `docs/specs/0012-effects/evidence/` sob demanda.

### 4.10 Pontos de entrada do importador: `RoStrConverter`, menu

Atende FR-2, FR-10 (e FR-4, FR-7: texturas das entradas autorais).

```csharp
public sealed class RoStrConverter : IRoConverter                    // RoJobKind.Effect; Handles(.str)
{
    public const string Category = "effect"; public const int Rules = 1;
    public RoResult<UnityEngine.Object> Convert(RoImportContext ctx, RoPath str);
}
// RoImport ganha: Effect(string strPath, RoImportOptions o = null), EffectFolder(string prefix, ...), EffectIndex()
```

- Entrada do ledger: origem = o STR (hash), saídas = o asset, dependências = toda textura resolvida (caminho, hash; uma ausente com hash vazio, PLAN-0002 §4.10), de modo que uma textura alterada reconverte seus STRs e uma nova execução não importa nada (FR-2).
- Tudo é construído em memória, verificado e então escrito (PLAN-0007 D14(b)); relatório por arquivo via `RoReport`.
- Menu: `Tools/Ragnarok/Effects/Convert Effect Folder…` (linhas de prefixo como a janela de importação; padrão `texture/effect/` e `sprite/이팩트/` para `.str`), `Convert Effect Sprites`, `Rebuild Effect Index`, `Check Effect Data`; o popup de tipo da janela de importação ganha os três tipos. `Convert Effect Folder…` também converte as texturas nomeadas por entradas autorais (§4.7), sob as mesmas regras de ledger.

### 4.11 Janela de preview: `RoEffectPreviewWindow`, `EffectPreviewStage`

Atende FR-11 (e as checagens do dono de FR-3, FR-4).

- Menu `Tools/Ragnarok/Effect Preview`; somente editor (`Uninarok.Effects.Editor`), funciona sem nenhuma cena aberta. Catálogo a partir do índice por `AssetDatabaseEffectSource` (mesmo `EffectCatalog`, D8).
- **Browse**: lista plana ou árvore de pastas das keys (alternável), filtro de texto sobre a key, lista virtualizada (cerca de 3.200 entradas); entradas `SourceMissing` marcadas. A lista vem do `_index.asset` gerado quando ele existe e, caso contrário, de um índice em memória feito varrendo `t:EffectAsset` (nenhuma entrada marcada como ausente; D36).
- **Play**: `EffectPreviewStage` mantém uma cena `PreviewRenderUtility` com seu próprio `EffectRuntime` (raiz nessa cena, materiais e pools próprios). As entradas de sprite desenham seus sprites reais sem play mode e sem chamada ao Addressables (D34): o stage define `Runtime.SpriteMaterial` como `Assets/Art/Materials/sprite_unit.mat` e `Runtime.SpriteAnimations.Resolver` como uma busca que constrói o `SpriteCatalog` uma vez, de forma lazy, a partir dos assets de índice importados (`RoCatalogLookupWindow.LoadInEditor`) e carrega o asset de animação pelo `AssetDatabase`; um nome sem entrada no catálogo ou sem asset dá o placeholder e um aviso como no jogo; a janela o faz avançar a partir de `EditorApplication.update`; pausa = `TimeScale` 0. Play, pause, stop (seek 0, pausado), alternância de loop, passo ±1 quadro (`Seek((frame ± 1) / Fps)`; entradas autorais usam `EffectSettings.AuthoredFrameRate` quadros por segundo de `Length`), um scrubber sobre a duração mostrando quadro e segundos, campo de velocidade (0,1 a 4) = `SetSpeed` na instância em preview, o mesmo multiplicador do FR-4 que o jogo (§4.5), para todo tipo. O seek é exato para todo tipo desenhado por malha, já que cada imagem é uma função pura de `Age` (amostragem STR, curvas autorais e aleatoriedade com seed).
- **View**: fundo escuro, cinza, xadrez (quad distante voltado para a câmera) ou grade do chão (uma grade de células de 0,5 u em y = 0); câmera em órbita (arrastar para yaw e pitch, roda para distância, a mesma órbita esférica do palco de preview do PLAN-0009), perspectiva de 15° por padrão.
- **Inspect**: key, tipo, fps, duração (quadros e segundos), contagem de keys; por camada a contagem de keys e os nomes de blend de origem/destino (os pares distintos que suas keys usam, já que o blend é por key, FR-2); para entradas autorais seus valores e um pequeno gráfico de cada curva ao longo do ciclo, e a velocidade atual; por textura uma miniatura, a key aplicada (`key=` do userData do importer) e um marcador de ausente / placeholder; os avisos desse efeito: as linhas de ausentes da checagem para ele, as linhas do relatório de importação mantidas pela execução do ledger, e os avisos do runtime capturados enquanto toca (o runtime dispara `Warned(string key, string message)`); linhas `Doubtful` autorais.
- **Save image**: renderiza o stage em uma `RenderTexture` no tamanho da janela e escreve um PNG (pasta padrão `docs/specs/0012-effects/evidence/`, nome a partir da key e do quadro).
- **Revisão 2026-12-07 (FR-12, FR-13, FR-14):** o stage tem duas entidades de preview, "conjurador" (id 1) e "alvo" (id 2), desenhadas como marcadores simples no chão a 5 células uma da outra, e implementa `IEffectEntities` para elas (`Runtime.Entities`); a janela escolhe a **âncora** (alvo, conjurador, célula sob o alvo), a **outra ponta** (conjurador, alvo, nenhuma) e os **golpes** (1 a 10), e um alternador faz o alvo andar em círculo (para ver uma parte seguir ou ficar). Tocar uma **pasta** da árvore toca todos os assets dela juntos com o mesmo contexto (os ids importados, §4.13). A câmera do preview não tem Cinemachine: o stage só indica que há um tremor ativo (o tremor em si é verificado em Play). O inspetor mostra, para Part/Ring/Spr, os parâmetros como no arquivo (`Row.Parameters`), os não tratados (`Row.Unhandled`) e os valores duvidosos; para um procedural, sua família e seus parâmetros; para Shake, atraso e duração. O seek continua exato com entidades paradas: partes por dados e procedurais são funções puras da idade e das posições capturadas (§4.13, §4.14); um seek recaptura as posições "ao nascer" a partir das posições atuais, então com o alvo andando a imagem após um seek pode diferir da tocada continuamente (aceito: só preview).

### 4.12 Contexto de reprodução: âncora, outra ponta, golpes, semente

Atende FR-13 (e FR-6, FR-9). Contrato consumido pela SPEC-0015 (FR-16 dela).

```csharp
namespace Uninarok.Effects
{
    /// Posição atual de uma entidade (pés, mundo) pelo id de servidor; false = não existe ou saiu de vista. Thread principal.
    public interface IEffectEntities { bool TryGetPosition(uint id, out Vector3 feet); }
    /// Opcional, no mesmo objeto de `Entities` (D63): a direção no chão (x leste, y = z norte, unitária) para onde a entidade
    /// está virada; false = não informa. Thread principal.
    public interface IEffectFacings { bool TryGetFacing(uint id, out Vector2 way); }

    public enum EffectEndKind : byte { None, Entity, Transform, Cell, Point }
    public readonly struct EffectEnd
    {
        public readonly EffectEndKind Kind;
        public readonly uint EntityId;          // Entity
        public readonly Transform Transform;    // Transform (PlayOn legado, testes)
        public readonly Vector3 Point;          // Point; Cell: MapData.CellCenter
        public readonly int CellX, CellY;       // Cell
        public static EffectEnd Entity(uint id);
        public static EffectEnd Of(Transform t);
        public static EffectEnd Cell(MapData map, int x, int y);
        public static EffectEnd At(Vector3 point);
        public bool IsSet { get; }
    }
    public readonly struct EffectContext
    {
        public readonly EffectEnd Anchor;       // onde o efeito acontece (em geral o alvo; o conjurador nos papéis "no conjurador")
        public readonly EffectEnd Other;        // a outra ponta; None → a própria âncora
        public readonly int Hits;               // golpes do resultado do servidor; < 1 → 1
        public readonly bool HasSeed; public readonly uint Seed;   // sem semente → a do D19
        public EffectContext(in EffectEnd anchor, in EffectEnd other = default, int hits = 1);
        public EffectContext(in EffectEnd anchor, in EffectEnd other, int hits, uint seed);
    }
    /// Eixos e giro da câmera que desenha este runtime (rotateToTarget, rotateWithCamera, rumo menos giro da câmera).
    public struct EffectView { public Vector3 Right, Up, Forward; public float YawDegrees; }

    public sealed class EffectRuntime                                       // só os acréscimos
    {
        public IEffectEntities Entities { get; set; }                      // null: pontas Entity contam como perdidas desde o início
        public EffectView View { get; set; }                               // definido a cada frame pelo driver (câmera de saída) ou pelo preview
        public EffectHandle Play(EffectRef effect, in EffectContext context, bool loop = false);
        public bool TryGetHitTime(EffectHandle h, int hit, out float seconds);   // segundos de efeito desde o início em que o objeto do golpe `hit` (base 0) chega; false: o tipo não tem tempo por golpe ou o asset ainda carrega
    }
    public static partial class EffectSystem                                // só os acréscimos
    {
        public static IEffectEntities Entities { get; set; }               // definido pelo WorldBootstrap ao carregar o mapa
        public static EffectHandle Play(string path, in EffectContext context, bool loop = false);
        public static bool TryGetHitTime(EffectHandle h, int hit, out float seconds);
        public static bool UsesHits(string path);                          // O(1) pelo índice, sem carregar o asset (§4.4, D47)
    }
}
```

- **Pontas por instância** (`EffectInstance` ganha `AnchorEnd`, `OtherEnd`, `Hits`, e o estado resolvido `AnchorNow`, `OtherNow`, `AnchorBirth`, `OtherBirth`, `AnchorLost`, `OtherLost`): resolvidas pelo runtime **uma vez por tick, antes das partes**, sem alocação. `Entity` → `Entities.TryGetPosition`; `Transform` → `transform.position` enquanto o objeto vive; `Cell`/`Point` → fixos. Falhou → mantém a última posição conhecida e marca perdida (nunca volta a seguir; FR-13 "termina na última posição conhecida"); uma ponta que nunca teve posição usa a outra ponta, e sem nenhuma a instância não desenha e termina (um aviso por key). As posições "ao nascer" são as do tick em que a instância se vincula (D29).
- **Direção da âncora ao nascer** (D63): no tick do vínculo, junto com as posições ao nascer, uma âncora `Entity` cujo `Entities` também é `IEffectFacings` grava `AnchorFacing` (unitária); outra âncora, ou sem resposta, grava zero (desconhecida). Lida só ao nascer: nada por tick, sem alocação (a checagem de tipo não aloca). A moldura do procedural recebe `AnchorFacing` (§4.14). `PresenterEffectEntities` responde pela `UnitView.Facing` (direção de rede: 0 norte, sentido anti-horário, 45° por passo).
- **O objeto da instância fica na âncora atual** (como o `PlayOn` de hoje); assim STR, quad, cylinder, sprite e modelo continuam seguindo uma âncora entidade. Partes por dados e procedurais desenham em posições de mundo e o `EffectDrawSpan` as converte para o espaço do objeto (só translação, o objeto não gira).
- **Regra do FR-13 por parte**: uma cópia de parte por dados com `attachedEntity` usa `AnchorNow`; sem ele, a âncora capturada no nascimento **da cópia**; um trajeto (`toSrc`/`fromSrc`) captura as duas pontas no nascimento da cópia. Um procedural escolhe pela família (§4.14) e recebe as quatro posições.
- **Sem outra entidade ela é a âncora, sem golpes vale 1** (FR-13): normalizado no construtor do contexto e em `Play`.
- **Semente**: `HasSeed` permite à SPEC-0015 e aos testes fixar a imagem; senão, o hash do D19 (slot, geração, entrada).
- **Custo** (FR-9): `EffectContext` e `EffectEnd` são structs passados por `in`; o `Transform` é a única referência; resolver pontas é O(1) por instância.

### 4.13 Partes por dados: `part`, `ring`, `spr` (`EffectRowData`, `EffectRowSampler`, `EffectRowPart`, parser)

Atende FR-12 (e FR-13, FR-9). Contrato de dados consumido pela SPEC-0014 (FR-11 dela). Referência normativa: [effect-parameters.md](effect-parameters.md).

```csharp
namespace Uninarok.Effects
{
    public enum EffectRowSpace : byte { ThreeD, TwoD }                 // coluna <2D|3D> de `part`; as duas desenham como billboard de mundo (D43)
    public enum EffectTrajectory : byte { None, ToSrc, FromSrc }        // toSrc: outra → âncora; fromSrc: âncora → outra; os dois: ToSrc
    public enum EffectSidePattern : byte { None, SoulStrike, Drain }
    [Serializable] public struct EffectRange { public float Min, Max; public bool IsFixed => Min == Max; }   // sorteio uniforme em [Min, Max]
    [Serializable] public struct EffectAxis                              // uma dimensão ao longo da vida da cópia
    {
        public EffectRange Start, End;        // valor na ponta inicial e na final (já com a precedência do parser)
        public bool OneDraw;                  // um único sorteio para as duas pontas (posxRand, sizeRandY, sizeRand)
        public bool Smooth;                   // posySmooth, poszSmooth, sizeSmooth: curva suavizada em vez de linear
    }
    [Serializable] public sealed class EffectRowData
    {
        public EffectRowSpace Space;
        // Entidades e trajeto
        public bool AttachedEntity, RotateToTarget; public EffectTrajectory Trajectory; public EffectSidePattern SidePattern;
        public float Arc, Retreat, ZOffsetStart, ZOffset;                 // células
        // Cópias e tempo (ms)
        public int Duplicate = 1;                                          // -1 = uma cópia por golpe (D46)
        public float TimeBetweenDupli = 200f, DelayStart, DelayLate, RepeatDelay;
        public EffectRange Duration = new EffectRange { Min = 1000f, Max = 1000f };   // durationRand → Min < Max
        public bool HasDuration;                                           // `duration` ou `durationRand` escritos na linha (D51)
        public bool Repeat;
        // Posição (células: x através, y ao longo, z altura) e tamanho (part: pixels STR; sprite: porcentagem)
        public EffectAxis PosX, PosY, PosZ, SizeX, SizeY; public float SizeDelta;
        // Rotação e órbita
        public EffectRange Angle; public bool Rotate; public float ToAngle; public bool RotateWithCamera;
        public Vector2 OrbitRadius; public float OrbitTurns = 1f, OrbitPhase, OrbitPhaseDelta; public bool OrbitClockwise;
        // Cor, opacidade, mistura e ordem
        public Color Tint = Color.white; public float AlphaMax = 1f, AlphaMaxDelta; public bool FadeIn, FadeOut;
        public bool Sparkling; public EffectRange SparkNumber;
        public byte SrcBlend = 5, DstBlend = 6;                            // códigos D3D (§4.5); blendMode convertido pelo parser
        public bool Overlay; public int ZIndex; public bool RenderBeforeEntities, ShadowTexture;
        // Textura ou sprite
        public int FirstTexture, TextureCount; public float FrameDelay = 10f;   // faixa em EffectAsset.Textures (file, fileList)
        public string SpriteName; public bool PlaySprite;                  // nome do SPEC-0008 (sprite/이팩트/<nome>)
        public bool CirclePattern; public float CircleInnerSize; public EffectRange CircleOuterSize;
        // Cilindro (ring)
        public float TopSize = 1f, BottomSize = 1f, Height = 1f; public int Animation, TotalSides = 20, ShownSides = 20;
        public float RepeatTextureX = 1f; public Vector3 Tilt, TiltRandom, RingOffset; public bool Spin;
        // Só spr
        public bool IsSpr;                                                 // linha `spr`: o sampler usa Scale, SprAlpha, SprDelay e a vida do sprite (D51)
        public int Action, SideAction = -1, FirstFrame, FrameTicks, FrameTicksRand, Drawn;
        public float FrameMs, Scale = 1f, YOffset, SprAlpha = 1f, SprDelay; public bool StopAtEnd, Hold, Restart, Head, Follows;
        // Rastreio (não lidos pelo player)
        public string[] Parameters;                                        // "nome=valor" como na linha, na ordem
        public string[] Unhandled;                                         // nomes ou valores que o player não desenha (FR-12)
        public int SourceLine; public string SourceRevision;               // linha do effects.txt e commit da cópia local
    }
    [Serializable] public struct EffectRowSample                           // uma cópia em um instante
    {
        public bool Visible; public Vector3 Pivot;                         // mundo
        public Vector2 Size; public float AngleDegrees; public Color Color; public int Texture;   // Size em unidades; com sprite: fator do tamanho natural (porcentagem / 100)
        public bool Ray;                                                   // circlePattern: o quad parte do centro
    }
    public struct EffectRingSample                                         // uma cópia de `ring` em um instante (D51)
    {
        public bool Visible; public Vector3 Center;                        // mundo, já com RingOffset
        public float TopRadius, BottomRadius, Height, SpinDegrees;         // unidades e graus
        public Vector3 Tilt; public Color Color;
        public int ShownSides, TotalSides; public float UPerSide;          // u do lado i = i × UPerSide
    }
    public static class EffectRowSampler                                   // puro, sem alocação
    {
        public static int CopyCount(EffectRowData d, int hits, EffectSettings s);
        public static float CopyBirth(EffectRowData d, int copy);          // segundos de efeito
        public static float CopyLife(EffectRowData d, int copy, uint seed);
        public static float Length(EffectRowData d, int hits, uint seed, EffectSettings s);   // maior (nascimento + vida) entre as cópias: com durationRand uma anterior pode acabar depois (D51)
        public static void Sample(EffectRowData d, EffectSettings s, int copy, float copyAge, uint seed,
                                  in Vector3 anchor, in Vector3 other, in EffectView view, out EffectRowSample q);
        public static void SampleRing(EffectRowData d, EffectSettings s, int copy, float copyAge, uint seed,
                                      in Vector3 anchor, out EffectRingSample r);   // raios, altura, giro, inclinação, cor, lados mostrados
        public static float CyclePeriod(EffectRowData d, EffectSettings s, int hits, uint seed);   // segundos entre dois ciclos (D51)
        // Sprites (D51): `frames` e `actFrameMs` são os da ação devolvida por SpriteAction, lidos pelo chamador no SpriteAnimation
        public static int SpriteAction(EffectRowData d, int copy, uint seed);
        public static float SpriteLife(EffectRowData d, EffectSettings s, int copy, uint seed, int frames, float actFrameMs);      // spr, segundos
        public static bool SampleSpriteFrame(EffectRowData d, EffectSettings s, int copy, float copyAge, uint seed,
                                             int frames, float actFrameMs, out int frame);                                        // spr; false = terminou
        public static int PartSpriteFrame(EffectRowData d, float copyAge, int frames, float actFrameMs);                           // part com sprite
    }
}
```

- **Parser e precedência** (`RoEffectRowParser`, puro, test-first): converte a linha nos campos acima com a precedência do `Floating::new` / `Ring::new` do rustnarok para os parâmetros `R` (por eixo: `posStart`/`posEnd` < `pos` < `posRand` < `posStartRand`/`posEndRand` em torno do `…RandMiddle`; tamanho: `size` (+ `sizeDelta` × cópia) < `sizeStart`/`sizeEnd` < `sizeX`/`sizeY` < `sizeStartX`… < `sizeRandStartX`… < `sizeRandY` (meio 100) < `sizeRand`; `angleRand` vence `angle`; `toAngle` só com `rotate`; `alphaMax` saturado em [0, 1] depois de `alphaMaxDelta` × cópia; `red`/`green`/`blue` ≤ 0 contam como 1, como na pista) e o significado da coluna `B` da referência para os demais. Essas regras vão para uma seção "Regras de combinação" do effect-parameters.md no mesmo commit (referência normativa). `blendMode` (tabela da referência, origem sempre SrcAlpha): ausente → 5/6; `2` → 5/2; `1` → 5/1; `8` → 5/6 (OneMinusSrcAlpha, alpha normal); `head=true` em `spr` → deslocamento vertical de 100 px para cima quando não há `yOffset`; outro valor → listado em `Unhandled`. `fade` em `part` vira `FadeOut` (como o rustnarok) e vai para `Doubtful`. `wav` não é do player: é preservado em `Parameters` e não conta como não tratado (é da SPEC-0013 pela tabela da SPEC-0014). Um nome fora da referência ou um valor que não se lê como o tipo dela → `Unhandled` (FR-12: nunca ignorado em silêncio).
- **Texturas**: `file`/`fileList` são relativos a `data\texture\` e `textureName` a `data\texture\effect\` com `.tga`; o builder grava os caminhos completos de origem em `TextureNames` (`texture/effect/ring_blue.tga`) e resolve cada um por `RoImportContext.EffectTexture` (categoria `effecttexture`, regras de color key do §4.3, mesmo para pastas fora de `texture/effect/`); um ausente dá o placeholder e `TextureMissing`, como no FR-1. `spriteName` → `SpriteName` (busca do SPEC-0008 por nome de efeito); `absoluteSpriteName` sob `sprite/이팩트/` vira o nome do arquivo, fora dela → `Unhandled`.
- **Sampler** (fixado por `EffectRowSamplerTests`, um grupo da referência por teste): progresso p = idade da cópia / vida ∈ [0, 1]; posição por eixo = lerp(início, fim, p ou suavizado), as pontas sorteadas por `EffectRandom` com canais (cópia, parâmetro, ponta) a partir da semente da instância, de modo que uma cópia é igual em todo frame e em todo seek; células → unidades por `RoUnits`; x e y no chão, z para cima, somados à âncora (agora ou capturada, §4.12). Trajeto: início e fim = pontas capturadas, mais `zOffsetStart`/`zOffset`, posição = lerp + `arc × sin(πp)` para cima − `retreat × sin(πp)` ao longo da direção; `soulStrikePattern`/`drainPattern` deslocam o lado de saída (5 lados, 72°, 2 células) como a referência. Órbita (`rotatePosX`/`Y`): substitui a posição no eixo por raio × cos/sin(fase + 2π × voltas × p). Tamanho por dimensão como a posição, pixels / `PixelsPerCell` células (sprite: porcentagem da escala natural). Ângulo = lerp(inicial, `toAngle`, p) quando `rotate`, mais o giro da câmera com `rotateWithCamera`, ou o ângulo do trajeto na tela (projeção pela `EffectView`) com `rotateToTarget`. Alpha = `AlphaMax` (+ delta × cópia) × rampas de quarto (`fadeIn` primeiro quarto, `fadeOut` último), × `sparkling` (0,5 + 0,5 cos(2π × frequência × idade), frequência sorteada de `SparkNumber`; unidade a verificar). Textura = `FirstTexture + ⌊idade ms / FrameDelay⌋ mod TextureCount`. `circlePattern` (D51): ângulo da cópia = 360° × cópia / cópias + `Angle`; o quad fica no plano da tela, com `Ray`, largura `SizeX` e comprimento `SizeY`; a distância do seu início ao centro é lerp(`CircleInnerSize`, externo sorteado em `CircleOuterSize`, p), em pixels / `PixelsPerCell` (unidade a verificar); sem os dois parâmetros a distância é 0.
- **Ring**: `EffectRingSample` com raios e altura pela `animation` 0 a 5 (fatos do `Ring::mesh`), fade em quartos, giro 0,25°/ms com `rotate`, inclinação `angleX`, `angleY`, `angleZ` (+ sorteio `…Random` truncado) na ordem da referência, deslocamento `posX`/`posY`/`posZ`, `ShownSides` de `TotalSides` lados com u esticado (`lado / TotalSides × TotalSides / ShownSides × RepeatTextureX`), v 1 embaixo e 0 em cima. Desenhado como `ShownSides` quads de mundo por cópia (não pelo `AddCylinder`, que não tem arco parcial nem inclinação).
- **Spr** (D51, regras do `SprPart` do rustnarok): ação = `SideAction` em metade dos sorteios quando ≥ 0, senão `Action` (`SpriteAction`). Tempo de quadro = `(FrameTicks + sorteio em [0, max(1, FrameTicksRand))) × tick` quando `FrameTicks` > 0, senão `FrameMs` (mínimo 1) quando > 0, senão `actFrameMs`. Vida (`SpriteLife`), pela primeira regra que valer: `Repeat` com `HasDuration` → `Duration`; `Drawn` > 0 → `Drawn × tick`; senão `(frames − FirstFrame) × tempo de quadro`, estendida até `Duration` quando há `StopAtEnd`/`Hold` e `HasDuration` (a verificar). Quadro (`SampleSpriteFrame`) = `FirstFrame + ⌊idade ms / tempo⌋`: com `Repeat`, módulo `frames`; sem ele, passado o último quadro fica nele com `StopAtEnd`/`Hold`, senão devolve false; idade ≥ vida devolve false. Nascimento = `SprDelay` + cópia × intervalo. `Sample` de uma linha `spr` dá posição (âncora subida de −`YOffset` pixels), `Size` = (`Scale`, `Scale`) e alpha `SprAlpha` (0–1); `Head` não soma nada (o parser já gravou a subida em `YOffset`). `Length` do sampler vale só para `part` e `ring`: para `spr` o `EffectRowPart` usa o maior nascimento + `SpriteLife`. `Restart` (recomeçar a cada novo pedido) é do player, não do sampler. `onTop` → `Overlay`; a coluna "segue 1/0" → `Follows` = `AttachedEntity`.
- **Sprite em `part`** (`spriteName`): a vida é a da parte; quadro = `FirstFrame` parado, ou `⌊idade ms / actFrameMs⌋` módulo `frames` com `playSprite` (`PartSpriteFrame`).
- **Repetição** (D51): `CyclePeriod` = max(`Length` + (`RepeatDelay` + `DelayLate`) / 1000, um tick); `DelayStart` conta só no primeiro ciclo (está no `Length` do primeiro, e é descontado do período).
- **`EffectRowPart : IEffectPart`** (Kind Part, Ring, Spr): no bind calcula cópias (`CopyCount`), cópias vivas ao mesmo tempo (`⌈vida máxima / intervalo⌉ + 1`, limitado às cópias), declara os lotes (um por textura da faixa, ou por página de atlas do sprite, × cópias vivas × quads por cópia: 1 para textura, as camadas máximas do sprite, `ShownSides` para ring) e pré-aloca o array de estado das cópias vivas (âncora e outra ponta capturadas ao nascer; nada mais, o resto é sorteado da semente). Por tick: nasce cada cópia cujo `CopyBirth` passou (captura as pontas), amostra as vivas, escreve pelo `EffectDrawSpan` (§4.14), oculta o resto. Sprites são desenhados **como quads na nossa malha** a partir do quadro do `SpriteAnimation` (`EffectSpriteQuads`: cada camada com textura de página, uv do `Sprite`, deslocamento, espelho, escala, rotação, tint), para que blend aditivo, alpha, tamanho e rotação valham como para as texturas (D44); o sprite é resolvido no bind por `EffectSpriteAnimations.TryGet`, e sem ele a parte toca o placeholder (mesma regra do `SpritePart`). Comprimento: `Length` do sampler; `Repeat` faz a instância dar a volta com `RepeatDelay` (negativo sobrepõe) e `DelayLate` aplicado só nos reinícios.
- **Asset de dados para a SPEC-0014** (`RoEffectRow`, `RoEffectRowParser`, `RoEffectRowAssets`, editor):

```csharp
public enum RoEffectRowKind : byte { Part, Ring, Spr, Quake }
public sealed class RoEffectRow
{
    public RoEffectRowKind Kind; public int EffectId; public int Index;    // Index: ordem da linha entre as do mesmo id e tipo, base 0
    public string Space;                                                   // part: "2D" ou "3D"
    public string Sprite; public bool Follows;                             // spr: arquivo sob sprite/이팩트/, coluna "segue"
    public IReadOnlyList<KeyValuePair<string, string>> Parameters;         // na ordem da linha
    public int DelayMs, DurationMs;                                        // quake
    public int Line;
}
public static class RoEffectRowParser                                     // Uninarok.RoImport.Core, puro
{
    public static bool TryParseLine(string line, int lineNumber, out RoEffectRow row, out string error);   // false sem erro: linha de outro tipo (str, skill, ...) ou comentário
    public static EffectRowData ToData(RoEffectRow row, List<string> textureSources, List<string> doubtful);   // Unhandled preenchido
    public static string KeyFor(RoEffectRow row);                          // "texture/effect/_imported/<id>/<index>.<part|ring|spr|shake>"
    public static IReadOnlyList<string> KnownParameters { get; }           // os nomes do effect-parameters.md
}
public static class RoEffectRowAssets                                      // Uninarok.RoImport.Editor
{
    // Em memória: Kind, Path = KeyFor, Row ou Shake, TextureNames e Textures (ctx.EffectTexture), Length (Shake: atraso + duração),
    // Doubtful ("valor: rustnarok 5f860af, a verificar" e os do parser). O chamador (importador da SPEC-0014) escreve, registra no
    // seu ledger e chama Ensure/índice; RoEffectRowAssets não escreve nada.
    public static EffectAsset Build(RoImportContext ctx, RoEffectRow row, string sourceRevision, RoReport report);
}
```

  As linhas de um id ficam numa pasta (`_imported/<id>/`), o que permite tocá-las juntas no preview e no `/effect` (§4.8, §4.11) sem a tabela por id da SPEC-0014. As cópias, atrasos e duração de uma linha estão no asset; a linha da tabela da SPEC-0014 que aponta para ele deve levar `Duplicates` 1, `DelayMs` 0 e sem `DurationMs` próprio, senão o tempo é aplicado duas vezes (D42; anotado para a SPEC-0014).

### 4.14 Procedurais por família: `IEffectProcedure`, `EffectDrawSpan`, famílias

Atende FR-13 (substitui o limite do FR-4; e FR-9). As famílias são por comportamento, nunca por skill.

```csharp
namespace Uninarok.Effects
{
    [Serializable] public abstract class EffectProcedureParams { }      // [SerializeReference] em AuthoredData.Params; uma subclasse por família

    public interface IEffectProcedure
    {
        /// Aquecimento (bind): declara lotes e capacidades a partir dos parâmetros e dos golpes; false + problema → placeholder.
        bool Layout(EffectAsset asset, int hits, ref EffectLayoutBuilder layout, out float lengthSeconds, out string problem);
        /// Por tick: puro na moldura; sem alocação, sem estado.
        void Write(in EffectProcedureFrame frame, ref EffectDrawSpan draw);
        /// Tick em que o objeto do golpe `hit` chega; < 0 se a família não tem objeto por golpe. A semente é a da instância
        /// (o pouso depende de sorteios, D52). Quem quer segundos multiplica pelo `ProcedureTickSeconds` das suas configurações (D53).
        int HitTick(EffectAsset asset, int hit, uint seed);
        bool UsesHits { get; }                                            // um objeto por golpe (lido pelo índice, D47); revisão 2026-12-10: UsesHitsOf(EffectAsset), D59
    }
    public readonly struct EffectProcedureFrame
    {
        public readonly EffectAsset Asset; public readonly EffectProcedureParams Params;
        public readonly float Age, Length; public readonly int Cycle, Hits, Tick;   // Tick = ⌊Age / ProcedureTickSeconds⌋
        public readonly uint Seed;
        public readonly Vector3 AnchorNow, AnchorBirth, OtherNow, OtherBirth; public readonly bool AnchorLost, OtherLost;
        public readonly EffectView View; public readonly EffectSettings Settings;
        public readonly Vector2 AnchorFacing;   // D63: para onde a âncora estava virada ao nascer; zero = desconhecida
    }
    public ref struct EffectLayoutBuilder
    {
        public int Batch(int texture, byte src, byte dst, EffectFacing facing, int quads, bool overlay = false, int zIndex = 0);   // texture: índice em asset.Textures
        public int SpriteBatch(string spriteName, byte src, byte dst, int frames);   // frames: quadros de sprite simultâneos; resolve o sprite e reserva camadas × páginas
    }
    public ref struct EffectDrawSpan                                       // posições em mundo; convertidas ao espaço do objeto da instância
    {
        public void Billboard(int batch, in Vector3 pivot, Vector2 size, float angleDegrees, in Color color, bool ray = false);   // size em unidades; ray: parte do pivô para cima
        public void WorldQuad(int batch, in EffectWorldQuad quad);         // 4 cantos de mundo com uv e cor (faixas, anéis, flechas cruzadas)
        public void Sprite(int batch, int action, int frame, in Vector3 pivot, float scale, float angleDegrees, in Color tint);
    }
    public struct EffectWorldQuad { public Vector3 P0, P1, P2, P3; public Vector2 Uv0, Uv1, Uv2, Uv3; public Color Color; }
    public static class EffectProcedures { public static bool TryGet(string name, out IEffectProcedure p); }   // instâncias sem estado, criadas uma vez
}
```

- `AuthoredPart` (Kind Procedural) passa a chamar `Layout` no bind e `Write` a cada tick com a moldura montada pelo runtime; `EffectQuadSpan` e a antiga `IEffectProcedure.Write(d, t, seed, cycle, ref quads)` saem (nenhum procedimento as implementava). Um lote é uma submalha com um material (textura, blend, facing, ZTest, fila); um lote de sprite tem uma submalha por página de atlas. Mais de uma textura por procedural: um lote por textura (FR-13).
- **Pureza**: `Write` só lê a moldura; o que a referência faz por estado acumulado por tick (alpha que sobe 5 por tick, posição passo a passo) é escrito em forma fechada sobre `Tick`, ou, onde não houver, reconstruído da semente por um laço limitado sobre os ticks (≤ 160 na família de queda, ≤ 100 nas faixas), sem alocação. Sorteios: `EffectRandom.Range(seed, canal, …)` com canal = (objeto, parâmetro), equivalentes aos `rand(n)` da referência.
- **Famílias desta revisão** (os valores são da referência, viram campos dos parâmetros, marcados em `Doubtful`; a aceitação do FR-13 pede estas quatro entradas):

| Família (`Procedure`) | Parâmetros (`EffectProcedureParams`) | Entradas autoradas (key) | Comportamento |
|---|---|---|---|
| `projectile` (`ProjectileParams`) | `SpriteName`, `Action`, `LaunchTicks[]`, `FlightTicks`, `RiseCells`, `Scale`, `Looks[]` (cor e alpha por objeto), `NearCells` (some perto da mira), `TurnToBearing` | `texture/effect/_authored/fire_ball/fire_ball.proc` (24: `fireball`, ticks 20/24/28/32, voo 20, sobe 15 RO, escala 1,3, 4 aparências) | cada objeto sai de `OtherBirth` (o conjurador ao nascer) e vai até `AnchorBirth` (o alvo ao nascer) em passos por tick, com o rumo "inteiro anterior" da referência; girado por rumo − `View.YawDegrees`; um objeto por `LaunchTicks`; está em `OtherBirth` no primeiro tick de lançamento e em `AnchorBirth` `FlightTicks` depois (um tick depois da referência, D52); `UsesHits` false |
| `fall_per_hit` (`FallPerHitParams`) | `FirstTexture`, `TextureCount` (troca por tick), `FirstTick`, `EveryTicks`, `MaxObjects`, `SpeedRo`, `LifeTicks`, `LandedAge`, `FadeFrom`, `HalfLength`, `HalfWidth`, `StartBoxMin`, `StartBoxMax` (RO), `AimSpread`, `LengthTicks` (duração total; 160), anel (`RingTexture`, `RingLife`, `RingStep`, `RingWidth`, `RingSides`, `RingLift`), faíscas (`SparkSprite`, vazio = sem faíscas; `SparkEvery`; `SparkLife` 6–30 ticks, `SparkSpeed` 0,6–1,5, `SparkScale` 0,2–0,5) | `texture/effect/_authored/fire_bolt/fire_bolt.proc` (31: `불화살1..6.tga`, anel `ring_yellow.tga`, faíscas `particle4`) | uma flecha por golpe (até `MaxObjects`), duas faixas cruzadas de mundo caindo até os pés da **âncora agora** (segue o alvo que anda), anel plano ao pousar, faíscas como sprite; `HitTick(hit, seed)` = `FirstTick` + `EveryTicks` × hit + ticks até pousar, do mesmo sorteio que o desenho (`EffectRuntime.TryGetHitTime` converte em segundos); `UsesHits` true. Cold Bolt (26) é a mesma família com outros dados |
| `rising_bands` (`RisingBandsParams`) | `LengthTicks`, `Bands[]` (`RisingBand`), `Sparkles` (`RisingSparkles`): tipos abaixo (D52) | `texture/effect/_authored/heal/heal_312.proc`, `…/heal_320.proc` (variantes 4 e 3 do `heal.rs`) | faixas de segmentos de mundo em volta da âncora (agora), com onda e esmaecimento em forma fechada por tick, e brilhos billboard que sobem; um lote por textura de faixa e, para cada conjunto de brilhos, um lote do brilho e um do clarão (2 no 312, 3 no 320). 253, 313, 325, 1143, 1144 são os mesmos dados com outras variantes do `heal.rs` (SPEC-0014, entradas `texture/effect/_authored/rising_bands/<id>.proc`) |
| `arc_per_hit` (`ArcPerHitParams`, D58) | `SpriteName`, `Action` (0), `FirstTick` (6), `EveryTicks` (11), `MaxObjects` (7), `FlightTicks` (40), `RiseRo` (10), `BackRo` (3,5), `BowRo` (−2), `Scale` (2,75), `Color` (branco, alfa 254/255), `TrailCount` (12) | `texture/effect/_authored/soul_strike/soul_strike.proc` (15: `particle1`) | um objeto por golpe, do `OtherBirth` ao `AnchorBirth`, lançado em `FirstTick` + `EveryTicks` × k; recua e depois acelera, e abre em leque ao redor da linha até o alvo; rastro de `TrailCount` posições anteriores. Mais golpes que `MaxObjects`: não desenha nada, como nas referências. `HitTick` = lançamento + `FlightTicks` (−1 além de `MaxObjects`); `UsesHits` true |

```csharp
[Serializable] public sealed class RisingBandsParams : EffectProcedureParams
{ public int LengthTicks; public RisingBand[] Bands; public RisingSparkles Sparkles; public RisingSparkles SecondSparkles; }

[Serializable] public struct RisingBand
{ public int Texture; public Color Color; public int FadeAge, Segments; public float SegmentStepDegrees;
  public bool SharedHeightDraw; public RisingBandPass[] Passes;          // SharedHeightDraw: um sorteio de altura para todas as passadas (320)
  public RisingBandMotion Motion; }

public enum RisingBandMotion : byte { Wall, Turning, Blooming }           // auras de cast (SPEC-0014 D20)

[Serializable] public struct RisingBandPass
{ public float Radius, RadiusRandom, Height, HeightRandom; public bool HeightPerSegment;   // unidades RO
  public float LeanDegrees, StartDegrees; public bool RandomStart; public int WaveSpeed;
  public int Alpha; public float TurnPerTick, WavePhaseDegrees; }        // só Turning e Blooming

[Serializable] public struct RisingSparkles
{ public int EveryTicks, LastTick, Count, Texture, FlashTexture;         // FlashTexture -1: sem clarão (312)
  public Color Color; public float Spread, Size, SizeRandom, Rise, RiseRandom;             // unidades RO
  public int FirstTick; }                                                                  // tick do primeiro grupo
```

- **Auras de cast na família `rising_bands`** (SPEC-0014 FR-10, D20 dela; só acréscimo de campos; fonte rustnarok `src/fx/effects.rs`, `turning` e `bloom`): entradas `texture/effect/_authored/rising_bands/<id>.proc` de 12, 54 a 59. `Wall` (zero, o da cura) não muda.
  - `Turning` (54 a 57 e 59): topo em lombada, `h × sen(180° × j / (Segments − 1))`, subindo com `sen(idade°)` até a idade 90; alpha constante `Alpha`; o início gira `TurnPerTick` por tick. Os arcos abertos de 315° são `SegmentStepDegrees` −15,75 em 21 pontos; a coluna é uma segunda faixa (−18).
  - `Blooming` (12 e 58): oito cones, topo `h × (1 + 0,3 × lombada × sen(WaveSpeed × idade + WavePhaseDegrees))`; raio, inclinação e alpha em forma fechada, com os ritmos da referência como constantes no código (como D52): o primeiro cone parte de 4,10, 80° e `Alpha`, abrindo 0,07 e deitando 1° por tick e perdendo 3 de alpha; cada renascido parte de 3,37 e 74°, ganha 10 de alpha por tick até 4,00 e perde 3 daí, a cada 39 ticks. `Radius` e `LeanDegrees` não são lidos.
  - **Idade e laço**: em `Turning` e `Blooming` a idade é `Cycle × LengthTicks + Tick`, então o laço não tem emenda. `LengthTicks` é a menor duração de aura da referência (56 nos cones, 70 nos arcos): é o que dura quem toca uma vez (o efeito por golpe), e quem toca em laço (o cast) para a aura quando quer. Não há o esmaecimento final da referência, que depende do tempo do cast, que a moldura não dá.
- **Segundo conjunto de brilhos** (SPEC-0014 FR-10, D20 dela; só acréscimo de campos): o 325 tem dois ritmos de brilhos (a cada 6 ticks desde o 0, e a cada 9 desde o 2). `SecondSparkles` com `Count` 0 não desenha nada; os grupos nascem em `FirstTick` + k × `EveryTicks` até `LastTick`.
- **Tipos dos campos** (D53): `ProjectileParams`: `int[] LaunchTicks`, `Color[] Looks`. `FallPerHitParams`: `Vector3 StartBoxMin, StartBoxMax`, `float AimSpread`, `EffectRange SparkLife, SparkSpeed, SparkScale`.
- **Projétil** (D53): `NearCells` ≤ 0 desliga o sumiço perto da mira (o 24 usa 0,6); "chega a `AnchorBirth`" admite o desvio do rumo arredondado ao grau anterior (até 2°).
- **Projétil de textura** (SPEC-0014 FR-10, PLAN-0014 §4.9 "Ladrão"; só acréscimo de campos): sem `SpriteName`, `ProjectileParams` desenha `asset.Textures[Texture]` como quadrado voltado à câmera de meia largura `Scale` (unidades RO), num lote de textura. `HopCells` sobe o objeto `HopCells × sen(180° × passo / FlightTicks)` acima da reta e `SpinPerTick` gira `SpinPerTick × (passo + 1)` graus, os dois 0 no 24. Entrada `texture/effect/_authored/projectile/308.proc` (a pedra do Arremessar Pedra; rustnarok `prims/throw.rs`, `STONE_FLING`): `돌.bmp`, a pedra e três cópias mais fracas lançadas um tick antes uma da outra, voo de duração fixa (a referência anda 2 RO por tick).
- **Projétil que dá o golpe e flechas em volta** (revisão 2026-12-10, SPEC-0012 FR-13; PLAN-0014 §4.9 "Pendentes das primeiras classes"; só acréscimo de campos, D59, D60):
  - `bool HitOnArrival`: `HitTick(hit)` = tick de chegada do último lançamento (`max(LaunchTicks) + FlightTicks`) para todo golpe; falso → −1, como hoje. Ligado em `fire_ball.proc` (24); desligado no 308.
  - `Vector2Int[] AroundCells` (offsets de célula em volta da âncora) e `bool AimAnchor`: com `AroundCells` não vazio, cada lançamento vai a um ponto (a âncora, se `AimAnchor`, e depois o centro de cada célula em volta, na ordem), todos com o tick de `LaunchTicks[0]`; vazio → a âncora, como hoje. `RiseCells` vale na saída e `PointRiseCells` na chegada aos pontos.
  - `int WaitTicks` (espera antes do voo) e `bool ActionByDirection` (ação do sprite pela direção do voo em 8 setores, como as unidades; o rustnarok `arrows.rs` tem uma ação por direção).
  - Entradas `texture/effect/_authored/projectile/100001.proc` e `100002.proc` (SPEC-0014 D40): sprite `data\sprite\몬스터\skel_archer_arrow`, espera 27 ticks (432 ms), voo de 12 ticks (a referência anda 8 passos de 24 ms), sobe 10 RO e 20 RO nos pontos (rustnarok `arrows.rs`).
  - Entrada `texture/effect/_authored/projectile/80.proc` (Lança Bumerangue; SPEC-0014 D46): as quatro lanças do sprite `이팩트\창`, com `HitOnArrival`; valores na tabela "Cavaleiro" do PLAN-0014 §4.9. Só dado.
- **Família `hit_spark`** (revisão 2026-12-10, segunda; SPEC-0012 FR-13; PLAN-0014 §4.9 "Golpe padrão"; D61, D62). O golpe padrão do client, feito em código (rustnarok `effects.rs`, `HitSpark`). `HitSparkParams`: `LengthTicks` (50), `RingTexture` (índice em `asset.Textures`), `RingTicks` (10), `RingHeightRo` (10), `RingInnerRo` (5), `RingOuterRo` (10), `RingFunnelRo` (3,5), `RingSides` (10), `SparkSprite` (`particle1`), `SparkColor` (branco; `#141414` no 180), `SparkScale` (`EffectRange`, 0,6 a 1,6).
  - **Rumo** (D63, substitui o D61): a direção para onde o alvo (a âncora) estava virado ao nascer, `AnchorFacing`; desconhecida, o sul (−z, a direção 0 da referência). A outra ponta não conta. Tudo fica nos pés do alvo ao nascer (`AnchorBirth`).
  - **Anel**: em pé, atravessado no rumo, centro `RingHeightRo` acima dos pés; `RingSides` quads entre o raio de dentro e o de fora, com a borda de fora `RingFunnelRo` adiante no rumo (um funil raso); u sobe 0,25 por lado e recomeça a cada quatro, v vai de 0 (dentro) a 1 (fora): o lado cheio da textura fica na borda de dentro (a referência escreve 1 dentro porque conta v do topo da imagem; no Unity o 0 é a base). Anda no rumo `Σ (0,7 − 0,035 k)`, k = 1 .. min(tick, `RingTicks` − 1) + 1; alpha 254 até o tick 4 e 51 a menos por tick depois; some no tick `RingTicks`.
  - **Faíscas**: quatro, sorteadas por instância: rumo (duas a até 40° do rumo do anel, duas atrás, de 140° a 220°), inclinação de −50° a 50°, saída de 4 a 7 RO no rumo, velocidade de 0,6 a 1,5 RO por tick, vida `L` de 6 a 30 ticks, escala em `SparkScale`; as duas de trás sobem de 0,3 a 1,2 RO por tick no início. As da frente andam no rumo `v·(n − n(n + 1)/(4L))`; as de trás andam no chão com a velocidade caindo à metade ao longo da vida, pulam (a subida perde `2·sobe/L` por tick) e quicam no chão (subida dividida por −1,5; chão plano na altura dos pés, D62), num laço de até `L` ticks sem alocação. Alpha 254·(1 − (a + 1)/L). Rastro: três cópias, a cópia i onde a faísca estava i ticks antes (nos pés antes do primeiro tick), com 1, 2/3 e 1/3 do alpha e 1, 5/6 e 2/3 da escala. Quadro 0 da ação 0 do sprite, na cor `SparkColor`.
  - Ritmos (passo e alpha do anel, faixas dos sorteios, rastro, quique) são constantes no código, com a fonte no comentário (como D52). Lotes: o do anel e o das faíscas (4 × 3 quadros). `UsesHitsOf` falso, `HitTick` −1. Entradas `texture/effect/_authored/hit_spark/0.proc` e `180.proc` (SPEC-0014).
- **Duração em segundos** (D53): `Layout` obtém o `ProcedureTickSeconds` por um acesso `internal` do `EffectLayoutBuilder`, alimentado pelo `EffectMaterials` do runtime; nada estático.
- **Ritmos fixos de `fall_per_hit`** (D53, constantes no código): divisor 70 do crescimento do anel, rampa de alpha do anel, alpha 254 da flecha e rumo, inclinação e frenagem das faíscas.
- **Família `arc_per_hit`** (D58): com `n` = ticks desde o lançamento + 1 e `L` = `FlightTicks`, em unidades RO (convertidas por `RoUnitsPerCell`): ao longo da linha, `n·dist/L − (BackRo·n − (2·BackRo/L)·n(n+1)/2)`; afastamento `a(n) = BowRo·n + (−2·BowRo/L)·n(n−1)/2`; o objeto `k` (de 1 a golpes) abre no ângulo `k·passo + base`, com passo por número de golpes 1→1°, 2→180°, 3→90°, 4→60°, 5→45°, 6→30°, 7→25° e base 0° com um golpe, −90° com mais; lateral (à direita do rumo) `a·sin`, altura `RiseRo − a·cos`, mais o desnível até o alvo na proporção do caminho andado. Rastro: o passo `i` (0 = o objeto) mostra a posição de `n − i` (só se ≥ 1), com alfa `α·(1 − i/TrailCount)` e escala `Scale·(1 − i/(2·TrailCount))`; some junto com o objeto, no tick `L`. Passos de ângulo constantes no código; `MaxObjects` acima de 7 é problema de `Layout` (placeholder). O objeto e o rastro aparecem para `n` de 1 a `L` e somem no tick do `HitTick`. O desnível entra na proporção `percurso/dist`; com `dist` ≈ 0 o rumo é +z e não há desnível.
- **Ritmos fixos da família `rising_bands`** (constantes no código, com a fonte no comentário, não campos; D52): crescimento até a idade 90; alpha da faixa +5 por tick por 16 ticks e −2 por tick a partir de `FadeAge`; fase da onda 34° por segmento; alpha do brilho +15 e −3, giro −5° por tick e o tempo do clarão.
- Nome desconhecido, parâmetros nulos ou de outra família, layout acima do limite → placeholder e um aviso por key (como hoje). Nenhum procedural acessa Unity fora do `EffectDrawSpan`.
- **`UsesHits` no índice** (D47): o passo de índice grava `EffectCatalogIndex.UsesHits[i]` = procedural cuja família diz `UsesHits` **para aquele asset** (revisão 2026-12-10, D59: `IEffectProcedure.UsesHits` vira `bool UsesHitsOf(EffectAsset asset)`; `projectile` responde `HitOnArrival`, as outras famílias o valor fixo de hoje), ou parte por dados com `Duplicate = -1` (D46); a versão de regras do índice sobe; `EffectSystem.UsesHits(path)` responde sem carregar o asset, para a SPEC-0015 iniciar uma vez por resultado.
- **Família `layered_parts`** (SPEC-0014 FR-10, D33 dela): `LayeredPartsParams` com `int LengthTicks` e uma lista de partes. Cada parte tem um tipo, uma textura ou sprite, o tick de nascimento, a vida, a envoltória de alpha (subida, patamar, descida) e os campos do seu tipo: `Billboard` (quadrado voltado à câmera, deslocamento e meia largura que muda com a idade; com `SpriteName`, um quadro de sprite no lugar do quadrado, a ação 0 trocando de quadro a cada `FrameMs` desde o nascimento: os anjos da Bênção, 42, SPEC-0014), `Streaks` (riscos nascidos ao longo de um intervalo, com ângulo, tamanho e distância sorteados em faixas e velocidade radial), `GroundRing` (anel deitado, raio por idade e largura), `Dome` (esfera de linhas e colunas, raio por idade e giro por tick) `Particles` (sprite, quantidade e movimento; no máximo uma por entrada, quadro por `FrameMs` como no billboard de sprite; sem `SpriteName`, quadrados de `Texture` voltados à câmera, de meia largura `Scale` em unidades RO, num lote de textura: a areia do Chutar Areia, 310, `first.rs` `SPRINKLE_SAND`) e `GroundDecal` (quadrado texturizado deitado no chão: meia largura, giro por tick e cor por idade; SPEC-0014, lock-on e marcador de célula). Toda parte pode pulsar o alpha por `PulseTicks` (|sen(180° × idade / PulseTicks)|, as faíscas da Bênção). As partes de textura têm um lote cada, na ordem da lista; as de sprite vêm depois, na ordem da lista, cada uma com suas páginas. Uma entrada por id; os valores vêm de `prims/first.rs` (a Bênção, de `effects.rs` `BLESSING_*`), com a fonte em `Doubtful`. Não usa golpes (`UsesHits` falso).

### 4.15 Tremor de câmera: impulso do Cinemachine (`EffectShakeData`, `ShakePart`)

Atende FR-14. Nenhum código próprio move a câmera: o tremor é um evento de impulso do Cinemachine, ouvido pela `CinemachineCamera` do jogo (PLAN-0009 §4.7).

```csharp
[Serializable] public struct EffectShakeData { public float DelayMs, DurationMs; }   // da linha `func <id> quake <atraso> <duração>`, como no arquivo
internal sealed class ShakePart : IEffectPart { }                                    // Kind Shake: comprimento = atraso + duração; não desenha
```

- Quando a idade da instância passa do atraso, `ShakePart` pede um evento a `CinemachineImpulseManager.Instance.NewImpulseEvent()` (reaproveitado pelo pool do Cinemachine), preenche envelope (`SustainTime` = duração dividida pela velocidade, sem ataque nem decaimento), `SignalSource` = `EffectSettings.ShakeSignal`, canal `ShakeChannel`, sem atenuação por distância, e chama `AddImpulseEvent`. `CinemachineImpulseDefinition.CreateAndReturnEvent` não é usado porque aloca uma fonte de sinal por chamada (FR-9).
- `Stop`/`StopAll` antes do atraso: o evento nem é criado. Durante o tremor: `Cancel(agora, true)`. A parte solta a referência quando a janela acaba, para não cancelar um evento reaproveitado.
- **Força (D55):** não há ganho nosso. Ela está nas amplitudes do `NoiseSettings` (pico de cerca de 0,1 unidade Unity, que é ~1,0 unidade RO) e no `Gain` do `CinemachineImpulseListener`. Tremor curto e longo têm a mesma amplitude; só a duração muda.
- **Não somar além do maior** (FR-14): o `CinemachineImpulseListener` usa `SignalCombinationMode = UseLargest`.
- **A câmera volta exatamente ao lugar:** o impulso é uma correção do estado da câmera aplicada pelo pipeline do Cinemachine; o `RoCamera` e o alvo não mudam.
- O sinal tem só posição, sem rotação: o setor de direção dos sprites (`RoCamera.Sector`) vem da rotação da câmera de saída e não pode oscilar com o tremor.
- O asset Shake é criado pelo importador da SPEC-0014 (`RoEffectRowKind.Quake`, key `_imported/<id>/<n>.shake`) e tocado pela tabela de efeitos dela como qualquer parte.

### 4.16 Chamada pela SPEC-0015 (FR-16 dela)

Atende FR-13. Nada aqui é código da SPEC-0015; é o contrato que ela usa.

- Para cada parte de efeito: `EffectSystem.Play(chave, new EffectContext(âncora, outra, golpes), loop)`, com âncora `EffectEnd.Entity(id do alvo)` (ou `EffectEnd.Cell(map, x, y)`; o conjurador nos papéis "no conjurador") e outra `EffectEnd.Entity(id da outra ponta)`; `EffectSystem.Entities` é o `PresenterEffectEntities` definido pelo `WorldBootstrap`.
- `EffectSystem.UsesHits(chave)` true → iniciar uma vez por resultado com `hits` do pacote (não uma vez por golpe); `EffectSystem.TryGetHitTime(handle, i, out s)` dá o momento de chegada do objeto `i` para alinhar o número de dano.
- Os carriers do `SkillEffectPlayer` continuam válidos para STR, quad, cylinder e sprite (o `PlayOn(Transform)` não muda); para partes por dados e procedurais o contexto substitui o carrier de trajeto.

## 5. Threads e ciclo de vida

Atende FR-6, FR-9 (e FR-13, FR-14 na revisão de 2026-12-07: pontas resolvidas no `Tick` antes das partes; `EffectSystemDriver` define `View` a partir de `EffectSystem.Camera` (nova propriedade estática, preenchida por `World.View` com a mesma câmera de `UnitSystem.Camera`; `Uninarok.Effects` não referencia `Uninarok.Units`) antes do tick; tudo na thread principal).

- Importação e checagem: thread principal, síncrona, dentro de `RoBatch` (PLAN-0002 §4.10); texturas antes do STR que precisa delas (sob demanda); o índice por último.
- Tempo de execução: somente thread principal. `EffectSystemDriver` (`[DefaultExecutionOrder(950)]`, oculto, criado no primeiro play) chama `Tick` em `LateUpdate`, depois que as unidades são posicionadas (900) e antes do `SpriteSystem` (1000). As conclusões do Addressables chegam na thread principal; uma instância que espera seu asset está ativa e não desenha nada até ser carregada.
- Os estáticos do `EffectSystem` são reiniciados com `[AutoStaticsCleanup]` (PLAN-0007 D12); os objetos de pool vivem sob uma única raiz oculta `DontDestroyOnLoad`; `StopAll` devolve tudo ao pool; o `Release` do catálogo libera os assets carregados.
- Uma unidade seguida que é destruída: a instância mantém sua última posição e termina normalmente (as em loop são paradas pelas dev tools ou por `StopAll`).
- Preview: runtime próprio; descartado (pools e materiais destruídos) quando a janela fecha ou o domínio recarrega.

## 6. Plano de testes

Atende FR-1 a FR-11. NUnit EditMode, salvo quando marcado PlayMode. `NeedsData` = precisa da pasta de dados de trabalho (arquivos do cliente); o resto constrói os dados em código.

| Classe de teste | FR | Verificações | Dados |
|---|---|---|---|
| `RoStrReaderTests` | 2, 10 | os 10 arquivos de referência: versão, fps, contagem de quadros, contagem de camadas lidas por `RoStrReader` (GRF) iguais ao registro de T0.1, mantidas como constantes no teste (sem parse de bytes brutos no importador nem em seu teste: os arquivos RO são lidos apenas pelo GRF); contagens de keys e de texturas por camada iguais ao registro de T0.1; entrada truncada, lixo e de versão errada retornam false com a issue certa, nunca lançam exceção | NeedsData |
| `RoStrCompilerTests` | 2 | o achatamento mantém todo campo e ordem das keys, incluindo o blend de origem e de destino de cada key (uma camada sintética com dois blends mantém ambos); faixas de textura; reflexão: `EffectAsset` não tem campo de atraso inicial, duplicata, wav/som ou anexo no nível do asset, enquanto `KeyData.Delay` (o atraso de animação por key do arquivo) está presente e permitido | — |
| `RoEffectTextureLookupTests` | 2, 10 | a pasta própria vence; a raiz é achada quando ausente da pasta própria; nenhuma → placeholder, um aviso que o nomeia (pasta de origem temporária); um nome com extensão resolve só para esse arquivo; um nome simples com `.tga` e `.bmp` retorna o `.tga`; a ordem de pastas vence a preferência de extensão; `pok1.tga` e `pok1.bmp` convertem em duas texturas sem aviso `OutputCollision`; `jong_mini.str` e `new_splash.str` resolvem todas as suas texturas | ambos |
| `RoEffectColorKeyTests` | 2, 10 | rosa removido pela key; preto removido pela key; `None` mantém os pixels; tolerâncias; sobrescritas vencem os padrões; regras lidas do JSON; key escrita no userData | — |
| `RoStrConverterTests` | 2, 10 | STR sintético → um asset no seu caminho do §3; textura compartilhada convertida uma vez para dois STRs; segunda execução `Skipped`; execução forçada mantém os GUIDs; textura alterada reconverte seu STR; versão corrompida / não suportada → uma issue, nenhuma saída | — |
| `EffectSamplerTests` | 3, 10 | só base mantida; base + delta morfam; delta não adjacente → mantida; oculta antes da primeira key e depois da última; anitype 0–4 (0 mantém o aniframe da base; 2 a 4 usam o delay da key base), 5 e 6 mantêm; duração e último quadro; unidades de ângulo; cor / 255; seek igual à reprodução contínua | — |
| `EffectSamplerReferenceTests` | 3, 10 | os 10 arquivos de referência no primeiro quadro, em um do meio e no último: cantos, cor, ângulo, quadro de textura, blend iguais a valores calculados a partir das keys do arquivo (oráculo: a interpolação do GRF se T0.1 a validar, senão as fórmulas do str-reference aplicadas a `RoStr`), tolerância 1e-3; duração = quadros / fps | NeedsData |
| `EffectPathTests` | 5, 10 | caixa, barras, `data\`, separadores iniciais, formas relativas chegam a uma só key; desconhecida → false; tabela de normalização fixada | — |
| `EffectPathAgreementTests` (em `Uninarok.RoImport.Tests`, `Assets/Tests/EditMode/RoImport/Effects/`) | 5, 10 | no conjunto de amostras fixado, `EffectPath.TryNormalize` e `RoPath.TryParse(…).Canonical` dão a mesma string (D21) | — |
| `EffectCatalogIndexTests` | 5, 10 | uma entrada por asset; key duplicada → um aviso, a primeira vence; o índice guarda apenas keys e refs; `SourceMissing` definido quando a origem sumiu; keys da lista obrigatória presentes | ambos |
| `RoEffectDataCheckTests` | 1, 5, 10 | contagens por tipo em uma pasta temporária; cada arquivo ausente uma vez; duas execuções dão texto igual; hashes das pastas inalterados após uma execução; apagar um STR o lista; uma textura autoral nomeada por um caminho de origem completo (`texture/effect/pok1.tga`) está presente quando existe na origem e ausente quando não (D35) | — |
| `EffectBlendTests` | 3 | a tabela de códigos fixada; código desconhecido → padrão e um aviso; os códigos 7, 8 e 11 leem o alfa de destino como a constante 1, de modo que o par 5>7 é SrcAlpha / One (D33) | — |
| `EffectPlayTests` (PlayMode) | 3, 4, 6 | posicionamento em ponto e em célula; `PlayOn` segue um transform em movimento; o disparo único não deixa nada ativo após sua duração (±1 quadro); parar um em loop o encerra de imediato; `StopAll` → 0 ativos; key desconhecida → placeholder, um aviso; entrada procedural sem procedimento registrado → placeholder, um aviso; entrada de sprite toca pelo `SpriteCatalog` sem nova importação (contagem de assets inalterada) | — e NeedsData (sprite) |
| `AuthoredSamplerTests` | 4, 7 | valores do cylinder do warp em t 0, 0.25, 0.5, 0.75, 1: raios (× (1 − t)), altura (0 → máx em 0.5 → 0), alfa (quartos de fade, × 0.4), unidades a partir de células; a faixa de cylinder com `Sides` 20 tem 42 vértices com u = i / 20 e v 1 embaixo / 0 em cima; curvas nulas dão seus valores neutros; quad: deslocamento dentro da caixa inicial em t 0 e da caixa final em t 1, tamanho = `SizePixels` / `PixelsPerCell` células, rotação vinda da curva; mesma seed → amostra idêntica, o mesmo t em um ciclo posterior → o mesmo deslocamento (sorteado uma vez por execução), seeds diferentes diferem; sem alocação (`GC.GetAllocatedBytesForCurrentThread` em torno de 10.000 amostras) | — |
| `EffectSpeedPlayTests` (PlayMode) | 4, 6, 11 | a aceitação do FR-4 em um relógio único: uma entrada STR e uma entrada de cylinder autoral, disparo único na velocidade 2, cada uma termina na metade do tempo real da velocidade 1 (±1 quadro), e o índice de ciclo de uma em loop após o tempo real T na velocidade 2 é igual ao de 2T na velocidade 1; a imagem amostrada na velocidade 2 e tempo real T é igual à da velocidade 1 em 2T (quadro STR, raios do cylinder); a velocidade 0.5 dobra uma execução (o caso de velocidade do FR-11); `TimeScale` 0 congela `Age`; uma entrada de sprite na velocidade 2 avança seu `SpriteActor` duas vezes mais rápido | — e NeedsData (sprite) |
| `AuthoredAssetTests` (EditMode) | 4, 5, 7 | cada entrada autoral em `Data/Effects/Authored/`: o tipo é Quad, Cylinder ou Procedural (ou Model), `Length` > 0, índice de textura válido e sua entrada em `TextureNames` coincidindo com a textura convertida referenciada, códigos de blend na tabela `EffectBlend`, `Sides` do cylinder ≥ 3, curvas cobrem t 0..1, `Doubtful` lista todo valor da referência; as três keys do portal de warp presentes, os dois anéis em `ring_blue.tga`, o brilho em `pok1.tga` (não `pok1.bmp`) | — (NeedsData para a checagem da referência de textura) |
| `EffectOnUnitPlayTests` (PlayMode) | 6, 7 | uma entrada de portal de warp em um `UnitView` de poring andando (carregador do Entity Sandbox) permanece nele | NeedsData |
| `EffectAllocationTests` (PlayMode) | 9 | 300 instâncias (STR, sprite, cylinder autoral e quad de brilho misturados; 100 em transforms em movimento): 0 B de GC por quadro ao longo de 300 quadros, `ProfilerRecorder` "GC.Alloc" sobre o quadro inteiro menos uma linha de base sem efeitos, e em torno de `EffectRuntime.Tick` sozinho; 1.000 start/stop em loop após o warm-up: 0 B; tempo de quadro registrado | NeedsData |
| `EffectCommandParseTests` (World EditMode) | 8 | `/effect a b.str 10 20 loop`, `/effect "x y.str"`, `/effect p loop`, `/effect stop` e `/effect STOP` → `Stop`, `/effect "stop"` → um caminho, `/effect stop loop` → um caminho `stop` em loop (não `Stop`), números inválidos | — |
| `EffectDevStopPlayTests` (PlayMode, development) | 8 | dois efeitos em loop iniciados pelos comandos de dev, depois `/effect stop`: 0 ativos e a fonte da lista de debug (`FillDebug`) vazia | — |
| `RoEffectFolderImportTests` | 2 | as texturas nomeadas por entradas autorais convertem com entradas de ledger e uma nova execução as pula; um nome simples é encontrado na raiz de efeitos; um nome não encontrado em lugar nenhum dá um aviso `TextureMissing` | — |
| `EffectPreviewStageTests` | 3, 11 | um STR carrega por GUID e toca no stage (`ActiveCount` 1); um efeito de sprite (`05vallentine.act`, `fireball.act`) toca com seu sprite real, sem aviso e com uma renderização que não é chapada (D34); o quadro 32 de `hasty_fire_in_the_hole_7x7.str` renderizado no alvo próprio da janela não tem quads quase brancos (D33); o quadro 59 de `angelus.str` mostra só o sino, sem fundo removido pela key (D37) | NeedsData |
| `EffectPreviewWindowLogicTests`, `EffectPreviewControllerTests` | 11 | filtro, lista plana e árvore, faixa virtual, limite do passo e passo de um quadro, limite da velocidade, último quadro de um disparo único e de um loop; a leitura `frame n / <frame count>` (n o quadro mostrado, base 0; um STR de 70 quadros termina em `frame 69 / 70`); play, pause, loop desligado; o filtro do portal de warp lista exatamente as três keys do warp entre os assets de efeito do projeto (D36) | NeedsData (filtro do warp) |
| `EffectInspectorModelTests`, `EffectInspectorReferenceTests` | 2, 11 | o modelo do inspector dos 10 assets de referência (camadas, keys, texturas, fps, quadros, segundos) é igual ao registro de T0.1; a key aplicada é lida do userData; as linhas de aviso são coletadas; as curvas do brilho são amostradas para o gráfico | NeedsData (referência) |
| `RoArchitectureTests` (estendido) | 2, 4 | novos asmdefs: tipos do GRF apenas em `Core/Formats/`, nenhum `BinaryReader` no código do importador (a checagem de cabeçalho usa `BitConverter` em 8 bytes, permitido como no PLAN-0007), `Uninarok.Effects` não referencia nenhum assembly de editor; nenhum tipo em `Uninarok.Effects` usa `UnityEngine.VFX`, `ParticleSystem` ou `ComputeShader` (FR-4: sem sistema de partículas, sem visual effect graph, sem compute) | — |

**Revisão 2026-12-07 (FR-12, FR-13, FR-14).** `NeedsRefs` = precisa da cópia local `Tools/refs/rustnarok-client` (fora do git).

| Classe de teste | FR | Verificações | Dados |
|---|---|---|---|
| `RoEffectRowParserTests` (RoImport) | 12 | toda linha `part`/`ring`/`spr`/`func quake` sintética: cada parâmetro de `KnownParameters` cai no seu campo com a unidade da referência; precedência por eixo e por dimensão (tabela fixada); `blendMode` 2/1/ausente; `fade` em `part` → `FadeOut` + duvidoso; `wav` preservado e não tratado como pendente; nome desconhecido e valor ilegível → `Unhandled` uma vez; `KeyFor` dá `texture/effect/_imported/<id>/<n>.<tipo>`; `KnownParameters` é igual à lista do effect-parameters.md (lido como texto do repositório) | — |
| `RoEffectRowRealDataTests` (RoImport) | 12 | parse do `effects.txt` real: toda linha `part`/`ring`/`spr`/`quake` lê sem erro, contagens por tipo registradas, **0 nomes fora da referência e 0 valores não tratados além de `wav` e de `shadowTexture=true` (exceção do FR-12)** (o que restar é listado na falha); os ids 1, 15, 93 têm as linhas esperadas | NeedsRefs |
| `RoEffectRowAssetsTests` (RoImport) | 12 | `Build` sobre fonte temporária: Kind, Path, Row, texturas resolvidas por `EffectTexture` (ausente → placeholder e um `TextureMissing`), `Length` de Shake = atraso + duração, `Doubtful` com a revisão; nada escrito em disco | — |
| `EffectRowSamplerTests` | 12, 13 | um teste por grupo da referência: posição (fixa, início/fim, `Rand` com um sorteio, ponta em torno do meio, suavizada), tamanho (X e Y independentes, `sizeDelta` por cópia, porcentagem de sprite), rotação (`rotate`/`toAngle`, `angleRand`, `rotateWithCamera`, `rotateToTarget` pela vista, órbita com voltas, fase e sentido), opacidade (`alphaMax` saturado, delta por cópia, quartos de fade, `sparkling`), mistura (códigos), número de cópias (`duplicate`, `-1`, intervalo), tempos (`delayStart`, `durationRand`, `repeat`, `repeatDelay` negativo, `delayLate` só no reinício); trajeto `toSrc`/`fromSrc` com arco, recuo e `zOffset`; `circlePattern`; ring (animações 0 a 5, giro, inclinação, arco parcial e uv); spr (quadros por ms e por ticks, `drawn`, `stopAtEnd`); mesma semente → mesma amostra em qualquer ordem de chamada; sem alocação em 10.000 amostras | — |
| `EffectContextTests` | 13 | normalização (sem outra → âncora, golpes < 1 → 1, semente fixa vs D19); resolução de pontas: entidade presente segue, entidade que some mantém a última posição e fica perdida para sempre, transform destruído idem, célula e ponto fixos; posições ao nascer guardadas no tick do vínculo | — |
| `EffectRowPartPlayTests` (PlayMode) | 12, 13 | com um `IEffectEntities` de teste e uma unidade andando: cópia com `attachedEntity` segue, sem ele fica onde nasceu; trajeto captura as duas pontas ao nascer da cópia; `duplicate` 8 desenha 8 quads com seus intervalos; textura `fileList` troca; parte com sprite desenha as camadas do quadro (contagem de quads); fim no comprimento do sampler; `Stop` limpa | — e NeedsData (sprite) |
| `EffectProcedureTests` | 13 | por família, com moldura montada em código: `projectile` sai de `OtherBirth` e chega em `AnchorBirth` no tick 20 + voo, gira pelo rumo menos o giro da vista, um objeto por tick de lançamento; `fall_per_hit` desenha uma flecha por golpe (1 e 5 golpes), acompanha `AnchorNow`, `HitTime` dos golpes 0 a 4, anel ao pousar, faíscas; `rising_bands` (312, 320): número de segmentos e brilhos por tick, alpha em forma fechada igual à simulação por tick da referência reescrita no teste, um lote por textura usada (2 no 312, 3 no 320); `Write` duas vezes com a mesma moldura escreve o mesmo; sem alocação | — |
| `ProcedureAssetTests` | 13 | as quatro entradas `.proc`: família registrada, `Params` do tipo da família, texturas nomeadas presentes e convertidas, `Doubtful` lista os valores da referência; `UsesHits` no índice para `fire_bolt.proc` | NeedsData |
| `EffectShakeTests` (PlayMode) | 14 | nenhum evento antes do atraso e um depois, com a duração do dado (velocidade 1 e 2); `Stop` antes do atraso → nenhum evento; durante → cancelado; sem alocação após o aquecimento | — |
| `RoCameraShakeTests` (PlayMode, CameraRig) | 14 | o rig tem o listener em `UseLargest`; um impulso desloca a câmera de saída sem girá-la; dois sobrepostos não passam da amplitude de um; depois do fim a pose é a de antes | — |
| `EffectCommandParseTests` (estendido) | 13 | `on=self`, `on=123`, `other=45,60`, `hits=5`, ordem livre, repetida e desconhecida → erro, `hits` fora de 1..999 → erro, caminho com espaços e opções, caminho terminado em `/` | — |
| `EffectAllocationTests` (estendido) | 9, 13 | a mistura do FR-9 com 50 partes por dados (cópias e sprite), 30 procedurais (as quatro entradas) com pontas entidade em movimento e 10 tremores: 0 B por frame; 1.000 início e parada com contexto após o aquecimento: 0 B | NeedsData |
| `EffectMeshWriterTests` e `EffectBlendTests` (ajustados) | 9, 12 | vértice de 36 bytes com pivô em `TEXCOORD1`; STR e autorais escrevem pivô 0 (imagem igual, `EffectPreviewStageTests` do quadro 32 e do angelus continuam passando); lotes; chave de material com ZTest e fila | — |
| `RoStrCompilerTests` (ajustado) | 2, 12 | o teste de reflexão continua proibindo atraso inicial, duplicata, wav e anexo **no nível do `EffectAsset`** e permite `Row` aninhado (D42) | — |

**Checagens manuais da revisão (dono):** no preview, os 8 clarões do hit (pasta `_imported/1/`), a Soul Strike (`_imported/15/`, saindo do conjurador) e a bola do Jupitel (`_imported/93/`, com as duas entidades) (FR-12; depois que o importador da SPEC-0014 gerou os assets); Fire Ball (24) voando de uma entidade à outra, Fire Bolt (31) com 5 golpes acompanhando o alvo que anda, uma parte com `attachedEntity` seguindo e uma sem ele parada, cura 312 e 320 com suas faixas, no preview e com `/effect … on= other= hits=` num build de desenvolvimento (FR-13); Meteor Storm (`_imported/92/`) tremendo no tempo do dado e a câmera voltando ao lugar (FR-14); build de release sem as opções de dev (FR-13).

**Tarefas test-first:** `EffectSampler`, `AuthoredSampler` e `EffectRandom`, `EffectPath`, `RoEffectKeyRules`/color key, `RoEffectTextureLookup` (extensão e preferência por `.tga`), `RoStrCompiler`, `RoEffectDataCheck`, `EffectCommand.TryParse` (com `stop`); na revisão de 2026-12-07: `RoEffectRowParser`, `EffectRowSampler`, a resolução de pontas do `EffectContext`, cada família de procedural (`EffectProcedureTests`), `EffectShake`, e a extensão de `EffectCommand.TryParse`.

**Spikes (antes das tarefas que eles condicionam):** T0.1 mapeamento do GRF e checagem de interpolação contra a regra da referência (§4.1, §4.2); T0.2 levantamento de color key (§4.3); T0.3 ordem das submalhas STR e seu custo contra o fallback por camada (D4), sua carga FR-9 incluindo cylinders e quads autorais. Nenhum outro spike: os tipos autorais usam apenas a malha, o shader e os materiais que T0.3 já exercita (os spikes anteriores de VFX Graph T0.4 e T0.5 são retirados junto com o VFX Graph).

**Checagens manuais (evidência, dono):** a aceitação da janela de preview do FR-11 passo a passo em uma entrada de portal de warp e nos 10 arquivos de referência (confirmada visualmente pelo dono, na janela de preview ou no jogo); escala, orientação e blend desses arquivos (FR-3); uma entrada STR e uma entrada de warp na velocidade 1 e 2 no preview, um ciclo reduzido à metade para ambas (FR-4); o visual das três entradas do portal de warp (anéis encolhendo e subindo, brilho se movendo e esmaecendo, azul aditivo) confirmado visualmente pelo dono (FR-7); toda entrada da lista obrigatória sem textura ausente (§5 da spec); `/effect` nas células de warp de prontera em um build de desenvolvimento (confirmado visualmente pelo dono no jogo, FR-7); a lista F11 e `/effect stop` (FR-8); captura do Profiler da carga do FR-9; o relatório do FR-1 salvo.

## 7. Migração e compatibilidade

Atende FR-2, FR-4, FR-5, FR-7.

- Sem mudança de pacote: `Packages/manifest.json` e `packages-lock.json` permanecem como estão; sem mudança nos assets URP (`PC_RPAsset`, `Mobile_RPAsset`) nem nas configurações do projeto.
- Novos: `RoJobKind.Effect`, `EffectSprites`, `EffectIndex`; `RoIssueCode.UnsupportedStrVersion`, `EffectKeyDuplicate`, `EffectKeyPathMismatch`, `EffectBlendUnknown`; ledgers `effect.json`, `effecttexture.json`; caminho reservado `Art/Imported/effect/`; grupo Addressables `effects`.
- `RoColorKey.Apply(RoImage)` mantém seu comportamento (texturas de mundo inalteradas); a nova sobrecarga é usada apenas por texturas de efeito. `RoTextureConverter` mantém sua versão de regras; sua expansão de pastas (`Handles`) exclui `texture/effect/**`, de modo que `Convert All Textures` não converte mais texturas de efeito como texturas de mundo (D7). Não existe saída anterior ali (`Art/Imported/texture/effect/` está ausente hoje), então nada é migrado.
- `SpriteCatalog`, `SpriteActor`, `UnitView` e as cenas de mapa não mudam; as unidades de job 45 continuam sem desenhar nada (SPEC-0009 FR-2).
- As saídas são commitadas e puxadas, não regeneradas (PLAN-0002 D4); `Art/Imported/**/*.asset` e PNG estão sob as regras de LFS existentes.
- O SPEC-0014 referencia entradas por key por meio de `EffectCatalog.TryResolve`; o SPEC-0015 as toca por `EffectRuntime`/`EffectSystem`. Nada aqui pressupõe o design deles.
- **Revisão 2026-12-07 (FR-12, FR-13, FR-14):**
  - `EffectKind` cresce só no fim (`Part` 6, `Ring` 7, `Spr` 8, `Shake` 9): os assets STR, autorais, de sprite e de modelo existentes não mudam nem são reimportados. `EffectAsset.Row`/`Shake` e `AuthoredData.Params` são nulos neles.
  - **Quebra de contrato interno:** `IEffectProcedure` e `EffectQuadSpan` são substituídos (§4.14); não havia implementação, só o ramo Procedural de `AuthoredPart`, que é reescrito.
  - `EffectVertex` passa de 24 para 36 bytes e o shader lê `TEXCOORD1`; malhas são dinâmicas e nada serializado guarda o formato, então nenhum asset muda. `ZTest [_ZTest]` com padrão `LEqual` deixa os materiais existentes como estão (eles são criados em runtime por `EffectMaterials`).
  - `EffectCatalogIndex.UsesHits`: o `RoEffectCatalogIndexConverter` sobe sua versão de regras e reescreve `_index.asset` uma vez; um índice antigo responde false.
  - `RoCameraRig` e seu prefab ganham o `CinemachineImpulseListener`: sem impulso, nenhuma mudança de comportamento.
  - `EffectSystem.Play/PlayOn/PlayAtCell` e `EffectRuntime.Play/PlayOn/PlayAtCell` mantêm assinatura e comportamento; o `SkillEffectPlayer` da SPEC-0015 continua compilando e funcionando sem mudança.
  - `docs/devtools-commands.md`: a linha `/effect … on= other= hits=` passa de planned a implemented no commit do comando.

## 8. Decisões

| # | Decisão | Alternativas rejeitadas |
|---|---|---|
| D1 | STR lido pelo adaptador `StrFormat` do GRF; a versão vem do próprio `StrHeader` do GRF (D24 substitui a checagem anterior de cabeçalho de 8 bytes) | Parser de STR próprio (PLAN-0002 §1 o proíbe; o GRF já tem o formato) |
| D2 | Um `EffectAsset` por STR com arrays brutos planos; conversões apenas na amostragem | Quads pré-calculados por quadro (grandes, escondem os valores do arquivo das contagens do FR-2 e do inspector); `AnimationClip`s do Unity (mesmos motivos do PLAN-0007 D3) |
| D3 | STR: uma malha dinâmica por instância, submalha por camada, billboard no shader, materiais compartilhados por (textura, blend, facing), material trocado quando a key de uma camada muda o blend | Um `MeshRenderer` por camada (milhares de renderers e envios com 300 efeitos); uma malha grande por material para todos os efeitos (perde a ordenação por distância entre efeitos e a ordem de camadas dentro de um); `Graphics.RenderMesh` por camada (sem ordem confiável entre desenhos de um efeito); sistema de partículas ou VFX Graph (excluídos pela spec, D15) |
| D4 | Ordem de camadas pela ordem das submalhas; T0.3 confere a ordem e mede o custo deste e do fallback sob a carga do FR-9 | Renderers filhos por camada com `sortingOrder` dentro de um `SortingGroup` por instância: evitado por ser caro (dono), mantido como fallback **somente** se T0.3 mostrar que a ordem de submalhas falha e medir o fallback dentro do FR-9; se não couber, a opção seguinte é um passe de render URP desenhando as camadas de uma instância em ordem a partir de um único command buffer (registrado em §8 antes do uso) |
| D5 | Tipos autorais (quad, cylinder, procedural) são `EffectAsset`s com `AuthoredData`: valores e `AnimationCurve`s ao longo do ciclo, amostrados por um `AuthoredSampler` puro e desenhados por `AuthoredPart`, irmã de `StrPart` sobre o mesmo writer de malha, shader, materiais, pools e relógio (decisão do dono 2026-11-24, spec FR-4) | Assets de VFX Graph (decisão do dono 2026-11-24: compute shaders são um risco em mobile; a spec agora o exclui); sistemas de partículas Shuriken (excluídos pelo FR-4; partículas de CPU para o que são alguns quads e um tubo); os modos de animação numerados do cylinder da referência como código (os valores não seriam dados, e cada visual novo precisaria de um modo; as curvas cobrem os modos); uma família de renderers separada para tipos autorais (um segundo pool, cache de materiais e caminho de alocação para verificar no FR-9) |
| D6 | Color key por textura (padrões por formato mais sobrescritas) em `effect-textures.json`, aplicada na importação, key guardada no userData | Descartar o preto no shader para toda camada, como faz a referência (remove pixels pretos intencionais de camadas com alpha blend, e a spec põe a key nas regras de importação); key por blend como primeira forma (uma textura serve camadas com blends diferentes); mantida como a opção `ByBlend` se T0.2 mostrar que a regra segue o blend |
| D7 | Texturas de efeito em categoria e pasta de saída próprias, extensão mantida no nome de saída; `RoTextureConverter` deixa de tratar `texture/effect/**`. A spec (FR-2, §6) define esta regra para texturas de efeito: `.tga` e `.bmp` de um mesmo nome são duas texturas; esta é a regra da spec para esta categoria, não um desvio que precise de confirmação; a regra de textura de mundo do SPEC-0002 (uma textura por nome, `.bmp` preferido, PLAN-0002 D19) permanece como está para texturas de mundo | Pelo conversor de texturas de mundo (uma regra para dois usos; a preferência por `.bmp` fundiria `pok1.tga` em `pok1.bmp` e avisaria, contra o FR-2 e o FR-7); uma flag de uso no conversor de mundo (duas regras de key sob um ledger) |
| D8 | Um só `EffectCatalog`/`EffectRuntime` para jogo e preview, fonte de assets trocada (Addressables / AssetDatabase) | Um player só para preview (o FR-11 exige o mesmo player) |
| D9 | Key do catálogo = caminho completo canônico, as buscas também tentam as formas relativas do cliente por uma lista de prefixos | Keys relativas apenas a `texture/effect/` (sprites e modelos precisariam de outro espaço); várias keys por asset (duplicatas no índice) |
| D10 | Entradas de sprite de efeito geradas como pequenos assets que referenciam o sprite por nome | Buscar nomes de sprite diretamente ao tocar (dois caminhos de busca, sem entrada no inspector, sem key uniforme) |
| D11 | Portal de warp = três entradas autorais (dois `.cylinder` em `ring_blue.tga`, um `.quad` em `pok1.tga`), valores da linha `EF_WARPZONE2` da referência, cada uma tocada sozinha, em loop | Compô-las em um só efeito (trabalho do SPEC-0014); uma entrada com as três partes (o FR-7 verifica cada parte por seu próprio caminho); um warp procedural (a referência desenha cylinders simples e um quad, que os tipos de dados cobrem) |
| D12 | Dev tools em `Uninarok.World.Dev` (guard em nível de assembly); efeitos carregados apenas por elas | Um novo assembly `Uninarok.Effects.Dev` (mais um asmdef para dois arquivos que precisam do mundo de qualquer jeito); carregar o catálogo no início do jogo (os builds de release carregariam o carregamento de efeitos sem uso) |
| D13 | A checagem de dados só lê; salvar seu relatório é uma ação explícita separada | Escrever o relatório a cada execução (a checagem não deve alterar nenhum arquivo) |
| D14 | **Velocidade de reprodução (FR-4)**: um multiplicador por instância em reprodução (`EffectRuntime.SetSpeed`, padrão 1), aplicado no relógio único do player (`Age += Δt × TimeScale × Speed`) para todo tipo, STR, autoral, sprite, modelo e placeholder igualmente; o controle de velocidade do preview o define; `TimeScale` continua sendo a pausa e a escala do runtime inteiro. Nenhum pacote novo | Um campo `PlaySpeed` no `EffectAsset` (um asset STR guardaria um valor que o arquivo não guarda, contra o FR-2; a velocidade por uso é dado do SPEC-0014/0015 de qualquer forma); velocidade por tipo (escala da taxa de quadros do STR, escala da duração autoral: duas regras para manter iguais); escalar `Time.timeScale` (global, desacelera também unidades e UI) |
| D15 | **STR no nosso próprio player** (D2, D3): um STR são quads texturizados com keyframes e blend por keyframe, exatamente o que uma malha dinâmica com submalhas por camada desenha; o player próprio também é o que os tipos autorais usam (D5), de modo que um caminho é colocado em pool, medido e testado | Um sistema de partículas ou VFX Graph (excluído pela spec, FR-4); STR assado em animações de prefab (`AnimationClip`s, motivos do PLAN-0007 D3) |
| D16 | Busca de textura de efeito: um nome com extensão resolve exatamente para esse arquivo; um nome simples prefere `.tga` a `.bmp`; a ordem de pastas (pasta própria, depois raiz) vem antes da preferência de extensão | Preferência de extensão antes da ordem de pastas (um `.tga` da raiz venceria o `.bmp` próprio do STR, contra a ordem pasta-própria-primeiro do FR-2); `.bmp` primeiro (a regra de mundo do SPEC-0002; a spec afirma `.tga` para efeitos) |
| D17 | A interpolação de keyframes segue a regra derivada do roBrowserLegacy (referência, aceita pelo dono em 2026-11-24); T0.1 a comparou com a interpolação própria do GRF no conjunto de referência; o dono decidiu as diferenças em 2026-11-25 (T10.2): O1 as fórmulas do §6 sobre `RoStr` são o oráculo, O2 duração contagem de quadros / fps e último quadro contagem de quadros − 1, O3 o anitype 0 mantém o aniframe da base, O4 os anitypes 2 a 4 usam o delay da key base, O5 os anitypes 5 e 6 mantêm o aniframe da base com um aviso por efeito | A interpolação do GRF como regra (sua semântica não está confirmada e o dono aceitou a regra da referência); uma regra inventada por nós (sem fonte) |
| D18 | *Retirada em 2026-11-24*: o fallback de dispositivo sem compute é irrelevante, já que nenhum efeito usa compute shaders | — |
| D19 | Os valores aleatórios das entradas autorais (as caixas inicial e final do brilho) vêm de um hash sem estado apenas da seed da instância, `EffectRandom.Range(seed, channel, …)`, com seed vinda do handle da instância e da key, de modo que são sorteados **uma vez por execução** (quando a instância começa): os ciclos em loop repetem o mesmo caminho, e qualquer `Age` dá uma imagem exata (seek do preview, passo para trás, testes determinísticos) (decisão do dono 2026-11-24) | `UnityEngine.Random` (estado global: um seek ou passo para trás dá outra imagem, testes não reproduzíveis); um novo sorteio por ciclo (hash de seed e índice do ciclo; o dono escolheu um sorteio por execução); valores fixos (a referência sorteia) |
| D20 | Tipo procedural = um `IEffectProcedure` C# registrado por nome em `EffectProcedures`, escrevendo quads pelo mesmo writer a partir dos dados da entrada; o registro está vazio nesta spec (a lista obrigatória não precisa de nenhum), de modo que as entradas procedurais tocam o placeholder com um aviso (FR-4) | Procedimentos como scripts de dados (um interpretador para um punhado de efeitos); construir procedimentos agora para efeitos fora da lista obrigatória (FR-4: só onde a lista obrigatória precisa de um); um renderer separado por procedimento (quebra o pool único e o caminho do FR-9) |
| D21 | `EffectPath` faz sua própria normalização leve de runtime (barras, trim, separadores iniciais, minúsculas, prefixos conhecidos como `data/`), keys relativas à pasta para a qual os arquivos de efeito são extraídos; `RoPath` continua sendo normalização de tempo de importação (editor); um teste afirma que ambos concordam em um conjunto de amostras (decisão do dono 2026-11-24, FR-5) | `Uninarok.Effects` referenciando `RoPath` (código de editor em um assembly de runtime, contra o §3); mover `RoPath` para um assembly de runtime compartilhado (altera o layout de assemblies do PLAN-0002 por causa de um auxiliar de busca) |
| D22 | Os quads STR desenham com o uv guardado nas keys do STR (decisão do dono 2026-11-24, R5 resolvido; FR-2, FR-3) | uv de retângulo inteiro como a referência desenha (ignora o que o arquivo guarda); uma configuração alternando entre os dois (um segundo caminho para testar, sem uso) |
| D23 | `EffectSampler.Sample` recebe `EffectSettings` como parâmetro (como `AuthoredSampler`), de modo que as unidades de ângulo por volta continuam sendo dados (T2.2: a assinatura do §4.2 não tinha como alcançar `AngleUnitsPerTurn`; FR-3) | Um 1024 fixo no sampler (o valor deixaria de ser dado); uma referência estática ao asset de settings (estado global oculto, o sampler deixaria de ser puro) |
| D24 | **Versão do STR e código de issue somente pelo GRF (auditoria T3.1).** O que estava errado: D1 e str-reference §3, §9 checavam magic e versão lendo os primeiros 8 bytes, contra a regra do dono de que arquivos RO só são lidos pelo GRF; e o `TryRead` do §4.1 não dava código de issue, de modo que um chamador não distinguia `CorruptFile` de `UnsupportedStrVersion`. O que mudou: `TryReadVersion` e `TryRead` constroem o `StrHeader(new ByteReader(bytes, 0), new Str())` do GRF, que faz parse só do cabeçalho e rejeita um magic errado (`GrfException`); a versão é `MajorVersion \| MinorVersion << 8` (o GRF dá 148, minor 0, para `0x94`) e deve ser igual a `RoStrReader.SupportedVersion` (`0x94`) antes de `new Str(bytes)` ler o corpo. `TryRead` ganha uma sobrecarga com `out RoIssueCode code`; a forma do §4.1 permanece e delega. O reader também rejeita fps ≤ 0 e contagem de quadros negativa como `CorruptFile` (duração = quadros / fps adiante). A entrada de teste de versão errada é escrita pelo próprio GRF (`Header.SetVersion`, `Save`) por um auxiliar de teste interno em `Core/Formats`, de modo que nem o importador nem seu teste tocam bytes | Alterar ou checar bytes de cabeçalho à mão (proibido pelo dono); ler a versão de `Str.Header` após o parse completo (o GRF lê qualquer versão com o layout 0x94, então o corpo de outra versão poderia lançar exceção ou ler lixo antes da checagem); um GRF referenciado no assembly de teste (os tipos do GRF ficam em `Core/Formats`) |
| D25 | **A busca emite `TextureMissing` por si mesma (achado de T3.4).** A assinatura do §4.3 não tinha como reportar, então "`TextureMissing` uma vez por (textura, STR)" não podia vir da busca. `TryResolve` recebe o `RoReport` da execução (o padrão existente: `RoGndReader`, `RsmMeshBuilder`) e avisa com o STR como referrer; `RoReport` deduplica por (código, item), então o item é `<str>: <name>` e um segundo STR que peça o mesmo nome recebe seu próprio aviso. `EffectRoot` e `BareNamePreference` são propriedades estáticas, não campos (o analisador de campos estáticos do repositório, UAL0010/UAL0013) | O conversor emitindo o aviso a partir do retorno false (teria de reconstruir a deduplicação por (textura, STR) e a busca não poderia ser testada para isso isoladamente) |
| D26 | **Tipo de conjunto de keys e auxiliares das regras (T3.6/T3.7).** A sobrecarga do §4.3 recebia um `RoKeySet` que nenhuma seção definia. É um struct readonly (Key, PinkTolerance, BlackTolerance). `RoEffectKeyRules` ganha `KeySetFor(texture, sourceHadAlpha)` (a key de `For` mais as duas tolerâncias) e um `FromJson(string)` estático (nomes de key como string, para o arquivo continuar legível; lido com `JsonUtility` por um modelo privado, sem nova dependência). `Apply(image, keys)` casa rosa (255,0,255) e preto (0,0,0) cada um dentro da sua própria tolerância por canal e aplica a key independentemente de `SourceHadAlpha`, porque a seleção de regra (`For`) já a usava | Passar key e tolerâncias como três argumentos (o conversor e os testes repetiriam a trinca); Newtonsoft (uma nova dependência) |
| D27 | **O grupo Addressables de efeitos segue a convenção do Ensure (T4.2, decisão do orquestrador 2026-11-24).** O grupo `effects` guarda duas entradas de pasta. `Assets/Data/Effects` são dados autorais feitos à mão, portanto é uma pasta ours: o Ensure a cria e sua entrada existe logo após o Ensure. `Assets/Art/Imported/effect` é gerada pelo importador, portanto é ours=false como as pastas de sprite: o Ensure nunca a cria, e sua entrada aparece na primeira execução do Ensure depois que uma importação de efeitos escreveu a pasta (T3.11 e T4.4 a escrevem; todo importador de efeitos que escreve nela chama Ensure, como `RoCatalogEntryConverter` faz para o catálogo). | Criar `Art/Imported/effect` a partir do Ensure (o importador é dono das pastas geradas); uma regra de entrada `effects` separada fora de `Layout` (a convenção de sprites é a revisada e testada) |
| D28 | **Contrato do writer de malha (auditoria T5.3).** O que estava errado: (1) o §4.5 listava o vértice como "float3 position, float2 uv, `Color32`"; um struct nessa ordem não casa com um layout válido de `SetVertexBufferParams`, que exige a ordem de `VertexAttribute` dentro de um stream (evidência de T0.3); (2) índices de 16 bits impõem um limite rígido de 65.535 vértices em uma malha de instância (16.383 camadas STR, ou um cylinder de 32.766 lados) que nenhuma seção declarava, e um arquivo STR ou entrada autoral acima dele estouraria os índices em silêncio; (3) "um layout de índices estático por contagem de lados" implicava um cache de arrays de índices por contagem de lados (estado gerenciado e uma alocação por nova contagem) para o que é um laço curto no bind. O que mudou: `EffectVertex` é float3 position, `Color32`, float2 uv (offsets 0, 12, 16). `EffectMeshWriter` vincula um layout (`BeginLayout`, `AddQuads(n)`, `AddCylinder(sides)`, `EndLayout(bounds)`); um add acima do limite ou com sides < 3 faz `EndLayout` retornar false e deixa a malha vazia, e o chamador toca o placeholder. Os índices são escritos no bind por uma função pura da forma (quad: (0, 1, 2), (0, 2, 3) sobre cantos em ordem de perímetro; cylinder: vértice 2i embaixo, 2i + 1 em cima, lado i = (b_i, t_i, t_i+1), (b_i, t_i+1, b_i+1)), absolutos (sem `baseVertex`, que nem toda API gráfica tem), e somente quando o layout difere do vinculado; os descritores de submalha carregam `firstVertex` e `vertexCount` por si mesmos já que os bounds não são recalculados. Materiais: `SetMaterial` compara referências (`EffectMaterials` dá uma instância por chave, então uma mudança de referência é uma mudança de chave) e `Upload` chama `SetSharedMaterials` apenas quando um mudou | Um cache de arrays de índices por contagem de lados (estado gerenciado estático, alocação por nova contagem, sem ganho); `baseVertex` com layouts relativos compartilhados (suporte de plataforma); índices de 32 bits (o dobro de memória de índices para todo efeito, para servir arquivos que não existem nos dados) |
| D29 | **Contrato do ciclo de vida do runtime (auditoria T5.4).** O que estava errado: (1) o §2 passo 2 faz uma instância em espera começar "no carregamento do catálogo", mas `EffectCatalog.RequestAsset` não enfileira nenhum callback enquanto uma entrada está Loading, e um callback por execução alocaria um closure e poderia disparar depois de `Stop` em um slot já reutilizado por outra execução; (2) nenhuma regra dizia o que `default(EffectHandle)` significa, nem o que acontece quando todos os `capacity` slots estão tomados; (3) "Duração e loop" não dava duração para um valor não positivo ou não finito (fps 0, `Length` 0, um loop daria a volta por zero), para um tipo cuja parte ainda não existe, ou para um carregamento falho; (4) um `Age` em loop que só cresce perde precisão de float numa sessão longa (um portal de warp em loop por horas). O que mudou: o runtime requisita o asset sem callback e **consulta por polling** `TryGetAsset`/`GetState` em `Tick` para as instâncias em espera (O(1) por instância, sem closure; uma instância em espera parada não deixa nada para trás; `NotLoaded` após um `Release` do catálogo requisita de novo); uma instância em espera é ativa, seu `Age` fica onde `Play`/`Seek` o puseram e seu relógio começa no tick em que ela se vincula. Handles: as gerações começam em 1 e avançam a cada liberação (0 pulado no wrap), de modo que `default` nunca é ativo e um handle obsoleto nunca alcança um slot reutilizado; um pool cheio retorna `default` com um aviso por runtime. Duração de um ciclo: a duração própria da parte quando ela a dá (a duração da ação do sprite, T5.7), senão STR `FrameCount / Fps`, `Length` de Quad / Cylinder / Model, e `EffectSettings.PlaceholderSeconds` para Sprite sem parte, Procedural (registro vazio, D20), um carregamento falho, e qualquer duração que não seja positiva e finita. Um `Age` em loop é mantido dentro de [0, length) com um contador de ciclos; um disparo único termina em um tick que avança seu relógio até `Age` ≥ length (um preview pausado com seek ao fim continua a mostrá-lo); `Seek` limita um disparo único a [0, length] e dá a volta em um loop. `Tick` percorre o array fixo de slots (512 verificações, sem lista a reordenar, de modo que um `Stop` de dentro do tick de uma parte é seguro) e pula instâncias iniciadas durante esse tick. Velocidades, `TimeScale` e Δt não finitos ou negativos contam como 0. O runtime é `IDisposable` (o preview descarta o seu, §5). A seed da instância (D19) mistura por hash slot, geração e o índice da entrada (a identidade da key no catálogo, sem percorrer string a cada execução) | Um callback por execução com guarda de geração do slot (alocação de closure por execução contra o FR-9); enfileirar callbacks no catálogo (altera o contrato de T4.1 sem ganho sobre um polling); crescer o pool além de `capacity` (memória sem limite por um chamador hostil ou com bug); um `Age` sem limite para loops (perda de precisão) |
| D30 | **Entrada da checagem de dados e significado de ausente (T6.1, decisão do coordenador 2026-11-24).** O que estava errado: o `Run(source, index, authored)` do §4.9 não dava à checagem como saber os nomes de textura de um STR (eles vivem no `EffectAsset` gerado, o índice guarda apenas keys e GUIDs, e a checagem não pode ler bytes RO), e "ausente" para os casos de sprite, modelo, autoral e origem sumida e as linhas do portal de warp não tinha forma definida. O que mudou: `Run` recebe um carregador `Func<EffectAssetRef, EffectAsset>` mais uma lista opcional `authored`; "ausente" é definido por tipo no §4.9 (nomes resolvidos com `RoEffectTextureLookup`, `.act`/`.spr` do sprite, `Path` do modelo, origem do STR por `TryGetFile` e não por `index.SourceMissing`); o relatório ganha `WarpPortal`, mostrado apenas em `ToText` (FR-1, FR-5, FR-10) | Ler bytes de STR na checagem (proibido); usar `index.SourceMissing` (definido pelo construtor do índice, esconderia um arquivo removido depois); uma lista sem `Referrer` ou entradas do portal de warp em `Missing` (mistura uma lista de status com uma lista de ausentes) |
| D31 | (O carregamento do `EffectSettings` por Addressables foi substituído pelo D57.) **Ligação de dev do `EffectSystem` (T7.3):** `EffectDevCommands` carrega no primeiro `/effect` o catálogo (`EffectCatalog.LoadAsync`), o asset `EffectSettings` pelo Addressables (endereço `Assets/Settings/Effects/EffectSettings.asset`, adicionado ao grupo `effects`) e o catálogo de sprites `Effects` (`SpriteCatalog.LoadAsync(Effects)`, opcional), define `EffectSystem.Catalog/Settings/SpriteCatalog` e usa `WorldBootstrap.UnitMaterial` como `SpriteMaterial`; o comando então roda sozinho quando o carregamento termina. `World.Dev` ganha as referências `Unity.Addressables`, `Unity.ResourceManager`, `Uninarok.SpriteCatalog`; um caminho desconhecido diz isso e ainda toca o placeholder (FR-6) | Um campo de settings serializado no `WorldBootstrap` (põe referências de efeitos em builds de release e na cena Bootstrap); `Resources` (o repositório não tem); bloquear o quadro com `WaitForCompletion` |
| D32 | **Alocações ocultas no caminho de reprodução (auditoria T9.3).** O que estava errado: o §4.5 diz que um play após o warm-up não aloca nada, mas `EffectAllocationTests` mediu 3,25 alocações na thread principal por início e parada: (1) `EffectCatalog.RequestAsset` guardava a lambda de conclusão de carregamento, que captura seu parâmetro `done`, de modo que o compilador alocava o closure na entrada do método a cada chamada (uma por play, também para um asset carregado); (2) os bounds do `StrPart` (um por key base) e os bounds de quad do `AuthoredPart` (três por bind) chamavam a sobrecarga `params` de `Mathf.Max`, um array por chamada. O que mudou: a lambda foi movida para um `StartLoad` privado chamado apenas quando um carregamento começa; ambos os bounds usam apenas `Mathf.Max` de dois argumentos (mesmos valores). Por quê: FR-9 0 B para inícios e paradas após o warm-up; sem mudanças de contrato. Verificação: a checagem de quadro inteiro compara as alocações do marcador `GC.Alloc` da thread principal (`CollectOnlyOnCurrentThread`) com a linha de base sem efeitos, porque o contador `GC Allocated In Frame` também conta as threads de fundo do editor (seus bytes são reportados em `evidence/alloc-report.txt`, não afirmados) | Deixar o closure e aceitar uma alocação por play (quebra o FR-9); um delegate em cache por entrada (mais estado para o mesmo resultado) |
| D33 | **O alfa de destino é a constante 1 (T8.6, bug do dono: quadrados brancos no preview).** O que estava errado: o §4.5 mapeava os códigos Direct3D 7 DESTALPHA, 8 INVDESTALPHA e 11 SRCALPHASAT para `DstAlpha`, `OneMinusDstAlpha`, `SrcAlphaSaturate` do Unity, que leem o alfa do alvo do Unity. O cliente desenha em um backbuffer sem canal alfa, então o Direct3D lê o alfa de destino como 1 e o par STR mais comum 5 / 7 é aditivo (SrcAlpha / One). No alvo HDR da janela de preview (`ARGBHalf`, alfa não limitado) cada camada 5 / 7 escreveu alfa srcA² + dstA² > 1 dentro do seu quad, e a camada 5 / 7 seguinte multiplicou a cor sob ela por esse alfa: quads inteiros ficaram brancos (`hasty_fire_in_the_hole_7x7.str` quadro 32: 2.217 pixels quase brancos de 65.536 em 256², 0 depois; o mesmo quadro em um alvo `ARGB32`, alfa limitado a 1, já estava certo). Não é a color key: toda camada desse STR é `5 / 7` em BMPs com key e renderiza como a referência quando o alfa de destino é 1. O que mudou: `EffectBlend` mapeia 7 → `One`, 8 → `Zero`, 11 → `Zero` (min(As, 1 − 1)); o shader mantém o alfa do alvo (`Blend [_SrcBlend] [_DstBlend], Zero One`), de modo que os efeitos nunca escrevem um alfa que nada deveria ler; o inspector ainda nomeia o fator Direct3D do arquivo (`DstAlpha(7)`). Por quê: a mesma imagem em todo alvo (LDR, HDR com ou sem alfa, seja o que for que outros desenhos escreveram no alfa). Sem mudança de spec; a decisão de color key (D6, str-reference.md §10) permanece. Evidência: `evidence/hasty-fire-f32-before.png`, `-after.png` | Manter `DstAlpha` e limpar / limitar o alfa do alvo a 1 (depende do formato do alvo da câmera e de todo outro shader que escreve alfa); aplicar key ao preto nas camadas aditivas (`ByBlend`, D6: não era a causa, os BMPs com key estavam certos) |
| D34 | **Busca de sprites no stage de preview (T8.5, bug do dono: todo efeito de sprite no preview registrava "has no sprite catalog" e mostrava o placeholder).** O que estava errado: o §4.11 diz que o preview usa o mesmo `EffectRuntime`, mas o stage não definia `SpriteMaterial`, `SpriteCatalog` nem `Resolver`; a busca própria do runtime passa pelo Addressables e por `SpriteCatalog.LoadAsync`, que precisam de play mode e de um catálogo carregado. O que mudou: `EffectPreviewStage` define `Runtime.SpriteMaterial` (`sprite_unit.mat`) e um `SpriteAnimations.Resolver` que constrói um `SpriteCatalog` lazy a partir dos assets de índice importados (`RoCatalogLookupWindow.LoadInEditor`) e carrega a `SpriteAnimation` pelo `AssetDatabase`; `Uninarok.Effects.Editor` ganha uma referência `Unity.Addressables` porque a API do `SpriteCatalog` que ele recebe expõe tipos do Addressables (nenhuma chamada ao Addressables é feita). Por quê: o modo de edição não tem conteúdo Addressables carregado nem play mode, e uma mudança de runtime estava fora de escopo (o gancho `Resolver` já existia); as mesmas imagens do jogo para o FR-11. `RoArchitectureTests` espera a nova referência | Carregar pelo Addressables em modo de edição (precisa de conteúdo construído e handles assíncronos em uma janela conduzida por tick); uma mudança de runtime para adotar outra busca (toca o caminho do jogo); deixar o placeholder (o bug do dono) |
| D35 | **A checagem de dados aceita um caminho de origem completo como nome de textura (T6.10).** O que estava errado: as entradas autorais nomeiam texturas com caminhos completos (`texture/effect/pok1.tga`) e o importador toma esse nome como está, mas `RoEffectDataCheck` passava todo nome apenas à busca por pasta e os reportava como ausentes. O que mudou: um nome contendo `/` ou `\` que existe na origem (`TryGetFile`) conta como resolvido; um caminho ausente continua sendo reportado (§4.9). Por quê: a checagem deve concordar com o importador (FR-1, FR-5); a busca do D30 não muda no mais | Reescrever nomes autorais para nomes de arquivo simples (altera os dados autorais e a regra do importador); pular entradas autorais na checagem |
| D36 | **Fonte de browse do preview antes de o índice existir (T8.2).** O que estava errado: o §4.11 lê a lista do índice, mas o asset de índice só é construído pelo menu de T6.9, então a janela não mostrava nada até lá. O que mudou: `EffectBrowseSource.Load` usa `Art/Imported/effect/_index.asset` quando ele existe, senão varre `t:EffectAsset` para um índice em memória (keys ordenadas ordinalmente, nenhuma marcada `SourceMissing`). Por quê: a janela funciona com o que estiver importado; quando o índice existe ele é usado e as marcas `SourceMissing` aparecem | Exigir o índice (bloqueia o preview em T6.9); sempre varrer (lento para cerca de 3.200 assets e nunca mostra `SourceMissing`) |
| D37 | **Texels com key não desenham nada sob blends que ignoram o alfa da textura (T8.8, bug do dono: `angelus.str` mostra um grande fundo opaco com padrão de circuito nos quadros 21 a 129 e um quadrado cinza extra nos quadros 117 a 124).** O que estava errado: os BMPs convertidos com color key mantêm seu RGB sob os texels com key (alfa 0, 85% de `jong0011.bmp`), e as camadas 1 (`jong*.bmp`, a partir do quadro 21 as 5 keys base do par 2 / 1) e 8 (`tul0003.bmp`, 2 / 1) usam One / Zero, que ignora o alfa da textura: o RGB da área com key desenhava opaco sobre o fundo. O par 5 / 7 nunca mostrou isso (SrcAlpha pesa a key para zero); os 10 arquivos de referência além de `angelus.str` não têm outro par. O que mudou: `Uninarok/RoEffect` tem `_Cutoff` (alfa da textura abaixo dele é descartado); `EffectMaterials` define 0,5 quando o fator de origem do par não é SrcAlpha, 0 caso contrário (o alfa suave dos pares SrcAlpha continua suave). A área com key é transparente como diz o FR-2; a tabela de blend (§4.5, D33) não muda. Evidência: `evidence/angelus-f59-before.png`, `-after.png`, `angelus-f120-before.png`, `-after.png`. | Tratar 2 / 1 como aditivo ou SrcAlpha (muda o blend do arquivo, e o sino ainda mostraria o circuito); zerar o RGB dos texels com key no conversor (muda toda textura convertida e custa o edge bleed que a filtragem bilinear precisa); cutoff em todo material (endurece o alfa suave dos brilhos 5 / x) |
| D38 | **Uma curva vazia significa não definida (T8.9, bug do dono: o brilho do warp não mostra nada no preview).** O que estava errado: as curvas de `AuthoredData` são documentadas "null = 1", mas o Unity serializa uma `AnimationCurve` não definida como vazia (sem keys), e uma curva vazia avalia como 0: o `SizeScale` do brilho (não definido) fez seu tamanho ser 0 (`SizePixels` 50 x 0), de modo que um quad, uma textura (`pok1.tga`, 64 x 64, alfa 0 a 237), um blend (5 / 2) e uma curva de alfa corretos não desenharam nada. Os cylinders definem suas curvas de escala e não foram atingidos. O que mudou: `AuthoredSampler.HasKeys` e toda leitura de curva opcional (`SizeScale`, `RadiusScale`, `HeightScale`, `Motion`, `Rotation` e o `MaxOf` dos bounds) tratam nulo e curva vazia igualmente (escala 1, movimento linear, rotação 0); `Alpha` já tinha keys. Nenhum valor de dados, blend ou contrato mudou. | Definir `SizeScale` como uma key constante no asset do brilho (esconde a regra nos dados, deixa toda outra curva não definida como armadilha); um padrão só no importador (assets autorados no inspector ainda quebrariam) |
| D39 | **Um piso no alfa da textura esconde a cauda cortada de um brilho (T8.10, bug do dono: o brilho do warp mostra um quadrado cinza rotacionado em volta do seu glow).** O que estava errado: nada no blend. `pok1.tga` é um glow radial cuja cauda de alfa (6 a 8 de 255 no texel 6, RGB cerca de 170) é cortada para exatamente 0 em um limite quadrado 5 a 6 texels para dentro. O cliente faz blend em espaço gamma, onde esse degrau sobre um fundo escuro de 31 é cerca de +4 níveis (31 + 6/255 × 170 × 0,9); o projeto está em espaço de cor linear (`m_ActiveColorSpace` 1), onde o mesmo degrau é cerca de +10 níveis (31 a 41) e o quadrado cortado aparece. Vale o mesmo para qualquer glow aditivo com cauda cortada. O que mudou: `AuthoredData.AlphaFloor` (padrão 0, serializado) e o `_AlphaFloor` do shader remapeiam o alfa para `saturate((a − f) / (1 − f))`, contínuo no piso, de modo que nenhuma borda nova aparece; apenas partes autorais; `sparkle.quad` define 0,1 (25/255). Evidência: no quadro 38 o pior desvio em relação ao fundo nos anéis de 20 a 40 px em volta do pico do glow foi 87 (soma de RGB) antes e 0 depois; pixels fora do fundo 2.417 antes e 826 depois. Decisão do dono de 2026-11-25. | Um cutoff de alfa rígido (deixa uma borda, com um degrau maior em alfa 25); blends que emulam gamma para todo efeito (o blend é de função fixa em um alvo linear, uma mudança de nível de spec); editar a textura na importação (o arquivo é usado como está); aceitar (um quadrado visível em chão escuro) |
| D40 | **Uma instância liberada esconde sua malha (T8.11, bug do dono: o preview continuou desenhando o último quadro STR / autoral depois de selecionar um efeito de sprite).** Todas as partes de um slot compartilham um `MeshFilter`/`MeshRenderer` no objeto de slot em pool, e o objeto é reutilizado pela próxima execução do slot, LIFO. Um `SpritePart` ou `ModelPart` nunca escreve essa malha, de modo que o que a execução anterior de STR / autoral / placeholder enviou por último era desenhado sob o novo efeito (no jogo também, na reutilização de slot). `EffectRuntime.Release` agora chama `EffectInstance.HideMesh` → `EffectMeshWriter.HideAll`: os vértices vinculados são zerados e enviados (área zero), o layout, os materiais e o index buffer permanecem, de modo que o próximo bind do mesmo layout ainda não envia nenhum deles e nada aloca. |
| D41 | **Pivô de billboard por vértice** (revisão 2026-12-07, FR-12, FR-13): `EffectVertex` ganha float3 `pivot` em `TEXCOORD1` (36 bytes) e o shader expande os cantos a partir do pivô transformado, de modo que as cópias de uma parte e os objetos de um procedural, cada um num lugar do mundo, ficam numa única malha de instância voltados para a câmera; STR e autorais escrevem 0 e desenham como antes | Billboard na CPU com os eixos da câmera do runtime (a imagem dependeria de qual câmera desenha: scene view, captura e preview divergiriam; as STR já fazem o billboard no shader); uma instância de pool por cópia (centenas de instâncias e materiais por efeito, contra o FR-9); `Graphics.RenderMeshInstanced` por cópia (sem ordem confiável entre desenhos, D3) |
| D42 | **Os parâmetros de tempo e cópias de uma linha `part`/`ring`/`spr` vivem no asset, aninhados em `EffectRowData`** (FR-12: o player trata todos os parâmetros; SPEC-0014 FR-11: preservados no asset); a linha da tabela por id da SPEC-0014 que aponta para um desses assets leva `Duplicates` 1, `DelayMs` 0 e sem duração própria. O teste de reflexão continua proibindo esses campos no nível do `EffectAsset` (STR e autorais) | Pôr `duplicate`, `delayStart`, `duration` nas colunas da tabela da SPEC-0014 (as cópias têm sorteios e deltas por cópia, `sizeDelta`, `alphaMaxDelta`, `rotateLateDelta`, que a tabela não expressa); aplicar os dois (tempo dobrado) |
| D43 | `2D` e `3D` de `part` desenham igual, billboard de mundo; a coluna é guardada (`Space`) e marcada duvidosa | Um modo de tela para `2D` (o rustnarok ignora a coluna e a referência não diz o que muda; seria inventado) |
| D44 | **Quadros de sprite como quads da nossa malha** (partes por dados e procedurais): `EffectSpriteQuads` lê as camadas do quadro do `SpriteAnimation` (página de atlas, uv do `Sprite`, deslocamento, espelho, escala, rotação, tint) e as escreve num lote por página, com o blend e o ZTest da parte | `SpriteActor`s em pool por cópia (o material de sprite é alpha blend: `blendMode 2` aditivo, `alphaMax` e rotação no plano não teriam como valer; muitos `GameObject`s); deixar sprites de partes como "não tratado" (o Fire Ball e as faíscas do Fire Bolt são sprites) |
| D45 | Parâmetros de procedural como uma classe por família em `[SerializeReference] AuthoredData.Params`, editável no inspector e verificada pelo tipo | Um `float[]` por índice (ilegível, sem checagem); um tipo de asset por família (fura o "assets são o catálogo" e o índice único); valores no código (o FR-13 pede parametrizado pelo asset) |
| D46 | `duplicate=-1` gera uma cópia por golpe do contexto, até `EffectSettings.MaxRowCopies`, e marca `UsesHits` (decisão do owner, 2026-12-07; só o id 15 usa) | 999 cópias enquanto o efeito durar, como a pista (a Soul Strike não mostraria uma alma por golpe) |
| D47 | `UsesHits` calculado na importação e guardado no índice, consultável sem carregar o asset, para a SPEC-0015 decidir "uma vez por resultado" no momento do pacote | Perguntar ao asset carregado (assíncrono: o pacote não pode esperar); uma coluna na tabela da SPEC-0014 (duplicaria o que o asset já sabe) |
| D48 | Tremor pelo impulso do Cinemachine (decisão do owner, 2026-12-07): evento criado pelo `ShakePart` e `CinemachineImpulseListener` em `UseLargest` na câmera do jogo | Deslocamento próprio somado pelo `RoCamera` (reimplementa o que o Cinemachine já faz); `CinemachineImpulseSource` por efeito (um componente e um `GameObject` por tremor, e alocação por disparo) |
| D49 | Entidades por **id de servidor** e `IEffectEntities`, resolvidas a cada tick; o `Transform` fica só para o `PlayOn` legado e testes | Só `Transform` (as views de unidade podem ser reaproveitadas: um transform vivo pode passar a ser de outra unidade, e "saiu de vista" não seria observável); posições passadas pelo chamador a cada frame (cada consumidor refaria o seguimento) |
| D50 | Partes por dados e procedurais continuam no nosso player (decisão do owner, 2026-12-07, à luz da regra "ecossistema Unity primeiro") | VFX Graph (já descartado: compute shaders em mobile); Particle System (mistura por quadro-chave, trajetos entre entidades e padrões por cópia das linhas importadas não saem direto dele, e seria um segundo caminho de desenho para pool, custo e preview) |
| D51 | (2026-12-07, durante a execução, aprovada pelo owner) O contrato do sampler (§4.13) ganha os métodos de sprite (`SpriteAction`, `SpriteLife`, `SampleSpriteFrame`, `PartSpriteFrame`), `CyclePeriod`, os campos de `EffectRingSample`, `EffectRowData.HasDuration` e `EffectRowData.IsSpr` (o tipo da linha, que o sampler não tinha como saber); fecha a geometria do `circlePattern` | O contrato anterior não recebia quadros nem tempo do sprite, não devolvia o quadro e não distinguia `duration` ausente de 1000 ms (T13.5 parou). Ler o `SpriteAnimation` dentro do sampler: ele deixaria de ser puro e testável sem assets |
| D52 | (2026-12-07, durante a execução, aprovada pelo owner) §4.14: `HitTime` recebe a semente; `FallPerHitParams` ganha `LengthTicks`, caixa em mínimo e máximo e os campos das faíscas; `RisingBandsParams` ganha tipos definidos, com os ritmos fixos como constantes da família; um lote por textura usada; sai `ProjectileParams.UsesHitsForCount`; o projétil chega `FlightTicks` depois do lançamento | O contrato anterior não permitia o tempo de impacto exato nem descrevia as curas (T14.4 parou). `HitTime` nominal, com erro de até 2 ticks: o número de dano sairia fora do pouso. `UsesHits(asset)` para manter a opção do projétil: nenhuma entrada a usa |
| D53 | (2026-12-07, durante a execução, aprovada pelo owner) `IEffectProcedure.HitTime` vira `HitTick` (ticks); tipos dos campos de `ProjectileParams` e `FallPerHitParams`; `NearCells` ≤ 0 desliga o sumiço; o projétil chega com até 2° de desvio; `Uninarok.Effects.Tests` passa a referenciar `Uninarok.Sprites` | `HitTime` em segundos não recebia a duração do tick, que é configuração de cada runtime. Passar `EffectSettings` na assinatura: mais um parâmetro em toda chamada para uma só multiplicação. Ler `EffectSystem.Settings`: estático, errado para o preview e os testes |
| D54 | (2026-12-07, durante a execução, aprovada pelo owner) A busca de sprite dos efeitos (`EffectSpriteAnimations`, e o resolvedor do preview) também aceita um sprite **parado** do catálogo (ACT estático: `Still` preenchido, sem `SpriteAnimation`), desenhado como uma ação de um quadro | A Fire Bolt real não desenhava: `particle4` é estático (T14.10 parou). Fazer o importador gerar `SpriteAnimation` para sprites estáticos: muda o comportamento do SPEC-0007 e reimporta saídas |
| D55 | (2026-12-07, durante a execução, decisão do owner: "só Cinemachine") A força do tremor vive nas amplitudes do asset `NoiseSettings` e no `Gain` do `CinemachineImpulseListener`; `EffectSettings.ShakeGain` sai. Um sinal só para tremor curto e longo: no rustnarok (`fx/effects.rs`, `quake`) a fórmula da amplitude é a mesma e só a duração muda | O `ImpulseEvent` do Cinemachine não tem campo de ganho (T15.2 parou). Um `ISignalSource6D` nosso que multiplica o sinal: código próprio para o que o asset já faz. Dois sinais por duração: a referência não os distingue |
| D56 | (2026-12-07, durante a execução, aprovada pelo owner) `EffectCatalog.KeyOf(EffectRef)` passa a público e `EffectDebugInfo` ganha os campos da outra ponta e dos golpes | A T16.5 parou: `CollectFolder` devolve `EffectRef` e `Uninarok.World.Dev` só toca por caminho. Um `EffectSystem.Play(EffectRef, …)` novo: mais superfície pública para o mesmo resultado. `InternalsVisibleTo` para o assembly de dev: abre todos os internos. Carregar o asset antes de tocar: um `/effect stop` no intervalo não o alcançaria |
| D57 | (2026-12-07, durante a execução, decisão do owner: "sem Addressables") O `/effect` não carrega mais o `EffectSettings`: usa o que o `WorldBootstrap` entrega a `EffectSystem.Settings` (referência direta na cena). Sem ele, o comando informa que não há configurações de efeito. O catálogo e o catálogo de sprites continuam como no D31 | O commit `4673b7416` tirou o asset do grupo `effects` e `EffectDevRealCatalogPlayTests` passou a falhar. Registrar de novo: o asset ficaria na cena e no pacote Addressables |
| D58 | (2026-12-07, depois do preview, decisão do owner) A Soul Strike é a família nova `arc_per_hit`; os valores são fatos do roBrowserLegacy atual (`SoulStrikeEffect`/`SoulStrikeSim`) e do rustnarok (`prims.rs`), que concordam; nada de código é copiado | Desenhar as linhas `part` do id 15: mostram um quadrado e partículas gigantes, não o efeito do jogo. Parâmetros de linha: não expressam o leque por golpe com rastro por objeto. Estender `projectile`: ele é o voo reto da Fire Ball, sem golpes, curva nem rastro |
| D59 | (revisão 2026-12-10, SPEC-0014 D35) "Usa golpes" passa a ser por asset (`UsesHitsOf`): o `fire_ball.proc` liga `HitOnArrival` e o resultado da Fire Ball espera a chegada; o 308 não muda. O `projectile/80.proc` (Lança Bumerangue, PLAN-0014 D46) também liga | `projectile` inteiro com `UsesHits` verdadeiro: mudaria o tempo do Arremessar Pedra, aprovado com a pedra no `BeforeHit`; família nova só para a Fire Ball (mesmo voo) |
| D60 | (revisão 2026-12-10, SPEC-0014 D41) As flechas da Chuva de Flechas estendem `projectile` com pontos em volta da âncora, espera e ação por direção | Família `arrow_volley` (o mesmo voo reto); usar a flecha da SPEC-0011 (é do ataque, ligada ao golpe, sem pontos em volta) |
| D61 | (substituída pela D63) (revisão 2026-12-10, segunda, SPEC-0014 D43) O rumo do golpe padrão é a direção de `AnchorBirth` para `OtherBirth` (golpeado, o alvo costuma estar virado para quem golpeia); sem a outra ponta, o sul. A referência usa a direção em que o alvo está virado | Dar a direção da unidade no contexto (`IEffectEntities`): contrato novo da SPEC-0012 e da SPEC-0015 para um efeito; rumo fixo: o anel sairia sempre para o mesmo lado |
| D62 | (revisão 2026-12-10, segunda, SPEC-0014 D43) O golpe padrão é a família nova `hit_spark`; o quique das faíscas usa chão plano na altura dos pés | Estender `layered_parts`: as partículas sorteiam o rumo de 0 a 360° sem rumo de referência e sem rastro, e o anel em pé que anda seria um tipo de parte novo; `fall_per_hit`: anel deitado e um objeto que cai por golpe; manter o quad autorado (o quadrado difuso que o owner reprovou). Chão real: a moldura não dá a altura do chão em volta |

| D63 | (revisão 2026-12-10, terceira, pedida pelo owner; substitui a D61) O rumo do golpe padrão é a direção para onde o alvo está virado, como na referência (`effects.rs`, `drift`). O contrato ganha `IEffectFacings`, opcional no mesmo objeto de `Entities` e lido uma vez no vínculo; a moldura ganha `AnchorFacing` (zero = desconhecida → o sul). Evidência: a malha do anel é a da referência vértice a vértice (plano, funil, voo, eixos), então só o rumo estava errado; nos GIFs `TF_THROWSTONE` (quadro 9) e `TF_SPRINKLESAND` (quadro 10), com quem golpeia a noroeste, o anel está no plano da linha atacante-alvo, com o rumo a sudoeste e a nordeste, e o rumo do atacante não o reproduz. Os alvos dos GIFs não têm sprite com direção, então a direção deles não se confirma pela imagem | Método novo em `IEffectEntities`: as sete implementações de teste mudariam para servir um efeito; ler a direção a cada tick: o golpe fica onde nasceu e a referência a lê só ao tocar; manter o rumo do atacante: os GIFs o desmentem; rumo perpendicular à linha atacante-alvo: o `AC_CHARGEARROW` (quadro 36, anel quase de perfil) o desmente; rumo sorteado: a referência não sorteia |

**Revisão 2026-12-10, terceira (FR-13, rumo do golpe padrão; item do BACKLOG).** Seções editadas: §4.12 (`IEffectFacings`, direção da âncora ao nascer), §4.14 (moldura com `AnchorFacing`, rumo do `hit_spark`), §8 (D61 substituída pela D63), §10. Tarefas novas: fase 18 da TASKS-0012.

**Revisão 2026-12-10, segunda (FR-13, golpe padrão apontado pelo owner na Chuva de Flechas).** Seções editadas: §4.14 (família `hit_spark`), §8 (D61, D62), §10. O código é feito pelas tarefas da SPEC-0014 (PLAN-0012 D20); nenhuma tarefa nova nesta spec.

**Revisão 2026-12-10 (FR-13, pedida pela conferência visual da SPEC-0014).** Seções editadas: §4.14 (projétil que dá o golpe e flechas em volta; `UsesHits` por asset), §8 (D59, D60). O código é feito pelas tarefas da SPEC-0014 (PLAN-0014 D20); nenhuma tarefa nova nesta spec.

**Revisão 2026-12-07 (spec revisada: FR-12, FR-13, FR-14 novos; o limite de procedurais do FR-4 substituído pelo FR-13).** O que mudou no plano: §1 (fatos do rustnarok e tick de procedural), §2 (diagrama e fluxo da revisão), §3 (arquivos novos e alterados, saída dos assets importados), §4.2 (tipos `Part`, `Ring`, `Spr`, `Shake` no fim de `EffectKind`; `Row`, `Shake`, `Params`; o registro vazio do D20 substituído), §4.4 (`UsesHits`, `CollectFolder`), §4.5 (pivô por vértice, lotes, ZTest e fila na chave, `Play` com contexto), §4.6 (settings novos), §4.8 (`/effect` com `on=`, `other=`, `hits=` e pasta), §4.11 (entidades de preview, pasta, tremor, inspetor), novas §4.12 a §4.16, §5, §6, §7, §9, §10. Por quê: a revisão da spec pede que todo parâmetro das linhas `part`/`ring`/`spr` seja desenhado por dados, que o efeito receba as entidades e os golpes e que comportamentos que dados não expressam sejam procedurais por família. Alternativas rejeitadas para a revisão inteira: converter linhas `part`/`ring` em entradas autorais `Quad`/`Cylinder` com curvas (perde sorteios por cópia, `sizeX`/`sizeY` independentes, trajetos e cópias; as curvas não expressam "um sorteio por cópia"); um procedural por skill (o FR-13 proíbe); um player novo fora da família (quebra o pool único e a verificação do FR-9). D20 fica superada pelo §4.14 quanto ao registro vazio; D5, D14, D19, D28 e D29 continuam valendo e são estendidos por D41 a D49.

**Revisão 2026-11-24 (decisões do dono na revisão de tarefas).** (1) `EffectPath` normaliza por conta própria em tempo de execução e não referencia `RoPath` (código de editor); `EffectPathAgreementTests` confere que ambos concordam em um conjunto de amostras (§4.4, §6, D21). (2) `KeyData.Delay`, o atraso de animação por key do arquivo, permanece no asset como importado; o teste de reflexão proíbe apenas campos de atraso inicial, duplicata, wav/som e anexo no nível do asset (§4.2, §6). (3) A checagem de contagem de vértices do cylinder fica com os testes do writer de malha (apenas tarefas). (4) R5 resolvido: os quads STR usam o uv das keys do STR, não o retângulo inteiro (§9, D22). Alternativas rejeitadas: ver D21 e D22. Ainda não existe código, então nada implementado é retrabalhado.

**Revisão 2026-11-24 (revisão pós-aprovação da spec, decisão do dono: sem VFX Graph).** A spec abandonou o VFX Graph (compute shaders são um risco em mobile): os tipos não-STR são dados autorais desenhados pela nossa própria família de players, e todo efeito, STR ou não, tem um multiplicador de velocidade de reprodução. Mudanças no plano: a entrada de pacote `com.unity.visualeffectgraph` removida (§1, §3, §7); assets `.vfx`, pools `VisualEffect`, `EffectVfxPool`, `EffectVfxIds`, `VfxPart` e `VfxData` removidos, substituídos por `AuthoredData` (valores e `AnimationCurve`s no `EffectAsset`), `AuthoredSampler`, `EffectRandom`, `AuthoredPart` sobre o writer de malha, shader e materiais do STR, e um registro `EffectProcedures` vazio (§2, §3, §4.2, §4.5, §4.7, D5, D11, D19, D20); valores do portal de warp relidos da referência (`EF_WARPZONE2`, `Cylinder.js`, `ThreeDEffect.js`): o blend SrcAlpha / One agora é conhecido, o modo 3 e os quartos de fade como keys de curva (§1, §4.7); o multiplicador de velocidade passa de `VisualEffect.playRate` para um relógio por instância para todo tipo (§4.5, D14); STR no player próprio rejustificado sem argumentos de VFX (D15); D18 retirada; o seek do preview é exato para todo tipo (§4.11); `EffectSettings` perde os campos de pool VFX e de seek e ganha `AuthoredFrameRate` (§4.6); os testes `EffectVfxPlayTests`, `EffectVfxAssetTests` e o caso de VFX de `EffectAllocationTests` substituídos por `AuthoredSamplerTests`, `EffectSpeedPlayTests`, `AuthoredAssetTests` e partes autorais na mistura de alocação; `RoArchitectureTests` proíbe APIs de VFX, partículas e compute em `Uninarok.Effects` (§6); spikes T0.4 e T0.5 retirados, T0.1-T0.3 mantidos (§6); riscos R12-R15 retirados, R16-R17 adicionados (§9). Alternativa rejeitada para esta revisão: manter um campo `PlaySpeed` no asset (rejeitada, D14: os assets STR guardam apenas o que o arquivo guarda). Ainda não existem código nem tarefas, então nada implementado é retrabalhado.

**Revisão 2026-11-24 (decisão do dono: aleatório uma vez por execução).** As posições iniciais e finais aleatórias do brilho são sorteadas uma vez por execução a partir da seed da instância, não de novo a cada ciclo: `EffectRandom.Range` e `AuthoredSampler.SampleQuad` perdem seu parâmetro de ciclo (§4.2), o texto de `AuthoredData` e `AuthoredPart` atualizado (§1, §4.2, §4.5), `AuthoredSamplerTests` confere o mesmo deslocamento em um ciclo posterior (§6), D19 reescrita. Alternativa rejeitada: um novo sorteio por ciclo (hash de seed e índice do ciclo). Ainda não existe código, então nada implementado é retrabalhado.

**Revisão 2026-11-24 (anterior, superada em parte pela revisão acima; revisão pós-aprovação da spec, decisões do dono):** os tipos não-STR passaram da nossa própria malha (`QuadPart`, `CylinderPart`, `AuthoredLayer` com curvas) para assets autorais de VFX Graph com `playRate` (D5, D14; §1, §2, §3, §4.2, §4.5, §4.7, §6, §7); STR mantido no nosso player com justificativa (D15); `com.unity.visualeffectgraph` adicionado como dependência (D14). Texturas `.tga`/`.bmp` distintas com `.tga` preferido por nome simples (D7 reescrita, D16; §4.3); deixa de ser um desvio da spec. Regra de interpolação aceita (D17). Fallback de um renderer por camada somente depois que T0.3 o medir (D4). Modelo da armadilha presente: R7 fechado. `/effect stop` adicionado (§4.8, testes). Alternativa rejeitada para a revisão inteira: manter a malha de quad/cylinder escrita à mão e usar o VFX Graph apenas para efeitos procedurais (rejeitada: o dono escolheu o VFX Graph para todos os tipos não-STR, e um único caminho para os tipos autorais é mais simples de colocar em pool e testar). Novos spikes T0.4 (VFX no editor) e T0.5 (dispositivos); ainda não existiam código nem tarefas, então nada implementado é retrabalhado.

## 9. Riscos

| Risco | Mitigação |
|---|---|
| R1 A semântica de amostragem é uma referência (base + delta por quadro, keys mantidas, modos de anitype, unidades de ângulo), aceita pelo dono (D17) | T0.1 compara com a interpolação própria do GRF no conjunto de referência e reporta diferenças; as fórmulas vivem em uma classe pura com testes de fixação; o dono confirma os visuais (janela de preview ou no jogo) |
| R2 Regra da key preta desconhecida: quais texturas usam preto, e se ela segue a textura ou o blend | **Precisa de uma decisão humana após T0.2**: levantamento de todas as texturas de efeito (classes de cor de canto) contra os blends de seus usuários; o dono escolhe padrões e sobrescritas; as regras são dados e reconvertem apenas o que mudou |
| R3 A ordem de submalhas de materiais transparentes no URP não é garantida | Spike T0.3 (duas camadas com alpha blend sobrepostas, as duas ordens) que também mede o custo da ordem de submalhas e do fallback por camada sob a carga do FR-9; fallback D4 apenas se medido dentro do FR-9 |
| R4 Escala, pivô (320, 320) e base vertical vindos da referência | Dados em `EffectSettings`, marcas de duvidoso; o dono confirma nos arquivos de referência e no portal de warp |
| R5 (resolvido pelo dono 2026-11-24) campos uv: a referência os ignora e desenha 0..1 | Decisão do dono: os quads STR usam o uv das keys do STR, não o retângulo inteiro (D22); sem configuração para uv de retângulo inteiro. T0.1 ainda conta arquivos cujo uv difere do retângulo inteiro, e T10.1 é apenas uma confirmação visual |
| R6 21.757 texturas de efeito (e cópias de uma imagem em muitas pastas) custam tempo de importação, disco e memória | Convertidas sob demanda por STR importado; deduplicação de conteúdo por hash (como PLAN-0007 D2) é uma opção se os exemplos importados mostrarem uma grande parcela de cópias; medido nos exemplos importados |
| R7 (fechado 2026-11-24) o modelo da armadilha agora está nos dados de trabalho | — |
| R8 Os valores da referência para o portal de warp (tamanhos em células, alfa, curvas, caixas aleatórias) e as duplicatas ausentes o fazem parecer mais esparso que o original; a ordem de desenho `zIndex` / `renderBeforeEntities` da referência não é modelada | Marcados como duvidosos; o dono julga visualmente (janela de preview ou no jogo); valores e curvas são dados do `EffectAsset`, alterados sem código; as duplicatas vêm com o SPEC-0014; se a ordem de desenho parecer errada, um bias de profundidade por entrada é adicionado como dado (registrado no §8) |
| R9 Os nomes de textura são CP949 em slots fixos de 128 bytes | T0.1 confere a decodificação do GRF em nomes coreanos; a busca usa as regras NFC do `RoPath` |
| R10 Versões diferentes de `0x94` nos dados (o GRF também conhece uma mais nova) | T0.1 conta as versões nos dados; as demais são reportadas como `UnsupportedStrVersion`, não fatais |
| R11 Guia de 1 ms com 300 efeitos (envios, amostragem, avaliação de curvas, draw calls) | Medido, não passa/falha; um envio por instância; SRP Batcher; materiais compartilhados por (textura, blend, facing, wrap); marcadores de profiler `EffectRuntime.Tick`, `EffectMeshWriter.Write`, `AuthoredSampler` |
| R12-R15 *Retirados em 2026-11-24* (VFX Graph em mobile, VFX no palco de preview, instancing de VFX, pacote beta de VFX): o VFX Graph não é mais usado | — |
| R16 Os fatos da referência para os tipos autorais (tubo do cylinder e layout de uv, modo 3 e quartos de fade, caixas do brilho, 35 px por célula para `size`) vêm de uma reimplementação, não do cliente original | Todo valor é dado (curvas e campos) marcado como duvidoso; `AuthoredSamplerTests` fixam nossa regra, não a da referência; o dono confirma o portal de warp visualmente na janela de preview e no jogo (FR-7) e altera valores sem código |
| R17 Texturas de cylinder que precisam de repetição horizontal conflitam com as texturas de efeito importadas como clamp (§4.3) | Apenas as entradas com `RepeatU` > 1 usam a keyword `_UV_REPEAT` (sampler repeat embutido, §4.5); os anéis do warp usam 1; registrado em str-reference.md |
| R18 Os significados da coluna `B` (`toSrc`, `arc`, `retreat`, `soulStrikePattern`, `drainPattern`, órbita, `sparkling`, `zIndex`, `renderBeforeEntities`, `shadowTexture`, `delayLate`) vêm só do roBrowserLegacy e o rustnarok não os desenha | Valores e regras são dados e o sampler é puro e testado; o dono julga Soul Strike e Jupitel no preview; um valor errado é corrigido no effect-parameters.md e no sampler no mesmo commit |
| R19 (resolvido, 2026-12-07) `duplicate=-1` | Uma cópia por golpe (D46) |
| R20 **Decisão humana:** `renderBeforeEntities` e `zIndex` como fila de material dependem da fila dos sprites de unidade (SPEC-0009) | `BeforeEntitiesQueue` é dado; a tarefa confere a fila real das unidades e o dono julga no jogo |
| R21 O vértice com pivô (36 B) aumenta a banda de envio em 50% para todo efeito | Medido pela carga do FR-9 (`EffectAllocationTests` e tempo de quadro); se pesar, as STR podem usar um stream sem pivô (registrado aqui antes) |
| R22 Procedurais da referência são escritos por estado acumulado por tick; a forma fechada pode divergir | `EffectProcedureTests` compara a forma fechada com uma simulação por tick escrita no teste a partir dos fatos; onde não houver forma fechada, laço limitado sem alocação |
| R23 A forma e a força do tremor vêm do sinal do Cinemachine, não da fórmula do rustnarok | O owner ajusta as amplitudes do `ShakeSignal` e o `Gain` do listener vendo o Meteor Storm |
| R24 A aceitação do FR-12 (ids 1, 15, 93) e do FR-14 (92) depende dos assets gerados pelo importador da SPEC-0014 (FR-11 dela) | Esta spec entrega parser, builder e testes sobre o `effects.txt` real; as checagens visuais dessas ids rodam depois da importação da SPEC-0014 (ordem de tarefas) |

## 10. Rastreabilidade

| FR | Seções do plano |
|---|---|
| FR-1 | 1, 2, 4.3, 4.4, 4.7, 4.9, 6 (`RoEffectDataCheckTests`, `RoEffectTextureLookupTests`, `EffectCatalogIndexTests`), D13, D30, D35 |
| FR-2 | 1, 2, 3, 4.1, 4.2, 4.3, 4.5 (blend por key), 4.7, 4.10, 6 (`RoStrReaderTests`, `RoStrCompilerTests`, `RoEffectTextureLookupTests`, `RoEffectColorKeyTests`, `RoStrConverterTests`, `RoEffectFolderImportTests`), 7, D1, D2, D6, D7, D16 |
| FR-3 | 1, 2, 4.2, 4.5, 4.6, 4.7, 6 (`EffectSamplerTests`, `EffectSamplerReferenceTests`, `EffectBlendTests`, `EffectPlayTests`, casos do quadro 32 e do quadro 59 do angelus em `EffectPreviewStageTests`), D3, D4, D15, D17, D22, D23, D33, D37, R1, R3, R4, R5 |
| FR-4 | 1, 2, 3, 4.2 (`AuthoredData`, `AuthoredSampler`, `EffectProcedures`), 4.4, 4.5 (relógio do player e velocidade, `AuthoredPart`), 4.6, 4.7, 4.10, 4.14 (o limite de procedurais substituído pelo FR-13), 6 (`EffectPlayTests`, `AuthoredSamplerTests`, `EffectSpeedPlayTests`, `AuthoredAssetTests`, `RoArchitectureTests`, checagem manual de velocidade), 7, D5, D10, D11, D14, D15, D19, D20, R8, R16, R17 |
| FR-5 | 2, 3, 4.2, 4.4, 4.7, 4.9, 6 (`EffectPathTests`, `EffectPathAgreementTests`, `EffectCatalogIndexTests`, `AuthoredAssetTests`), 7, D9, D21 |
| FR-6 | 2, 4.4, 4.5, 4.8, 5, 6 (`EffectPlayTests`, `EffectSpeedPlayTests`, `EffectOnUnitPlayTests`) |
| FR-7 | 1, 2, 3, 4.5, 4.7, 4.8, 4.10, 4.11, 6 (`AuthoredSamplerTests`, `AuthoredAssetTests`, `EffectOnUnitPlayTests`, manual), 7, D11, D19, R8, R16 |
| FR-8 | 3, 4.8, 6 (`EffectCommandParseTests`, `EffectDevStopPlayTests`, manual), D12 |
| FR-9 | 2, 4.4, 4.5 (verificação de 0 B, pools, index buffers, pivô e lotes), 4.12, 4.13, 4.14, 4.15, 5, 6 (`EffectAllocationTests` estendido, casos sem alocação de `AuthoredSamplerTests`, `EffectRowSamplerTests`, `EffectProcedureTests`, T0.3, captura do Profiler), D3, D4, D5, D19, D41, R3, R11, R21 |
| FR-10 | 1, 3, 4.1, 4.2, 4.10, 6 (todos os testes EditMode de importador, sampler, caminho e checagem) |
| FR-11 | 3, 4.5 (seek exato, velocidade), 4.6, 4.11, 6 (`EffectSpeedPlayTests`, `EffectPreviewStageTests`, `EffectPreviewWindowLogicTests`, `EffectPreviewControllerTests`, `EffectInspectorModelTests`, `EffectInspectorReferenceTests`, manual), D8, D14, D19, D34, D36 |
| FR-12 | 1, 2, 3, 4.2 (`Part`, `Ring`, `Spr`, `Row`), 4.5 (pivô, lotes, ZTest e fila), 4.11 (inspetor, pasta), 4.13 (`EffectRowData`, parser, sampler, `EffectRowPart`, `RoEffectRowAssets`), 6 (`RoEffectRowParserTests`, `RoEffectRowRealDataTests`, `RoEffectRowAssetsTests`, `EffectRowSamplerTests`, `EffectRowPartPlayTests`, `RoStrCompilerTests` ajustado, manual dos ids 1, 15, 93), 7, D41, D42, D43, D44, D46, R18, R19, R20, R21, R24 |
| FR-13 | 1, 2, 3, 4.2 (`Params`), 4.4 (`UsesHits`, `CollectFolder`), 4.5 (`Play` com contexto), 4.8 (`/effect on= other= hits=`), 4.11 (entidades de preview), 4.12 (`EffectContext`, `IEffectEntities`, `IEffectFacings`), 4.13 (`attachedEntity`, trajetos), 4.14 (famílias `projectile`, `fall_per_hit`, `rising_bands`, `hit_spark`; entradas 24, 31, 312, 320, 0, 180), 4.16, 5, 6 (`EffectContextTests`, `EffectRowPartPlayTests`, `EffectProcedureTests`, `ProcedureAssetTests`, `EffectCommandParseTests`, `EffectAllocationTests`, `PresenterEffectEntitiesTests`, manual), 7, D45, D47, D49, D59, D60, D61, D62, D63, R22 |
| FR-14 | 3, 4.6 (`ShakeSignal`), 4.15 (`EffectShakeData`, `ShakePart`, listener do Cinemachine), 5, 6 (`EffectShakeTests`, `RoCameraShakeTests`, manual do 92), 7, D48, D55, R23, R24 |

# TASKS-0007: Importação de sprites SPR, ACT e PAL (núcleo)

| | |
|---|---|
| **Implementa** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented (2026-11-19) |

**Como usar este arquivo**
- Comece apenas quando as fases 0 a 6 da TASKS-0002 estiverem concluídas (caminhos, fonte, writer, ledger, contexto, lote, menu, janela). Esta spec não depende das 0003 a 0006.
- Faça as tarefas **em ordem**. Uma tarefa = um commit revisável. Marque a caixa no mesmo commit. Formato da mensagem de commit: `feat(0007): T4.2 implement RoActCompiler` (CLAUDE.md §1.4).
- Cada tarefa lista os requisitos que atende (`FR-n`) e uma verificação **Done when**. Não marque sem verificar e relatar a evidência.
- Os testes vêm antes da implementação. Uma tarefa de "testes" é commitada com seus testes marcados `[Ignore("pending Tn")]`; a tarefa de implementação remove o atributo e os testes devem passar.
- Comando de teste (batch): `Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -quit`. Testes marcados `NeedsData` precisam da pasta de dados de origem e são ignorados com uma mensagem quando ela está ausente.
- Os caminhos são relativos a `Uninarok-client/Assets/` salvo quando escritos por inteiro. Nomes de classe e contratos estão em `plan.md` §4; não os redesenhe aqui. Se uma verificação da fase 0 mostrar que uma regra do plano está errada, pare e atualize o `plan.md` primeiro com uma nota em Decisions.
- Os scripts da fase 0 são código descartável: apague-os quando a tarefa terminar. O código de produção nunca faz parse de bytes de SPR, ACT ou PAL (PLAN-0002 §1).
- Os passos que precisam do editor em execução (cenas descartáveis, screenshots, Profiler) são feitos com o Unity MCP quando conectado, senão pelo owner. As comparações com o visualizador de referência são feitas pelo owner a partir de imagens e gravações que a tarefa produz.
- Problemas não relacionados vão para `docs/specs/BACKLOG.md`, uma linha cada.

Conjunto de referência (spec §5), usado por toda verificação abaixo: um monstro de várias camadas `몬스터/poring` e um monstro true-colour `몬스터/elemetal_master_s3` (escolhido em T0.1: 113 frames true-colour, nenhum indexado), um NPC `npc/4_f_agentkafra`, um corpo masculino `인간족/몸통/남/초보자_남`, uma cabeça `인간족/머리통/남/1_남`, um headgear `악세사리/남/남_고글`, uma capa `로브/천사날개` (folha raiz `로브/천사날개/천사날개.spr` + seu ACT raiz + o ACT de classe `로브/천사날개/남/abyss_chaser_남.act`, que não tem SPR próprio), uma arma com rastro `인간족/검사/검사_남_검` (+ `_검광`), um escudo `방패/검사/검사_남_2189_방패`, um item no chão `아이템/사과`, um ícone de skill `아이템/sm_bash`, o sprite de emote `이팩트/emotion`.

---

## Fase 0: Verificar antes de construir

- [x] **T0.1** Verificação do mapeamento do GRF (plano §4.1). Em um script de editor descartável, carregue todo arquivo do conjunto de referência pelo GRF (`new Act(bytes)`, `new Spr(bytes)`, `new Pal(bytes)`) e imprima, por arquivo: versões, contagens e tamanhos de frames indexados e true-colour, as primeiras linhas de um frame (ordem das linhas), o índice 0 da paleta, o `AnimationSpeed` e a contagem de frames de cada ação, e para alguns frames todo campo de camada, `SoundId` e âncoras. Escolha o monstro true-colour para o conjunto de referência. Escreva em `plan.md` §4.1 uma linha por campo de `RoSpr`/`RoAct`/`RoPal` com o membro do GRF de onde vem, a ordem das linhas e os membros não usados. (FR-1, FR-3, FR-7)
  *Done when:* todo campo tem seu membro do GRF no `plan.md`, a ordem das linhas está registrada e o script descartável foi apagado.
- [x] **T0.2** Verificação das regras (plano §4.3). Em um script de editor descartável, desenhe frames do conjunto de referência como sprites descartáveis sob as regras candidatas e produza imagens e gravações curtas para o owner comparar com o visualizador de referência: a origem nos pés sobre uma célula GAT, offsets (Y para baixo), eixo do espelhamento, sinal da rotação, escala, tonalização, ordem de desenho, tempo do frame, loop; meça pixels por unidade a partir da altura de um monstro contra células GAT; verifique se os arquivos de efeito de 8 ações são direcionais. Para qualquer regra que difira, mude a regra (não o sprite) e repita. Registre o valor final de cada regra em `plan.md` §4.3. (FR-1, FR-3, FR-5, FR-6)
  *Done when:* o owner confirmou toda regra a partir das imagens, a tabela em `plan.md` contém os valores finais e o script descartável foi apagado.
- [x] **T0.3** Spike da API do Unity (plano §4.2, R3). Em um script de editor descartável: escreva um PNG RGBA32 pequeno e um PNG R8; fatie o primeiro em sprites nomeados com `ISpriteEditorDataProvider` (pivô no centro, PPU escolhido, malha de retângulo completo); anexe o segundo como textura secundária `_IndexTex`; reimporte duas vezes e confirme que ids de sprite, nomes, retângulos e a textura secundária não mudaram; renderize um sprite com um shader descartável que lê `_IndexTex` e uma textura de paleta por um `SpriteRenderer`. Registre as chamadas de API e qualquer ressalva do Unity 6000.7 em `plan.md` §4.2. (FR-1, FR-7, FR-9)
  *Done when:* a renderização com paleta funciona a partir de uma folha, os ids são estáveis entre reimportações, as ressalvas estão no `plan.md` e o script descartável foi apagado.
- [x] **T0.4** Verificação de dados (plano §4.4 sprites estáticos). Com um script descartável, conte, em todo `sprite/`: ACT estáticos (1 ação, 1 frame, no máximo uma camada não vazia) e quantos deles têm offset de camada diferente de zero; ACT cuja contagem de ações não é múltiplo de 8. Registre as contagens em `plan.md` §4.4. (FR-11, FR-3)
  *Done when:* as contagens estão no `plan.md` e o script descartável foi apagado.

## Fase 1: Tipos de dados e leitores

- [x] **T1.1** Adicione `Editor/RoImport/Core/Sprites/RoSpr.cs`, `RoAct.cs`, `RoPal.cs` exatamente como o plano §4.1, os códigos de issue `UnsupportedSprVersion`, `UnsupportedActVersion`, `SpriteIndexOutOfRange`, `SpriteSheetTooLarge` em `RoIssueCode`, e um builder só para testes `Tests/EditMode/RoImport/Sprites/SpriteTestData.cs` (um sprite indexado com duas animações de 8 direções e direções repetidas, um sprite true-colour, um sprite misto, um ACT tipo arma com ações vazias e frames parcialmente vazios, um ACT estático, um com âncoras, um com eventos, um com índice fora do intervalo, um SPR de 100 frames). (FR-1, FR-3, FR-8)
  *Done when:* o projeto compila sem novo warning e um teste constrói cada amostra e verifica suas contagens.
- [x] **T1.2** Adicione `RoSprReaderTests`, `RoActReaderTests`, `RoPalReaderTests` (`NeedsData`, ignorados): o conjunto de referência é lido com os valores registrados pela T0.1; `SpriteType`/`SpriteIndex` por tipo; entrada truncada e vazia retornam false com um motivo e nunca lançam exceção. (FR-1, FR-3, FR-8)
  *Done when:* os testes compilam e são ignorados com `pending T1.3`.
- [x] **T1.3** Implemente `Editor/RoImport/Core/Formats/RoSprReader.cs`, `RoActReader.cs`, `RoPalReader.cs` com os membros do GRF da T0.1. (FR-1, FR-3, FR-8)
  *Done when:* `[Ignore]` removido, os testes passam e `RoArchitectureTests` ainda passa (nenhum parse de bytes adicionado).

## Fase 2: Assembly de runtime

- [x] **T2.1** Crie `Scripts/Sprites/Uninarok.Sprites.asmdef`, `SpriteAnimation.cs` (plano §4.5, dados e `TryGetAction`), `SpriteMissingAction.cs`, e o assembly de testes `Tests/EditMode/Sprites/Uninarok.Sprites.Tests.asmdef` com `SpriteAnimationLookupTests`: dentro da contagem do arquivo → essa ação mesmo vazia; fora → `DrawNothing` false, cadeia de `Fallback`; arquivos não direcionais ignoram a direção. Adicione os novos asmdefs ao `RoArchitectureTests`. (FR-3, FR-5)
  *Done when:* o projeto compila sem novo warning e os testes de busca passam.
- [x] **T2.2** Adicione `SpriteActorTests` e `SpriteSystemTests` (ignorados): avanço de frame com `Speed`; renderers tocados só na troca de frame; frames vazios e camadas −1 escondem seus slots; slots não usados inativos; transformação da camada, flip, tonalização a partir dos dados com as regras do plano §4.3; âncoras em espaço local; `FrameEvent` uma vez por entrada de frame; `Play(…, restart: false)` mantém o frame; 1.000 atores custam zero alocação de GC por frame; desabilitar cancela o registro. (FR-3, FR-5, FR-6)
  *Done when:* os testes compilam e são ignorados com `pending T2.3`.
- [x] **T2.3** Implemente `SpriteActor.cs` e `SpriteSystem.cs` (plano §4.6), incluindo a orientação billboard no mesmo laço. (FR-3, FR-5, FR-6)
  *Done when:* `[Ignore]` removido e os testes da T2.2 passam.
- [x] **T2.4** Implemente o shader `Shaders/Sprites/RoSprite.shader` e `SpritePalette.cs` (plano §4.7) com `SpritePaletteTests`: um sprite renderizado com duas paletas difere por pixel, não cria textura e deixa pixels true-colour inalterados; sem paleta renderiza como a textura principal. (FR-7, FR-1)
  *Done when:* os testes passam e o shader compila para URP 17.7 sem warning.

## Fase 3: Folhas

- [x] **T3.1** Adicione `RoSpriteSheetPackerTests` e `RoSpriteSheetPixelsTests` (ignorados): layout determinístico; sem sobreposição; dentro dos limites; tamanho potência de dois ≤ 4096; padding preenchido por sangria de borda; 100 frames → um layout; ordem dos slots indexado e depois true-colour; paleta aplicada; índice 0 transparente qualquer que seja o seu alfa; true-colour mantém o alfa; a textura de índices contém índices apenas para pixels indexados. (FR-1, FR-7, FR-9)
  *Done when:* os testes compilam e são ignorados com `pending T3.2`.
- [x] **T3.2** Implemente `Editor/RoImport/Core/Sprites/RoSpriteSheetPacker.cs` e `RoSpriteSheetPixels.cs`. (FR-1, FR-7)
  *Done when:* `[Ignore]` removido e os testes da T3.1 passam.
- [x] **T3.3** Implemente `Editor/RoImport/Editor/Sprites/RoSpriteSheetWriter.cs` e `RoSpriteOutputPaths.cs` com a API da T0.3 (configurações de textura do plano §4.2, sprites `f<slot>`, pivô no centro, PPU de `RoSpriteRules`, `_IndexTex` opcional), e um teste que escreve uma folha sintética e lê de volta configurações, nomes, retângulos, pivôs e a textura secundária. (FR-1, FR-7, FR-9)
  *Done when:* o teste passa e uma segunda escrita deixa os PNGs idênticos byte a byte e os ids de sprite inalterados.
- [x] **T3.4** Implemente `Editor/RoImport/Editor/Sprites/RoSpriteSheetIndex.cs` (hash de conteúdo → caminho da folha e flag de índice, JSON ao lado dos ledgers, ordenado, escrito apenas quando muda) com testes: busca, adição, promoção para textura de índices, arquivo determinístico. (FR-2, FR-9)
  *Done when:* os testes passam.

## Fase 4: Regras e compilador

- [x] **T4.1** Adicione `RoSpriteRulesTests` e `RoActCompilerTests` (ignorados): a tabela do plano §4.3 fixada com os valores da T0.2; o achatamento mantém todo campo de camada; slots calculados a partir de tipo e índice; ações idênticas armazenadas uma vez e mapeadas; ações vazias e frames parcialmente vazios mantidos; ms do frame = speed × 25; flag direcional; eventos e âncoras mantidos. (FR-3, FR-4, FR-5, FR-6)
  *Done when:* os testes compilam e são ignorados com `pending T4.2`.
- [x] **T4.2** Implemente `Editor/RoImport/Core/Sprites/RoSpriteRules.cs` e `RoActCompiler.cs` (produz os arrays de `SpriteAnimation`). (FR-3, FR-4, FR-5, FR-6)
  *Done when:* `[Ignore]` removido e os testes da T4.1 passam.

## Fase 5: Conversores, menu e pré-visualização

- [x] **T5.1** Adicione `RoSpriteConverterTests` (ignorados): um par sintético converte em uma folha e uma animação nos caminhos do plano §3; um segundo SPR idêntico byte a byte reaproveita a folha; um ACT converte contra o SPR de outro arquivo; um índice fora do intervalo, um arquivo corrompido, um SPR ausente e uma versão não suportada geram cada um uma issue e nenhuma saída; um ACT estático gera um sprite e nenhum asset de animação (um com offset recebe seu sprite com offset); a segunda execução `Skipped`; a execução forçada mantém GUIDs, ids de sprite e bytes; um SPR alterado reconverte os ACT que o usam. (FR-2, FR-8, FR-9, FR-11)
  *Done when:* os testes compilam e são ignorados com `pending T5.2`.
- [x] **T5.2** Implemente `Editor/RoImport/Editor/Sprites/RoSpriteConverter.cs`, `RoSpriteOptions`, `RoImportContext.Sprite(act, spr, options)`, `RoImport.Sprite(string)`, `RoJobKind.Sprite` e a entrada no registro; o material compartilhado `Art/_materials/sprite_default.mat`. (FR-2, FR-3, FR-8, FR-9, FR-11)
  *Done when:* `[Ignore]` removido e os testes da T5.1 passam.
- [x] **T5.3** Implemente `RoPaletteConverter.cs`, `RoJobKind.Palette`, `RoImport.Palette(string)`, com `RoPaletteConverterTests` (256 × 1, índice 0 transparente, configurações); adicione os dois tipos à janela e os itens de menu `Tools/Ragnarok/Convert Sprite Folder…` e `Convert All Palettes`. (FR-7)
  *Done when:* os testes de paleta passam e um sprite e uma paleta sintéticos convertem pela janela e pelo menu com progresso e cancelamento funcionando.
- [x] **T5.4** Implemente `SpriteAnimationEditor.cs` e `RoSpritePreviewWindow.cs` (plano §4.8). (FR-10)
  *Done when:* em um sprite de referência convertido o inspetor mostra suas contagens, a pré-visualização o reproduz, o seletor de direção, o passo, a velocidade, a política de ação ausente e o slot de paleta funcionam, e as âncoras são desenhadas; screenshots no PR.

## Fase 6: Dados reais

- [x] **T6.1** Adicione `RoSpriteReferenceTests` (`NeedsData`): o conjunto de referência converte sem falha; folhas = hashes de SPR distintos; ações armazenadas ≤ ações do arquivo; as ações de walk da arma são vazias e as de ataque não; o ícone de skill e o item no chão são sprites. (FR-1 a FR-9, FR-11)
  *Done when:* os testes passam nos dados do owner.
- [x] **T6.2** Execução de amostra (alterada pelo owner em 2026-11-19 a partir da execução com todos os dados: "all classes, poring, fabre, lunatic and some basic weapons like knife, main gauche, sword, club"): converta todo ACT de corpo sob `sprite/인간족/몸통/` com paletas, os ACT de arma de toda classe para adaga `_단검`, main gauche `_1207`, espada `_검` e clava `_클럽` (com seus rastros `_검광`), e `몬스터/poring`, `fabre`, `lunatic`, para dentro do projeto. Registre contagens, issues, tempo, folhas, pixels, memória, disco e uma segunda execução, e extrapole para o conjunto inteiro para R1. (FR-2, FR-8, FR-9)
  *Done when:* todo arquivo da amostra converte ou sua falha é uma issue listada, a segunda execução pula tudo e os números estão em `plan.md` §9.
- [x] **T6.3** Importação mínima de dados (alterada pelo owner em 2026-11-19 a partir da execução com todos os dados: "I'll run full data later if needed or I'll import only specific assets"): a amostra da T6.2 mais todo ACT de cabeça sob `sprite/인간족/머리통/` com paletas (85, 0 falhas, 55 s), convertida localmente e não commitada. A execução completa (`Tools/Ragnarok/Convert Sprite Folder…` em `sprite/`, `Convert All Palettes`) fica a cargo do owner, sob demanda. (FR-2, FR-8, FR-9)
  *Done when:* o conjunto mínimo converte sem falha e a execução completa continua disponível pelo menu.

## Fase 7: Verificar e encerrar

- [x] **T7.1** Verificação visual contra o visualizador de referência para todo o conjunto de referência: layout, tempo, direção, espelhamento, rotação, sem fundo nem franja em chão claro e escuro em 1× e 4×, um sprite de pé sobre uma célula GAT, a âncora de cabeça de um corpo acompanhando o corpo, uma arma oculta ao andar e exibida ao atacar, um corpo com duas paletas de roupa a partir de uma folha. (FR-1, FR-3, FR-5, FR-6, FR-7)
  *Done when:* gravações ou screenshots estão no PR e o owner marca cada caso como coincidente.
  *Resultado (owner, 2026-11-19):* layout, tempo, direção, espelhamento, rotação, paletas, a âncora de cabeça e a arma oculta/exibida coincidem. Dois achados vão para specs posteriores (`BACKLOG.md`): a espada desenhada atrás da cabeça (ordem das partes, spec de composição), e pés abaixo da origem do ACT afundando no chão sob uma câmera inclinada; a variante E (voltar-se para a câmera, mover-se em direção a ela mantendo o tamanho) está aprovada como boa, para a spec de exibição.
- [x] **T7.2** Orçamento: em uma build de desenvolvimento, coloque 300 atores (uma mistura do conjunto de referência) e registre o tempo do laço do `SpriteSystem`, o custo de renderização e a alocação gerenciada por frame, em tela e fora de tela. Se estourar o orçamento, abra o fallback D5 como item do plano. (FR-3)
  *Done when:* os números estão no PR, o `GC.Alloc` em regime estável é zero e o owner aceita o orçamento ou o fallback é aberto.
- [x] **T7.3** Encerramento: verifique cada FR contra testes e evidências; defina `spec.md`, `plan.md` e `tasks.md` como `Implemented`; mova as pendências (limpeza de folhas não usadas, exportação de clips para Timeline, compressão de textura se pendente) para `docs/specs/BACKLOG.md`.
  *Done when:* a tabela de rastreabilidade do plano tem um teste aprovado ou evidência registrada para cada FR e as pendências estão em `BACKLOG.md`.

---

## Verificação de cobertura (FR → tarefas)

| FR | Tarefas |
|---|---|
| FR-1 | T0.1, T0.2, T0.3, T1.1, T1.2, T1.3, T2.4, T3.1, T3.2, T3.3, T6.1, T7.1 |
| FR-2 | T3.4, T5.1, T5.2, T6.1, T6.2, T6.3 |
| FR-3 | T0.1, T0.2, T0.4, T1.1–T1.3, T2.1–T2.3, T4.1, T4.2, T5.2, T6.1, T7.1, T7.2 |
| FR-4 | T4.1, T4.2, T6.1 |
| FR-5 | T0.2, T2.1–T2.3, T4.1, T4.2, T6.1, T7.1 |
| FR-6 | T0.2, T2.2, T2.3, T4.1, T4.2, T7.1 |
| FR-7 | T0.1, T0.3, T2.4, T3.1–T3.3, T5.3, T7.1 |
| FR-8 | T1.1–T1.3, T5.1, T5.2, T6.2, T6.3 |
| FR-9 | T0.3, T3.1, T3.3, T3.4, T5.1, T5.2, T6.2, T6.3 |
| FR-10 | T5.4 |
| FR-11 | T0.4, T5.1, T5.2, T6.1 |

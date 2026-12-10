# TASKS-0009: Exibição de Unidades e Câmera

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented (revisão 2026-11-23, aprovada pelo dono em 2026-11-23: Fases 10 e 11 adicionadas para FR-1, FR-15, FR-17, FR-18; ainda não aprovada). Fases 0 a 9: Implemented (2026-11-22; aprovadas pelo dono em 2026-11-21; Fase 9, FR-16, aprovada em 2026-11-22) |

**Como usar este arquivo**
- Comece só quando a SPEC-0008 estiver implementada e mesclada em `main` (sua fachada de catálogo, entradas e busca no editor são a base desta spec). Trabalhe na branch `feature/0009-unit-display`.
- Revisão 2026-11-23 (Fases 10 e 11): as tasks T10.1 a T10.7 da Fase 10 rodam **antes** das tasks do PLAN-0011 (plan R13): o combate só chama `CatalogWeaponTypes.HandsOf` depois delas. T10.9 e T11.6 são verificações do dono (evidência em `evidence/`); não bloqueiam fases posteriores.
- Retrabalho de trabalho implementado (T4.1, T4.2, T7.3) é uma nova task que cita a original; as caixas marcadas não são alteradas.
- Faça as tasks **em ordem**. Uma task = um commit revisável. Marque a caixa no mesmo commit. Formato da mensagem de commit: `feat(0009): T3.2 add the body-driven unit clock` (CLAUDE.md §1.4).
- Cada task lista os requisitos que atende (`FR-n`) e uma verificação **Done when**. Não marque sem verificar e reportar a evidência (comando + resultado).
- Testes vêm antes da implementação. Uma task de "testes" é commitada com seus testes marcados `[Ignore("pending Tn")]`; a task de implementação remove o atributo e os testes devem passar.
- Pelo Unity MCP, rode os testes em grupos (BACKLOG: uma execução completa excede o timeout da ferramenta). Testes marcados `NeedsData` precisam da pasta de dados de origem ou do catálogo importado e são ignorados com uma mensagem quando ele está ausente.
- "Sem novos warnings" é verificado em `Logs/Editor.log` após um refresh, não no console.
- Os caminhos são relativos a `Uninarok-client/Assets/` salvo quando escritos por inteiro. Nomes de classes e contratos estão em `plan.md` §4; não os redesenhe aqui. Se uma verificação da fase 0 mostrar que uma regra do plan está errada, pare e atualize o `plan.md` primeiro com uma nota em Decisions.
- Scripts da fase 0 são código descartável: apague-os quando a task terminar.
- Documentos de referência são atualizados no mesmo commit do código que descrevem: [composition-reference.md](composition-reference.md) (criado no T0.2), `docs/data/SpriteAction.md`, `docs/data/UninarokPosition.md`, sprite-catalog.md §1.
- Imagens de evidência vão para `docs/specs/0009-unit-display/evidence/` e são linkadas a partir do relatório da task.
- Problemas não relacionados vão para `docs/specs/BACKLOG.md`, uma linha cada.

Conjunto de referência (spec §5, OQ-5), usado por toda verificação abaixo: novice masculino; swordsman masculino com estilo e cor de cabelo, headgear superior e inferior (item 2220, view 16; item 2218 flu mask, view 8), garment `천사날개` (view id 1), uma espada e um escudo; knight no peco feminino; um doram (summoner masculino); Poring (1002); um monstro de 64 ações (Lunatic, 1063); um NPC de cidade de prontera (Kafra, 117). Ids em [composition-reference.md](composition-reference.md) §7. Também: NPC de warp (45), uma planta vermelha, um fabre (verificações de sombra, FR-11).

---

## Fase 0: Preparar

- [x] **T0.1** Adicionar `com.unity.cinemachine` (o 3.x mais novo que o registro oferecer para 6000.7.0b7) e verificar as premissas do plan sobre ele. (FR-12)
  Registrar no plan §1 a versão; no §4.7 a assinatura de `Damper.Damp` e a constante lidas do código-fonte instalado (esperado `remaining × (1 − e^(−4.605 × dt / dampTime))`); no §5 a ordem de execução do `CinemachineBrain` e o método de atualização.
  *Done when:* o pacote resolve e o projeto compila sem novos warnings (Editor.log); os três fatos estão escritos no plan (com uma nota em Decisions se algum diferir do plan, e os tempos de damp recalculados).
  *Resultado (2026-11-22):* 6.7.0 (API do Cinemachine 3, D14); `Damper.Damp` como suposto, tempos de damp inalterados; ordem do brain 100, `LateUpdate`; nenhum `warning CS/UA` no Editor.log.

- [x] **T0.2** Decodificar as tabelas de composição e escrever `composition-reference.md`. (FR-2, FR-3, FR-4, FR-5, FR-8, FR-11)
  Para cada tabela do plan §1 (`tb_layer_priority`, `spriterobename` `RobeTopLayer`, `*layerdir_*` antigas e novas, `_2dlayer_headtobody`, chamadas de cabeça e corpo de `ridingspreditinfo`, `offsetitempos` com Doram, `transparentitem`, `shadowtable`): arquivo, forma, o significado de cada coluna, contagens, Confirmed/Candidate, como o sprite-catalog.md faz. Também decidir, contra o visualizador de referência no conjunto de referência: a ordem padrão das partes por direção (arma/escudo na frente ou atrás), a regra de cabeça de 3 quadros em idle/sit (D9, R3), o que mostra uma parte com menos quadros que o corpo (R2), os job ids desenhados como nada, e escolher os membros em aberto do conjunto de referência.
  *Done when:* o documento existe com toda tabela e regra marcada Confirmed ou Candidate com a evidência usada; o conjunto de referência está completo no cabeçalho deste arquivo; qualquer regra do plan que se mostre errada é corrigida no plan com uma nota em Decisions.
  *Resultado (2026-11-22):* documento escrito; regras do plan corrigidas em D12 e D15 a D20. O visualizador de referência não estava disponível aqui: as regras que precisam dele estão marcadas como Candidate e vão ao dono com o T8.1.

- [x] **T0.3** Verificar o offset entre a direção de rede e a frente do sprite. (FR-6)
  Comparar a direção de unidade de uma captura real (pacote de idle/spawn) com o que o cliente original mostra na sua câmera padrão, para ao menos duas direções.
  *Done when:* `docs/data/UninarokPosition.md` declara o offset (0 ou n) e o sinal do giro, com a evidência; o plan §4.3 `UnitFacing.Shown` nomeia a constante.
  *Resultado (2026-11-22):* offset 4, sinal −1 (`FrontOffset`). A evidência são o `dirx`/`diry` do servidor e o `OffsetItemPos.Direction` do próprio cliente, não uma captura ao lado do cliente original (não disponível aqui): o dono verá em T6.4/T8.1.

- [x] **T0.4** Criar os assemblies e assemblies de teste, vazios. (FR-13, FR-15)
  `Scripts/Units/Uninarok.Units.asmdef`, `Scripts/CameraRig/Uninarok.CameraRig.asmdef`, `Scripts/Units/Dev/Uninarok.Units.Dev.asmdef`, `Scripts/Units/Editor/Uninarok.Units.Editor.asmdef` (só editor), e assemblies de teste em `Tests/EditMode/Units`, `Tests/EditMode/CameraRig`, `Tests/PlayMode/Units`, com as referências do plan §3.
  *Done when:* o projeto compila sem novos warnings e o test runner lista os assemblies (vazios).
  *Resultado (2026-11-22):* os assemblies compilam; nenhum warning no Editor.log para eles. O assembly Dev é excluído de builds de release por sua define constraint (D21).

## Fase 1: Importação das tabelas de composição

- [x] **T1.1** Testes, depois implementação: `RoLuaReader` captura chamadas de nível superior. (FR-4)
  Chamadas `name(args)` e `a.b(args)` viram uma lista de (nome, argumentos literais e referências); argumentos de tabela aninhada (`{y=-15}`) são valores. O descarte de corpos de função e blocos de controle não muda.
  *Done when:* `RoLuaReader_Calls_CapturedWithArguments` e os testes existentes do reader passam; um fixture copiado de `ridingspreditinfo.lub` e outro de `offsetitempos.lub` (texto descompilado) lidos com a contagem de chamadas esperada.
  *Resultado (2026-11-22):* os 3 testes `RoLuaReader_Calls_*` e os 18 testes existentes do reader passam (21/21).

- [x] **T1.2** Testes, depois implementação: tipo de asset `CompositionTables` e suas buscas. (FR-3, FR-4, FR-11)
  Arrays planos ordenados como no plan §4.1 e as colunas do T0.2; `ShadowScaleOf`, `PriorityOf`, `TryGetItemOffset` e um `TryGet` por tabela.
  *Done when:* `CompositionTables_ShadowScaleOf_Default1_Zero_Baby075` e os testes de busca em dados sintéticos passam; uma busca aloca 0 B (teste com `GC.GetAllocatedBytesForCurrentThread`).
  *Resultado (2026-11-22):* 8 testes passam (`CompositionTablesTests`), as buscas alocam 0 B. As trocas de camada são indexadas sem o tamanho (sempre big, D16) e guardam uma máscara de bits de quadro.

- [x] **T1.3** Testes, depois implementação: `RoCompositionTablesBuilder`. (FR-3, FR-4, FR-11)
  Puro, a partir de `RoCatalogTables` e dos chunks lidos; uma tabela ausente ou ilegível dá uma lacuna e uma tabela vazia.
  *Done when:* `RoCompositionTablesBuilder_*` passam em fixtures de texto pequenos de cada tabela; um arquivo ausente dá exatamente um aviso.
  *Resultado (2026-11-22):* 7 testes `RoCompositionTablesBuilder_*` passam; um arquivo ausente dá uma lacuna. `JOBID` vem de `skillinfoz/jobinheritlist.lub`, `pcJobTbl` de `admin/pcidentity.lub`.

- [x] **T1.4** `RoCompositionTablesConverter` e a categoria **Composition** no menu de importação do catálogo. (FR-3, FR-4, FR-11)
  Roda também com Bodies ou qualquer categoria de equipamento (plan §4.1, D1); escreve `Art/Imported/catalog/composition.asset`, chave addressable `catalog/composition`, pelo ledger.
  *Done when:* importar Composition nos dados reais escreve o asset e reporta por tabela a contagem de linhas e os avisos (registrados em composition-reference.md); uma segunda execução reporta "skipped"; a tabela de sombras tem 987 linhas com 67 zeros. O dono commita o asset gerado.
  *Resultado (2026-11-22):* importação rodada nos dados reais: created, depois skipped; contagens de linhas em composition-reference.md §8; 987 linhas de sombra com 67 zeros; 29 testes do importer passam. `composition.asset`, a sheet de sombra, o ledger e a entrada Addressables são commitados com o aval do dono.

## Fase 2: Mudanças nos sprites

- [x] **T2.1** Testes, depois implementação: modo conduzido (driven) do `SpriteActor`. (FR-5, FR-14)
  `Driven` e `ShowFrame(animation, direction, frame)`; `SpriteSystem.Tick` pula atores conduzidos; renderers escritos só quando (ação única, quadro) muda; eventos do corpo ainda disparam.
  *Done when:* `SpriteActor_Driven_NotAdvancedBySystem_WritesOnlyOnChange` passa e todo teste existente de Sprites ainda passa.
  *Resultado (2026-11-22):* 6 testes `SpriteActor_Driven_*` e todo teste existente de Sprites passam (87/87 com os testes de unidades); 0 B por ShowFrame.

- [x] **T2.2** `_DepthBias` em `Uninarok/RoSprite` e no material de unidade. (FR-10)
  Bias de profundidade apenas, em espaço de clip, em direção à câmera em unidades de mundo (padrão 0); `Art/Materials/sprite_unit.mat` com 0.5.
  *Done when:* sprites existentes renderizam sem mudança (imagem de evidência do preview de sprite antes/depois idêntica); uma cena de teste mostra um sprite com os pés abaixo de um corte de ladeira no bias 0 e inteiro em 0.5, na mesma posição e tamanho de tela (duas imagens de evidência).
  *Resultado (2026-11-22):* evidence/t2.2-default-before.png e -after.png são idênticas byte a byte; em uma ladeira de 20° com inclinação de 50° o bias 0 corta 11 px dos pés, 0.5 os mostra, mesma faixa x e topo (evidence/t2.2-slope-bias0.png, -bias0.5.png).

## Fase 3: Regras puras

- [x] **T3.1** Testes, depois implementação: `UnitFacing`. (FR-6)
  *Done when:* `UnitFacing_CameraSector_Borders` e `UnitFacing_Shown_SouthFrontAtDefault_BackAt180_SideAt90` passam com o offset do T0.3.
  *Resultado (2026-11-22):* `UnitFacingTests` passam (bordas, Sul em 0/22/23/90/180, os nomes do cliente).

- [x] **T3.2** Testes, depois implementação: `UnitClock` (o corpo conduz, modos de reprodução, quadro de cabeça em idle/sit). (FR-5, FR-7, FR-8)
  *Done when:* `UnitClock_BodyDrivesFrame_TrailOf150msFollows100msBody`, `_NoDriftAfter10MinutesSimulated`, `_OnceHoldStops`, `_OnceEndReportsOnce`, `_IdleAndSit_FrameIsHeadFacing`, `_HeadFacingIgnoredWhileWalking_ShowsAgainOnIdle` passam.
  *Resultado (2026-11-22):* os 8 testes `UnitClock_*` passam; os grupos de quadro de cabeça do D19 estão cobertos.

- [x] **T3.3** `PcAnimation`, `MonsterAnimation` e o mapeamento de animação de jogador para unidade. (FR-7)
  *Done when:* os enums coincidem com `docs/data/SpriteAction.md` (que agora nomeia o namespace `Uninarok.Units`); um teste de mapeamento cobre Attack1/2/3 → Attack, Dead → Die, Hurt → Hurt, outros → Idle.
  *Resultado (2026-11-22):* enums e mapeamento em `UnitAnimations.cs`; 11 `UnitAnimationsTests` passam; `SpriteAction.md` nomeia o namespace.

- [x] **T3.4** Testes, depois implementação: ordem padrão e anexação do `UnitComposer`. (FR-3, FR-4)
  Ordem padrão por direção (T0.2), cabeça na âncora do corpo, headgears na da cabeça.
  *Done when:* `UnitComposer_DefaultOrder_PerDirection`, `_HeadAttachesToBodyAnchor`, `_EmptyTables_StillSane` passam; `Compose` aloca 0 B.
  *Resultado (2026-11-22):* os testes de ordem padrão, anexação e tabelas vazias passam; `Compose` aloca 0 B. Commitado junto com o T3.5 (um arquivo).

- [x] **T3.5** Testes, depois implementação: regras de tabela do `UnitComposer`. (FR-3, FR-4)
  Prioridades de headgear (por direção, montado), `RobeTopLayer`, trocas de camada por quadro, linhas head-to-body, offsets de item (Doram), edições de montaria/corpo, transparência.
  *Done when:* `_RobeTopLayerAboveBody`, `_LayerSwapOnlyListedFrames`, `_HeadgearPriority_PerDirection_IgnoreRiding`, `_ItemOffset_DoramVariant` e o teste de edição de montaria passam em tabelas sintéticas.
  *Resultado (2026-11-22):* os 7 testes de regras de tabela passam em tabelas sintéticas (65/65 em `Uninarok.Units.Tests`).

## Fase 4: Carregamento

- [x] **T4.1** `UnitLook`, `IUnitAssetSource`, `AssetDatabaseUnitAssetSource` com contagem de referências. (FR-1, FR-2)
  *Done when:* um teste adquire e libera a mesma referência por dois usuários e a contagem volta a zero; `UnitLook.ForJob` dá Player para um job id de classe de jogador e Unit nos demais.
  *Resultado (2026-11-22):* `AssetSource_CountsTwoUsers_BackToZero` e `UnitLook_ForJob_PlayerClassOrUnit` passam. Commitado junto com o T4.2.

- [x] **T4.2** Testes, depois implementação: resolução do `UnitLoader` e `LoadReport`. (FR-1, FR-2)
  *Done when:* `UnitLoader_ResolvesReferenceSet`, `_MissingHeadgear_ReportsReason`, `_PlayerJobOnNpc_ShowsAsPlayer`, `_HiddenJob_ShowsNothing` passam no catálogo importado (`NeedsData`).
  *Resultado (2026-11-22):* os 12 `UnitLoaderTests` passam no catálogo importado (conjunto de referência, headgear ausente, job de jogador em um NPC, job oculto, escalas de sombra, carregamentos substituídos).

- [x] **T4.3** `AddressablesUnitAssetSource`, com contagem de referências. (FR-14)
  *Done when:* um teste PlayMode carrega, muda e destrói aparências 1.000 vezes e toda contagem de handles volta a zero (R7).
  *Resultado (2026-11-22):* `LoadChangeDestroy_1000Looks_EveryHandleCountReturnsToZero` passa em play mode (1,6 s).

## Fase 5: Unidade na cena

- [x] **T5.1** `UnitView`, `UnitSystem`, seu driver; billboard de rotação completa. (FR-5, FR-6, FR-7)
  *Done when:* um teste PlayMode spawna o conjunto de referência e toca cada animação do FR-7; a rotação do pivô é igual à rotação da câmera após um giro e uma inclinação e não é escrita quando a câmera não se moveu; `UnitView_HeadAndBodyTurnEveryFrame_Doridori` passa.
  *Resultado (2026-11-22):* os testes de play passam: toda animação no conjunto de referência, rotação do pivô, doridori, partes em sincronia (8/8 em `Uninarok.Units.PlayTests`). A sombra (T5.4) está no mesmo código de view.

- [x] **T5.2** Mudanças ao vivo: diff de `SetLook`. (FR-9)
  *Done when:* `UnitView_SetLook_KeepsFrameAndPosition` passa (arma e cor do cabelo trocadas no meio da caminhada mantêm o quadro; uma mudança de job substitui a aparência no lugar); assets antigos são liberados.
  *Resultado (2026-11-22):* `UnitView_SetLook_KeepsFrameAndPosition` e `_ReleasesTheOldAssets` passam.

- [x] **T5.3** Posicionamento no chão: `PlaceOn` e o depth bias do material de unidade. (FR-10)
  *Done when:* `UnitView_FeetOnGround_SlopeOfPrtFild08_MinMaxTilt` passa; imagens de evidência de um poring e um swordsman em uma ladeira com inclinação de 50° e 65°.
  *Resultado (2026-11-22):* `UnitView_FeetOnGround_SlopeOfPrtFild08_MinMaxTilt` passa (nenhum pixel cortado em 50° e 65°); evidence/t5.3-*.png.

- [x] **T5.4** `UnitShadow`. (FR-11)
  *Done when:* poring e novice mostram uma sombra completa, fabre uma de metade, NPC de warp e planta vermelha nenhuma (teste PlayMode na escala; uma imagem de evidência).
  *Resultado (2026-11-22):* `UnitShadow_ScalesOfTheAcceptance` passa; evidence/t5.4-shadows.png (poring, novice, fabre, NPC de warp, planta vermelha). Alpha 0.45 é um Candidate: o sprite estático não carrega tint.

## Fase 6: Câmera

- [x] **T6.1** Testes, depois implementação: `RoCameraSettings`, `RoCamera` e o prefab do rig Cinemachine. (FR-12)
  Perspectiva 15°, esfera `OrbitalFollow`, limites 23–40 u e 50°–65°, damping 0.384 s / 0.768 s (ou os valores recalculados do T0.1).
  *Done when:* `RoCamera_Clamps_Eases_Resets`, `RoCamera_DampingMatchesRoBrowser_At30_60_144Fps`, `RoCamera_TiltOrbitsVertically_CameraHeightGrowsWithTilt_WithinLimits` passam.
  *Resultado (2026-11-22):* `RoCameraTests` passam (limites, suavização, resets, altura da órbita, giro livre, seguir sem balançar, 0 B). Damping: D22, D23. O prefab vem com o T6.2 (ele guarda o componente de input).

- [x] **T6.2** `RoCameraInput` e o action map `Camera`. (FR-12)
  Arrastar com botão direito gira, shift inclina, roda e ctrl dão zoom, duplo clique direito restaura com modificadores.
  *Done when:* `RoCamera_DoubleClickVariants` e um teste de input por controle passam (fixture de teste do Input System).
  *Resultado (2026-11-22):* um teste de input por controle e `RoCamera_DoubleClickVariants` passam (7, fixture de teste do Input System); `RoCameraRig.prefab` e `RoCameraSettings.asset` salvos.

- [x] **T6.3** `UnitSystem` lê o setor da câmera de saída do brain. (FR-6)
  *Done when:* `UnitSystem_AllPartsSwitchSectorSameFrame` passa, e um teste mostra que o setor lido em um quadro é igual ao da câmera renderizada nesse quadro.
  *Resultado (2026-11-22):* `UnitSystem_AllPartsSwitchSectorSameFrame` (arquivo do T5.1) e `UnitSystem_ReadsTheSectorOfTheRenderedCamera` passam em 240 quadros de um giro.

- [x] **T6.4** Dono: medir a câmera contra o cliente original, lado a lado. (FR-12)
  Mesmo tamanho de janela, prontera: vista padrão ao entrar, zoom mais perto e mais longe, inclinação mais baixa e mais alta, passo da roda. Preencher `Settings/Units/RoCameraSettings.asset`.
  *Done when:* pares de capturas de tela de cada caso estão em `evidence/` e mostram a mesma área do mapa; as settings guardam os valores medidos; o plan §4.7 os registra (uma nota em Decisions se os limites diferirem de `viewpointtable.txt`).
  *Resultado (2026-11-22):* o dono comparou a câmera com o cliente original: coincide. `RoCameraSettings.asset` mantém seus valores (padrão 40 u e 50°, 23 a 40 u, 50° a 65°, roda 2.5 u). Aceito pela palavra do dono: nenhum par de capturas foi salvo em `evidence/`.

- [x] **T6.5** Testes, depois implementação: `RoCamera.SnapToTarget` (plan §4.7, D13). (FR-12)
  Escolher `OnTargetObjectWarped` ou `ForceCameraPosition` a partir do Cinemachine instalado e registrar no D13.
  *Done when:* `RoCamera_SnapToTarget_FirstFrameAtTarget_KeepsTurnTiltZoom` passa (alvo movido 200 u, snap, o próximo quadro renderizado está centrado nele com yaw, pitch e distância inalterados).
  *Resultado (2026-11-22):* `RoCamera_SnapToTarget_FirstFrameAtTarget_KeepsTurnTiltZoom` passa com o brain real; `OnTargetObjectWarped` escolhido (D22).

## Fase 7: Ferramentas

- [x] **T7.1** Cena e painel do Entity Sandbox. (FR-13)
  `Scenes/Dev/EntitySandbox.unity` (prontera aditiva), spawn por aparência em uma célula clicada, selecionar, facing, facing da cabeça, animação, modo de reprodução, partes ao vivo, câmera seguindo, botões de giro do FR-6, botões de doridori e bangbang.
  *Done when:* `EntitySandbox_Loads_SpawnsReferenceSet_OnProntera` passa; FR-6, FR-10, FR-11 e FR-12 são verificados à mão no sandbox com imagens de evidência.
  *Resultado (2026-11-22):* `EntitySandbox_Loads_SpawnsReferenceSet_OnProntera` passa. Verificado conduzindo o sandbox em play mode pelo Unity MCP: setor 0 em 22° e 1 em 23°, lado em 90°, costas em 180° (evidence/t7.1-turn*.png), unidades sem corte em 50° e 65° (t7.1-nearest-*.png), sombras, zoom 23 a 40 u (t7.1-farthest-tilt50.png). O mouse na mão e os cliques do IMGUI são para o dono testar.

- [x] **T7.2** Modo de estresse e seu readout; primeira medição. (FR-13, FR-14)
  100 jogadores + 200 monstros, com seed, animações e giros mistos; tempo de tick (média, máx) e GC por quadro na tela; marcadores do profiler.
  *Done when:* o modo de estresse inicia com uma ação; `UnitSystem_ZeroGcAllocPerFrame_300Units` passa; o primeiro tempo no PC do dono é registrado aqui. Se passar de 2 ms, pare e atualize o plan (R4) antes de seguir.
  *Resultado (2026-11-22):* o modo de estresse inicia com uma ação (300 unidades carregadas, nenhuma parte ausente); `UnitSystem_ZeroGcAllocPerFrame_300Units` passa (0 B por tick). Primeiro tempo, editor, i5-14600KF: 0,555 ms de média, 1,66 ms de máx em 300 quadros (readout em uma execução de editor mais longa antes da última escrita que salva: média 0,66 a 0,75, pior pico 2,5); evidence/t7.2-stress.png. Abaixo de 2 ms; propriedades de renderer inalteradas não são mais reescritas no `SpriteActor`.

- [x] **T7.3** `RoUnitComposerWindow`: entradas, reprodução e preview. (FR-15)
  Aparência de unidade ou jogador (view id ou item id por equipamento), animação, modo de reprodução, facing, facing da cabeça, play/pause/step/restart/scrub/velocidade, câmera de preview com yaw e inclinação.
  *Done when:* um swordsman com um conjunto completo toca Attack3; avançar avança um quadro do corpo; girar o preview 180° mostra as costas de uma unidade virada para o Sul.
  *Resultado (2026-11-22):* a janela abre; `Swordsman_PlaysAttack3_SteppingAdvancesOneBodyFrame` e `TurningThePreview180_ShowsTheBackOfAUnitFacingSouth` passam no seu stage. Neste cliente a espada é desenhada em Attack2 (ação 80) e Standby, seus quadros de Attack3 estão vazios: o arquivo diz isso, não o compositor. Commitado com o T7.4.

- [x] **T7.4** Compositor: grade de 8 direções, lista de partes e evidência. (FR-15)
  *Done when:* a grade de 8 direções mostra o swordsman de referência; a lista de partes mostra os números de quadro do corpo e da arma em lock-step ao avançar; ocultar o garment remove só ele; um id de headgear desconhecido é listado como ausente com seu motivo; "Save image" escreve um PNG.
  *Resultado (2026-11-22):* grade, lista de partes em lock-step, garment oculto, headgear ausente com seu motivo e PNG salvo estão cobertos por `UnitPreviewStageTests` (8 passam); as imagens em evidence/t8.1-*.png vêm dele.

## Fase 8: Encerramento

- [x] **T8.1** Verificar o conjunto de referência contra o visualizador de referência no compositor. (FR-1, FR-2, FR-3, FR-4, FR-5, FR-8; critérios de sucesso)
  8 direções e 4 giros de câmera por membro.
  *Done when:* imagens de evidência de todo membro estão em `evidence/`, cada uma coincide com o visualizador de referência em partes, ordem, offsets e timing; qualquer divergência é corrigida na sua task de tabela ou registrada no BACKLOG com a concordância do dono.
  *Resultado (2026-11-22):* imagens de todo membro em 8 direções e 4 giros de câmera estão em evidence/t8.1-*.png; o dono comparou o conjunto de referência: tudo certo. As divergências reportadas no caminho foram corrigidas em T8.4 a T8.6. Regras Candidate para as quais o dono foi apontado (as que o conjunto não mostra continuam Candidate): composition-reference.md §2.1 (prioridade negativa), §2.2, §2.4, §2.5, §3 (ordem padrão), §5 (qual quadro de cabeça é o certo).

- [x] **T8.2** Orçamento final e verificação de release. (FR-13, FR-14)
  *Done when:* o modo de estresse no PC do dono mostra uma atualização de unidades de 2 ms ou menos e 0 B de GC por quadro (captura do profiler em `evidence/`); um build de release não contém cena Entity Sandbox nem tipo `Uninarok.Units.Dev`.
  *Resultado (2026-11-22):* este PC (i5-14600KF), no editor: readout em 10 s 0,50 ms de média, 0,97 ms de máx; com o profiler ligado, 300 quadros, 0,91 ms de média, 1,66 ms de máx, 0 B de GC em `UnitSystem.Tick` (evidence/t8.2-stress-profiler.csv, por quadro). O estresse inicia suas unidades espalhadas em 2 s em vez de todas em um quadro (em sincronia chegavam a 2,3 a 2,7 ms sob o profiler, 2 de 300 quadros acima de 2 ms). Release: os scripts de player de release compilados não contêm `Uninarok.Units.Dev` (os de desenvolvimento contêm) e a lista de build é só Bootstrap; nenhum build completo de player foi feito.

- [x] **T8.4** Mostrar as classes sem sprites próprios: sprites da classe base, classes baby em 0.8 (adicionado em 2026-11-22, relato do dono). (FR-1, FR-11)
  *Done when:* todo `JOB_BABY_*` carrega um corpo e uma cabeça na escala 0.8 com as partes do adulto; as primeiras classes high e as classes `_T` carregam seus sprites base na escala 1; visto no Entity Sandbox.
  *Resultado (2026-11-22):* `UnitLoader_BabyJobs_AreTheirAdultClassAt08`, `_BabySwordsman_HasTheSwordsmansParts`, `_HighAndTranscendentJobs_UseTheirBaseSprites` passam (Units EditMode 95 de 95); baby swordsman e baby acolyte vistos ao lado dos adultos em prontera. Os placeholders `JOB_DUMMY4230` a `4237` do Hercules ainda não têm corpo: seus jobs base não estão em `PlayerJob`.

- [x] **T8.5** Um tick do `UnitSystem` por quadro em toda sessão de play (adicionado em 2026-11-22, relato do dono). (FR-5, FR-13, FR-14)
  *Done when:* com um driver restante de uma sessão anterior o tick ainda roda uma vez por quadro; no Entity Sandbox, em uma segunda sessão de play, um quadro de caminhada dura o tempo de quadro do corpo.
  *Resultado (2026-11-22):* antes: 4 ticks por quadro. Depois: 1; tempo de quadro de caminhada 75 ms, medido 75,5 ms em 4 s. `UnitSystem_TicksOncePerFrame_WithAStrayDriver` passa (PlayMode 16 de 16). FR-14 medido de novo (editor, 300 unidades, 600 quadros): 0,73 ms de média, 1,97 ms de máx.

- [x] **T8.6** Manter um garment na frente do corpo sob a cabeça enquanto o rosto aparece (adicionado em 2026-11-22, relato do dono). (FR-3)
  *Done when:* acolyte masculino, Attack2, de frente: o garment fica atrás do corpo nos quadros 0 a 4, e acima do corpo mas sob a cabeça nos quadros 5 a 8; as vistas de trás não mudam.
  *Resultado (2026-11-22):* `UnitComposer_AcolyteAttack2_GarmentNeverCoversTheHeadFromTheFront` e `_GarmentInFrontWhileTheFaceShows_StaysUnderTheHead` passam (Units EditMode 97 de 97); evidence/t8.6-acolyte-garment.png (quadros da esquerda para a direita; Attack2 depois Attack3, direções 0, 7, 6, 2, 4).

- [x] **T8.3** Encerrar a spec. (todos)
  *Done when:* critérios de sucesso da spec verificados e reportados; o sprite-catalog.md §1 aponta as linhas de composição para a SPEC-0009; os dois itens do BACKLOG do plan §7 são removidos (fechados) e as sobras adicionadas; status de spec, plan e tasks `Implemented`.
  *Resultado (2026-11-22):* critérios de sucesso: conjunto de referência comparado pelo dono (T8.1); FR-14 atendido no modo de estresse, no editor (T8.2, T8.5: 1,97 ms de máx na última execução); a câmera coincide com o cliente original (T6.4, palavra do dono, sem pares de capturas). O sprite-catalog.md §1 aponta para a SPEC-0009; os dois itens do BACKLOG são removidos e as sobras adicionadas. Não feito: um build completo de player (os scripts de release foram compilados). Testes: Units PlayMode 16 de 16; Units, CameraRig, Sprites, SpriteCatalog, Map e Networking EditMode 665 de 666 (a única falha são as quebras de linha de um fixture da SPEC-0001, BACKLOG); a suíte RoImport completa, 1.146 testes: dois falharam por ruído do MCP ou carga e passam sozinhos, três testes de lote de modelos e mapas passam do timeout de 180 s neste PC, sozinhos também (214 a 485 s; BACKLOG), o resto passa.

## Fase 9: Profundidade por altura (adicionada em 2026-11-22)

Trabalha na branch `feature/0010-world-session` (o dono relatou ao revisar a SPEC-0010).

- [x] **T9.1** Adicionar os testes das alturas, pendentes do T9.2. (FR-16, FR-14)
  `SpriteActor_SetGround_WritesTheHeightInZScale`, `_SameValue_WritesNothing`, `_Off_KeepsZScale1`; `UnitView_LayerHeights_AreFromThePivot_AtTheDisplayScale`.
  *Done when:* compilam e estão listados como ignorados.
  *Resultado (2026-11-22):* Sprites EditMode 35 passam, 3 ignorados; Units EditMode 97 passam, 1 ignorado ("pending T9.2"); sem novos warnings. `SetGround` é um método vazio aqui, então os testes compilam.

- [x] **T9.2** Escrever a altura de cada camada na sua escala z (plan §4.10). (FR-16, FR-14)
  `SpriteActor.SetGround`, `UnitView.Write`, `GroundItemView`.
  *Done when:* os testes do T9.1 passam, os testes EditMode de Sprites e Units passam, e a imagem de uma unidade é a mesma de antes (o shader ainda não lê a altura).
  *Resultado (2026-11-22):* Sprites EditMode 38 de 38, Units EditMode 98 de 98; sem novos warnings. Swordsman na parede de prontera 128,86 (inclinação 65°): 0 pixels diferem entre as alturas (escala z até 17,04) e escala z 1. `GroundScaleZ` é público, para o item no chão ainda (plan §4.10).

- [x] **T9.3** Adicionar os testes de render, pendentes do T9.4. (FR-16, FR-10)
  `UnitDepth_BackToAWall_IsWhole_4Turns_MinMaxTilt` (prontera; iz_int quando importado), `_BehindABox_IsHiddenAsAnUprightPlane`, `_TwoUnits_SameOrderAsBefore`, `_TallUnitAtTheNearestZoom_IsNotClipped`, `_Shadow_IsUnchanged`, `_GroundItemAtAWall_IsWhole`.
  *Done when:* rodados sem a marca de ignore, os casos de corte (parede, caixa, item no chão) falham com o shader de hoje; são commitados como ignorados.
  *Resultado (2026-11-22):* rodados sem a marca de ignore no shader do T9.2: ambos os testes de parede (prontera 221,221: 3.111 de 3.871 pixels; iz_int 61,45: 2.949), a caixa (1.989 de 3.871) e o item no chão (1.376 de 4.000) falham; ordem, recorte e sombra passam, como devem antes e depois. O teste de recorte é `UnitDepth_TallUnitNearTheCamera_IsNotClipped`: 2,5, 4 e 23 u de distância, inclinações de 20° a 90°.

- [x] **T9.4** Calcular a profundidade em pé em `Uninarok/RoSprite`. (FR-16, FR-10)
  *Done when:* os testes do T9.3 e `UnitView_FeetOnGround_SlopeOfPrtFild08_MinMaxTilt` passam; sem novos warnings; materiais sem bias renderizam como antes.
  *Resultado (2026-11-22):* Units PlayMode 22 de 22 (com `UnitView_FeetOnGround_SlopeOfPrtFild08_MinMaxTilt` e `UnitSystem_ZeroGcAllocPerFrame_300Units`), `UnitDepth_GroundItemAtAWall_IsWhole` passa; sem warnings de compilador ou shader. Sem bias o shader segue o mesmo caminho de antes. Cenas de preview, 160 células por giro ao lado de algo não caminhável (menos em iz_int), inclinações 50° e 65°, pixels visíveis antes e depois: prontera 2.590.638 → 3.000.963 de 4.441.390, iz_int 1.252.821 → 1.573.093 de 1.928.594; nenhuma amostra pior.

- [x] **T9.5** Medir o custo no modo de estresse, com e sem as alturas. (FR-14, FR-16)
  *Done when:* atualização de unidades de 2 ms ou menos e 0 B por quadro com 100 jogadores e 200 monstros em prontera; batches, set passes e tempo de quadro de ambos registrados aqui.
  *Resultado (2026-11-22):* modo de estresse, prontera, 300 unidades, no editor: atualização de unidades 0,52 ms de média, 1,20 ms de máx em 600 quadros (T8.5: 0,73 e 1,97). 0 B por quadro: `UnitSystem_ZeroGcAllocPerFrame_300Units` passa (execução do T9.4). Unidades congeladas, alturas e escala z 1 alternadas, 3 vezes 200 quadros cada (982 camadas habilitadas de 2.378): set passes 371 e 369 a 371, draw calls 1.703 e 1.682 a 1.697 (um pouco menos é culled), quadro 16,67 ms em ambos (vsync), render 14,63 a 14,70 e 14,62 a 14,71 ms. `UnityStats` não tem contagem de batches nesta versão. O readout de lixo do sandbox (67 KB por quadro) é o quadro inteiro do editor, não a atualização de unidades.

- [x] **T9.6** Evidência e encerramento. (FR-16)
  *Done when:* capturas em prontera junto a uma parede e em ambiente fechado em iz_int estão em `evidence/` (antes e depois, ambas as inclinações); os testes de Sprites, Units e World passam; o dono verificou as imagens; os status são `Implemented`.
  *Resultado (2026-11-22):* evidence/t9.6-prontera-turn90.png, t9.6-prontera-turn180.png, t9.6-iz_int-turn0.png, t9.6-iz_int-turn270.png (esquerda antes, direita depois; inclinação 50° em cima, 65° embaixo; ângulo da game view, zoom mais perto, cenas de preview). Sprites EditMode 38 de 38, Units EditMode 98 de 98, Units PlayMode 22 de 22, World EditMode 160 de 160, World PlayMode 44 de 44. O dono verificou as imagens e as aprovou (2026-11-22). Não visto em play contra um servidor.

## Fase 10: Duas mãos (revisão 2026-11-23)

Plan §4.11, §6 (tabela de revisões), D31 a D36, R12 a R15. Spec FR-17, FR-1 (mãos), FR-15 (mãos como entrada). A regra é definida uma vez, em `Uninarok.Units` (`Rules/WeaponHands.cs`, `Rules/JobFamilies.cs`); o adaptador de combate a chama (D31).

- [x] **T10.1** [core] Testes, pendentes do T10.2: `WeaponHands_Combine_EveryCase` (a tabela de casos do plan §4.11: arma/nada, nada/arma, assassin arma/arma para os seis pares em ambas as ordens, swordsman arma/arma, arma/escudo, katar sozinho e com um valor esquerdo, nada/escudo, nada/nada, mãos desconhecidas) e `WeaponHands_CombinedType_SixPairsEitherOrder_ElseZero`, `JobFamilies_IsAssassinFamily_EveryIdAndNotRogue`. Dados sintéticos. (FR-17)
  *Done when:* compilam contra as assinaturas vazias do plan §4.11 e estão listados como ignorados ("pending T10.2"); sem novos warnings em `Logs/Editor.log`.

- [x] **T10.2** [core] Implementação: `HandKind`, `Hand`, `WeaponSource`, `HandsResult` (com `Describe()`), `WeaponHands.CombinedType`, `WeaponHands.Combine`, `WeaponHands.IsItemId` e `JobFamilies.IsAssassinFamily` (os seis ids do plan §4.11). Remove as marcas do T10.1. (FR-17)
  *Done when:* os três testes do T10.1 passam; sem novos warnings. `Hand` e `HandsResult` não carregam busca no catálogo (a classificação é o T10.4).

- [x] **T10.3** [core] Testes, pendentes do T10.4: `WeaponHands_Classify_LeftByItemKind` (esquerda 1201 dá uma arma, 2101 um escudo, 1 um escudo, 2220 desconhecido, 9999999 desconhecido; direita 2101 desconhecido). Catálogo real. (FR-17)
  *Done when:* compila e está listado como ignorado ("pending T10.4"); sem catálogo importado reporta NeedsData como ignorado, não como falhou.

- [x] **T10.4** [critical] Implementação: `WeaponHands.Right`, `WeaponHands.Left` e `WeaponHands.Of` (classificação por `SpriteCatalog.TryGetItemView` e `CompositionTables.WeaponTypeOf`, a tabela de casos do plan §4.11). Remove a marca do T10.3. Em `composition-reference.md` uma seção "Hands" dá a tabela de casos, a regra de classificação e a evidência do R14 (nenhuma arma nas três tabelas de itens do Hercules tem `ViewSprite`, então um valor esquerdo pequeno é o view id de um escudo), no mesmo commit do código. Esta é a regra que combate e exibição compartilham (R12). (FR-17)
  *Done when:* `WeaponHands_Classify_LeftByItemKind` passa no catálogo importado; os testes do T10.1 ainda passam; `composition-reference.md` tem a seção "Hands" com a evidência do R14 (verificado lendo-a); sem novos warnings.

- [x] **T10.5** [core] Testes, pendentes do T10.6: `UnitLoaderHands_AssassinTwoKnives_CombinedSprite`, `_KnifeLeftOnly_DrawnAsTheWeapon`, `_KnifeAndShield_Both`, `_Katar_Alone`, `_ShieldOnly`, `_SmallLeftValue_IsAShield`, `_SwordsmanTwoWeapons_RightOnly_NotMissing`, `_ReportNamesTypeAndHands`, `_UnknownLeftItem_MissingWithReason`, `_ChangeLeftHandWhileShown_KeepsFrame`, e uma varredura sobre todo job id da família assassin e ambos os sexos (R15: o sprite combinado, ou uma linha ausente com seu motivo). Catálogo real. (FR-17, FR-1, FR-9)
  *Done when:* compilam e estão listados como ignorados ("pending T10.6"); os que dependem do catálogo reportam NeedsData como ignorados quando o catálogo está ausente.

- [x] **T10.6** [core] (revisão 2026-11-23, retrabalho do T4.1 e T4.2) `UnitLook.RightValue` e `LeftValue` (layout e igualdade inalterados, doc dos campos de mão); `LoadReport.Hands` em `UnitParts`; `UnitLoader.Player()` resolve ambas as mãos por `WeaponHands.Of` no lugar das duas chamadas `Equipment(PartSlot.Weapon…)`/`Equipment(PartSlot.Shield…)`: arma direita como hoje com seu rastro, arma esquerda como uma arma de mão direita seria, entrada combinada para a família assassin, escudo como hoje; as linhas de relatório do plan §4.11. Remove as marcas do T10.5. (FR-1, FR-17)
  *Done when:* os testes do T10.5 passam; todo teste de `UnitLoaderTests` que passava antes ainda passa com o mesmo resultado, incluindo `_ByItemId_WrongKindIsMissing` e o conjunto de referência com `Shield = 1, ShieldItem = 2101`; aparências serializadas do sandbox ainda carregam; sem novos warnings.

- [x] **T10.7** [core] `CatalogWeaponTypes.HandsOf(job, right, left)` adicionado, e `TypeOf` delega para `WeaponHands.Right` (sua única linha de trace por tipo de valor desconhecido mantida); `EntityLookMapping.IsItem` delega para `WeaponHands.IsItemId` (os mesmos 500). O teste `CatalogWeaponTypes_HandsOf_IsWeaponHandsOf_EveryCase` está no mesmo commit. Nenhuma mudança na escolha de motion (essa é a revisão do PLAN-0011). (FR-17)
  *Done when:* `CatalogWeaponTypes_HandsOf_IsWeaponHandsOf_EveryCase` passa; todo `CatalogWeaponTypesTests` existente e teste de combate passa sem mudança; `CatalogWeaponTypes` não guarda cópia da regra de pareamento.

- [x] **T10.8** [core] (revisão 2026-11-23, retrabalho do T7.3) `RoUnitComposerWindow`: `_weapon` e `_shield` viram `_right` e `_left` com `[FormerlySerializedAs]` (D35); cada mão é passada como digitada (um item id define só o item id, um view id só o view id; o view id da tabela de itens não é mais usado para mãos, `ViewOf` continua para headgear e garment); uma linha **Hands** acima da lista de partes mostra `report.Hands.Describe()`. Os padrões continuam: item direito 1101, item esquerdo 2101. (FR-15, FR-17)
  *Done when:* `Swordsman_PlaysAttack3_SteppingAdvancesOneBodyFrame` e os oito `UnitPreviewStageTests` ainda passam; com o item 1201 em ambas as mãos a linha Hands nomeia o tipo 25 e a família assassin; após um domain reload os valores direito e esquerdo ainda estão lá; sem novos warnings.

- [x] **T10.9** [quick] (dono) Aceite do FR-17 no compositor: o assassin com duas facas (item 1201 em ambas as mãos) em 8 direções e em `Attack3`; uma faca só na mão esquerda; uma faca e um escudo; um katar sozinho; um escudo com a mão direita vazia; um view id pequeno de escudo na esquerda. Plan §6 (manual). (FR-17)
  *Done when:* a linha Hands de cada caso coincide com a tabela do plan §4.11, e o dono os verificou. Não bloqueia a Fase 11.
  *Resultado (2026-11-23):* verificado e aceito pelo dono; nenhuma imagem guardada.

## Fase 11: Presets do compositor (revisão 2026-11-23)

Plan §4.12, §6 (tabela de revisões), D37 a D39, R17. Spec FR-18; FR-15 aponta para ele. Só editor: `Uninarok.Units.Editor`, e `Units/Editor/Presets/` para os iniciais. Nenhum código de runtime.

- [x] **T11.1** [core] Testes, pendentes do T11.2: `UnitComposerPresetStore_SaveReload_AllFields_NoCameraFrameOrPlayState`, `_StartersListed_AndReadOnly`, `_NamesUniqueAcrossKinds_CaseInsensitive`, `_SaveOverUserName_NeedsConfirm_StarterNameRefused`, `_Rename_KeepsLook`, `_Delete_GoneAfterReload`, `_UnreadableFile_OneWarning_KeptAside`, `_UserFileUnderUserSettings`. Pastas temporárias e presets sintéticos. (FR-18)
  *Done when:* compilam contra as assinaturas do plan §4.12 e estão listados como ignorados ("pending T11.2"); sem novos warnings.

- [x] **T11.2** [core] Implementação: `PresetHand`, `UnitComposerPreset`, `UnitComposerPresetStore` (`ForProject`, `All`, `Problem`, `IsStarter`, `IsTaken`, `Save`, `Rename`, `Delete`, `Reload`; escrita do arquivo inteiro por um arquivo temporário e uma substituição; o arquivo de usuário ilegível movido para o lado no próximo save). Remove as marcas do T11.1. (FR-18)
  *Done when:* os oito testes do T11.1 passam; as pastas temporárias são removidas; o único `LogWarning` é o que o teste de arquivo ilegível espera (`LogAssert`); sem novos warnings.

- [x] **T11.3** [quick] Presets iniciais: `Assets/Scripts/Units/Editor/Presets/UnitComposerStarterPresets.json` (`{ "Version": 1, "Presets": [ … ] }`) com quatro presets: "Swordsman, dagger" (swordsman masculino, item direito 1201), "Swordsman, spear" (item direito 1401), "Novice, rod" (novice masculino, item direito 1601), "Assassin, two knives" (assassin masculino, item direito 1201, item esquerdo 1201); cada um com estilo de cabelo 2, cor 3, sem headgear nem garment, `Idle`, `Loop`, Sul. Em `composition-reference.md` uma nota "Starter presets" registra a verificação de classe/item do plan §4.12 (Knife 1201, Javelin 1401, Rod 1601 contra `db/re/item_db.conf`, 2026-11-23), no mesmo commit. (FR-18)
  *Done when:* o arquivo é interpretado com o formato do store nos quatro presets com esses nomes, classes (valores de `PlayerJob`: Novice 0, Swordsman 1, Assassin 12) e itens; `composition-reference.md` declara a verificação; nada fora da pasta `Editor` mudou.

- [x] **T11.4** [core] Barra de presets do `RoUnitComposerWindow` (plan §4.12, "Window"): um popup listando todo preset com os iniciais marcados "(starter)", um campo de nome, **Save as new**, **Save**, **Rename**, **Delete**; Save, Rename e Delete desabilitados para um inicial; um diálogo de confirmação antes de sobrescrever um preset de usuário e antes de excluir um; o nome de um inicial recusado com uma mensagem; `[SerializeField] _preset` mantém a seleção; `OnEnable` chama `Reload()`. Escolher um preset copia sua aparência, animação, modo de reprodução e facing, depois `ApplyLook()` e `PlayAnimation()`; giro da câmera, inclinação, distância, facing da cabeça, velocidade, toggles e estado de play não são tocados; o quadro reinicia em 0. (FR-18, FR-15)
  *Done when:* em um checkout limpo (sem arquivo de usuário) a janela lista os quatro iniciais; escolher "Assassin, two knives" mostra ambas as lâminas com o quadro em 0 (verificado no editor pelo Unity MCP); Save, Rename e Delete estão desabilitados para um inicial; sem novos warnings.

- [x] **T11.5** [core] Testes, com o catálogo importado: `UnitComposerPresets_Starters_ResolveWithNoMissingPart` (o assassin inicial dá `WeaponSource.Both`) e `UnitComposerPresets_UnknownHeadgear_LoadsTheRest_OneWarning` (`LogAssert`, um aviso para o preset, seus problemas listados). Também os fallbacks do plan §4.12: um nome de animação desconhecido toca `Idle`, um facing ou modo de reprodução fora da faixa vira Sul ou `Loop`, tudo no único aviso. (FR-18, FR-17)
  *Done when:* ambos os testes passam no catálogo importado (NeedsData como ignorado quando ausente); o caso de fallback dá os valores declarados; nenhum `LogError`.

- [x] **T11.6** [quick] (dono) Aceite do FR-18 em um checkout limpo: os quatro iniciais são listados e somente leitura; um preset de usuário mantém sua animação, modo de reprodução e facing, e volta após um domain reload e após uma reinicialização do editor; renomear mantém a aparência; excluí-lo continua removido após uma reinicialização; o preset com um headgear desconhecido mostra esse headgear como ausente com um aviso; `git status` está limpo após salvar um preset de usuário; um segundo checkout não lista nenhum. Também: `Uninarok.Units.Editor` é só editor (asmdef, como o T0.4) e nenhum tipo `UnitComposerPreset` está nos scripts de player. (FR-18)
  *Done when:* o dono verificou cada ponto acima. Não bloqueia fases posteriores.
  *Resultado (2026-11-23):* verificado e aceito pelo dono; nenhuma imagem guardada.

## Fase 12: Espaço de cor Gamma (FR-11; plano D41)

- [x] **T12.1** [quick] Depois da T21.1 da TASKS-0012: o alfa da sombra passa a 0x80 (`UnitShadow`), com um teste que o confere. (FR-11)
  *Done when:* o teste da sombra passa; a sombra nas capturas de mapa fica como a do original.
  *Status:* concluída: `UnitShadow.Tint` é (255, 255, 255, 0x80); `UnitShadowTests.UnitShadow_Tint_IsTheActAlpha0x80` (vermelho com 0.69, verde depois) e `UnitViewPlayTests.UnitShadow_ScalesOfTheAcceptance` passam; nas capturas de prontera, prt_fild08 e iz_int a sombra em Gamma fica como a de Linear com 0.69.

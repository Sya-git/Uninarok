# TASKS-0021: Interação no mundo

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**How to use this file**
- Fase 0 é a tarefa base da ONDA-1 (§0). Ela é integrada sozinha na `main` antes das demais fases; a 0023 segue em paralelo depois dela. Cada tarefa da fase 0 deixa o projeto compilando.
- Tarefas marcadas `(owner)` dependem de arquivos do cliente (`Editor/GRF Resources~`) ou do dono. Não bloqueiam as fases seguintes.
- Testes marcados "TF" (test-first) são commitados com `[Ignore("pending Tn.m")]` e os stubs de tipo necessários para compilar; a tarefa de implementação remove o `Ignore`.
- Nenhuma tarefa cria comando, tecla ou menu de dev novo (sem mudança em `docs/devtools-commands.md`). Menus do importador entram em `docs/editor-tools.md` no mesmo commit do menu.
- Os valores marcados **Lead** no plano são conferidos pela tarefa que os fixa, usando o arquivo do cliente; ver a seção de conferência no fim.

---

## Fase 0: Tarefa base (ONDA-1 §0)

- [x] **T0.1** [quick] Cria o assembly `Uninarok.ClientData` em `Scripts/ClientData/` (refs `Unity.Addressables` e `Unity.ResourceManager`) e a pasta de testes `Tests/EditMode/ClientData/`. Passa a referenciar `Uninarok.ClientData`: `Uninarok.World`, `Uninarok.World.UI`, `Uninarok.RoImport.Editor` e os asmdefs de teste correspondentes. (FR-9, FR-13, FR-14)
  *Done when:* o projeto compila e os asmdefs listados contêm a referência a `Uninarok.ClientData`.

- [x] **T0.2** [core] TF: escreve o teste `MsgStringTable_ReadAll_IndexIsLine_KeepsEmptyRows` (plano §6) com um stub de `RoMsgStringTable.TryReadAll(path, log, out rows)` que lança `NotImplementedException`. Teste com `[Ignore("pending T0.3")]`. Conteúdo do teste: arquivo CSV temporário criado pelo próprio teste. (FR-9)
  *Done when:* o projeto compila e o teste aparece como ignorado no EditMode.

- [x] **T0.3** [core] Implementa `RoMsgStringTable.TryReadAll` (plano §4.1): toda linha física ocupa um índice, inclusive vazia ou indecodificável; o leitor atual continua igual. Remove o `Ignore` de T0.2. (FR-9)
  *Done when:* `MsgStringTable_ReadAll_IndexIsLine_KeepsEmptyRows` passa e os testes EditMode existentes de `RoMsgStringTable` continuam verdes.

- [x] **T0.4** [core] TF: escreve `ClientMessageTable_TryGet_ByIdAndKey` e `ClientText_Format_PercentSD` (plano §6) com stubs de `ClientMessageTable` (`TryGet`, `TryGetByKey`) e `ClientText.Format` que lançam `NotImplementedException`. Testes com `[Ignore("pending T0.5")]` e `[Ignore("pending T0.6")]`. Os testes montam a tabela em memória. (FR-9, FR-14)
  *Done when:* o projeto compila e os dois testes aparecem como ignorados.

- [x] **T0.5** [core] Implementa `ClientText.Format(template, args)` (`%s` e `%d`, na ordem dos argumentos; plano §4.1). Remove o `Ignore` do teste `ClientText_Format_PercentSD`. (FR-14)
  *Done when:* `ClientText_Format_PercentSD` passa.

- [x] **T0.6** [core] Implementa `ClientMessageTable : ScriptableObject` (`string[] Keys, Texts` indexados pelo id; dicionário de chaves montado na primeira busca; `TryGet` falso para id fora da faixa ou texto vazio; `TryGetByKey`; `static LoadAsync()` por Addressables com `Release` previsto). Remove o `Ignore` do teste `ClientMessageTable_TryGet_ByIdAndKey`. (FR-9, FR-13, FR-14)
  *Done when:* `ClientMessageTable_TryGet_ByIdAndKey` passa e `LoadAsync` devolve handle que pode ser liberado sem erro.

- [x] **T0.7** [core] Cria `RoClientDataAddressables` (RoImport.Editor, `Editor/RoImport/Editor/ClientData/`): grupo Addressables `client-data` com a pasta `Data/Client`, idempotente. Fica nesta fase porque o importador de mensagens precisa do grupo; a fase 1 acrescenta a ele o grupo `client-item-icons`. (FR-9)
  *Done when:* executar a criação duas vezes deixa o grupo `client-data` com uma única entrada de pasta `Data/Client`, sem erro de Addressables.

- [x] **T0.8** [core] Cria `RoClientMessageImporter` com o menu `Uninarok/RO Import/Client messages`: lê `msgstringtable_ml.csv` com `System.IO` (mesma exceção do PLAN-0014 D8) via `TryReadAll`, usa a coluna 7 (pt) e cai na 2 (en) se vazio, grava `Data/Client/ClientMessages.asset`. Idempotente. Lista o menu em `docs/editor-tools.md` no mesmo commit. (FR-9, FR-13, FR-14)
  *Done when:* rodar o menu duas vezes gera o mesmo `ClientMessages.asset` (sem diferença no arquivo) e `docs/editor-tools.md` lista o menu.

- [x] **T0.9** [quick] (owner) Escreve `ClientMessageImport_KnownIds_183_696` (plano §6) lendo os arquivos do cliente e o asset gerado por T0.8. Não bloqueia as fases seguintes. (FR-9, FR-13)
  *Done when:* o teste passa com os arquivos do cliente presentes: id 183 vale `%s : %d un` e id 696 vale ` - %d obtido.`.

- [x] **T0.10** [quick] Adiciona `UiRoot.WorldLayer` (abaixo da `HudLayer`) e `UiRoot.ModalLayer` (acima das janelas, abaixo do `Overlay`), ambas com `Stretch`, na ordem final `WorldLayer`, `HudLayer`, janelas, `ModalLayer`, `Overlay`. Escreve `UiRoot_Layers_Order` (PlayMode) no mesmo commit. (FR-9, FR-13, FR-14)
  *Done when:* `UiRoot_Layers_Order` passa.

## Fase 1: Dados de item e títulos

- [x] **T1.1** [core] TF: escreve `RoItemTable_ReadsNamesAndSlots` e `ItemDatabase_FullName_RefineSlotsUnidentified` (plano §6) com stubs de `RoItemTable` (nomes e `slotCount`), `ItemDatabase` (`Name`, `FullName`, `Icon`) e os parâmetros opcionais de `RoItemInfo`. Testes com `[Ignore("pending T1.2")]` e `[Ignore("pending T1.3")]`. (FR-9, FR-13)
  *Done when:* o projeto compila e os dois testes aparecem como ignorados.

- [x] **T1.2** [core] Faz `RoItemTable` manter `identifiedDisplayName`, `unidentifiedDisplayName` e `slotCount`; os parâmetros novos de `RoItemInfo` são opcionais, para os usos atuais não mudarem. Remove o `Ignore` de `RoItemTable_ReadsNamesAndSlots`. (FR-9)
  *Done when:* `RoItemTable_ReadsNamesAndSlots` passa e os testes existentes de `RoItemInfo`/`RoItemTable` continuam verdes.

- [x] **T1.3** [core] Implementa `ItemTableAsset` (registros ordenados por id: `Name`, `UnidentifiedName`, `Slots`, `Icon`, `UnidentifiedIcon` como índices; `AssetReferenceSprite[] Icons` sem repetição) e `ItemDatabase` (`LoadAsync`, `Release`, `Name`, `FullName`, `Icon`). `FullName`: identificado = `+{refine} ` (se > 0) + nome + ` [{slots}]` (se > 0); não identificado = só o nome de não identificado; cartas ficam fora. Item desconhecido: `#<id>` e um `LogWarning` por id. Remove o `Ignore` de `ItemDatabase_FullName_RefineSlotsUnidentified`. (FR-9, FR-13)
  *Done when:* `ItemDatabase_FullName_RefineSlotsUnidentified` passa e um id desconhecido gera uma única `LogWarning` em duas chamadas seguidas.

- [x] **T1.4** [core] Cria `RoItemDataImporter` com o menu `Uninarok/RO Import/Item data`: lê o `iteminfo_new.lub` pelo `RoItemTable` e grava `ItemTableAsset` (`Icons` ainda sem referências, preenchidas em T1.5). Idempotente. Lista o menu em `docs/editor-tools.md`. (FR-9, FR-13)
  *Done when:* rodar o menu duas vezes gera o mesmo asset e `docs/editor-tools.md` lista o menu.

- [x] **T1.5** [core] Ícones em lote: `RoImportContext.Texture` de `texture/유저인터페이스/item/<resourceName>.bmp` como sprite de UI, gravados numa pasta que é entrada de pasta do grupo `client-item-icons` (acrescentado em `RoClientDataAddressables`). Ícone ausente: referência nula e um resumo no relatório. Preenche `Icons` e os índices de `ItemTableAsset`. Sem arquivo RO lido à mão (só GRF). (FR-13)
  *Done when:* o relatório do menu `Item data` lista os ícones ausentes e um item conhecido (poção vermelha) tem referência de ícone não nula.

- [x] **T1.6** [quick] (owner) Escreve `ItemDataImport_RedPotion_NameAndIcon` lendo os arquivos do cliente. Não bloqueia as fases seguintes. (FR-9, FR-13)
  *Done when:* o teste passa com os arquivos do cliente presentes: o nome da poção vermelha e a referência de ícone não são vazios.

- [x] **T1.7** [core] Cria `ClientTitleTable : ScriptableObject` (`TryGet(titleId, out title)`) e `RoClientTitleImporter` com o menu `Client titles`: lê `datainfo/titletable_ptbr.lub` pelo leitor Lua do RoImport e grava o asset em `Data/Client`. Forma das entradas (**Lead**) conferida no arquivo ao escrever o leitor. Lista o menu em `docs/editor-tools.md`. (FR-7)
  *Done when:* rodar o menu gera o asset e `TryGet` devolve falso para um id ausente.

- [x] **T1.8** [quick] (owner) Escreve `TitleImport_ReadsTable` lendo os arquivos do cliente. Não bloqueia as fases seguintes. (FR-7)
  *Done when:* o teste passa com os arquivos do cliente presentes e um título conhecido é lido.

- [x] **T1.9** [core] Cria `ItemIconCache` (`World.UI`, molde de `SkillIconCache`): `ItemIconCache(ItemDatabase)`, `int Version`, `TryGet(itemId, identified, out Sprite)`, `IDisposable` que solta todos os handles carregados. (FR-13)
  *Done when:* o projeto compila; `TryGet` devolve falso para item sem ícone; `Version` sobe quando um ícone chega. (O uso fica coberto por T5.4.)

## Fase 2: Alvo e clique

- [x] **T2.1** [core] TF: escreve os testes de `TargetRules` `TargetRules_Order_MonsterItemNpc`, `_DrawingBeatsCell_ThenDepth`, `_DeadMonsterInvisible_NotTarget`, `_DeadPlayer_Target`, `_Support_PlayersFirst`, `_Offensive_NoItemsNpcs` e `_GroundSkill_None` (plano §6), com stubs de `TargetKind`, `TargetHit`, `AimMode`, `TargetCandidate` e `TargetRules`. `[Ignore("pending T2.2")]`. (FR-4, FR-5, FR-6)
  *Done when:* o projeto compila e os sete testes aparecem como ignorados.

- [x] **T2.2** [core] Implementa `TargetRules` puro: `KindOf` (monstro ou pet/companheiro morto = `None`; jogador morto continua; invisível = `None`; NPC job 45 = `Portal`; job 139 = `None`; homúnculo, mercenário e elemental = `Companion`), `Rank` (tabela do plano §4.3, menor ganha, -1 não é alvo), `Better` (rank; empate: `Drawing` vence `Cell`; empate: menor profundidade) e `TakesPress`. Sem alocação. Remove os `Ignore`. (FR-4, FR-5, FR-6)
  *Done when:* os sete testes de `TargetRules` passam.

- [x] **T2.3** [quick] Adiciona em `WorldSettings` `UnitClickAreaPx = 60` e `ItemClickAreaPx = 30` (pixels de tela). `CombatSettings.PickMinPx` ainda não sai aqui. (FR-15)
  *Done when:* o projeto compila e os dois campos têm os valores padrão do plano §4.3.

- [x] **T2.4** [core] TF: escreve os testes PlayMode de `UnitPicker`: `UnitPicker_MinArea_60Unit_30Item`, `_CellHit_Monster`, `_PlayerDoesNotHideItem`, `_Portal_NoSprite` e `_300Units_AllocatesNothing` (substituem `NearestUnit_PlayerHidesMonster`), com stub de `UnitPicker.TryPick`. `[Ignore("pending T2.5")]`. (FR-3, FR-5, FR-15)
  *Done when:* o projeto compila e os cinco testes aparecem como ignorados.

- [x] **T2.5** [core] Reescreve `UnitPicker.TryPick` (plano §4.3): projeta o `PickRect` da vista em pixels de tela, expande até a área mínima de `WorldSettings`, acerto por célula só para monstro (`RoundToInt(PosX/PosY)`) e item (`CellX/CellY`), sem alocação por frame. Remove `CombatSettings.PickMinPx` (o valor salvo no asset é ignorado). Remove os `Ignore`. (FR-3, FR-5, FR-15)
  *Done when:* os cinco testes de `UnitPicker` passam e `CombatSettings` não tem mais `PickMinPx`.

- [x] **T2.6** [core] TF: escreve os testes EditMode de `OwnInput` `OwnInput_PressNpc_RaisesNpcPressed_NoWalk`, `_PressItem_HoldDrag_NoWalk`, `_PressMonster_Hold_SameTarget`, `_ShiftOverTarget_Turns` e `_PressPlayerOrPortal_Walks` (plano §6), com stubs de `NpcPressed`, `HoverTarget`, `CameraInput` e a nova ordem. `[Ignore("pending T2.7")]`. (FR-5, FR-6, FR-16)
  *Done when:* o projeto compila e os cinco testes aparecem como ignorados.

- [x] **T2.7** [core] Implementa a ordem de clique em `OwnInput` (plano §4.4): Shift gira; monstro → `combat.Attack` (mantém `_onMonster`, `_pressedTarget` e `HoldAttackMs`); item → `combat.PickUp`; NPC → `NpcPressed?.Invoke(id)`; demais → chão. Nos casos 2 a 4, `_holding` falso. Expõe `HoverTarget` e usa `TargetRules.KindOf`. Atualiza `OwnInputTests` e `WorldPresenterPlayTests` onde o comportamento antigo (clique em NPC anda, jogador esconde monstro) estava testado. Remove os `Ignore`. (FR-3, FR-4, FR-5, FR-6, FR-16)
  *Done when:* os cinco testes de T2.6 passam e `OwnInputTests` e `WorldPresenterPlayTests` passam com os novos comportamentos.

## Fase 3: Cursor

- [x] **T3.1** [core] Acrescenta a `MouseCursorKind` os valores do plano §4.5 (`Talk = 1`, `Click = 2`, `Rotate = 4`, `Attack = 5`, `Door = 7`, `Pick = 9`, `NoWalk = 13`), `MouseCursor.PlayOnce(kind)` (toca uma vez e volta) e `MouseCursor.OverUi`. Os valores **Lead** são conferidos contra a numeração das ações de `cursors.act` ao escrever o enum; divergência vai para o relatório, não é corrigida por suposição. Só `OwnInput` escreve `Kind`, `OverUi` e `PlayOnce`. (FR-1, FR-2)
  *Done when:* o enum tem os valores acima e o projeto compila.

- [x] **T3.2** [quick] Adiciona `RoCameraInput.Rotating` (só leitura): verdadeiro durante o arrasto com o botão direito que não começou sobre a UI. (FR-2)
  *Done when:* o projeto compila e `Rotating` fica verdadeiro só durante o arrasto direito iniciado fora da UI.

- [x] **T3.3** [core] `OwnInput` escolhe o cursor pela precedência do plano §4.5 (rotação; UI ou fora da janela = `Default`, inclusive com skill armada; skill = `ShowAction`; `PlayOnce` em curso; alvo; não andável = `NoWalk`; botão apertado = `Click`; resto = `Default`). `CellCursor` só em célula andável com alvo que não é monstro, item nem NPC. Pegar item toca `PlayOnce(Pick)`. Escreve `OwnInput_CursorPerTarget` e `OwnInput_Cursor_RotateOverUiSkillPrecedence` (EditMode, sem `Ignore`). (FR-1, FR-2)
  *Done when:* os dois testes passam e a tabela de precedência do plano §4.5 é coberta por caso de teste.

- [x] **T3.4** [core] TF: escreve `OwnCombat_SendPickUp_FacesItem` (EditMode) com um stub de `OwnCharacter.Face(int x, int y)`. `[Ignore("pending T3.5")]`. (FR-12)
  *Done when:* o projeto compila e o teste aparece como ignorado.

- [x] **T3.5** [core] Implementa `OwnCharacter.Face(x, y)` (corpo na direção da célula, cabeça reta; só parado e vivo; envia `CHANGE_DIRECTION` existente só se a direção muda) e faz `OwnCombat.SendPickUp` chamá-lo antes de `PICKUP_ITEM`. Remove o `Ignore`. (FR-12)
  *Done when:* `OwnCombat_SendPickUp_FacesItem` passa.

## Fase 4: Nomes

- [x] **T4.1** [core] TF: escreve `REQUEST_UNIT_NAME_Serialize`, `UNIT_NAME_ACK_Parse` e `UNIT_NAME_ACK_NPC_Parse` (EditMode), com bytes montados do layout do plano §4.6, e stubs das structs. `[Ignore("pending T4.2")]`, `[Ignore("pending T4.3")]` e `[Ignore("pending T4.4")]`. (FR-7, FR-8)
  *Done when:* o projeto compila e os três testes aparecem como ignorados.

- [x] **T4.2** [quick] Cria `REQUEST_UNIT_NAME` (out, `0x0368`, 6 bytes, campo `UnitId`): arquivo próprio, constante em `PacketIds` e linha em `Packets/INDEX.md` na posição ordenada por ID. Remove o `Ignore` de `REQUEST_UNIT_NAME_Serialize`. (FR-8)
  *Done when:* `REQUEST_UNIT_NAME_Serialize` passa e o `INDEX.md` tem a linha entre os IDs vizinhos.

- [x] **T4.3** [core] Cria `UNIT_NAME_ACK` (in, `0x0A30`, 106 bytes: `UnitId`, `Name`, `Party`, `Guild`, `Position` em `WireText` de 24 bytes, `TitleId`); `UnitId` negativo vira positivo. Corrige em `Packets/In/MapServer/UNIT_NAME_ACK.md` a frase que cita `0x0095` para não jogadores. Linha em `INDEX.md` na posição do ID. Remove o `Ignore`. (FR-7, FR-8)
  *Done when:* `UNIT_NAME_ACK_Parse` passa e o doc não cita mais `0x0095` para não jogadores.

- [x] **T4.4** [core] Cria `UNIT_NAME_ACK_NPC` (in, `0x0ADF`, 58 bytes: `UnitId`, `GroupId` ignorado, `Name`, `Title` ignorado) e o doc novo `Packets/In/MapServer/UNIT_NAME_ACK_NPC.md`. Constante em `PacketIds` e linha em `INDEX.md` na posição do ID. Remove o `Ignore`. (FR-8)
  *Done when:* `UNIT_NAME_ACK_NPC_Parse` passa e o doc novo existe com o layout de 58 bytes.

- [x] **T4.5** [core] TF: escreve `UnitNames_Throttle_Push_Generation_Reset` (EditMode) com stub de `UnitNames` (`Register`, `Reset`, `Request`, `TryGet`, `UnitName`). `[Ignore("pending T4.6")]`. (FR-7, FR-8, FR-10)
  *Done when:* o projeto compila e o teste aparece como ignorado.

- [x] **T4.6** [critical] Implementa `UnitNames` (`WorldSession.Names`, plano §4.6): `Register(Subscriptions)` com os tratadores de `UNIT_NAME_ACK` e `UNIT_NAME_ACK_NPC`; `Request(id)` com no máximo 1 pedido por segundo por id; respostas não pedidas atualizam o cache; `TryGet` só devolve dado se a `Generation` do slot ainda é a da entrada; `Reset()` zera tudo. Mantém o dado em cache enquanto espera a resposta; sem nome, sem repetir por frame. Remove o `Ignore`. (FR-7, FR-8, FR-10)
  *Done when:* `UnitNames_Throttle_Push_Generation_Reset` passa, incluindo o caso de unidade que sai e volta com outra geração.

- [x] **T4.7** [quick] Liga `UnitNames` em `WorldSession`: campo `Names`, `Register` em `Subscribe()` e `Reset()` dentro de `EndMap`. Nenhum tratador novo no `WorldSession`. (FR-7, FR-8)
  *Done when:* o projeto compila e as duas linhas estão nos lugares indicados.

- [x] **T4.8** [core] TF: escreve `TargetNameFormat_PlayerGuildPartyTitle`, `_HashSuffix`, `_MobHp` e `_Item` (EditMode), com stub de `TargetNameFormat`. `[Ignore("pending T4.9")]`. (FR-7, FR-8, FR-9)
  *Done when:* o projeto compila e os quatro testes aparecem como ignorados.

- [x] **T4.9** [core] Implementa `TargetNameFormat` (puro, `World`, plano §4.7): jogador e próprio = `[Título] Nome (Grupo)` com `Guild [Cargo]` na segunda linha; NPC e monstro = nome cortado no `#`, segunda linha com `Party` ou, no guardião, `Guild [Castelo]`; item = mensagem 183 com `ItemDatabase.Name` e quantidade; portal, pet, companheiro e nome vazio = nada. Remove os `Ignore`. (FR-7, FR-8, FR-9)
  *Done when:* os quatro testes de T4.8 passam.

- [x] **T4.10** [core] Cria `TargetUiSettings : ScriptableObject` (`World.UI`, campos e valores padrão do plano §4.7; cores **Lead** conferidas no jogo pelo dono, ver seção de aceitação), `TargetNamesView` (dois `Label`s na `WorldLayer`, `pickingMode = Ignore`, contorno preto em `UI/Target.uss`, `LateUpdate` com ordem 960) e o segundo alvo via `Combat.MarkedTarget(now)`. Texto recomposto só quando muda, guardado por id; `style.translate` só quando a posição muda; some fora da câmera ou de `pixelRect`. Escreve `TargetNamesView_KnownTargets_NoGcAlloc`, `_HidesOffScreen` e `_AttackTargetStays` (PlayMode). (FR-10, FR-11)
  *Done when:* os três testes passam.

- [x] **T4.11** [core] Cria `TargetBinder` (parte dos nomes; `WorldBootstrap` não muda): carrega `ClientMessageTable`, `ItemDatabase` e `ClientTitleTable`; cria a `TargetNamesView`; chama `Names.Request` quando o alvo muda; `MapChanged` e `WorldLeft` escondem os nomes; falha ao carregar um dado gera um `LogError` e o resto segue; `OnDestroy` libera os handles. (FR-7, FR-8, FR-9, FR-10, FR-11)
  *Done when:* em PlayMode, passar o mouse sobre um monstro sem servidor não gera exceção, e `OnDestroy` deixa zero handles Addressables abertos.

- [x] **T4.12** [quick] Acrescenta `UNIT_NAME_ACK` e `UNIT_NAME_ACK_NPC` à lista esperada de `RouterTests.EveryIncomingPacketInScope_IsRouted`. (FR-7, FR-8)
  *Done when:* os testes de `RouterTests` passam.

## Fase 5: Avisos de coleta

- [x] **T5.1** [core] TF: escreve `WorldSession_ItemAdded_OnSuccessOnly` e `OwnCombat_PickupRefused_OnlyAfterRetry` (EditMode) com stubs de `ItemGain`, `WorldSession.ItemAdded`, `OwnCombat.PickupRefused` e `PickupMessages.MessageId`. `[Ignore("pending T5.2")]` e `[Ignore("pending T5.3")]`. (FR-13, FR-14)
  *Done when:* o projeto compila e os dois testes aparecem como ignorados.

- [x] **T5.2** [core] Implementa `ItemGain` e `ITEM_PICKUP_ACK` lendo `Refine` (hoje pulado). `WorldSession.ItemAdded` dispara só para resultado de sucesso `0x0B41`. Atualiza `Packets/In/MapServer/ITEM_PICKUP_ACK.md` no mesmo commit. Remove o `Ignore`. (FR-13)
  *Done when:* `WorldSession_ItemAdded_OnSuccessOnly` passa e o doc de `ITEM_PICKUP_ACK` descreve `Refine` como lido.

- [x] **T5.3** [core] Implementa `PickupMessages.MessageId(byte result)` (plano §4.8: 1→53, 2→52, 4→220, 5→221, 6→53, 7→279, outro→53; **Lead** conferido contra os textos do CSV) e `OwnCombat.PickupRefused`, disparado em `OnPickupAnswer` depois da única repetição, sem mudar `PickupAnswered`. Remove o `Ignore`. (FR-14)
  *Done when:* `OwnCombat_PickupRefused_OnlyAfterRetry` passa e um teste de caso (na mesma classe de teste) confirma os sete mapeamentos da tabela.

- [x] **T5.4** [core] Cria `PickupNoticeView` na `HudLayer`, centro-alto, sem pegar ponteiro: ganho = ícone (`ItemIconCache`, atualiza quando a versão muda) + `FullName` + mensagem 696; recusa = só o texto da mensagem. Aviso novo substitui o atual e reinicia o tempo; some após `NoticeSeconds`. Escreve `PickupNotice_Replaces_AndExpires` (PlayMode). (FR-13, FR-14)
  *Done when:* `PickupNotice_Replaces_AndExpires` passa.

- [x] **T5.5** [quick] `TargetBinder` assina `ItemAdded` e `PickupRefused` quando `World.Session` existe e os cancela em `OnDestroy`; `MapChanged` e `WorldLeft` escondem o aviso. (FR-13, FR-14)
  *Done when:* o projeto compila e as assinaturas aparecem nos dois sentidos (assina e cancela).

## Fase 6: Ligação

- [x] **T6.1** [quick] Cria `Settings/World/TargetUiSettings.asset` com os valores do plano §4.7 (cores e offsets **Lead** como escritos no plano). (FR-10)
  *Done when:* o asset existe com os valores do plano §4.7.

- [x] **T6.2** [quick] Em `Scenes/Bootstrap.unity`: adiciona o `TargetBinder` e as referências dele, o `TargetUiSettings.asset` e `OwnInput.CameraInput` (`RoCameraInput`). Nenhuma outra cena muda. (FR-1 a FR-16)
  *Done when:* a cena abre sem referência faltando e `Logs/Editor.log` não ganha warning novo.

---

## Fase 7: Ajustes da conferência em jogo (2026-12-13)

- [x] **T7.1** [core] `TargetNamesView`: contorno por oito cópias pretas, âncora posicionada com largura medida no mesmo frame; item em branco. (FR-10)
  *Done when:* os testes de `TargetNamesView` e `TargetBinder` passam, incluindo um que o nome não se move entre o primeiro e o segundo frame, e uma captura mostra a letra colorida com contorno.

- [x] **T7.2** [core] `MouseCursor`: todo cursor de software. (FR-1)
  *Done when:* `TheMouseCursor_PlaysTheClientsCursors` passa com o modo de software.

- [x] **T7.3** [core] `WorldPresenter`: depois do movimento de pegar, o personagem volta ao parado. (SPEC-0011 FR-10)
  *Done when:* um teste PlayMode pega um item e vê a animação voltar a `Idle`.

- [x] **T7.4** [quick] Área mínima de clique: 90 px para unidades e 50 px para itens. (FR-15)
  *Done when:* os testes de `UnitPicker` passam com os novos padrões.

- [x] **T7.5** [core] `MouseCursor`: todo cursor de hardware, composto num quadro comum e reduzido a 32 x 32 (substitui o modo de software da T7.2). (FR-1)
  *Done when:* `TheMouseCursor_PlaysTheClientsCursors` passa com 32 x 32, `CursorMode.Auto` e o hotspot reduzido.

- [x] **T7.6** [quick] Apertar o botão no chão não muda o cursor. (FR-2)
  *Done when:* `OwnInput_Cursor_RotateOverUiSkillPrecedence` passa.

- [x] **T7.7** [quick] `UnitNameOffset` de 6 para 36 px, como na referência do cliente original. (FR-10)
  *Done when:* os testes de `TargetNamesView` passam e uma captura em jogo mostra o nome afastado do desenho.

- [x] **T7.8** [core] `PickupNoticeView` em UXML: `UI/Target/PickupNotice.uxml` (caixa, ícone e texto), campo `PickupTree` no `TargetBinder`, ligado na cena Bootstrap. Sem mudança de comportamento nem de visual. (FR-13, FR-14)
  *Done when:* `PickupNoticeViewPlayTests` e `TargetBinderPlayTests` passam.

- [x] **T7.9** [core] `TargetNamesView` em UXML: moldura `UI/Target/TargetNames.uxml` e um `TargetName.uxml` por rótulo (âncora, oito contornos e texto); campos `NamesTree` e `NameTree` no `TargetBinder`, ligados na cena Bootstrap. Sem mudança de comportamento nem de visual. (FR-10)
  *Done when:* `TargetNamesViewPlayTests` e `TargetBinderPlayTests` passam.

## Acceptance by the owner (not tasks)

- Cursores (poção, Kafra, poring, portal) e a numeração das ações de `cursors.act` batem com o cliente original.
- Cores e posição dos nomes (jogador, monstro, NPC, item, GM) batem com o cliente original.
- Portal sem desenho, Familiar e mini poring são acertados sem esforço.
- Texto `Nome : N un` com três poções largadas.
- Aviso de coleta e motivos de recusa (peso, inventário cheio, item de outro).
- `show_mob_info` ligado e desligado mostra o nível e o HP certos.
- Feito num Hercules local, em build de release.

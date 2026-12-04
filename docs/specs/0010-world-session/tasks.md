# TASKS-0010: World Session and Movement

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented (revisão 2026-11-30 para o FR-19, D39: retrabalho da T8.7, aprovada pelo dono; antes Implemented 2026-11-22; aprovada pelo dono 2026-11-21) |

**Como usar este arquivo**
- Comece só quando a SPEC-0009 estiver implementada e mesclada em `main` (seus `UnitView`, `UnitSystem`, `RoCamera` com `SnapToTarget` e `AddressablesUnitAssetSource` são o que esta spec usa como base). Trabalhe no branch `feature/0010-world-session`.
- Faça as tarefas **em ordem**. Uma tarefa = um commit revisável. Marque a caixa no mesmo commit. Formato da mensagem de commit: `feat(0010): T4.2 walk entities along their paths` (CLAUDE.md §1.4).
- Cada tarefa lista os requisitos que atende (`FR-n`) e uma verificação **Done when**. Não marque sem verificar e relatar a evidência (comando + resultado).
- Os testes vêm antes da implementação. Uma tarefa de "testes" é commitada com seus testes marcados `[Ignore("pending Tn")]`; a tarefa de implementação remove o atributo e os testes devem passar.
- Pelo Unity MCP, rode os testes em grupos (BACKLOG: uma execução completa excede o timeout da ferramenta). Os testes marcados `NeedsData` precisam dos mapas ou do catálogo importados, ou das fixtures da T3.4/T0.5, e são ignorados com uma mensagem quando ausentes.
- "Nenhum aviso novo" é verificado em `Logs/Editor.log` após um refresh, não no console.
- Os caminhos são relativos a `Uninarok-client/Assets/` a menos que escritos por inteiro. Os nomes de classe e contratos estão em `plan.md` §4; não os redesenhe aqui. Se uma verificação da fase 0 mostrar que uma regra do plano está errada, pare e atualize o `plan.md` primeiro com uma nota em Decisions.
- Os scripts da fase 0 são código descartável: apague-os quando a tarefa terminar.
- Os documentos de referência são atualizados no mesmo commit do código que descrevem: os docs de pacote e o `INDEX.md` (`docs/specs/0001-networking-core/Packets/`), `docs/data/UninarokMoveData.md`, `docs/data/UninarokPosition.md`, o `README.md` das fixtures.
- A evidência (capturas de tela, capturas de profiler, logs) vai para `docs/specs/0010-world-session/evidence/` e é linkada do relatório da tarefa.
- Servidor local: o build do Hercules em `Hercules-2026.09/` com os map caches de prontera, izlude e prt_fild08 reconstruídos a partir dos dados do cliente (BACKLOG). Um segundo cliente para as verificações de "visto pelos outros" é um segundo player do editor ou um build conectado com outra conta.
- Problemas não relacionados vão para `docs/specs/BACKLOG.md`, uma linha cada.

---

## Fase 0: Preparar

- [x] **T0.1** Ler o código mesclado da SPEC-0009 e fixar os fatos em que este plano se apoia. (FR-1, FR-6, FR-12)
  O `DefaultExecutionOrder` de `UnitSystemDriver` e `SpriteSystemDriver`, as assinaturas de `UnitView` (`SetLook`, `Facing`, `HeadFacing`, `Play`, `PlaceOn`), `UnitClock.Speed`, `RoCamera.Follow` e `RoCamera.SnapToTarget`, a construção de `AddressablesUnitAssetSource`.
  *Done when:* o §5 do plano contém os valores de ordem de execução; qualquer assinatura que difira do §4.9/§4.10 do plano é registrada em Decisions e o texto do plano segue o código.
  *Resultado (2026-11-22):* ordens no §5 do plano (`WorldBootstrap` 10, antes de `RoCamera` 50, brain 100, `UnitSystemDriver` 900, `SpriteSystemDriver` 1000); `SetLook`, `Facing`, `HeadFacing`, `Play`, `PlaceOn`, `RoCamera.Follow` e `SnapToTarget` como planejado; `UnitView.Speed` multiplica o tempo do frame; diferenças na D12 (loader, fonte assíncrona, itens no chão) e na D13 (`UnitView.Clear`).

- [x] **T0.2** Verificar todo pacote do §4.1 do plano contra o Hercules para o PACKETVER 20220406. (FR-4 a FR-9, FR-13, FR-15, FR-16, FR-19)
  Para cada um: ID, tamanho, layout de campos em `packets_struct.h` e `clif.cpp`; os tipos de aparência do `0x01D7` (`enum look`, `map.h`); os valores de `objecttype` (`clif_bl_type`); como `UNIT_STAND_ENTRY`/`UNIT_NEW_ENTRY` carregam sentado e morto; se o Hercules envia `0x009C` e `0x008A` de volta ao jogador que girou ou sentou (D9 do plano). Conferir com uma captura real onde o pacote aparece (a T0.5 pode fornecê-la).
  *Done when:* uma tabela dos resultados está escrita no §4.1 do plano (uma nota em Decisions para qualquer diferença); a D9 diz "eco" ou "local ao enviar".
  *Resultado (2026-11-22):* tabela no §4.1 do plano, a partir das fontes e da captura real da SPEC-0001 (0x0091, 0x01D7, 0x09FF, 0x00B0 vistos; o resto vem com a T0.5). Diferenças: sem eco dos giros (a D9 agora é "local ao enviar" para giros, "eco" para sentar), norte após um warp (D14), sem `state` em 0x09FE/0x09FD (107 e 114 bytes), valores de arma podem ser ids de item, bytes não inicializados em 0x008A.

- [x] **T0.3** Ler os fatos de exibição do código-fonte do roBrowser e do cliente original. (FR-5, FR-6, FR-16)
  Fórmula de subcélula do item para posição; velocidade da animação de caminhada em função da velocidade de caminhada; quanto tempo um monstro morto fica antes de desaparecer.
  *Done when:* as três regras estão no §4.5/§4.9 do plano com sua fonte (arquivo e linha, ou captura de tela), os padrões de `WorldSettings` atualizados se diferirem (nota em Decisions), e a regra do item está em `ITEM_FALL_ENTRY.md`.
  *Resultado (2026-11-22):* do código-fonte do roBrowserLegacy (regras e nomes de arquivo no §4.5, §4.9, D8 do plano, e `ITEM_FALL_ENTRY.md`); o tempo do monstro morto mudou de 1,500 para 5,000 ms. O cliente original não está disponível aqui: o dono vê os três na T9.1.

- [x] **T0.4** Dono: comparar os controles de giro do personagem próprio com o cliente original. (FR-9, FR-13)
  Shift + clique em cada um dos 8 vizinhos; `/doridori` (ordem e tempo); `/bangbang` (direção); a taxa de repetição quando o botão esquerdo é segurado.
  *Done when:* os resultados estão escritos no §4.6/§4.11 do plano (nota em Decisions para qualquer diferença da regra da spec, que então vai ao dono como mudança de spec, CLAUDE.md §1.4 regra 6).
  *Em aberto (2026-11-22):* o dono comparou (2026-11-22): `/bangbang` está certo; shift + clique não estava: o segundo clique no lado da cabeça gira o corpo (corrigido, D28, FR-13 alterado); `/doridori` não pôde ser visto, o personagem não tinha cabeça (corrigido, D27). Segunda comparação (2026-11-22): o corpo gira no segundo clique, certo; um clique a dois ou três passos girou o corpo e a cabeça na mesma quantidade, onde o original deixa o corpo um passo antes (corrigido, D31); `/doridori` fez seus passos em um comando, onde o original faz um para cada (corrigido, D32); FR-13 alterado. Terceira (2026-11-22): `/doridori` voltava ao reto, onde o original só vai entre esquerda e direita (corrigido, D32, FR-13). `/doridori` e shift + clique estão certos (dono, 2026-11-22). O botão segurado era sentido como um tranco a cada pedido, onde o original é suave (corrigido, D36, FR-6 e FR-9). O botão segurado está certo agora (dono, 2026-11-22); o passo mais lento em uma mudança de direção está em `BACKLOG.md` (dono).

- [x] **T0.5** Gravar sessões reais para testes de reprodução. (FR-3, FR-18)
  Com o capture tee da SPEC-0001 e o auto-login de desenvolvimento no servidor local: (a) entrar em prontera, ficar 60 s perto de NPCs e jogadores; (b) andar entre monstros em prt_fild08 por 3 minutos, incluindo mortes de monstros e um item largado; (c) andar até o warp sul de prontera. Salvar o estado de "quem está aqui" do servidor ao final de cada uma (dump estilo `@who` de GM ou o walk log da T3.8 quando disponível).
  *Done when:* as capturas estão em `docs/specs/0010-world-session/fixtures/` com um `README.md` (data, commit do servidor, tipo de conta, o que acontece em cada), e nenhuma contém credenciais (verificado por busca do nome da conta e da senha).
  *Ordem (2026-11-22):* feita após a T3.8, cujo plugin dá o estado do servidor; ela precisa dos pacotes da fase 1 para andar (reordenação permitida pelo CLAUDE.md §1.4 regra 6).
  *Resultado (2026-11-22):* três capturas em `fixtures/` com a última visão do servidor de cada (`README.md`): prontera 60 s, prt_fild08 nove minutos com perseguições, mortes e itens largados, o warp sul. Nenhum nome de conta ou senha nelas (buscado). Feita após o plugin da T3.4 dar as visões.

## Fase 1: Pacotes

- [x] **T1.1** Escrever os novos docs de pacote e atualizar os existentes. (FR-4 a FR-9, FR-13, FR-15, FR-16, FR-19)
  Novos: `UNIT_MOVE` (0x0086), `UNIT_SLIDE` (0x01FF), `UNIT_DIRECTION` (0x009C), `UNIT_LOOK_CHANGE` (0x01D7), `UNIT_ACT` (0x008A), `ITEM_ENTRY` (0x009D), `MAP_CHANGE` (0x0091), `MAP_SERVER_CHANGE` (0x0AC7), `PARAMETER_CHANGE` (0x00B0). Existentes: a tabela de `objecttype` em `UNIT_MOVE_ENTRY.md`, campos de sentado e morto da T0.2.
  *Done when:* todo doc segue o Packet-Implementation.md com o layout verificado da T0.2; o `INDEX.md` é regenerado e os lista.
  *Resultado (2026-11-22):* 9 docs novos, a tabela de `objecttype` e notas de estado; `INDEX.md` regenerado a partir dos docs (78 linhas, ordenadas por direção e ID). 0x00B0 linkado em `CATALOG.md`.

- [x] **T1.2** Testes, depois structs: entradas de unidade, movimentos, parada, deslize, desaparecimento (`0x09FD`, `0x09FE`, `0x09FF`, `0x0086`, `0x0087`, `0x0088`, `0x01FF`, `0x0080`). (FR-4 a FR-7)
  *Done when:* os testes de tamanho contra a tabela do Hercules e os testes de decodificação (amostras reais da T0.5 onde houver, senão montadas à mão a partir do doc) passam, cada um não deixa nenhum byte sem ler, e os quentes passam um teste de alocação de 1,000 decodificações a 0 B; docs movidos para `implemented`/`verified`.
  *Resultado (2026-11-22):* as 8 structs; `Uninarok.Networking.Tests` 460 de 461 passam (a que falha é a fixture de fim de linha do BACKLOG), com testes de tamanho (`PacketSizeTests`), 9 testes de decodificação (`UNIT_STAND_ENTRY` também da captura real) e 1,000 decodificações de cada a 0 B; docs implemented, `UNIT_STAND_ENTRY` verified. Nenhum aviso novo.

- [x] **T1.3** Testes, depois structs: direção, mudança de aparência, ato, mudança de parâmetro (`0x009C`, `0x01D7`, `0x008A`, `0x00B0`). (FR-8, FR-13, FR-19)
  *Done when:* como a T1.2.
  *Resultado (2026-11-22):* 466 de 467 testes de rede passam (o de fim de linha conhecido falha): testes de decodificação (bytes de aparência e parâmetro da captura real), tamanhos, 1,000 decodificações a 0 B; `UNIT_ACT` ignora os bytes não inicializados.

- [x] **T1.4** Testes, depois structs: itens no chão (`0x009D`, `0x0ADD`, `0x00A1`). (FR-16)
  *Done when:* como a T1.2.
  *Resultado (2026-11-22):* 471 de 472 testes de rede passam (o de fim de linha conhecido falha): decodificação, tamanho e 1,000 decodificações a 0 B; docs implemented.

- [x] **T1.5** Testes, depois structs: troca de mapa e troca de servidor de mapa (`0x0091`, `0x0AC7`, com as ordens de bytes de IP e porta do §4.1 do plano). (FR-15)
  *Done when:* como a T1.2, mais um teste de decodificação de `0x0AC7` dando o host `127.0.0.1` e uma porta acima de 32767 a partir de bytes montados como `clif_changemapserver` os escreve.
  *Resultado (2026-11-22):* 474 de 475 testes de rede passam (o de fim de linha conhecido falha): `MAP_CHANGE` da captura real; `MAP_SERVER_CHANGE` dá 127.0.0.1 e porta 50121 a partir de bytes montados como `clif_changemapserver` os escreve.

- [x] **T1.6** Testes, depois os pacotes de saída em uso: `REQUEST_MOVE`, `CHANGE_DIRECTION`, `REQUEST_ACT` (sentar 2, levantar 3). (FR-9, FR-13, FR-19)
  *Done when:* os testes de serialização dão os bytes dos docs; o envio aloca 0 B; docs movidos para `implemented`.
  *Resultado (2026-11-22):* 478 de 479 testes de rede passam (o de fim de linha conhecido falha): bytes de referência dos docs, 0 B ao longo de 1,000 serializações e envios.

## Fase 2: Fluxo de rede

- [x] **T2.1** Testes, depois implementação: `ZoneManager.HeartbeatAnswered` e o heartbeat extra logo após `MAP_LOADED` (§4.2 do plano, D6). (FR-2)
  *Done when:* `ZoneManager_HeartbeatAnswered_RttFromSendTime` passa; uma resposta sem pedido pendente não dispara nada; os testes de keepalive da SPEC-0001 são atualizados para o heartbeat extra e passam (intervalo ainda 10 s).
  *Resultado (2026-11-22):* `ZoneManager_HeartbeatAnswered_RttFromSendTime` e mais dois passam; uma resposta sem pedido pendente não dispara nada; os testes de keepalive contam o heartbeat extra (481 de 482, o de fim de linha conhecido falha). O teste de jornada em loopback também o lê.

- [x] **T2.2** Testes, depois implementação: `MAP_CHANGE` no `ZoneManager` e a aresta `InGame → LoadingMap → InGame` do `NetworkFlow` (§4.8 do plano). (FR-15)
  *Done when:* `NetworkFlow_MapChange_LoadingMapThenInGame` passa com a conexão simulada (nome em `Context.Map` e `Context.Entry` atualizados, `MAP_LOADED` enviado de novo, prazo armado); uma desconexão no novo `LoadingMap` ainda falha o fluxo.
  *Resultado (2026-11-22):* `NetworkFlow_MapChange_LoadingMapThenInGame` e mais 3 passam (485 de 486, o de fim de linha conhecido falha). Um evento para o jogo, `MapLoadRequested` (D15); a direção é norte (D14).

- [x] **T2.3** Testes, depois implementação: `MAP_SERVER_CHANGE` e a reconexão ao novo servidor de mapa (§4.8 do plano). (FR-15)
  *Done when:* `NetworkFlow_MapServerChange_Reconnects` passa (conexão antiga descartada em silêncio, conexão ao novo endpoint, `REQUEST_ENTER_MAP` com a mesma conta, personagem e código de autenticação, depois o caminho da primeira entrada).
  *Resultado (2026-11-22):* `NetworkFlow_MapServerChange_Reconnects` e o teste de falha passam (487 de 488, o de fim de linha conhecido falha).

- [x] **T2.4** `DevAutoLoginDriver`: remover o `Flow.MapLoaded()` automático e adicionar `completeMapLoadWithoutWorld` para o network probe (§7 do plano). (FR-1)
  *Done when:* com a flag desligada, o fluxo fica em `LoadingMap` até algo chamar `MapLoaded`; com ela ligada (cena do probe), o probe `network` chega a `InGame` como antes.
  *Resultado (2026-11-22):* 27 `DevAutoLoginTests` passam. Ao vivo (editor, servidor local): flag desligada, o fluxo fica em `LoadingMap`; flag ligada, `InGame`, também pelo warp do servidor logo após `MAP_LOADED` (o driver segue `MapLoadRequested`); o probe `network`, executado no editor, relata outcome=ok. A flag também fica ligada quando o player é iniciado como probe (D16). Não executado em um player compilado.

## Fase 3: Tempo e busca de caminho

- [x] **T3.1** Criar os assemblies `Uninarok.World`, `Uninarok.World.View` e `Uninarok.World.Dev`, seus assemblies de teste, e `WorldSettings` com seu asset (§3 do plano). (FR-18)
  *Done when:* o projeto compila sem avisos novos; um teste EditMode vazio em `Tests/EditMode/World/` roda; `Settings/World/WorldSettings.asset` contém os padrões do plano (17, 14, 500 ms, 5,000 ms, 200 ms, animação de caminhada 150).
  *Resultado (2026-11-22):* compila sem avisos novos (Editor.log); `WorldSettings_Asset_HoldsThePlanDefaults` roda e passa em `Uninarok.World.Tests`. Assembly de desenvolvimento excluído por sua define constraint (D17).

- [x] **T3.2** Testes, depois implementação: `ServerClock` (§4.2 do plano). (FR-2)
  *Done when:* `ServerClock_Offset5s_Rtt50To200_WithinHalfRttPlus10`, `_MonotonicOver10Minutes`, `_LowerCorrectionSlews`, `_Wraps` passam; `Sample` aloca 0 B.
  *Resultado (2026-11-22):* 20 casos de teste `ServerClock_*` passam (os quatro nomeados, cinco sementes e ambos os sinais de offset para o de precisão); `Sample` 0 B ao longo de 1,000 chamadas.

- [x] **T3.3** `IWalkGrid`, `MapDataWalkGrid`, `WalkTiming` (§4.3 do plano). (FR-6, FR-10)
  *Done when:* `WalkTiming_200Straight5_Is1000ms`, `_OneDiagonal_Is1080ms` passam; `MapDataWalkGrid` concorda com `MapData.IsWalkable` em toda célula de prontera (`NeedsData`), com `y = z`.
  *Resultado (2026-11-22):* os testes de tempo passam; `MapDataWalkGrid` concorda com `MapData.IsWalkable` em toda célula de prontera. `UnknownWalkGrid` é a grade de um mapa sem dados (§4.7 do plano).

- [x] **T3.4** Plugin do Hercules `uninarok_pathdump`, modo de pares, e as fixtures de referência (§4.4 do plano, D3). (FR-10)
  Compilado com o build do servidor; semente e contagem de pares da linha de comando; resultados tanto do A* (flag 0) quanto do easy path (flag 1), mais `path_search_long`.
  *Done when:* o plugin compila sem avisos novos no build do Hercules, uma inicialização normal do servidor não o carrega, e `fixtures/paths-prontera.bin`, `paths-izlude.bin`, `paths-prt_fild08.bin` (10,000 pares cada, incluindo casos de "sem caminho" e "longo demais") estão commitados com semente e commit do servidor no `README.md` das fixtures. (Alternativa do §9 do plano se o plugin não puder ser compilado: registre em Decisions primeiro.)
  *Resultado (2026-11-22):* o plugin compila sem avisos (`ninja plugin.uninarok_pathdump`), não está em `conf/plugins.conf`, e escreveu 10,000 pares para cada mapa (contagens no README das fixtures).

- [x] **T3.5** Testes do `HerculesPathfinder` (§4.4, §6 do plano). (FR-10, FR-17)
  `HerculesPathfinder_MatchesServer_<map>` e `_EasyPath_MatchesServer_<map>` sobre as fixtures da T3.4 (`NeedsData`), e os sintéticos `_CornerRule`, `_SameCell`, `_NodeCollisionAborts`, `_Limits17And14`, `_ZeroAllocation1000Searches`.
  *Done when:* os testes compilam e são ignorados até a T3.6/T3.7.
  *Resultado (2026-11-22):* os 18 casos de teste compilam e são ignorados até a T3.6/T3.7; o carregador de fixtures também confere que as células do cliente têm o mesmo hash que as do servidor.

- [x] **T3.6** Implementar o port do A* `Search` (§4.4 do plano). (FR-10, FR-17)
  *Done when:* `HerculesPathfinder_MatchesServer_*` passam nos 30,000 pares passo a passo (códigos de resultado incluídos), os testes sintéticos de A* passam, e 1,000 buscas alocam 0 B; o tempo médio de busca em prontera é registrado no relatório.
  *Resultado (2026-11-22):* `HerculesPathfinder_MatchesServer` passa nos 30,000 pares dos três mapas, passo a passo, com os códigos de resultado; os testes sintéticos passam; 1,000 buscas 0 B. Média de 4.3 µs por busca sobre os pares de prontera (pior 162 µs, editor).

- [x] **T3.7** Implementar `SearchEasy`, `StraightLine` e `SearchWalk` com os limites do servidor (§4.4 do plano). (FR-9, FR-10)
  *Done when:* `_EasyPath_MatchesServer_*` e `_Limits17And14` passam.
  *Resultado (2026-11-22):* `HerculesPathfinder_EasyPath_MatchesServer` e `_StraightLineAndWalkLimits_MatchServer` passam nos 30,000 pares (passos do easy path, linha reta, aceito e longo demais); `_Limits17And14` passa.

- [x] **T3.8** Modo walk log do plugin e a medição da D11; implementar `SearchForUnit` (§4.4 do plano, D11). (FR-6, FR-10)
  Registrar uma sessão de 10 minutos em prt_fild08 com monstros perseguindo e vagando.
  *Done when:* o log é uma fixture commitada; o relatório dá, para a regra padrão e para "sempre A*", a parcela de caminhadas de monstros reproduzida e a maior distância no meio da caminhada em uma divergência; a melhor regra está em `SearchForUnit` (nota em Decisions se não for a padrão); `SearchForUnit_WalkLog_*` passa na parcela medida.
  *Ordem (2026-11-22):* espera o dono permitir uma reinicialização do map-server local com o plugin; as fases 4 e 5 seguem com a regra padrão da D11 (reordenação permitida pelo CLAUDE.md §1.4 regra 6).
  *Resultado (2026-11-22):* walk log de nove minutos em prt_fild08 commitado. Sempre A*: 2,760 de 2,763 caminhadas de monstros reproduzidas (99.89 %), maior distância no meio da caminhada 1 célula; easy path primeiro: 2,722 (98.52 %), 2 células; jogadores 273 de 273. `SearchForUnit` agora é A*, com o easy path quando o A* não acha nenhum (D11); `SearchForUnit_WalkLog_PrtFild08` passa a 99.8 %.

## Fase 4: Modelo de mundo

- [x] **T4.1** Testes do `WorldModel` (§4.5, §6 do plano). (FR-3 a FR-8, FR-16, FR-17, FR-19)
  `WorldModel_UpsertTwice_OneEntity`, `_Walk_ArrivesAtServerTime`, `_ServerCellChangesAtStepEnd`, `_MidWalkEntryAppearsOnPath`, `_NewOrderWhileWalking_NoSnapWithinOneCell`, `_Stop_SnapsAndIdles`, `_Slide_KeepsFacing`, `_Vanish_<Reason>_<Kind>`, `_UnknownId_Ignored`, `_RaisesVanishedOnce`, `_SetLook_EachLookType`, `_Turn`, `_SitStand`, adicionar e remover itens, `_ZeroAllocation_300Walkers`.
  *Done when:* os testes compilam e são ignorados até a T4.2–T4.4.
  *Resultado (2026-11-22):* os 52 casos de teste compilam e são ignorados até a T4.2 a T4.4.

- [x] **T4.2** Implementar armazenamento, `Upsert`, `Walk` e `Advance` (§4.5 do plano, D4, D7). (FR-3, FR-4, FR-6)
  *Done when:* os testes de upsert, caminhada, fim de passo, meio da caminhada e nova ordem passam.
  *Resultado (2026-11-22):* os testes de upsert, caminhada, fim de passo, meio da caminhada, nova ordem, wrap e modelo cheio passam (16 casos). `SearchForUnit` está dentro com a regra padrão da D11, medida na T3.8.

- [x] **T4.3** Implementar `Stop`, `Slide`, `Turn`, `SetLook`, `SetState`, `SetSpeed`, `AddItem`, `Vanish` e o evento `Vanished` (§4.5 do plano, D8). (FR-5, FR-7, FR-8, FR-16, FR-19)
  *Done when:* os demais testes `WorldModel_*`, exceto o de alocação, passam.
  *Resultado (2026-11-22):* todo teste `WorldModel_*`, menos o de alocação, passa (51 casos).

- [x] **T4.4** `Advance` e drenos sem alocação com 300 andarilhos (§4.5 do plano). (FR-17)
  *Done when:* `WorldModel_ZeroAllocation_300Walkers` passa (600 frames após o aquecimento, 0 B), e o tempo médio de `Advance` para 300 andarilhos é registrado no relatório.
  *Resultado (2026-11-22):* `WorldModel_ZeroAllocation_300Walkers` passa (600 frames, 0 B, com as ordens de caminhada dentro). Média de `Advance` de 300 andarilhos: 3.1 µs, pior 112 µs (editor).

## Fase 5: Sessão e personagem próprio

- [x] **T5.1** Testes, depois implementação: handlers do `WorldSession` para todo pacote do §4.1 do plano (§4.6 do plano). (FR-3 a FR-8, FR-15, FR-16, FR-19)
  *Done when:* um teste por pacote com a conexão simulada mostra a mudança do modelo que ele causa; `WorldSession_ViewlessEntitiesStillUpdate` passa; os handlers dos pacotes quentes alocam 0 B; os handlers são liberados em `Dispose` (contagem de assinantes volta a zero).
  *Resultado (2026-11-22):* 15 `WorldSessionTests` passam: um teste por pacote, `WorldSession_ViewlessEntitiesStillUpdate`, handlers liberados em `Dispose` e na desconexão (contagem volta a 0), 0 B ao longo de 1,400 entregas dos pacotes quentes.

- [x] **T5.2** Personagem próprio na entrada a partir de `CharInfo` e `Context.Entry`, morto na entrada, velocidade de `PARAMETER_CHANGE` (§4.6 do plano). (FR-1)
  *Done when:* os testes mostram a entidade própria com a aparência, célula, direção e velocidade do personagem selecionado; `OwnCharacter_DeadOnEntry_NoInput` passa (HP 0: estado morto, todo pedido recusado, nada enviado).
  *Resultado (2026-11-22):* 8 `OwnCharacterTests` passam: aparência, célula, direção e velocidade na entrada; `OwnCharacter_DeadOnEntry_NoInput` (estendido pela T5.3 a T5.5 conforme os pedidos chegam); após uma troca de mapa a aparência e a velocidade são o que o servidor disse por último e a direção é norte (D14).

- [x] **T5.3** Testes, depois implementação: `OwnCharacter.RequestWalk` e seu dry run (§4.6 do plano). (FR-9)
  *Done when:* `OwnCharacter_RequestWalk_<Result>` passam para todo resultado, e só `Sent` envia um pacote; a caminhada só começa em `PLAYER_MOVE`.
  *Resultado (2026-11-22):* `OwnCharacter_RequestWalk_*` passam para todo resultado; só `Sent` envia (conferido com o dry run), e a caminhada começa só em `PLAYER_MOVE`.

- [x] **T5.4** Testes, depois implementação: `TurnTowards`, `Doridori`, `Bangbang` (§4.6 do plano, regras da T0.4). (FR-13)
  *Done when:* `OwnCharacter_TurnTowards_8Neighbours`, `_Doridori_Sequence`, `_Bangbang_Clockwise` passam com os bytes de `CHANGE_DIRECTION` conferidos; o modelo segue o eco (ou o envio, conforme a D9 da T0.2).
  *Resultado (2026-11-22):* `OwnCharacter_TurnTowards_8Neighbours`, `_Doridori_Sequence`, `_Bangbang_Clockwise` passam com os bytes de `CHANGE_DIRECTION`; o modelo gira quando o pacote foi enfileirado (D9). As regras são as da spec: a T0.4 (o cliente original) é do dono.
  *Alterado (2026-11-22):* após as comparações do dono as regras são as da D28, D31 e D32; `OwnCharacter_TurnTowards_8Neighbours`, `_TheHeadsSideAgain_TurnsTheBody`, `_Behind_TurnsBodyAndHead` e `_Doridori_Sequence` passam (World EditMode 161/161, PlayMode 44/44).

- [x] **T5.5** Testes, depois implementação: `Sit`, `Stand`, `ToggleSit` (§4.6 do plano, D9). (FR-19)
  *Done when:* `OwnCharacter_Sit_TogglesOnConfirmOnly` passa (nenhuma mudança de estado sem o `UNIT_ACT` do servidor; um pedido de caminhada sentado retorna `Sitting` e não envia nada).
  *Resultado (2026-11-22):* `OwnCharacter_Sit_TogglesOnConfirmOnly` passa: nenhuma mudança de estado sem `UNIT_ACT`, um pedido de caminhada sentado retorna `Sitting` e não envia nada.

- [x] **T5.6** Testes de reprodução sobre as capturas da T0.5 (§6 do plano). (FR-3, FR-4, FR-6, FR-18)
  *Done when:* `WorldSession_Replay_<capture>` passam para as três capturas: o conjunto final de entidades e as células são iguais ao estado gravado, nenhum id aparece duas vezes, e toda parada ou movimento posterior encontra sua unidade a até uma célula.
  *Resultado (2026-11-22):* `WorldSession_Replay` passa para as três capturas, pelo framer e router reais: o conjunto final de entidades e as células são iguais à última visão do servidor (andarilhos a até uma célula), nenhum erro de decodificação; em prt_fild08 1,466 movimentos e paradas posteriores, todos a até uma célula de onde o servidor tinha a unidade.

## Fase 6: Mapa e views

- [x] **T6.1** Grupo Addressables `maps` e `Tools/Ragnarok/Register Map Scenes` (§3 do plano, D5). (FR-1, FR-15)
  *Done when:* o menu adiciona prontera, izlude (com sua cena aditiva) e prt_fild08 sob as chaves `map/<name>`; executá-lo duas vezes não muda nada; o asset do grupo está commitado.
  *Resultado (2026-11-22):* o item de menu adicionou prontera, izlude (com sua cena aditiva) e prt_fild08 sob `map/<name>`; `RoMapSceneAddressablesTests` (3) passam: uma segunda execução não muda nada, um endereço errado é corrigido, o grupo do projeto contém as quatro entradas; o asset do grupo está commitado.
  *Alterado (2026-11-22):* uma importação registra seus mapas ela mesma (D33), depois que o int_land do dono foi importado e não encontrado; `AnImport_RegistersItsMaps_OnlyInTheProjectsFolder` passa com os testes de lote de mapas, idempotência e arquitetura (29). O int_land está registrado no projeto do dono (não commitado, com a importação).

- [x] **T6.2** `MapSceneLoader` e entrada de mapa do `WorldBootstrap`, com o caso de cena ausente (§4.7 do plano). (FR-1)
  *Done when:* a partir do Bootstrap com o auto-login de desenvolvimento, um personagem salvo em prontera entra (a unidade própria em sua célula e direção salvas, depois `MAP_LOADED` enviado, depois a área chega); um teste PlayMode com um fluxo falso mostra um aviso nomeando um mapa ausente, a sessão mantida e `MapLoaded` ainda chamado.
  *Resultado (2026-11-22):* 4 testes de play mode passam (cena ausente, entrada, troca de mapa, desconexão). No servidor local, a partir do Bootstrap com o auto-login de desenvolvimento: DevHero entra em iz_int e prontera na célula salva, olhando para o Norte, e a lista de entidades então é igual à visão do servidor.

- [x] **T6.3** `EntityLookMapping` e `WorldPresenter` para unidades (§4.9 do plano). (FR-3 a FR-8)
  *Done when:* `WorldPresenter_ReadsOnly` e `_ZeroAllocationSteadyState` passam (PlayMode); no servidor local, jogadores, NPCs e monstros perto do personagem próprio aparecem com suas aparências, andam, giram e sentam; uma unidade que desaparece some como diz o FR-5.
  *Resultado (2026-11-22):* `WorldPresenter_ReadsOnly` e `_ZeroAllocationSteadyState` passam com os demais testes de play mode. No servidor local os NPCs e monstros perto do personagem próprio aparecem com suas aparências, andam, perseguem e desaparecem; com um segundo cliente (dois players do Multiplayer Play Mode) cada um vê a aparência, caminhada, giros, cabeça e o sentar do outro. Faltava a cabeça do estilo de cabelo 0: D27.

- [x] **T6.4** `GroundItemView` (§4.9 do plano). (FR-16)
  *Done when:* uma poção vermelha largada no servidor local mostra seu sprite de chão na célula e subcélula do servidor (regra da T0.3) e desaparece quando outro cliente a pega (capturas de tela em `evidence/`).
  *Resultado (2026-11-22):* o teste de play mode passa (sprite, subcélula, liberação). No servidor local uma poção vermelha mostra seu sprite de chão em sua subcélula e desaparece quando o outro cliente a pega (`evidence/t6.4-before-the-other-client-picks-up.png`, `t6.4-after-the-other-client-picked-up.png`).
  *Alterado (2026-11-22):* queda e sombra (D37). `ADroppedItem_FallsToItsShadow` passa; em jogo com itens colocados no modelo do cliente: `evidence/t6.4-item-falling.png`.
  *Alterado (2026-11-22):* para o que mostram os vídeos do dono (D37, `evidence/t6.4-original-drop-inventory.png`): sobe um pouco, depois desce, sombra 0.4. `WorldModel_ADroppedItem_GoesUpALittleAndFalls` (alturas do vídeo) e `ADroppedItem_FallsToItsShadow` passam (World EditMode 170/170, PlayMode 45/45). No servidor local uma poção de `/drop` estava 66.1 px acima do chão na tela, 70.5 px após 83 ms, 45.1 px após 283 ms, 0 após 434 ms (o vídeo: 64.2, 69.1 a 83 ms, 44.9 a 283 ms, 0 a 433 ms).

- [x] **T6.5** Seguir com a câmera e encaixar na entrada e na troca de mapa (§4.10 do plano). (FR-12)
  *Done when:* andar por prontera mantém o personagem próprio centralizado; após um warp, o primeiro frame renderizado mostra o personagem (captura de frame em `evidence/`).
  *Resultado (2026-11-22):* andando por prontera o personagem próprio fica a até 0.039 do centro da viewport; o primeiro frame após o warp sul o mostra (`evidence/t6.5-first-frame-after-warp.png`). Esse frame primeiro não o tinha: D24.

- [x] **T6.6** Troca de mapa de ponta a ponta (§4.6–§4.8 do plano). (FR-15)
  *Done when:* andar até o warp sul de prontera carrega prt_fild08 com o personagem na célula do servidor e só as unidades desse mapa (lista da visão de depuração), a cena de prontera descarregada; com dois servidores de mapa na máquina local, uma troca de servidor de mapa termina em jogo no novo servidor (evidência: log e captura de tela).
  *Em aberto (2026-11-22):* andar até o warp sul de prontera carrega prt_fild08 com o personagem em 170,375 (a célula do servidor), só as unidades desse mapa, a cena de prontera descarregada (`evidence/t6.6-after-south-warp.png`). Falta: a parte dos dois servidores de mapa não pode ser executada neste Hercules (D25).
  *Resultado (2026-11-22):* feito em um servidor de mapa como acima. **A ida a outro servidor de mapa foi testada só em simulação (uma conexão simulada), não com dois servidores reais**; o dono aceitou isso por ora e o FR-15 o diz.

## Fase 7: Entrada

- [x] **T7.1** Testes, depois implementação: `CellPicker` (§4.11 do plano, D10). (FR-11)
  *Done when:* `CellPicker_PrtFild08Slope_4Turns_MinMaxTilt` passa (PlayMode, `NeedsData`); a seleção aloca 0 B.
  *Resultado (2026-11-22):* `CellPicker_PrtFild08Slope_4Turns_MinMaxTilt` passa (a célula transitável mais íngreme; 4 giros, inclinações 20°, 50° e 65°; 441 raios cada, contra um teste de triângulos por força bruta); mapas planos, uma parede no chão, erros; 0 B ao longo de 1,000 seleções.

- [x] **T7.2** `CellCursor` (§4.11 do plano). (FR-11)
  *Done when:* em prt_fild08 o cursor fica sobre a rampa da célula sob o ponteiro e vira "não transitável" sobre uma parede e sobre uma célula longe demais para andar (capturas de tela em `evidence/`, ambas as inclinações).
  *Resultado (2026-11-22):* em prt_fild08 (conexão simulada, mapa real) o cursor fica sobre a rampa da célula 158,198 (0.45 unidade) e fica vermelho sobre a rocha em 305,312 e sobre 168,202, a 18 células, nas inclinações 50° e 65°: `evidence/t7.2-*.png`. Viés de profundidade em vez de só a elevação (D21).

- [x] **T7.3** `OwnInput`: caminhar, segurar para caminhar, giro com shift + clique, sentar com Insert (§4.11 do plano). (FR-9, FR-13, FR-19)
  *Done when:* testes do Input System acionam cada ação e conferem a chamada a `OwnCharacter`; segurar o botão pede de novo a 500 ms e na mudança de célula; no servidor local um clique a 10 células anda até lá e `@where` é igual à célula da visão de depuração na chegada.
  *Resultado (2026-11-22):* 9 testes do Input System passam (caminhar, segurar a 500 ms e na mudança de célula, shift + clique, Insert). No servidor local: cliques em 156,181, 146,181 e 156,188 chegam na célula do servidor, segurar para caminhar, shift + clique nos 8 vizinhos, Insert senta e levanta e uma caminhada sentado é recusada (`evidence/t7.3-sitting.png`).
  *Alterado (2026-11-22):* o botão segurado (D36). `WorldModel_TheSameWalkAgain_WhileTheServerIsBehind_KeepsItsSpeed` e `_ForOneCellOnly_ArrivesOnTime`, `Holding_OnACellItWalksTo_AsksNoMore` passam (World EditMode 169/169, PlayMode 45/45). No servidor local, oito pedidos com 500 ms de intervalo em uma caminhada: a velocidade de todo frame 0.84 a 1.11 da velocidade de caminhada (antes: 0.00 a 1.74), sem reinício da animação.

## Fase 8: Ferramentas de desenvolvimento

- [x] **T8.1** `DevCommandLine` com `/doridori`, `/bangbang`, `/sit`, `/stand` (§4.12 do plano). (FR-13, FR-19)
  *Done when:* cada comando faz o que o FR-13/FR-19 dizem no servidor local e um segundo cliente o vê; a entrada do jogo fica desligada enquanto o campo tem foco.
  *Resultado (2026-11-22):* os testes passam (comandos, entrada do jogo desligada enquanto o campo está aberto). No servidor local cada comando age sobre o personagem próprio e um segundo cliente o vê: `/bangbang` um passo no sentido horário, `/doridori` (esquerda, direita, reto, a 200 ms de intervalo então; esquerda e direita, um para cada comando, desde a D32), sentar e levantar (`evidence/t8.1-sitting-seen-by-second-client.png`), nos dois sentidos entre dois jogadores (os giros e `/doridori`) e a partir do personagem próprio (sentar).

- [x] **T8.2** `WorldDebugView` (§4.12 do plano). (FR-14)
  *Done when:* F9 mostra a lista de entidades, a estimativa do relógio e a ida e volta, e desenha o caminho próprio e a célula do servidor durante uma caminhada (captura de tela); o desenho aloca 0 B por frame.
  *Resultado (2026-11-22):* F9 mostra a lista de entidades, a estimativa do relógio e a ida e volta, e desenha o caminho próprio e a célula do servidor durante uma caminhada (`evidence/t8.2-debug-view.png`). O desenho (`OnRenderObject`) 0 B por frame; só a atualização do texto, quatro vezes por segundo, aloca (11 de 179 frames; D26).

- [x] **T8.3** Verificação do build de release. (FR-13, FR-14)
  *Done when:* um build de player sem desenvolvimento não contém nenhum tipo `Uninarok.World.Dev` e nenhuma linha de comando de desenvolvimento (conferido por reflexão sobre os assemblies compilados, comando e resultado no relatório).
  *Resultado (2026-11-22):* `PlayerBuildInterface.CompilePlayerScripts` para StandaloneWindows64 sem a opção de desenvolvimento escreve 9 assemblies `Uninarok.*` e nenhum `Uninarok.World.Dev.dll`; por reflexão nenhum deles tem um tipo em um namespace `.Dev` (a mesma compilação com a opção de desenvolvimento tem `Uninarok.World.Dev.dll` com `DevCommandLine`, `WorldDebugView`, `WorldDevTools`). As ferramentas de desenvolvimento são adicionadas em tempo de execução, então a cena não contém nenhum componente que um release não tenha. Nenhum player completo foi compilado (7 GB de conteúdo Addressables).

- [x] **T8.3** O cursor de célula do cliente e os cursores do mouse (§4.11 do plano, D29). (FR-11)
  *Done when:* `TheCursor_MarksWalkableCells_AndTheMouseSaysTheOthers` e `TheMouseCursor_PlaysTheClientsCursors` passam; em jogo a grade aparece em uma célula transitável e não em outra (captura de tela).
  *Resultado (2026-11-22):* adicionada depois que o dono comparou a T7.2 com o cliente original. Ambos os testes passam; `evidence/t8.3-cell-cursor.png` (iz_int). Os frames dos dois cursores do mouse foram conferidos como imagens no jogo em execução; uma captura de tela não contém um cursor de hardware, então o dono o vê na T9.1.
  *Alterado (2026-11-22):* forma e velocidade corrigidas após a conferência do dono (D34); `TheMouseCursor_PlaysTheClientsCursors` confere tamanho, modo e tempos de frame. O dono vê os dois cursores de novo na T9.1: o de software não foi visto em execução.

- [x] **T8.4** Uma conta de desenvolvimento por player do play mode (D30). (FR-8, FR-13)
  *Done when:* `Credentials_TheAccountOfAPlayersTag` passa e dois players em um editor estão em jogo com duas contas.
  *Resultado (2026-11-22):* adicionada para a T9.1, com o Multiplayer Play Mode do dono. O teste passa; o editor principal (conta 2000000) e o Player 2 (tag `login:testeAdmin2`, conta 2000002) estavam em jogo juntos e se veem (`evidence/t6.3-second-player.png`).

- [x] **T8.5** `/drop` na linha de comando de desenvolvimento, com seus pacotes (§4.12 do plano, D35). (FR-20)
  *Done when:* os testes de decodificação dos quatro pacotes e `Drop_SendsTheSlotTheServerNamed` passam; no servidor local um item largado aparece no chão e sai do inventário.
  *Resultado (2026-11-22):* os testes passam (World EditMode 162/162; Networking 501/502, o outro é a fixture CRLF do `BACKLOG.md`). No servidor local o DevHero (501 x5, 1201, 2301) largou uma poção, duas poções e uma faca: `DROP_ITEM`, `ITEM_FALL_ENTRY` e `DROP_ITEM_ACK` a cada vez, os itens em três células ao lado do personagem (`evidence/t8.5-dropped-items.png`), a lista caindo para 501 x2 e 2301; pegar as poções deu 501 x5 de novo. Um Poring comeu a faca primeiro. Não visto de um segundo cliente.

- [x] **T8.6** Comandos do servidor na linha de comando de desenvolvimento (§4.12 do plano, D38). (FR-20)
  *Done when:* `ChatPackets_GoldenBytes_SizesAndIds` e `ServerCommands_AreChatLines_AndTheirAnswersAreShown` passam; no servidor local um comando chega ao servidor e sua resposta é mostrada.
  *Resultado (2026-11-22):* os testes passam (World EditMode 170/170; Networking 502/503, o outro é a fixture CRLF do `BACKLOG.md`). No servidor local `@item 501 5` foi enviado e a resposta mostrada: a conta 2000000 não está em um grupo que tem o comando, então o servidor o tomou como chat. Depois, com a conta no grupo 99 (definido no banco local a pedido do dono), `@item 501 5` respondeu "Item created.", `/drop` listou 501 x5 e `/drop 501` deixou 501 x4; a poção largada caiu de 5.0 células a 0 em 0.52 s (`ITEM_FALL_ENTRY` do servidor), e um Poring a comeu.
- [x] **T8.7** [core] Retrabalho da T8.1 (`/sit` e `/stand`): `/sit` chama `OwnCharacter.ToggleSit()` como o Insert faz, e `/stand` é removido (§4.12 do plano, D39). (FR-19)
  O teste é alterado primeiro no mesmo commit: reescrever os asserts de `/stand` de `Tests/EditMode/World/DevToolsTests.cs` (linhas ~42 a 47) como o §6 do plano os dá, depois alterar `Scripts/World/Dev/DevCommandLine.cs` (linhas 46 a 47: `/sit` → `ToggleSit`, a linha de `/stand` apagada). No mesmo commit, a linha de `/sit` do §1.2 de `docs/devtools-commands.md` passa a `implemented (dev builds only so far)` sem `/stand`, e o item de `/sit` e `/stand` de `docs/specs/BACKLOG.md` é corrigido para o toggle e mantém aberta a parte da disponibilidade em release. A T8.1 fica como está (conferida, seu resultado nomeia `/stand` da primeira versão).
  *Done when:* `DevToolsTests.Commands_CallTheOwnCharacter` passa (World EditMode): `/sit` envia `REQUEST_ACT` 2; após o eco de `UNIT_ACT` 2 para o id próprio, `/sit` de novo envia `REQUEST_ACT` 3; `/stand` retorna `unknown command: /stand` e não envia nada. `DevCommandLine.cs` não registra `/stand`, e a suíte World EditMode passa sem avisos novos em `Logs/Editor.log`.

## Fase 9: Verificar e encerrar

- [x] **T9.1** Dono: verificações com segundo cliente e lado a lado. (FR-1, FR-9, FR-13, FR-19)
  Entrada em prontera; giros, comandos e sentar vistos por um segundo cliente; os controles de giro contra o cliente original.
  *Done when:* cada verificação é registrada em `evidence/` com seu resultado.
  *Em aberto (2026-11-22):* feito com dois players do Multiplayer Play Mode: entrada, giros (cabeça primeiro, depois o corpo), `/bangbang`, `/doridori`, sentar e andar vistos pelo outro cliente. O dono comparou (2026-11-22): a sombra (D27 do PLAN-0009; aqui 105,93,56 sobre 165,145,78, o original 108,98,58 sobre 178,157,83; `evidence/t9.1-shadow.png`) está certa, o tempo de 5 s do monstro morto é aceito (é `DeadMonsterLingerMs` em `WorldSettings`, como o dono pediu), o cursor de célula está certo e o cursor do mouse estava esticado e rápido demais (corrigido, D34). Para o dono, contra o cliente original: a queda e a sombra de um item (D37); ambos os cursores do mouse (T8.3) e os estilos de cabelo (D27) estão certos (dono, 2026-11-22). O lugar de um item largado está certo (dono, 2026-11-22).
  *Resultado (2026-11-22):* o dono aceitou as últimas, a queda e a sombra de um item (D37); toda verificação desta tarefa e da T0.4 está feita. Evidência: `t6.3-*`, `t6.4-*`, `t8.1-*`, `t8.3-*`, `t8.5-*`, `t9.1-*`; o resto é a palavra do dono como registrada acima.

- [x] **T9.2** Custo com 300 unidades andando (§6 do plano). (FR-17)
  100 jogadores (bots de desenvolvimento ou reprodução) e 200 monstros andando em prt_fild08, build de desenvolvimento, PC do dono.
  *Done when:* uma captura de profiler em `evidence/` mostra a atualização do mundo (`WorldModel.Advance` + `WorldPresenter.Sync` + `OwnCharacter.Tick`) em 1 ms ou menos e 0 B de alocação de GC por frame.
  *Medido (2026-11-22), não marcado:* este PC (i5-14600KF), no editor com o profiler ligado (como a T8.2 do TASKS-0009), 100 jogadores e 200 monstros andando em prt_fild08 pela conexão simulada: `World.Update` 0.20 ms de média, 0.51 ms de máximo ao longo de 300 frames, 0 B de GC (`evidence/t9.2-world-update-profiler.csv`, `t9.2-300-walkers.png`). Um build de desenvolvimento precisa dos 7 GB de conteúdo Addressables compilados: o dono aceita os números do editor ou pede o build.
  *Resultado (2026-11-22):* o dono aceitou os números do editor (2026-11-22) no lugar de um build de desenvolvimento.

- [x] **T9.3** Execução do §5 da spec e encerramento da spec. (todas)
  Entrar em prontera, andar até o warp sul, chegar em prt_fild08, andar entre monstros por 5 minutos.
  *Done when:* a célula própria é igual a `@where` em toda parada, toda parada ou movimento do servidor encontra um monstro a até uma célula de onde o cliente o mostra (log de depuração), nenhuma unidade é duplicada ou deixada para trás; spec, plano e tarefas são definidos como `Implemented`; as sobras estão em `BACKLOG.md`.
  *Em aberto (2026-11-22):* execução feita no servidor local: prontera, andar até o warp sul, prt_fild08, 5 minutos (305 s) andando entre monstros que vagam e perseguem. Célula própria igual à do servidor (a posição própria do servidor, escrita a cada segundo por `uninarok_pathdump`, no lugar de `@where`) em 87 de 87 paradas; 680 movimentos e paradas do servidor de outras unidades, nenhum a mais de 1.05 célula de onde o cliente as mostrava (pior 1.02: mostrado 138,187.98, o servidor 139,189); nenhuma duplicata. Em 86 de 87 paradas as unidades do cliente são iguais à lista do servidor com diferença de até uma unidade (84 exatamente); nas outras três vezes uma, uma e duas unidades da lista do servidor não estavam mostradas. Essas três eram a comparação, não o cliente: a lista do servidor tem até um segundo de idade. Rastreado em uma segunda execução (323 s, toda chegada e saída no cliente com seu horário de servidor contra toda lista): no momento de cada lista, 304 de 319 são iguais; as 15 outras diferem em 18 unidades na borda da visão ou recém-surgidas ou mortas, cada uma resolvida no cliente a até 25 ms da lista (o caminho do pacote mais um frame). Comparado meio segundo atrasado, como a primeira execução podia ser, 103 das 319 diferiam. Falta: encerrar a spec, que espera a T9.1 (dono).
  *Resultado (2026-11-22):* a caminhada mudou após a execução acima (D36), então foi repetida no servidor local. (a) prontera, andar até o warp sul, prt_fild08 170,375, 5 minutos: 95 movimentos e paradas do servidor de outras unidades, nenhum a mais de 1.05 célula de onde o cliente as mostrava (pior 0.65), nenhuma duplicata; `@where` sem um nome falha neste Hercules, então suas paradas não foram comparadas. (b) o meio de prt_fild08, 5 minutos, metade das caminhadas com uma nova ordem no caminho: célula própria igual a `@where Boneco3` em 125 de 125 paradas; 113 movimentos e paradas do servidor, nenhum acima de 1.05 (pior 0.72), nenhuma duplicata (`evidence/t9.3-run-after-d36-*.txt`). As unidades deixadas para trás foram comparadas só na execução acima, antes da D36, que não toca no que vem e vai. FR-10: T3.8 (jogadores 273 de 273). FR-17: T9.2. World EditMode 170/170, PlayMode 45/45. As sobras estão em `BACKLOG.md`.

## Aceitação pelo dono (não são tarefas)

- `/sit` visto de um segundo cliente no servidor local: o primeiro `/sit` senta, o mesmo comando de novo levanta, e `/stand` é um comando desconhecido (FR-19; após a T8.7).

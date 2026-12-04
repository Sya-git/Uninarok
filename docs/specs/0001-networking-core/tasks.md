# TASKS-0001: Networking Core

| | |
|---|---|
| **Implementa** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**Como usar este arquivo**
- Faça as tarefas **em ordem**. Uma tarefa = um commit revisável. Marque a caixa no mesmo commit.
- Cada tarefa lista os requisitos que atende (`FR-n`) e uma verificação **Done when**. Não marque sem verificar.
- Os testes vêm antes da implementação (red → green). Uma tarefa de "teste falhando" é commitada falhando ou ignorada com `[Ignore("pending Tn")]`, e depois habilitada pela tarefa de implementação.
- Se uma tarefa precisa de uma mudança não coberta pelo plano, pare e atualize o `plan.md` primeiro.

---

## Fase 0: Preparar

- [x] **T0.1** Criar a branch `feature/0001-networking-core`.
  *Done when:* a branch existe e o projeto compila.
- [x] **T0.2** Registrar as decisões de estado da sessão e de keepalive (`InGame` após `MAP_LOADED`; mapa 10 s, char 12 s; `spec.md` seção 6).
  *Done when:* a seção 6 da spec as declara.
- [x] **T0.3** Decidir a codificação do texto na rede: Windows-1252 como padrão, uma constante (`spec.md` seção 6).
  *Done when:* a codificação está declarada na referência de pacotes e na seção 6 da spec.
- [x] **T0.4** Adicionar `com.unity.collections` e `com.unity.test-framework` como dependências diretas em `Packages/manifest.json` (versões já resolvidas em `packages-lock.json`).
  *Done when:* o manifest lista ambos; o projeto compila.
- [x] **T0.5** Criar os assemblies do plano §3: `Uninarok.Networking.Core` (`noEngineReferences: true`), `Uninarok.Networking` (referencia Core e `Unity.Collections`, `InternalsVisibleTo` para os testes), `Uninarok.Networking.Editor`, `Uninarok.Networking.Tests` (EditMode). *(FR-17)*
  *Done when:* o projeto compila; um teste vazio roda no Test Runner e em modo batch.

## Fase 1: Primitivas de wire e dados compartilhados (FR-6, FR-18)

- [x] **T1.1** Escrever `PacketReaderWriterTests` falhando: primitivas little-endian, `ReadSpan`, `Skip`, `Remaining`, estouro lança `PacketFormatException`, zero alocação no caminho feliz.
- [x] **T1.2** Implementar `PacketReader`, `PacketWriter`, `PacketFormatException` em `Core/Wire/` (plano §4.1).
  *Done when:* T1.1 passa.
- [x] **T1.3** Escrever `WireTextTests` falhando: terminação NUL, preenchimento com zeros, truncamento, round trip Windows-1252 incluindo 0x80–0x9F, verificação de capacidade. *(FR-6)*
- [x] **T1.4** Implementar `WireText` com a tabela Windows-1252 escrita à mão, uma sobrecarga por tamanho de `FixedString*` em uso (plano §4.2).
  *Done when:* T1.3 passa.
- [x] **T1.5** Implementar os tipos de dados compartilhados de `docs/data/` (`AccountSex`, `CharInfo`, `UninarokDirection`, `UninarokPosition`, `UninarokMoveData`) em `Runtime/Data/` com `Read`/`Write` e `DataTypeTests` a partir dos vetores de cada doc. *(FR-18)*
  *Done when:* os testes de dados passam.

## Fase 2: Enquadramento (FR-1, FR-2, FR-3, FR-5, FR-6, FR-17, FR-19)

- [x] **T2.1** Adicionar `IPacketLengthTable`, `IPacketRouter`, `IInboundSink` em `Core/Framing/` e os helpers de teste `TableStub` (tamanhos orientados por tabela) e `RecordingRouter` (registra `(id, cópia do payload)`, IDs tratados configuráveis).
  *Done when:* compila; os helpers são usados por um teste.
- [x] **T2.2** Escrever `FramerFramingTests` falhando: fixo, variável, dividido em cada offset de byte, agrupado, em sequência. *(FR-1)*
- [x] **T2.3** Escrever `FramerFaultTests` falhando: ID desconhecido, ID 0, tamanho variável < 4, tamanho inválido na tabela, limite excedido, sem roteamento após falha, um único `FaultReason` com hex. *(FR-2)*
- [x] **T2.4** Escrever `FramerSkipTests` falhando: descarte dividido entre blocos, descarte de `00 00 00 00`, descarte maior que os dados disponíveis. *(FR-3)*
- [x] **T2.5** Escrever `FramerLimitsTests` falhando (limite 256 → 4 chamadas para 1000 pacotes; router que lança exceção deixa o estado consistente; `Stop`; ID conhecido mas não tratado é pulado) e `FramerConcurrencyTests` (`Append` não é bloqueado enquanto o router executa). *(FR-5, FR-19)*
- [x] **T2.6** Escrever `FramerAllocTests` falhando com `Is.Not.AllocatingGCMemory()` sobre 1000 pacotes fixos. *(FR-6)*
- [x] **T2.7** Implementar os buffers do `PacketFramer`: double buffer inbox/work, `Append` (retorna `false` acima do limite), drenagem com compactação e crescimento por dobra (plano §4.3, D1).
  *Done when:* as partes de buffer de T2.2 e T2.5 passam.
- [x] **T2.8** Implementar os passos 1–3 de `Process` com tratamento de cabeçalho, avançar-e-depois-rotear, descarte de não tratados, limite por chamada e `Stop`. *(FR-1, FR-5, FR-19)*
  *Done when:* T2.2, T2.5 e T2.6 passam.
- [x] **T2.9** Implementar `SkipNextBytes` e o passo de descarte antes da análise do cabeçalho. *(FR-3)*
  *Done when:* T2.4 passa.
- [x] **T2.10** Implementar as falhas (`IsFaulted`, `FaultReason` com até 32 bytes em hex, parar a análise, retornar 0). *(FR-2)*
  *Done when:* T2.3 passa; todos os testes da Fase 2 estão verdes.

## Fase 3: Despacho e transporte (FR-2, FR-4, FR-6, FR-7, FR-8, FR-9)

- [x] **T3.1** Escrever `DispatcherTests` falhando: handler que lança exceção não bloqueia o próximo; subscribe/unsubscribe durante o despacho vale a partir do próximo pacote; 100 ciclos de subscribe/unsubscribe deixam a contagem inalterada; `Dispatch` com 3 assinantes aloca 0 bytes. *(FR-4, FR-6, FR-9)*
- [x] **T3.2** Implementar `PacketHandler<T>` e `PacketDispatcher` (slots por tipo, arrays copy-on-write, `try/catch` por callback, plano §4.5).
  *Done when:* T3.1 passa.
- [x] **T3.3** Adicionar `ConnectionRole`, `CloseReason`, `CloseInfo`, `IOutgoingPacket` em `Core/Transport/`.
  *Done when:* compila.
- [x] **T3.4** Escrever `TcpConnectionTests` falhando (`TcpListener` em loopback): fechamento remoto observado em < 1 s com `RemoteClosed`; `Dispose` é silencioso (`LocalDispose`) e ambas as threads terminam; envio vazio retorna `true` e não envia nada; envio após o fechamento retorna `false`; estouro do sink fecha com `ProtocolFault`. *(FR-7, FR-8)*
- [x] **T3.5** Implementar `ConnectAsync` (o cancelamento descarta o socket), o fechamento (`Close`, first-wins `CompareExchange`, `IsClosed`, `Closure`) e a thread de leitura com `Receive` bloqueante, filtros de shutdown silencioso e `Shutdown(Both)` ao fechar (plano §4.4). *(FR-2, FR-7)*
  *Done when:* as partes de recebimento e fechamento de T3.4 passam.
- [x] **T3.6** Escrever `OutgoingTests` falhando: 10 000 envios chegam completos e em ordem; 4 threads emissoras concorrentes não produzem pacotes parciais ou intercalados; `Send<T>` de um pacote de teste fixo aloca 0 bytes após o warm-up; um `Serialize` que lança exceção não deixa bytes parciais; estouro do backlog fecha com `Error` e retorna `false`. *(FR-6, FR-8)*
- [x] **T3.7** Implementar a outbox, a troca do buffer de escrita, a flag de ociosidade, o despertar por `AutoResetEvent`, a thread de escrita, `MaxSendBacklogBytes`, `Send<T>` e `Send(ReadOnlySpan<byte>)`. *(FR-6, FR-8)*
  *Done when:* T3.4 e T3.6 passam.
- [x] **T3.8** Tratar a propriedade dos recursos na saída: a última thread a sair descarta `_outSignal` e o socket. Teste de estresse: 100 ciclos de connect/dispose sem exceção e sem thread vazada. *(FR-7)*
  *Done when:* o teste de estresse passa.

## Fase 4: Pacotes, tabela de tamanhos e router gerado (FR-4, FR-6, FR-18, FR-19)

- [x] **T4.1** Adicionar `InPacketAttribute`/`OutPacketAttribute` em `Core/Protocol/` e o `HerculesPacketTableGenerator` (menu do Editor) que transforma `fixtures/hercules-packetlen-20220406.json` em `Core/Protocol/HerculesPacketTable.g.cs` (plano §4.8). Gerar e commitar a tabela. *(FR-18, FR-19)*
  *Done when:* a tabela compila e `GetLength(0x0064) == 55`, `GetLength(0x006B) == -1`, `GetLength(0x0000) == -2`.
- [x] **T4.2** Copiar o fixture para `Tests/EditMode/Networking/Fixtures/` e adicionar `PacketTableTests` (a tabela gerada é igual ao fixture; sem valores inválidos). *(FR-18)*
  *Done when:* o teste passa.
- [x] **T4.3** Criar o projeto gerador `Tools/Uninarok.Networking.Generator/` (`netstandard2.0`, versão de `Microsoft.CodeAnalysis` suportada pelo editor), emitindo `GeneratedPacketRouter` e os diagnósticos em tempo de compilação do plano §4.6. Compilá-lo para `Runtime/Packets/Generator/` com o label `RoslynAnalyzer` e todas as plataformas excluídas. *(FR-4, FR-18)*
  *Done when:* com um `struct` `[InPacket]` de teste o router é gerado; um ID duplicado ou tamanho `0` falha a compilação com o diagnóstico do gerador; um assembly sem pacotes compila sem arquivo gerado.
- [x] **T4.4** Escrever `RouterTests` falhando: payload malformado chama `onDecodeError` uma vez e o próximo pacote é despachado; ID não tratado retorna `false`. *(FR-4, FR-19)*
  *Done when:* os testes existem e falham ou estão ignorados até T4.6.
- [x] **T4.5** Escrever `PacketSizeTests`: o `Size` de cada `[InPacket]`/`[OutPacket]` é igual ao de `HerculesPacketTable`. *(FR-18)*
  *Done when:* o teste existe (passa trivialmente até que pacotes sejam adicionados).
- [x] **T4.6** Implementar os pacotes do servidor de login no escopo (plano §4.6) com `PacketIds`, seguindo `Packets/Packet-Implementation.md`; adicionar seus `PacketDecodeTests` e testes de bytes de referência (golden-byte) a partir dos docs. Atualizar o `Status` de cada doc no mesmo commit. *(FR-6, FR-18)*
  *Done when:* os testes de decodificação, golden-byte, tamanho e router passam para esses pacotes.
- [x] **T4.7** O mesmo para os pacotes do servidor de personagem no escopo. *(FR-6, FR-18)*
  *Done when:* como T4.6.
- [x] **T4.8** O mesmo para os pacotes do servidor de mapa no escopo. *(FR-6, FR-18)*
  *Done when:* como T4.6.

## Fase 5: Ponto de conexão (FR-5, FR-7, FR-8, FR-9, FR-16, FR-20)

- [x] **T5.1** Adicionar `NetLog` (`Trace` com `[Conditional("UNINAROK_NET_TRACE")]`, `ReportClosure`, `HandlerError`, `DecodeError`), `IClock`, `UnityClock` e `NetworkSettings`. *(FR-16)*
  *Done when:* compila; um teste mostra que as chamadas a `Trace` são removidas sem o define (sem alocação).
- [x] **T5.2** Adicionar `INetworkClient`, `ConnectionStatus` e `Subscriptions`, com um teste de `Subscriptions`: 100 ciclos de add/clear deixam as contagens de handlers inalteradas. *(FR-9, FR-20)*
- [x] **T5.3** Adicionar `FakeNetworkClient` no assembly de testes (registra os bytes enviados, dispara `Connected`/`Disconnected`, entrega pacotes por meio de um dispatcher real). *(FR-20)*
  *Done when:* usado por um teste.
- [x] **T5.4** Escrever `NetworkClientTests` falhando (plano §6): `Connected` disparado uma vez; porta fechada dispara `Disconnected(ConnectFailed)`; recusa seguida de fechamento do servidor entrega a recusa primeiro; `Disconnect` não dispara nada e não registra nada; reconectar a partir de um handler interrompe o stream antigo; ID desconhecido fecha com `ProtocolFault` e exatamente um log de erro. *(FR-2, FR-7, FR-8)*
- [x] **T5.5** Implementar `NetworkClient` (plano §4.7): instância única, `DontDestroyOnLoad`, composição em `Awake`, `Connect`/`Disconnect` com `Stop` do framer e limpeza de connect obsoleto, passos 1–4 de `Pump`, `Send`, `SkipNextBytes`, `Subscribe`. Deixar a construção do `Flow` para T6.8. *(FR-5, FR-7, FR-8)*
  *Done when:* T5.4 passa.
- [x] **T5.6** Escrever `PumpOwnershipTests` (varredura do código-fonte: `Process` só a partir de `NetworkClient` e dos testes; `TcpConnection` só a partir de `NetworkClient` e dos testes do Core). *(FR-5, FR-20)*
  *Done when:* o teste passa.
- [x] **T5.7** (Opcional, `UNINAROK_NET_TRACE`) Adicionar o tee de captura que grava os bytes recebidos em `persistentDataPath/captures/{role}-{timestamp}.bin`.
  *Done when:* uma execução contra o Hercules produz arquivos de captura. *(Verificado aqui contra um servidor em loopback com `UNINAROK_NET_TRACE` definido: `Login-20261117-112049.bin` continha os bytes recebidos. A execução contra o Hercules é a T9.1.)*

## Fase 6: Managers e fluxo (FR-3, FR-9 a FR-14, FR-20)

- [x] **T6.1** Adicionar `SessionContext` (`ServerEndpoint` já existe desde T4.6), `CharacterSlots`, `MapEndpoint`, `MapEntry`, `CharacterDraft`, `FlowState`, `FailureCode`, `FlowFailure`, `IServerManager`, `LoginRefusal`, `PinState` e `FakeClock` nos testes (plano §4.9). *(FR-12)*
  *Done when:* compila.
- [x] **T6.2** Escrever `LoginManagerTests` falhando (`FakeNetworkClient`): bytes de `REQUEST_LOGIN` enviados em `OnConnected`, credenciais limpas depois; `ACCEPT_LOGIN` preenche `Context` e `Servers` e dispara `Accepted`; cada um dos três pacotes de recusa dispara `Refused` uma vez; nenhuma assinatura após `Exit`. *(FR-9, FR-11, FR-12, FR-20)*
- [x] **T6.3** Implementar `LoginManager`.
  *Done when:* T6.2 passa.
- [x] **T6.4** Escrever `CharacterManagerTests` falhando: `SkipNextBytes(4)` é chamado antes de `CHARACTER_SERVER_REQUEST_ENTRY` ser enviado; `PinState` é `Unknown` após `Enter`; a lista de personagens preenche `Context.Characters`; sucesso na criação adiciona um personagem; falha na criação expõe o motivo; atribuição de mapa com porta 40000 armazena 40000; recusa expõe o motivo; ping a cada 12 s com `AccountId`, nenhum após `Exit`, o `Tick` do keepalive não aloca nada. *(FR-3, FR-12, FR-13, FR-14)*
- [x] **T6.5** Implementar `CharacterManager`.
  *Done when:* T6.4 passa.
- [x] **T6.6** Escrever `ZoneManagerTests` falhando: bytes de `REQUEST_ENTER_MAP` com valores de `Context` e timestamp do clock; `AUTHENTICATION_ACCEPTED` preenche `Context.Entry` e dispara `Authenticated`; `MAP_ENTRY_REFUSAL` dispara `EnterRefused`; nenhum heartbeat antes de `SendMapLoaded`; depois dele, `HEARTBEAT_REQUEST` a cada 10 s com timestamps crescentes; nenhum após `Exit`; o `Tick` do heartbeat não aloca nada. *(FR-6, FR-14)*
- [x] **T6.7** Implementar `ZoneManager`.
  *Done when:* T6.6 passa.
- [x] **T6.8** Escrever `FlowTransitionTests` falhando (`FakeNetworkClient`, `FakeClock`), orientados por tabela a partir do plano §4.9: toda transição válida com suas ações, todo comando inválido rejeitado com um aviso, todo prazo (`ConnectTimeout` vs `ReplyTimeout`, `MapLoadSeconds` após `Authenticated`), mapeamento `CloseReason` → `FailureCode`, fechamento em `InGame` → `Disconnected`, credenciais erradas enviam exatamente um `REQUEST_LOGIN`, `Reset`. *(FR-10, FR-11, FR-13)*
- [x] **T6.9** Implementar `NetworkFlow` (estado, comandos, ativação dos managers, prazos, `Tick`, `Dispose`) e construí-lo em `NetworkClient.Awake`. *(FR-10, FR-11, FR-20)*
  *Done when:* T6.8 passa; uma execução manual contra o Hercules local chega a `CharSelection`. *(T6.8 passa; a execução manual chegou a `CharSelection`, e na verdade a `InGame`, contra um Hercules real compilado para 20220406 em 2026-11-17.)*

## Fase 7: Auto-login de desenvolvimento (FR-15)

- [x] **T7.1** Implementar `DevAutoLogin` conforme o plano §7.1: uma ação por entrada de estado, `MapLoaded()` em `LoadingMap`, `maxLoginAttempts`, todo campo usado, credenciais vindas de `EditorPrefs` ou do arquivo local. Adicionar `NetworkClient` e `DevAutoLogin` à cena de bootstrap. *(FR-11, FR-15)*
  *Done when:* uma execução com credenciais erradas envia exatamente uma requisição de login; o arquivo da cena não contém credenciais. *(Verificado sobre sockets reais em loopback com um servidor de login que recusa: `DevAutoLoginIntegrationTests`; verificação da cena: `BootstrapScene_ContainsTheDevTools_ButNoCredentials`. Contra um Hercules real isso é repetido na T9.5.)*
- [x] **T7.2** Envolver `DevAutoLogin` em `#if UNITY_EDITOR || DEVELOPMENT_BUILD`; compilar um player de release e confirmar que o tipo está ausente. *(FR-15)*
  *Done when:* o build de release compila e não contém o tipo. *(Verificado em 2026-11-17 com um player de release, backend Mono porque o CoreCLR não está instalado aqui: o `Uninarok.Networking.dll` do player não tem nenhum de `DevAutoLogin`, `DevAutoLoginDriver`, `DevAutoLoginSettings`, `DevCredentials`, `DevCredentialsSource`, enquanto o assembly do editor tem os cinco; nenhum assembly de Editor está no player. Os acompanhamentos estão em `docs/specs/BACKLOG.md`.)*

## Fase 8: Verificação de alocação (FR-6)

- [x] **T8.1** Registrar as threads de socket com `Profiler.BeginThreadProfiling` a partir do Runtime (o Core continua sem dependência da engine).
  *Done when:* as threads de leitura e escrita aparecem no Profiler. *(Verificado no editor com um log binário do Profiler gravado enquanto um `NetworkClient` real conectava por loopback: ele contém o grupo `Uninarok.Net` com as threads `Login.Read` e `Login.Write`. O comportamento do hook é coberto por `SocketThreadHookTests`.)*
- [x] **T8.2** Build de desenvolvimento: captura do Profiler de login → mapa e 60 s em jogo. Verificar que não há GC Alloc por pacote vindo da camada de rede na thread principal; registrar as alocações das threads de socket. Se importarem, adicionar um acompanhamento (por exemplo `SocketAsyncEventArgs`) em `docs/specs/BACKLOG.md`.
  *Done when:* números ou capturas de tela estão no PR. *(Feito em 2026-11-17, player Windows de desenvolvimento, Unity 6000.7.0b7, backend **Mono** porque o suporte a player CoreCLR não está instalado; medido com `NetworkProbe` (`-uninarok-probe network`, `GC Allocated In Frame` por frame na thread principal) contra um Hercules real compilado para 20220406: **login até o mapa** 0,3 s, 851.653 B (decodificação e linhas de log a frio; máx. 93 KB em um frame); **60 s em jogo, ocioso**: 5,05 milhões de frames, 12.036 B em 15 frames, **todos no início da fase** (o frame de transição), depois nenhum; heap gerenciado nos 60 s: 2.433.024 B para 2.433.024 B (delta 0) e coletas de GC 18 para 18 em **todas as threads**, então as threads de socket não alocaram nada que sobrevivesse ou disparasse uma coleta. Baseline sem rede: 13.019 B em um frame de inicialização. Alocação por pacote vinda da camada de rede: nenhuma.)*

## Fase 9: Verificação com sessão real (FR-1, FR-17 e todos)

- [x] **T9.1** Gravar capturas (T5.7) de um login completo, de uma sessão no servidor de personagem e de pelo menos 60 s de tráfego do mapa. Confirmar que o prefixo do servidor de personagem é de 4 bytes para PACKETVER 20220406.
  *Done when:* existem arquivos `.bin` em `Assets/Tests/EditMode/Networking/Captures/`. *(Feito em 2026-11-17: `Login-`, `Character-` e `Map-20261117-124252.bin` gravados contra um Hercules compilado para 20220406; o prefixo do servidor de personagem é de 4 bytes, confirmado: `80 84 1E 00` é o ID da conta. A captura do mapa contém 62 s de jogo: 78 pacotes, 32 IDs distintos, 6 respostas de heartbeat.)*
- [x] **T9.2** Gerar `*.expected.txt` a partir da execução com o buffer inteiro (`skip=N`, depois `id,payloadLen,crc32`), revisar à mão, commitar.
  *(Feito: as listas foram revisadas à mão: o payload de todo pacote fixo é igual ao tamanho da tabela menos 2, todo pacote variável tem um tamanho consistente, sem falha.)*
- [x] **T9.3** Adicionar `CaptureReplayTests` sobre tamanhos de bloco {1,2,3,7,64,inteiro}. *(FR-1, FR-17)*
  *Done when:* todas as capturas × tamanhos de bloco passam, e os bytes consumidos são iguais ao tamanho do arquivo menos o skip, sem falha.
  *(Feito: as 3 capturas x 6 tamanhos de bloco passam, com `skip=4` para o servidor de personagem; `RealCaptureDecodeTests` também decodifica todo pacote recebido implementado nelas sem sobra.)*
- [x] **T9.4** Executar o smoke test manual completo contra o Hercules local: login, selecionar servidor, criar personagem, selecionar personagem, entrar no mapa, 60 s ocioso com heartbeat, parar o servidor. Verificar que não há exceções não tratadas, nem logs de erro repetidos, e que o fluxo termina em `Disconnected`. *(spec §5)*
  *(Servidor real compilado para 20220406, 2026-11-17. Login, seleção de servidor, lista de personagens, estado do PIN, seleção de personagem, atribuição de mapa e entrada no mapa funcionam: `InGame` em 113 ms. Criação de personagem: `DevHero` foi criado no slot 1 (`CREATE_CHARACTER` aceito); um nome duplicado voltou como `CreationFailed(0)` e o fluxo retornou a `CharSelection` com o motivo (13 ms). A resposta de sucesso é `0x0B6F`, não `0x006D`: `0x006D` é o ID anterior a `PACKETVER_MAIN_NUM 20201007`, então a primeira execução a pulou pelo tamanho e esperou o timeout de resposta; corrigido. Keepalives, com controles: em `CharSelection` o ping de 12 s mantém a sessão por 70 s, e sem ele o servidor fecha aos 60,5 s; em jogo o heartbeat de 10 s mantém a sessão por 62 s, e sem ele o servidor fecha aos 60,3 s e o fluxo termina em `Disconnected`, não em `Failed`. A resposta de sucesso `0x0B6F` foi então observada ao vivo com uma segunda criação (`DevHero2`, slot 2): decodificada em 15 ms, o fluxo retornou a `CharSelection` com 3 personagens e HP e SP de 64 bits corretos.)*
- [x] **T9.5** Executar as verificações de falha: porta fechada → `Failed(ConnectFailed)` ou `Failed(ConnectTimeout)` dentro do timeout; servidor silencioso → `Failed(ReplyTimeout)`; senha errada → uma requisição, `Failed(LoginRefused)`. *(FR-10, FR-11)* *(Verificado sobre sockets reais em loopback com um `NetworkClient` e um `NetworkFlow` reais, `FlowIntegrationTests`: porta fechada dá `Failed(ConnectFailed)` em cerca de 2 s; um servidor que aceita e fica em silêncio dá `Failed(ReplyTimeout)` dentro do timeout configurado; senha errada dá um `REQUEST_LOGIN` e `Failed(LoginRefused)`; um servidor que fecha de imediato dá `RemoteClosed`; lixo dá `ProtocolFault`. As mesmas verificações contra um Hercules real fazem parte da execução da T9.4.)*
- [x] **T9.6** Repetir a captura da T8.2 depois de todas as fases e comparar. *(FR-6)* *(Feito: a mesma captura depois de todas as fases. Os testes de editor da Fase 8 mostraram 0 B para um pump de 1000 pacotes recebidos, um envio, um pump ocioso e um tick do fluxo; a execução no player acima mostra o mesmo em regime estável com tráfego real (6 heartbeats e suas respostas em 60 s). Sem regressão. Repetido no backend CoreCLR (6000.7.0b7, player Windows de desenvolvimento) em 2026-11-17: baseline de 36 frames com alocação, todos nos primeiros 0,02 s; execução com rede, ocioso em jogo por 60 s: 13 frames com alocação (62.298 B), todos dentro da primeira rajada de frames no início da fase, depois nenhum; heap gerenciado 1.843.240 B antes e depois, coletas de GC 3 para 3; threads: 20 ciclos, 40 iniciadas, 40 encerradas, 0 em execução. Mesmo resultado do Mono.)*
  *Done when:* os números estão no PR.
- [x] **T9.7** Verificar que o fechamento destrava as threads de leitura e escrita em cada plataforma alvo (editor, build Windows, cada alvo mobile em uso), sem threads vazadas após 20 ciclos de connect/dispose. *(FR-7)*
  *Done when:* a contagem de threads volta à linha de base em cada plataforma. *(Verificado em 2026-11-17 para os alvos que este projeto usa: editor (`SocketThreadHookTests`, `TcpConnectionStressTests`, 100 ciclos) e o **player Windows de desenvolvimento** (`NetworkProbe threads`: 20 ciclos de connect/dispose deram 40 threads de socket iniciadas, 40 encerradas, 0 em execução, pico de 4). `Process.Threads` não é suportado no player Mono da Unity, então a contagem usa os hooks de início/parada (`NetProfiling.SocketThreadsRunning`). Nenhum alvo mobile está configurado neste projeto; execute o probe em um quando for adicionado: a D17 (fechar o socket após o shutdown) existe porque o Mono precisou dela.)*

## Fase 10: Encerramento

- [x] **T10.1** Executar a suíte EditMode completa em modo batch (CLI no plano §6).
  *Done when:* todos os testes passam na saída do batch. *(Verificado em 2026-11-17: `Unity.exe -batchmode -nographics -projectPath <cópia de rascunho> -runTests -testPlatform EditMode` em uma cópia de rascunho do projeto (para não perturbar o editor aberto): 446 de 446 passaram, 0 falharam, 0 ignorados, código de saída 0. Isso também cobre a metade batch-mode da T0.5.)*
- [x] **T10.2** Definir o status de `spec.md` como `Implemented`, marcar todas as caixas aqui, listar os itens adiados em `docs/specs/BACKLOG.md`.
  *Done when:* a descrição do PR linka spec, plano e resultados dos testes.

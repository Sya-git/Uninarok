# TASKS-0023: Entrada no jogo

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**Notas desta spec**
- Tarefa base do ONDA-1 (primeira do TASKS-0021, `Uninarok.ClientData`, `ClientMessageTable`, `ClientText`, `UiRoot.WorldLayer`, `UiRoot.ModalLayer`) já entregue. Não é recriada aqui.
- Testes test-first que referenciam tipos novos declaram o tipo vazio (sem lógica) na própria tarefa de teste, para o projeto continuar compilando. Cada caso fica com `[Ignore("pending Tn.m")]` até a tarefa que o implementa remover o Ignore.
- Pacote novo: struct, doc em `Packets/`, constante em `PacketIds` e linha em `Packets/INDEX.md` na posição ordenada por ID, tudo no mesmo commit.
- `Bootstrap.unity` é editada só em T5.6, com a `main` já integrada à branch (ONDA-1 §8).
- Nenhuma tarefa depende do dono. Conferências manuais estão em "Acceptance by the owner (not tasks)".
- Tarefas `[critical]`: T1.21 (máquina de estados do PIN) e T1.22 (transições do `NetworkFlow`).

---

## Fase 1: Rede (config, pacotes, motivos, PIN, comandos)

- [x] **T1.1** [core] Escrever `LoginServerConfigTests` (JSON válido, arquivo ausente, JSON inválido, porta fora de faixa) em `Networking.Tests`, com `[Ignore("pending T1.2")]`. (FR-5)
  *Done when:* os quatro casos compilam e aparecem como Ignored com o motivo "pending T1.2".

- [x] **T1.2** [core] Implementar `LoginServerConfig.TryParse` e a leitura de `server.json` em `NetworkClient.EnsureInitialized`, uma vez, antes de criar o `NetworkFlow`. Arquivo ausente usa `loginHost`/`loginPort`; inválido gera `LogWarning` e o mesmo fallback. Remover o Ignore de T1.1. (FR-5)
  *Done when:* `LoginServerConfigTests` passa; sem `server.json`, `LoginHost`/`LoginPort` devolvem o valor serializado.

- [x] **T1.3** [quick] Adicionar `StreamingAssets/server.json` com `{"host":"127.0.0.1","port":6900}`. (FR-5)
  *Done when:* o arquivo existe com esse conteúdo e `LoginServerConfig.TryParse` lê `127.0.0.1` e `6900`.

- [x] **T1.4** [core] Escrever `PacketSizeTests` e `PacketDecodeTests` com bytes dourados dos 17 pacotes da tabela §4.2 do plano e do slot de 1 byte do `CharInfo`. Declarar os structs como tipos vazios para compilar. Cada caso com `[Ignore("pending T1.5")]` … `[Ignore("pending T1.12")]`, conforme o grupo. (FR-4, FR-7, FR-8, FR-9, FR-12, FR-15, FR-16)
  *Done when:* a suíte compila; há casos para os 17 pacotes e para o slot de 1 byte; todos aparecem como Ignored.

- [x] **T1.5** [core] Implementar os pacotes de entrada do PIN: `0x08BB` PINCODE_MAKESTATE, `0x08BF` PINCODE_EDITSTATE, `0x0AE9` PINCODE_LOGINSTATE3. Remover o Ignore desses casos. (FR-7, FR-8)
  *Done when:* os casos desses três pacotes passam; as três linhas estão no `INDEX.md` em ordem de ID.

- [x] **T1.6** [core] Implementar os pacotes de saída do PIN: `0x08B8` PINCODE_CHECK, `0x08BA` PINCODE_SETNEW, `0x08BE` PINCODE_CHANGE, `0x08C5` PINCODE_WINDOW_REQUEST. Remover o Ignore. (FR-7, FR-8)
  *Done when:* os casos desses quatro pacotes passam; as linhas estão no `INDEX.md` em ordem de ID.

- [x] **T1.7** [core] Implementar os pacotes de exclusão de entrada: `0x0828` CHARACTER_DELETE_RESERVED, `0x082A` CHARACTER_DELETE_ACCEPTED, `0x082C` CHARACTER_DELETE_CANCELLED. Remover o Ignore. (FR-15, FR-16)
  *Done when:* os casos desses três pacotes passam; as linhas estão no `INDEX.md` em ordem de ID.

- [x] **T1.8** [core] Implementar os pacotes de exclusão de saída: `0x0827` CHARACTER_DELETE_RESERVE, `0x0829` CHARACTER_DELETE_ACCEPT (com nascimento AAMMDD), `0x082B` CHARACTER_DELETE_CANCEL. Remover o Ignore. (FR-15, FR-16)
  *Done when:* os casos desses três pacotes passam; as linhas estão no `INDEX.md` em ordem de ID.

- [x] **T1.9** [core] Implementar `0x083E` REFUSE_LOGIN_R2, com o mesmo layout do `0x0B02` (26 bytes). Remover o Ignore. (FR-4)
  *Done when:* o caso de `0x083E` passa; a linha está no `INDEX.md` em ordem de ID.

- [x] **T1.10** [core] Implementar os pacotes de slot: `0x0B70` CHARACTER_SLOT_MOVED (entrada, tamanho variável) e `0x08D4` CHARACTER_SLOT_MOVE (saída, 8 bytes). Remover o Ignore. (FR-12)
  *Done when:* os casos desses dois pacotes passam; as linhas estão no `INDEX.md` em ordem de ID.

- [x] **T1.11** [core] Ler o slot do `CharInfo` como 1 byte mais 1 byte ignorado, mantendo 175 bytes. Atualizar `docs/data/CharInfo.md` no mesmo commit. Remover o Ignore do caso de slot. (FR-9, FR-12)
  *Done when:* o caso de slot de 1 byte passa; `docs/data/CharInfo.md` descreve os dois bytes.

- [x] **T1.12** [core] Implementar `0x0B72` CHARACTER_PAGE_DATA (tamanho variável: `len.W` e registros de personagem em `CharInfo`). Remover o Ignore. (FR-9, FR-15)
  *Done when:* o caso de `0x0B72` passa com uma página de dois registros e com página vazia.

- [x] **T1.13** [core] Escrever `SecretLoggingTests`: senha, PIN e data de nascimento não aparecem em log nem em dump de pacote, com `[Ignore("pending T1.14")]`. (FR-3)
  *Done when:* os casos compilam e estão Ignored com o motivo indicado.

- [x] **T1.14** [core] Remover do log e do dump de pacote os campos secretos (login, `PINCODE_*`, `CHARACTER_DELETE_ACCEPT`), sem alterar o conteúdo enviado. Remover o Ignore de T1.13. (FR-3)
  *Done when:* `SecretLoggingTests` passa.

- [x] **T1.15** [core] Escrever `PinScrambleTests` com vetores derivados de `pincode.cpp` do Hercules (`Hercules-2026.09/src`), com `[Ignore("pending T1.16")]`. Declarar `PinScramble` vazio para compilar. (FR-7)
  *Done when:* há pelo menos três vetores (seeds diferentes) e todos estão Ignored.

- [x] **T1.16** [core] Implementar `PinScramble.Permutation(uint seed, Span<byte> table)` com o mesmo algoritmo de `pincode.cpp`. Remover o Ignore de T1.15. (FR-7)
  *Done when:* `PinScrambleTests` passa.

- [x] **T1.17** [core] Escrever `PinGateTests`, `FlowTransitionTests` e `CharacterRequestTests` conforme plano §6, com `[Ignore("pending T1.18")]`, `[Ignore("pending T1.20")]`, `[Ignore("pending T1.21")]`, `[Ignore("pending T1.22")]` ou `[Ignore("pending T1.23")]` por caso (casos de comando, `Pending` e tempo esgotado são da T1.23). (FR-4, FR-6, FR-7, FR-8, FR-9, FR-15, FR-16, FR-18)
  *Done when:* os três arquivos compilam; cada caso aparece Ignored com a tarefa correspondente.

- [x] **T1.18** [core] Criar `ReasonSource`, `ServerReason` e `FlowFailure.Reason`; ajustar as construções existentes de `FlowFailure`. `LOGIN_REFUSAL`, `REFUSE_LOGIN_3` e `REFUSE_LOGIN_R2` geram `ReasonSource.LoginRefusal` com o código. `NetworkFlow.Failure` passa a ser preenchido também em `Disconnected`. Remover os Ignores de T1.18 em `FlowTransitionTests` e atualizar `InGame_MapDisconnect_MovesToDisconnected_NotFailed`, que espera `Failure` nulo (plan §4.3). (FR-4, FR-18)
  *Done when:* os casos de motivo de recusa e de `Disconnected` passam; `ToString()` não é mais a única fonte do motivo.

- [x] **T1.19** [core] Ajustar os testes existentes de `NetworkFlow` e `CharacterManager` para injetar `0x08B9` com estado OK, antes do bloqueio do PIN. Sem mudança de produção. (FR-7)
  *Done when:* as suítes `Networking.Tests` existentes passam sem alteração de resultado.

- [x] **T1.20** [core] Implementar em `CharacterManager`: `Pending`, `CharacterRequest`, `RequestFinished(pedido, result)`, `CharactersChanged`, upsert por `CharId` no `0x0B72` (nunca remove em página vazia), remoção só por `0x082A` com sucesso, prazo de exclusão (valor acima de 1.000.000.000 é timestamp absoluto, abaixo são segundos restantes) e `ReplySeconds` em `NetworkSettings`. Remover os Ignores de T1.20 em `CharacterRequestTests`. (FR-9, FR-12, FR-15, FR-16)
  *Done when:* os casos de T1.20 de `CharacterRequestTests` passam, incluindo upsert e interpretação da data.

- [x] **T1.21** [critical] Implementar o `PinGate` em `CharacterManager` conforme plano §4.4: estados `Waiting`, `Enter`, `Create`, `Change`, `Passed`; graça de `PinPushGraceSeconds` (1 s) antes de enviar `0x08C5`; `PinReplySeconds` (3 s) sem resposta vira `Passed`; `SubmitPin`, `CreatePin`, `ChangePin` em `NetworkFlow`; `SelectCharacter`, `CreateCharacter`, exclusão e troca de slot devolvem `false` enquanto `PinGate != Passed`. Acrescentar os dois prazos em `NetworkSettings`. Remover os Ignores de `PinGateTests`. (FR-3, FR-7, FR-8)
  *Done when:* `PinGateTests` passa (estados 0/1/2/3/5/7/8, graça, `0x08C5` só sem estado, sem resposta em 3 s, bloqueio de comandos).

- [x] **T1.22** [critical] Implementar em `NetworkFlow` as transições de `FlowTransitionTests`: `ReturnToLogin` (de `ServerSelection` ou `CharSelection` para `Idle`, sem `Failure`, fecha a conexão); `0x0081` em qualquer servidor gera `ServerNotice` e encerra o fluxo na hora; `0x006C` em `ConnectingToChar` gera `CharacterRefusal`, e em `CharSelection` continua devolvendo à seleção. Remover os Ignores restantes de `FlowTransitionTests`. (FR-4, FR-6, FR-18)
  *Done when:* `FlowTransitionTests` passa sem nenhum Ignore pendente.

- [x] **T1.23** [core] Implementar em `NetworkFlow` os comandos `DeleteCharacter`, `CancelDelete`, `ConfirmDelete` e `MoveCharacter`, com `Pending` do `CharacterManager` e bloqueio pelo `PinGate`. Aplicar `ReplySeconds` enquanto `Pending != None`; estouro vira `ReplyTimeout`. (FR-12, FR-15, FR-16)
  *Done when:* os casos de comando e de timeout de `CharacterRequestTests` passam; nenhum caso de `Networking.Tests` ficou Ignored.

---

## Fase 2: Teclado, diálogos e linha de dev

- [x] **T2.1** [core] Escrever `UiKeyboardTests` e `UiDialogsTests` (pilha de Enter por prioridade, captura, frame de liberação, Esc do diálogo, `CloseAll` sem callback), com `[Ignore("pending T2.2")]` e `[Ignore("pending T2.3")]`. Declarar os tipos vazios para compilar. (FR-11, FR-16, FR-18)
  *Done when:* os testes compilam e estão Ignored com o motivo indicado.

- [x] **T2.2** [core] Implementar `UiKeyboard` (`UiRoot.Keyboard`): `Capture()` (IDisposable), `Captured` (captura ativa, liberada neste frame, ou campo de texto focado) e `Submit` (`UiEscapeStack`). `UiRoot` lê Enter e Enter numérico e chama `Submit.Dispatch()`. Remover os Ignores de `UiKeyboardTests`. (FR-11, FR-16)
  *Done when:* `UiKeyboardTests` passa.

- [x] **T2.3** [core] Implementar `UiDialogs` (`UiRoot.Dialogs`): `Message`, `Confirm`, `Input` (com senha e tamanho máximo), `IsOpen`, `BlocksInput`, `TryEscape`, `CloseAll`. Diálogos empilham em `ModalLayer`, só o do topo responde, cada um mantém uma `Capture()` e tem a classe `ui-blocks-world`; o campo é zerado ao fechar. Registrar `Submit` com prioridade 0. Remover os Ignores de `UiDialogsTests`. (FR-16, FR-18)
  *Done when:* `UiDialogsTests` passa.

- [x] **T2.4** [core] Ajustar `UiWorldBinder`: registrar `_escape.Register(5, Dialogs.TryEscape)`; despachar Esc também com diálogo aberto e `HotkeysAllowed` falso; `HotkeysAllowed` falso com `Keyboard.Captured`; `OnWorldLeft` chama `Dialogs.CloseAll()` só quando `InGame` era verdadeiro. (FR-11, FR-18)
  *Done when:* os testes existentes de `World.UI` passam e um caso novo mostra que Esc fecha o diálogo sem fechar a janela da frente.

- [x] **T2.5** [core] Fazer `DevCommandLine` abrir pelo `Submit` com prioridade 30: não consome (devolve `false`) se já está aberta, se o fluxo não está em `InGame` ou com `Keyboard.Captured`; ignora o Enter do `OnGUI` no frame em que abriu. Remover a abertura pelo `OnGUI`. (FR-1, FR-20)
  *Done when:* os testes existentes de `World.Dev` passam; `OnGUI` não abre mais a linha (busca no arquivo sem ocorrência).

---

## Fase 3: Assembly Front, importador, login, servidores, avisos, música e som

- [x] **T3.1** [quick] Criar o assembly `Uninarok.Front` (runtime) com as referências do plano §3, as pastas `Scripts/Front/` e `UI/Front/`, e os asmdefs de teste `Front.Tests` (`Tests/EditMode/Front/`) e `Front.PlayTests` (`Tests/PlayMode/Front/`). (FR-1)
  *Done when:* o Unity compila o assembly vazio e os dois asmdefs de teste aparecem no Test Runner.

- [x] **T3.2** [core] Escrever `FrontScreensTests`, `FrontMessagesTests`, `FrontPrefsTests` e `LoginValidationTests`, com `[Ignore("pending T3.3")]` e `[Ignore("pending T3.7")]` por caso. Declarar os tipos vazios para compilar. (FR-1, FR-2, FR-4, FR-18)
  *Done when:* os testes compilam e estão Ignored.

- [x] **T3.3** [core] Implementar `FrontScreens.For(FlowState, bool)`, `FrontMessages` (`ForFailure`, `ForCreation`, `ForDelete`, `ForPin`, com texto pt-BR fixo quando o id não está na tabela) e `FrontPrefs` (`Uninarok.Login.SaveId`, `Uninarok.Login.User`). Remover os Ignores de `FrontScreensTests`, `FrontMessagesTests` e `FrontPrefsTests`. (FR-2, FR-4, FR-18)
  *Done when:* esses três conjuntos passam.

- [x] **T3.4** [core] Implementar `RoFrontSkinImporter` no `Uninarok.RoImport.Editor` para as peças de login (fundo em mosaico `t_배경{1-3}-{1-4}` e `login_interface/`), menu "Uninarok/RO Import/Front skin" no padrão do `RoHotbarSkinImporter`, peça que falha fica nula com aviso. Acrescentar o menu em `docs/editor-tools.md` no mesmo commit. (FR-1)
  *Done when:* o menu existe em `docs/editor-tools.md` e o importador compila.

- [x] **T3.5** [quick] Executar o menu "Uninarok/RO Import/Front skin" e gerar `Data/UI/FrontSkin.asset` com as peças de login. (FR-1)
  *Done when:* o asset existe; o log do importador lista as peças nulas, se houver.

- [x] **T3.6** [core] Implementar `FrontController` (`DefaultExecutionOrder(20)`): deriva a tela de `FrontScreens.For`; `StateChanged` só marca sujo e a troca de tela ocorre no `LateUpdate`; assina em `Start` e solta em `OnDestroy`; raiz do Front é o primeiro filho de `ModalLayer`, opaca; Tab, Enter e Esc só fora de `Loading`/`None` e ignorados com `Dialogs.BlocksInput`. Remover os Ignores de `FrontScreensTests` que dependem do controller. (FR-1, FR-18)
  *Done when:* `FrontScreensTests` passa.

- [x] **T3.7** [core] Implementar `LoginView` e a validação `LoginValidation` (estática em `LoginView`): usuário e senha entre 4 e 23 caracteres, aviso sem enviar; senha com `isPasswordField`, zerada logo após `StartLogin`; "Salvar ID" grava o usuário ao conectar e apaga a chave se desmarcado; aviso de espera em `LoggingIn`; "Sair" chama `Application.Quit`. Remover os Ignores de `LoginValidationTests` e de `FrontPrefsTests` relacionados. (FR-1, FR-2, FR-3) A montagem da hierarquia em código foi trocada por UXML em T5.10.
  *Done when:* `LoginValidationTests` e `FrontPrefsTests` passam; a senha não aparece em `PlayerPrefs` (asserção no teste de `FrontPrefs`).

- [x] **T3.8** [core] Criar `FakeNetworkClient` (dublê de teste, sem fixture de servidor) e `FrontFlowPlayTests.ScreensFollowFlowState` cobrindo as telas por `FlowState`. (FR-1, FR-6)
  *Done when:* `FrontFlowPlayTests.ScreensFollowFlowState` passa.

- [x] **T3.9** [core] Implementar `ServerListView`: nome, novidade (`State`), manutenção (`Property == 1`), população (`UserCount` como classe 0..3; 4 = sem indicação); duplo clique ou Enter chama `SelectServer`; cancelar chama `ReturnToLogin`. (FR-6)
  *Done when:* `FrontFlowPlayTests.ServerListShowsServers` passa, com servidores do `FakeNetworkClient`.

- [x] **T3.10** [core] Implementar o aviso de falha e queda: um único `Dialogs.Message` com `FrontMessages.ForFailure`; ao confirmar, `Flow.Reset()` e tela de login; janelas, unidades, cena e sons saem pelo caminho existente. Recusa de login volta ao login sem nova tentativa. (FR-4, FR-18)
  *Done when:* `FrontFlowPlayTests.FailureShowsOnceAndReturnsToLogin` passa.

- [x] **T3.11** [core] Fazer `FrontController` chamar `SoundSystem.Music.PlayTrack("01")` ao mostrar Login, ServerList ou Characters; a mesma faixa não reinicia. A chamada ocorre no `LateUpdate`, depois do `CloseSession` do `WorldSoundBinding`. (FR-19)
  *Done when:* `FrontFlowPlayTests.MusicStartsOnceAcrossFrontScreens` passa (uma única chamada ao passar de Login para ServerList e Characters).

- [x] **T3.12** [core] Fazer os botões do `Uninarok.Front` e do `UiDialogs` tocarem `data/wav/버튼소리.wav` pelo sistema de som da SPEC-0013, o mesmo caminho que a 0022 usa. (FR-21)
  *Done when:* `FrontFlowPlayTests.LoginButtonPlaysClickSound` passa com o sistema de som de teste; a checagem auditiva fica com o dono.

---

## Fase 4: Seleção, retratos, PIN, criação, exclusão e troca

- [x] **T4.1** [core] Escrever `CharacterGridModelTests` e `CreationModelTests`, com `[Ignore("pending T4.2")]` e `[Ignore("pending T4.8")]`. Declarar os tipos vazios para compilar. (FR-9, FR-11, FR-13, FR-14)
  *Done when:* os testes compilam e estão Ignored.

- [x] **T4.2** [core] Implementar `CharacterGridModel` (puro): páginas de 15 (5 × 3), slot selecionado, slots trancados (índice maior ou igual a `CharSlots3`, excedentes travados), ocupado, modo de troca; setas atravessam páginas. Remover os Ignores. (FR-9, FR-11)
  *Done when:* `CharacterGridModelTests` passa.

- [x] **T4.3** [core] Implementar `CharacterPortraits` (câmera ortográfica única para as 15 células, `RenderTexture`, camada `UiPortrait`, Y -20000), com `UnitLoader` próprio sobre `AddressablesUnitAssetSource`; `Set`, `Clear`, `Tick`; `Dispose` libera handles e `RenderTexture`; grade ociosa sem alocação por frame. (FR-9, FR-13)
  *Done when:* `FrontFlowPlayTests.PortraitsDisposeReleasesTexture` passa.

- [x] **T4.4** [core] Estender `RoFrontSkinImporter` com as peças de seleção (`select_character_ver3/`, `select_character/` para os botões de exclusão) e de criação (`make_character_ver2/`). Sem alterar `UiSkin` nem `RoUiSkinImporter`. (FR-9, FR-13)
  *Done when:* o importador compila e lista as novas peças no log.

- [x] **T4.5** [quick] Executar o menu "Uninarok/RO Import/Front skin" e regenerar `Data/UI/FrontSkin.asset` com as peças de seleção e criação. (FR-9, FR-13)
  *Done when:* o asset tem as referências de seleção e criação; peças nulas listadas no log.

- [x] **T4.6** [core] Implementar `CharacterSelectView`: grade (`CharacterGridModel`) e painel com mapa, classe, nível, EXP, HP, SP e os 6 atributos do selecionado; setas e clique selecionam; duplo clique, Enter ou iniciar chamam `SelectCharacter`; recusa mostra o motivo e fica na seleção; último personagem em `Uninarok.Front.LastCharacter.<accountId>` e reselecionado; Esc pede confirmação e chama `ReturnToLogin`. (FR-10, FR-11, FR-14)
  *Done when:* `FrontFlowPlayTests.LastCharacterIsReselected` e `FrontFlowPlayTests.PanelMatchesServerValues` passam.

- [x] **T4.7** [core] Implementar `PinView` sobre a seleção para `Enter`, `Create` e `Change`: quatro cliques preenchem marcadores ocultos e enviam a posição `j` do botão (nunca o dígito); o buffer é zerado após o envio; há apagar, confirmar e cancelar (cancelar chama `ReturnToLogin`); `Waiting` mostra a seleção com ações desabilitadas; erro mostra `FrontMessages.ForPin`. (FR-3, FR-7, FR-8)
  *Done when:* `FrontFlowPlayTests.PinCancelReturnsToLogin` e `FrontFlowPlayTests.PinSendsPositionsNotDigits` passam.

- [x] **T4.8** [core] Implementar `CreationModel` (puro): raça (Humano `JOB_NOVICE` ou Doram `JOB_SUMMONER`), sexo, estilo (23 humanos e 6 Doram por sexo, id = número da imagem), cor (0..8), nome de 4 a 23 bytes, slot; monta `CharacterDraft` sem atributos. Remover os Ignores de `CreationModelTests`. (FR-13, FR-14)
  *Done when:* `CreationModelTests` passa.

- [x] **T4.9** [core] Implementar `CreationView`: cada escolha atualiza o `CharacterPortraits` de uma célula; setas de giro mudam o `UninarokDirection`; nome validado antes do envio; `0x006E` mostra `FrontMessages.ForCreation` e mantém as escolhas; sucesso volta à grade com o novo slot selecionado; cancelar volta à seleção. (FR-13, FR-14)
  *Done when:* `FrontFlowPlayTests.CreationRefusalKeepsChoices` passa.

- [x] **T4.10** [core] Implementar a exclusão agendada na seleção: confirmação, depois o tempo restante no slot (texto atualizado uma vez por segundo) e botão cancelar; personagem agendado não é selecionável nem entra no jogo; recusa mostra `FrontMessages.ForDelete`. (FR-15)
  *Done when:* `FrontFlowPlayTests.DeleteCancelRestoresCharacter` passa.

- [x] **T4.11** [core] Implementar a exclusão definitiva com data: após o prazo, `Dialogs.Input` de 6 dígitos (`AAMMDD`), validado antes do envio, não retido (zerado após uso); recusa mostra o motivo e nada é excluído. (FR-3, FR-16)
  *Done when:* `FrontFlowPlayTests.BirthDateValidatedBeforeSend` passa.

- [x] **T4.12** [core] Implementar a troca de slot: o botão aparece só com `SlotChangeEnabled != 0`; clique no destino e confirmação chamam `MoveCharacter`; falha mostra aviso. (FR-12)
  *Done when:* `FrontFlowPlayTests.MoveButtonOnlyWhenEnabled` passa.

---

## Fase 5: Loading, login automático, ligação e conferência

- [x] **T5.1** [core] Estender `RoFrontSkinImporter` com as imagens de loading (`loading??.jpg`) como `AssetReferenceT<Texture2D>[]` Addressables. (FR-17)
  *Done when:* o importador compila e a lista de referências aparece no log.

- [x] **T5.2** [quick] Executar o menu "Uninarok/RO Import/Front skin" e regenerar `Data/UI/FrontSkin.asset` com as imagens de loading. (FR-17)
  *Done when:* o asset tem as referências de loading.

- [x] **T5.3** [core] Implementar `MapSceneLoader.Progress` (`PercentComplete` da cena em carga) e `WorldBootstrap.MapLoadProgress`, sem mudar o fluxo de carga. (FR-17)
  *Done when:* `MapLoadProgressReachesOneOnMapReady` (PlayMode, criado nesta tarefa) passa.

- [x] **T5.4** [core] Implementar `LoadingView`: imagem sorteada na transição para `Loading` (não troca durante a mesma carga), carregada uma por vez e liberada ao esconder; barra em `ConnectingToMap` 0, `LoadingMap` até 90% por `MapLoadProgress`, 100% em `MapReady`, e some; falha de carga da imagem deixa fundo preto com a barra. (FR-17)
  *Done when:* `FrontFlowPlayTests.LoadingBarProgresses` e `FrontFlowPlayTests.LoadingFailureKeepsBar` passam.

- [x] **T5.5** [core] Implementar `DevAutoLoginDriver` sob `#if UNITY_EDITOR || DEVELOPMENT_BUILD`: `Driving` é `true` com credenciais configuradas até `InGame`, falha ou PIN exigindo digitação; espera `PinGate.Passed` (migra do `PinState`); enquanto `Driving`, o `FrontController` não mostra telas; depois de queda não relogа; sem credenciais, a tela de login aparece. Atualizar `docs/devtools-commands.md` no mesmo commit. (FR-20)
  *Done when:* `FrontFlowPlayTests.DevDriverWithoutCredentialsShowsLogin` passa; `DevAutoLoginDriver` aparece só dentro do guard (busca no arquivo).

- [x] **T5.6** [core] Montar em `Bootstrap.unity` o `FrontController`, o `FrontSkin` e a ligação com `UiRoot.Dialogs` e `UiRoot.Keyboard`, com a `main` já integrada à branch. (FR-1, FR-18)
  *Done when:* ao entrar em Play no editor, sem credenciais, a tela de login aparece; `Logs/Editor.log` não tem erro novo nem warning novo.

- [x] **T5.7** [quick] Rodar as suítes desta spec (`Networking.Tests`, `UI.Tests`, `Front.Tests`, `Front.PlayTests`) e buscar `pending T` nos testes. (todos)
  *Done when:* as suítes passam; a busca não encontra nenhum Ignore pendente desta spec.

- [x] **T5.8** [core] Correção pós-implementação do portão de PIN: o estado 4 do rAthena (`PINCODE_NEW`) vale como `Create`; depois que um estado fixou o passo, um 2 ou 4 posterior só atualiza o seed (plano §4.4). (FR-7, FR-8)
  *Done when:* os casos novos de `PinGateTests` (estado 4, 2/4 atrasado, nova sessão) passam com o restante de `Networking.Tests`.

- [x] **T5.9** [core] Correção pós-implementação do aviso de `0x0081`: o código 8 usa o id 440 de `msgstringtable`, não o 441 (plano §4.8). (FR-18)
  *Done when:* `FrontMessagesTests` passa com o id 440.

- [x] **T5.10** [core] Migrar a tela de login para UXML (emenda de FR-1, plano §4.8), pela regra "UI Toolkit em UXML" do `CLAUDE.md`: criar `Assets/UI/Front/Login.uxml`; mover para `Front.uss` o que o `LoginView` aplicava em código (só as imagens do `FrontSkin` ficam em código, por serem dados); o `LoginView` recebe o `TemplateContainer` e usa `Q<>` por nome; o `FrontController` ganha o campo `[SerializeField] loginAsset`, ligado na `Bootstrap.unity`; o `FrontFlowPlayTests` liga o mesmo asset. (FR-1)
  *Done when:* `LoginValidationTests` e os casos de login de `FrontFlowPlayTests` passam; `Login.uxml` abre no UI Builder; a tela de login do Play parece a de antes.

- [x] **T5.11** [core] Migrar a lista de servidores para UXML (emenda de FR-6, plano §4.8): criar `ServerList.uxml` e `ServerRow.uxml` (`item-template` da `ListView`); o `ServerListView` recebe o `TemplateContainer` e usa `Q<>` por nome; o `FrontController` ganha `serverListAsset`, ligado na `Bootstrap.unity`; o `FrontFlowPlayTests` liga o mesmo asset. (FR-6)
  *Done when:* os casos de `FrontFlowPlayTests` passam e a lista no Play parece a de antes.

- [x] **T5.12** [core] Migrar a seleção de personagem para UXML (emenda de FR-9, plano §4.8): criar `CharacterSelect.uxml` e `CharacterSlot.uxml`; o `CharacterSelectView` recebe o `TemplateContainer` e usa `Q<>` por nome; o `FrontController` ganha `characterSelectAsset`, ligado na `Bootstrap.unity`; o `FrontFlowPlayTests` liga o mesmo asset. (FR-9)
  *Done when:* os casos de `FrontFlowPlayTests` passam e a seleção no Play parece a de antes.

- [x] **T5.13** [core] Migrar a criação de personagem para UXML (emenda de FR-13, plano §4.8): criar `Creation.uxml`; o `CreationView` recebe o `TemplateContainer` e usa `Q<>` por nome; o `FrontController` ganha `creationAsset`, ligado na `Bootstrap.unity`; o `FrontFlowPlayTests` liga o mesmo asset. (FR-13)
  *Done when:* os casos de `FrontFlowPlayTests` passam e a criação no Play parece a de antes.

- [x] **T5.14** [core] Migrar a janela do PIN para UXML (emenda de FR-7, plano §4.8): criar `Pin.uxml`; o `PinView` recebe o `TemplateContainer` e usa `Q<>` por nome; o `FrontController` ganha `pinAsset`, ligado na `Bootstrap.unity`; o `FrontFlowPlayTests` liga o mesmo asset. (FR-7)
  *Done when:* os casos de `FrontFlowPlayTests` passam e a janela do PIN no Play parece a de antes.

- [ ] **T5.15** [core] Dar à janela do PIN o desenho do cliente original (emenda de FR-7 e FR-8, plano §4.8 e §4.10): importar `2ndpassword_bg`, `btn_num*` e `btn_numr*` no `FrontSkin`; refazer `Pin.uxml`; campos com asteriscos, "Resetar" e "Trocar" (troca voluntária). (FR-7, FR-8)
  *Done when:* `PinGateTests` e `FrontFlowPlayTests` passam e a janela no Play parece a referência do responsável.

- [x] **T5.16** [core] Migrar a tela de carregamento para UXML (emenda de FR-17, plano §4.12): `Loading.uxml`, asset em `loadingAsset`; a `LoadingView` só sorteia a imagem e escreve a barra. (FR-17)
  *Done when:* `FrontFlowPlayTests` passa e `Loading.uxml` abre no UI Builder.

---

## Acceptance by the owner (not tasks)

- Num Hercules local, build de release: ciclo login, criar, excluir, PIN, entrar, cair e voltar.
- Conferência de rAthena: resposta ao `0x08C5`, lista paginada e códigos de exclusão.
- Fidelidade visual das telas, retratos, fundo de login e imagens de loading com o cliente original.
- Arranjo da grade, estilos e cores da criação (0..8), e o uso dos estilos 13 a 23.
- Música de login `01` e o fade de saída ao entrar no mapa.
- Som de botão (FR-21) ouvido no jogo.
- Profiler com as telas paradas, sem geração de lixo por frame.

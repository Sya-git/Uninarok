# TASKS-0013: Áudio

| | |
|---|---|
| **Implementa** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented (aprovado pelo dono em 2026-12-01) |

**Como usar este arquivo**
- Escrito a pedido explícito do dono (2026-11-30) enquanto spec.md e plan.md ainda estão `Draft`. Nada aqui pode começar (`/sdd-exec`) até o dono aprovar a spec, o plano e este arquivo.
- As tarefas test-first fazem commit dos seus testes com `[Ignore("pending Tn.m")]` mais os menores stubs compiláveis dos tipos sob teste (só assinaturas, corpos lançam `NotImplementedException`); a tarefa de implementação substitui os stubs e remove os `[Ignore]`s que nomeia. Toda tarefa deixa o projeto compilando e todo teste não ignorado verde.
- Nenhuma tarefa depende do dono. As verificações de ouvido e de aceitação do dono estão listadas no fim do arquivo, não são tarefas e não são lidas como trabalho.
- Fora de todo commit: scripts de sonda, o script de criação de mixers da D20, `Library/Uninarok/sound-missing-names.txt`, as fixtures temporárias de `Assets/Audio/__soundtests/`, qualquer wav que o dono não tenha pedido para commitar, qualquer mudança em `Packages/manifest.json`, qualquer mudança em `Assets/Audio/BGM`.

---

## Fase 1: Assets de mixer

- [x] **T1.1** [core] Criar os quatro assets de mixer em `Assets/Settings/Audio/Mixers/`: `Master.mixer` (grupo Master, `MasterVolume` exposto), `Effects.mixer`, `Units.mixer`, `Ui.mixer` (grupo Master cada um, `EffectsVolume`, `UnitsVolume`, `UiVolume` expostos; o `outputAudioMixerGroup` de cada mixer definido para o grupo Master de `Master.mixer`), por um script de editor avulso, não commitado, executado pelo Unity-MCP como no plano §4.7 (D20). Fazer commit só dos assets e seus `.meta`. (FR-5, FR-12)
  *Done when:* os quatro arquivos `.mixer` e seus `.meta` existem em `Assets/Settings/Audio/Mixers/` após um save e `AssetDatabase.Refresh`, e o script de criação não está no commit.

## Fase 2: Fundações em `Uninarok.Audio` (dados, chaves, catálogo, níveis, prioridade)

- [x] **T2.1** [quick] Criar `Assets/Scripts/Audio/Uninarok.Audio.asmdef` (runtime, `autoReferenced: true`, referencia apenas `Unity.Addressables`, `Unity.ResourceManager`) e `AssemblyInfo.cs` com `InternalsVisibleTo` para `Uninarok.Audio.Tests`, `.PlayTests`, `.Testing`, `.Editor`, `Uninarok.World.Dev` (plano §3). (FR-10)
  *Done when:* a Unity importa o projeto sem novo erro ou aviso de compilação em `Logs/Editor.log`.

- [x] **T2.2** [core] Testes primeiro para `SoundKey`: criar `Assets/Tests/EditMode/Audio/Uninarok.Audio.Tests.asmdef` (Editor, `UNITY_INCLUDE_TESTS`, refs conforme plano §3) e `SoundKeyTests` (igualdade de `poring_attack.wav` / `PORING_ATTACK` / `\poring_attack.WAV`, `effect\` + nome vs `Effect/<name>`, ida e volta de nome coreano, `TryFromAssetPath` para raiz, subpasta, BGM (false), fora da raiz (false)), `[Ignore("pending T2.3")]`; stubs `SoundKey` e `SoundKeyComparer`. (FR-3, FR-10)
  *Done when:* o assembly compila e `SoundKeyTests` aparecem no Test Runner como ignorados.

- [x] **T2.3** [core] Implementar `SoundKey.TryFromAssetPath` e o `SoundKeyComparer` sem alocação (forma canônica na hora, FNV-1a sobre caracteres canônicos, plano §4.2); remover os `[Ignore]`s da T2.2. (FR-3)
  *Done when:* todos os `SoundKeyTests` da T2.2 passam.

- [x] **T2.4** [core] Adicionar os tipos de dados do plano §4.1: `SoundCue`, `SoundCategory`, `SoundSettings` (com `CategoryVolume`, `FolderCategory`, `SoundPriorityRule.Default`, `SoundSpatialData.Default` com `FallOff` e `BlendShape` lineares, o evento `Changed` disparado de `OnValidate`) e os campos de dados de `SoundCatalog` (`Keys`, `Cues`) com um stub `TryResolve`. (FR-11, FR-12, FR-5, FR-6, FR-7)
  *Done when:* o projeto compila; um novo teste EditMode `SoundDataDefaultsTests` passa verificando todo padrão do plano §4.1 (BaseVolume 1, MaxCopies 4, Priority 128, atraso 100 ms, sob demanda 32, regra de prioridade 0/64/1, espacial 5/16/20, célula 0,5, `Warm3D` 64, `WarmUi` 8).

- [x] **T2.5** [core] Implementar `SoundCatalog.TryResolve` (dicionário construído em `OnEnable` com `SoundKey.Comparer`, `HashSet` de primeira falha, um `Debug.LogWarning("[Audio] no sound for '<name>'")`, evento `MissingNameRecorded`) e `ISoundLookup`; adicionar a `SoundKeyTests` o caso de alocação de 1.000 consultas e uma classe `SoundCatalogLookupTests` com os casos de tempo de execução (50 pedidos de `spore_move.wav` dão um aviso via `LogAssert`, nenhum sinal, um evento). (FR-3, FR-9)
  *Done when:* os dois novos casos de teste passam; o delta de `GC.GetAllocatedBytesForCurrentThread` em 1.000 consultas é 0.

- [x] **T2.6** [quick] Testes primeiro para `SoundMixerLevel`: `SoundMixerLevelTests` com os casos listados no plano §6 (0 → -80, negativo → -80, 1 → 0, 0,5 → -6,02 ±0,01, 0,0001 → -80, acima de 1 → 0, monotônico), `[Ignore("pending T2.7")]`; stub `SoundMixerLevel`. (FR-5, FR-10, FR-12)
  *Done when:* o projeto compila; `SoundMixerLevelTests` listados como ignorados.

- [x] **T2.7** [quick] Implementar `SoundMixerLevel.ToDecibels` (plano §4.7) e adicionar `ISoundMixerLevels`; remover os `[Ignore]`s da T2.6. (FR-5, FR-12)
  *Done when:* todos os `SoundMixerLevelTests` passam.

- [x] **T2.8** [core] Testes primeiro para `SoundPriority.Of`: UI → 0; personagem próprio 128 → 64; personagem próprio 30 → 1; monstro 128 → 128; não-UI nunca abaixo de `MostImportantNonUi`; valores acima de 256 limitados a 256; um `OwnCharacterBoost` alterado muda o resultado; `[Ignore("pending T2.9")]`; stub `SoundPriority`. (FR-6, FR-10)
  *Done when:* o projeto compila; os testes são listados como ignorados.

- [x] **T2.9** [core] Implementar `SoundPriority.Of` conforme plano §4.7 (UI por lugar, nunca por categoria, D12); remover os `[Ignore]`s da T2.8. (FR-6)
  *Done when:* todos os testes da T2.8 passam.

## Fase 3: Curvas espaciais, configuração de fonte, regra do listener

- [x] **T3.1** [core] Testes primeiro para `SoundSpatial` (`SoundSpatialTests`, os casos de tempo de construção do plano §6): os padrões dão mistura 0 até 5 células, 0,5 a 10,5 células (linear), 1 a 16 e além; volume 1 até 5 células, caindo, 0 a 20; chaves de mistura (0,0), (0.25,0), (0.8,1), (1,1); `MinDistance` 2,5, `MaxDistance` 10; pan total 15 e 17, outra queda, outra forma de mistura, tamanho de célula 1 mudam as curvas, e um dado que difere só em `BlendShape` muda só a curva de mistura (só `FallOff`, só o rolloff); raio 18 / pan total 16 recusado com um aviso e padrões mantidos; `[Ignore("pending T3.2")]`; stubs `SoundSpatial`, `SoundSpatialCurves`. (FR-7, FR-10, FR-12)
  *Done when:* o projeto compila; os testes são listados como ignorados.

- [x] **T3.2** [core] Implementar `SoundSpatial.Validate`, `OrDefaults`, `Build` (remapeamento das formas para [r/s, p/s] e [r/s, 1] com escala de tangentes, chaves finais forçadas, final de mistura `(1,1)`), `VolumeAt`, `BlendAt` conforme plano §4.8; remover os `[Ignore]`s da T3.1. (FR-7, FR-12)
  *Done when:* todos os testes da T3.1 passam.

- [x] **T3.3** [core] Implementar `SoundSourceConfig.Apply` (distância mínima e máxima, `rolloffMode = Custom`, `SetCustomCurve` para `CustomRolloff` e `SpatialBlend`; nunca define spread) e adicionar a `SoundSpatialTests` os casos de `Apply`: uma fonte 3D criada no teste devolve na leitura mínima, máxima e ambas as curvas iguais às construídas, `spread` permanece 0; uma fonte configurada para UI não recebe curva personalizada. (FR-7)
  *Done when:* os dois novos casos passam na execução EditMode.

- [x] **T3.4** [core] Testes primeiro para `SoundListenerRule.Pose`: posição no chão própria com yaw apenas (y = 0, up da pose igual a `Vector3.up` para qualquer inclinação de câmera dada por uma fonte falsa), foco da câmera quando não há personagem próprio e seguindo o foco conforme ele se move, yaw 180 → rotação `Euler(0, 180, 0)`; `[Ignore("pending T3.5")]`; stubs `ISoundListenerSource`, `SoundListenerRule`. (FR-7, FR-10)
  *Done when:* o projeto compila; os testes são listados como ignorados.

- [x] **T3.5** [core] Implementar `SoundListenerRule.Pose` (plano §4.8, D13); remover os `[Ignore]`s da T3.4. (FR-7)
  *Done when:* todos os `SoundListenerRuleTests` passam.

## Fase 4: Carga, pré-carga e a lista sob demanda

- [x] **T4.1** [core] Adicionar `ISoundClipLoader`, `SoundLoadState`, `ISoundClock` e `PreloadScope`, `PreloadHandle` a `Uninarok.Audio`; criar `Assets/Scripts/Audio/Testing/Uninarok.Audio.Testing.asmdef` (Editor, `UNITY_INCLUDE_TESTS`) com `ManualSoundClock`, `FakeSoundClipLoader` (`SetDelay`, `LoadCount`, `UnloadCount`, clipes de `AudioClip.Create`), `FakeSoundMixerLevels` (plano §4.11). (FR-4, FR-10)
  *Done when:* o projeto compila; um caso `FakeSoundClipLoaderTests` passa: uma carga com `SetDelay(cue, 0.05)` reporta `Loading` a 0,04 s e `Ready` a 0,05 s de `ManualSoundClock`, `LoadCount` 1.

- [x] **T4.2** [core] Testes primeiro para `SoundOnDemandList`: capacidade 3, a 4ª adição expulsa a mais antiga e a devolve, a 5ª a seguinte; adicionar uma linha presente devolve false e não reordena; `Remove`; `Clear` devolve as linhas; nenhuma alocação após a construção; `[Ignore("pending T4.3")]`; stub. (FR-4, FR-10)
  *Done when:* o projeto compila; testes listados como ignorados.

- [x] **T4.3** [core] Implementar `SoundOnDemandList` como um anel fixo conforme plano §4.5 (D10); remover os `[Ignore]`s da T4.2. (FR-4)
  *Done when:* todos os `SoundOnDemandListTests` passam, inclusive o caso de alocação de 0 B.

- [x] **T4.4** [core] Testes primeiro para a tabela de sinais e pré-carga (`SoundPreloadTests`, casos em nível de tabela do plano §6, conduzidos por `FakeSoundClipLoader` e `ManualSoundClock` pela API interna `SoundCueTable` que a tarefa define): dois pedidos em um sinal o carregam uma vez; liberar um o mantém, ambos o descarregam; `IsDone` só após o último sinal; 1.000 consultas de `IsDone` alocam 0 B; `WaitAsync` completa; um segundo `Release` ignorado; `EndMapScope` libera só slots `Map`, mantém os `Session` (`LoadCount` permanece 1) e esvazia a lista sob demanda; um sinal expulso ainda tocando descarrega só quando sua última voz termina; um sinal pré-carregado nunca entra na lista e um sinal listado que é pré-carregado sai dela; um loader que reporta um sinal `Ready` como `Unloaded` reinicia a linha; uma liberação de "unidade invocada" descarrega só sinais que nenhum outro pedido mantém. `[Ignore("pending T4.5")]`; stubs `SoundCueTable`. (FR-4, FR-10)
  *Done when:* o projeto compila; testes listados como ignorados.

- [x] **T4.5** [critical] Implementar `SoundCueTable` (linhas, holds, `OnDemand`, `Playing`, `Copies`, `Always`, estado; listas de espera; slots de pré-carga com geração; contagem de `Remaining`; `Release`; `EndMapScope`) conforme plano §4.5, D10, D19; remover os `[Ignore]`s da T4.4. (FR-4)
  *Done when:* todos os `SoundPreloadTests` em nível de tabela passam.

- [x] **T4.6** [core] Criar `Assets/Tests/PlayMode/Audio/Uninarok.Audio.PlayTests.asmdef` (refs conforme plano §3) e `AddressablesSoundClipLoaderPlayTests` (nenhum `AudioClip` carregado ao carregar um sinal; `Load` → `Ready` só quando todo clipe do sinal tem `loadState Loaded` (`Loading` lê como não pronto, `Unloaded` após `LoadAudioData()` como rede de segurança); um segundo `Load` de um sinal já mantido não cria novo handle; `Unload` → `Unloaded` e `State` após `Unload` não lança nada; recarga após `Unload` funciona; um sinal que compartilha seu wav com outro permanece `Ready`), `NeedsData`: `[Ignore("pending T4.7")]` e ignorado por mensagem enquanto não existir wav; stub `AddressablesSoundClipLoader`. (FR-4, FR-11)
  *Done when:* o projeto compila; os testes PlayMode são listados como ignorados.

- [x] **T4.7** [core] Implementar `AddressablesSoundClipLoader` (`Addressables.LoadAssetAsync<AudioClip>(RuntimeKey)` por clipe, um handle por clipe, `Load` sem efeito para um sinal já mantido, `Unload` libera cada handle uma só vez apenas se `IsValid()` e o limpa, toda leitura de `Status`/`IsDone`/`Result` protegida por `IsValid()`, consulta de `AudioClip.loadState` para prontidão (`Loading` → não pronto, `Loaded` → pronto; os wavs são importados com `preloadAudioData = true`, então o clipe carrega sozinho), `LoadAudioData()` só como rede de segurança uma vez se um clipe carregado está `Unloaded`, `State` sem alocação com as verificações de `IsValid`, clipe destruído e `loadState`, um aviso por sinal que falhou) conforme plano §4.5; remover o `[Ignore("pending...")]` da T4.6 mas manter a mensagem de ignore `NeedsData`. (FR-4, FR-11)
  *Done when:* o projeto compila e a classe PlayMode é listada como ignorada só com a mensagem "needs wavs" (ela roda quando existirem wavs).

## Fase 5: Centro de áudio

- [x] **T5.1** [core] Testes primeiro para `SoundRequestBuffer`: 30 pedidos de um sinal em um frame dão uma entrada com o maior volume dado e o lugar mais próximo (um lugar UI conta como distância 0); um sinal diferente mantém sua própria entrada; pedidos com handle nunca são fundidos; limpo a cada frame; nenhuma alocação após aquecimento; `[Ignore("pending T5.2")]`; stub. (FR-6, FR-10)
  *Done when:* o projeto compila; testes listados como ignorados.

- [x] **T5.2** [core] Implementar `SoundRequestBuffer` (array pré-alocado indexado por sinal, lista separada para pedidos com handle) conforme plano §4.6, D16; remover os `[Ignore]`s da T5.1. (FR-6)
  *Done when:* todos os `SoundRequestBufferTests` passam, inclusive o caso de 0 B.

- [x] **T5.3** [core] Testes primeiro para o centro: adicionar `ISoundCentre`, `SoundHandle`, `SoundCounters`, `SoundCentre` (construtor e membros como stubs) conforme plano §4.6, e `SoundCentrePlayTests` e `SoundPoolTests` com todo caso listado no plano §6 para eles, mais os casos em nível de reprodução de `SoundPreloadTests` (sinal pré-carregado toca no frame pedido; carga de 50 ms toca, 200 ms descartada com `DroppedLoads` +1, o loader nunca é solicitado a completar de forma síncrona; atraso de 300 ms deixa a carga de 200 ms tocar; tamanho sob demanda 2/3 com expulsão e recarga com `LoadCount` 2; a troca de mapa deixa o conjunto permanente e os one-shots tocando), construídos sobre instâncias de `SoundSettings` no teste, `FakeSoundClipLoader`, `FakeSoundMixerLevels`, `ManualSoundClock`; todo teste `[Ignore("pending T5.4/T5.5/T5.6")]` nomeado por tarefa alvo. (FR-4, FR-5, FR-6, FR-11, FR-12, FR-10)
  *Done when:* o projeto compila; os testes são listados como ignorados, cada um com a tarefa que o habilita.

- [x] **T5.4** [core] Implementar em `SoundCentre`: pools (`ObjectPool<AudioSource>` para 3D e UI, aquecimento, `SoundSourceConfig.Apply` na criação), `SoundVoices` (array ativo pré-alocado, gerações), volumes (`SetMasterVolume`, `SetCategoryVolume`, `VolumeOf`, `VolumesChanged`, escritas por `ISoundMixerLevels` no único mixer; escrita dos padrões no primeiro `Tick`), adaptador `AudioMixerLevels` (um aviso por parâmetro em `false`), início de voz (roteamento para `category.Output`, escolha de clipe e pitch com `System.Random`, volume dado = base × pedido, prioridade via `SoundPriority`, posição achatada para (x, 0, z)), e a entrada de pedidos `PlayAt/PlayOn/PlayUi`. Habilitar os casos da T5.3 de roteamento, volume dado, volumes e escritas de mixer, escolha de clipe e pitch, prioridade, estabilidade do pool. (FR-5, FR-6, FR-11, FR-12)
  *Done when:* os casos da T5.3 marcados "pending T5.4" passam, e `SoundPoolTests` mostra `CountAll` estável em 1.000 reproduções.

- [x] **T5.5** [critical] Implementar em `SoundCentre.Tick`: regras de flush 1 a 5 (volume zero, mudo, distância de silêncio, cópias, verificação de estado de carga com `DroppedZeroVolume`/`DroppedMuted`/`DroppedSilent`/`DroppedCopies`), o caminho sem pré-carga (entrada na lista sob demanda, pedido estacionado com prazo, `DroppedLoads`, nunca uma espera síncrona), a nova verificação de validade (D19), API de pré-carga (`Preload`, `IsDone`, `WaitAsync`, `Release`), `EndMapScope`, o seguimento de vozes colocadas em unidades (parar de seguir quando a unidade é destruída ou inativa), fim de one-shot pelo clock, descarga no fim da última voz. Habilitar os casos da T5.3 marcados "pending T5.5". (FR-4, FR-5, FR-6, FR-12)
  *Done when:* todos os casos da T5.3 marcados "pending T5.5" passam (dedupe 30 → 1, 5ª cópia descartada, 25 células descartado, units 0 vs effects, casos de atraso de carga, expulsão sob demanda, caso de troca de mapa, seguimento de unidade e desativação).

- [x] **T5.6** [core] Implementar a família com handle (`StartAt/StartOn/StartUi`, `Stop`, `IsPlaying`; nunca fundidos, não contados em cópias, `Stop` enquanto ainda em buffer cancela, loops param em `EndMapScope`). Habilitar os casos da T5.3 marcados "pending T5.6". (FR-5, FR-6)
  *Done when:* esses casos passam: um loop para no seu handle e em `EndMapScope`; dois `StartAt` de um sinal em um frame recebem duas fontes e `Copies` permanece 0.

- [x] **T5.7** [core] Adicionar os membros de `SoundCentre` protegidos por dev (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`): `SoundDebugInfo`, `FillDebug`, `SetSpatialOverride` (validado, recusado mantendo os dados em vigor), `SpatialInForce`, `ClearSpatialOverride`, reaplicando as curvas reconstruídas a toda fonte 3D do pool (D6, D21); e o handler de `SoundSettings.Changed` que reconstrói curvas e volumes no editor (FR-12). Adicionar os casos de override a `SoundSpatialTests`. (FR-7, FR-8, FR-12)
  *Done when:* os casos de override passam: `SpatialInForce` devolve o override, `ClearSpatialOverride` os dados das configurações, um override inválido é recusado com um aviso, um `BlendShape` alterado muda só a mistura em uma fonte de teste tocando, e `SoundSettings.Changed` disparado em um teste reconstrói as curvas.

- [x] **T5.8** [core] Implementar `SoundSystem` e `SoundCentreDriver`: boot `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`, raiz oculta `DontDestroyOnLoad` `[Uninarok Audio]`, driver com `[DefaultExecutionOrder(960)]` chamando `Tick` em `LateUpdate`, o único filho `AudioListener` posicionado por `SoundListenerRule` (origem, yaw 0 sem fonte), configurações carregadas por endereço com `WaitForCompletion`, configurações ausentes → um aviso e um centro vazio, pré-carga `Session` de `AlwaysPreload`, reset `[AutoStaticsCleanup]`, `Dispose`. Adicionar `SoundBootTests` (EditMode, configurações no teste): um asset de configurações ausente dá um centro vazio que não resolve nada e não registra erro. (FR-4, FR-5, FR-7, FR-12)
  *Done when:* `SoundBootTests` passam; entrar em play mode com o projeto como está não registra erro e `FindObjectsByType<AudioListener>` devolve o que está sob `[Uninarok Audio]` mais o do rig de câmera (ainda presente até a T6.2).

- [x] **T5.9** [core] Adicionar marcadores de profiler `Sound.Tick`, `Sound.Flush`, `Sound.Follow` e `SoundAudioDisabledTests` (o centro inicia, toca, pré-carrega e termina one-shots com `LogAssert.NoUnexpectedReceived`, configurações no teste). (FR-9, FR-10)
  *Done when:* `SoundAudioDisabledTests` passam na execução normal; os três marcadores aparecem em uma captura do Profiler de uma execução em play mode (colada no corpo do commit).

- [x] **T5.10** [core] Testes primeiro para o centro falso: `FakeSoundCentreSampleTests` (um consumidor de exemplo toca um sinal em uma unidade e pré-carrega um conjunto; o falso registra sinal, lugar, categoria, depois a pré-carga e sua liberação, em ordem; a tabela `Names` responde consultas; `PreloadsDone` conduz `IsDone` e `WaitAsync`; `Start*`/`Stop` registrados com `HasHandle`/`Loop`); `[Ignore("pending T5.11")]`; stubs `FakeSoundCentre`, `SoundCall`, `SoundCallKind` em `Uninarok.Audio.Testing`. (FR-10)
  *Done when:* o projeto compila; testes listados como ignorados.

- [x] **T5.11** [core] Implementar `FakeSoundCentre` conforme plano §4.11; remover os `[Ignore]`s da T5.10. (FR-10)
  *Done when:* `FakeSoundCentreSampleTests` passam sem áudio, cena nem clipe.

## Fase 6: Remoção do listener do rig de câmera (revisão do FR-12 da SPEC-0009)

- [x] **T6.1** [quick] Testes primeiro: `RoCameraRigListenerTests` em `Assets/Tests/EditMode/CameraRig/` (`RoCameraRig.Create` não constrói `AudioListener` em sua hierarquia; `RoCameraRig.prefab` não tem nenhum), `[Ignore("pending T6.2")]`; adicionar uma referência a `Uninarok.Audio` só se o teste precisar. (FR-7)
  *Done when:* o projeto compila; os dois testes são listados como ignorados.

- [x] **T6.2** [core] Remover `output.AddComponent<AudioListener>()` de `Assets/Scripts/CameraRig/RoCameraRig.cs` e apagar o componente `AudioListener` de `RoCameraRig.prefab` (pelo Unity-MCP); remover os `[Ignore]`s da T6.1. (FR-7)
  *Done when:* `RoCameraRigListenerTests` passam; o Grep não encontra `AudioListener` em `Assets/Scripts/CameraRig`; os testes existentes do CameraRig ainda passam; entrar em play mode no Bootstrap não registra aviso "no audio listener".

## Fase 7: Importação no editor, sinais, entradas Addressables, catálogo (`Uninarok.Audio.Editor`)

- [x] **T7.1** [core] Criar `Assets/Scripts/Audio/Editor/Uninarok.Audio.Editor.asmdef` (`includePlatforms: [Editor]`, refs conforme plano §3, sem referência a RoImport) com um primeiro arquivo `SoundMenu.cs` contendo a raiz de menu `Tools/Ragnarok/Audio` e uma entrada `Sync Sounds` vazia que registra "nothing to do"; adicionar `WavFixture` (escreve wavs PCM sintéticos em `Assets/Audio/__soundtests/`, nunca lê) a `Uninarok.Audio.Testing`. (FR-1, FR-10)
  *Done when:* o projeto compila; a entrada de menu aparece; um caso `WavFixtureTests` escreve um wav de 0,5 s e um de 1,5 s, `AssetDatabase.ImportAsset` os importa, e `AudioClip.length` lê 0,5 e 1,5 (±0,05), depois `TearDown` apaga a pasta.

- [x] **T7.2** [core] Testes primeiro para `SoundImportRules` (`SoundImportRuleTests`: `Choose` a 0,99 s e 1,0 s; `Apply` define mono, preservar taxa de amostragem, PCM + decompress on load para Short, Vorbis + compressed in memory com `LongQuality` para Long, nunca streaming, `preloadAudioData = true` e `loadInBackground` true, tudo lido pelas configurações de amostra do importador (`GetOverrideSampleSettings` / `defaultSampleSettings`), não pela propriedade obsoleta do importador; overrides de plataforma limpos); `[Ignore("pending T7.3")]`; stub `SoundImportRules`, `SoundBucket`. (FR-2, FR-10)
  *Done when:* o projeto compila; testes listados como ignorados.

- [x] **T7.3** [core] Implementar `SoundImportRules` (`Choose`, `Apply`, `RulesHash` registrado com `AssetDatabase.RegisterCustomDependency("Uninarok/SoundImportRules")`, `Load` com padrões e um aviso se ausente) e criar `Assets/Editor/Audio/SoundImportRules.asset`; remover os `[Ignore]`s da T7.2. (FR-2, FR-1)
  `Apply` define `preloadAudioData = true` nas configurações de amostra por plataforma e `loadInBackground` true.
  *Done when:* todos os `SoundImportRuleTests` passam (inclusive `preloadAudioData` true nas configurações de amostra); o asset existe com limiar de 1 s e qualidade 0,7.

- [x] **T7.4** [core] Testes primeiro para o pipeline de importação: `SoundImportPostprocessTests` com todo caso do plano §6 (configurações por conta própria em uma fixture solta, inclusive `preloadAudioData = true` lido pelas configurações de amostra, não pela propriedade obsoleta do importador; sinal com padrões e categoria por pasta; entrada `audio`; chave de catálogo; tipo de carga alterado à mão restaurado; `BaseVolume` editado pelo dono sobrevive à reimportação e a `SoundCueSync.Run()`; sinal apagado refeito; `.wav` corrompido listado uma vez e o resto termina; arquivo em `Assets/Audio/BGM/__soundtests/` não recebe sinal, entrada nem chave; mudança de limiar move uma fixture de 1,5 s entre buckets; o `.meta` mantém as configurações, V13) usando `WavFixture`; cada um `[Ignore("pending T7.5")]` ou `"pending T7.11"`; stubs `SoundImportPostprocessor`, `SoundCueSync`. (FR-1, FR-2, FR-10)
  *Done when:* o projeto compila; testes listados como ignorados, cada um com a tarefa que o habilita.

- [x] **T7.5** [core] Implementar `SoundImportPostprocessor` (regra de escopo, `OnPreprocessAudio` em toda importação, bucket `len=` em `userData`, verificação de duração em `OnPostprocessAudio`, reimportação enfileirada em `OnPostprocessAllAssets` no máximo uma vez por wav, `DependsOnCustomDependency`, `GetVersion`, listagem de ilegíveis e não suportados); habilitar os casos da T7.4 marcados "pending T7.5". (FR-1, FR-2)
  As regras aplicadas em toda importação incluem `preloadAudioData = true` (configurações de amostra por plataforma, `loadInBackground` true).
  *Done when:* esses casos passam (configurações aplicadas com `preloadAudioData` true nas configurações de amostra, alteração à mão revertida, mudança de limiar move a fixture, `.meta` persiste) e uma segunda importação de uma fixture inalterada não enfileira reimportação.

- [x] **T7.6** [core] Testes primeiro para `SoundCuePlan.Decide` (`SoundCuePlanTests`: criar só os ausentes, manter os existentes, órfãos listados, ordem ordinal); `[Ignore("pending T7.7")]`; stub. (FR-1, FR-10)
  *Done when:* o projeto compila; testes listados como ignorados.

- [x] **T7.7** [core] Implementar `SoundCuePlan.Decide`; remover os `[Ignore]`s da T7.6. (FR-1)
  *Done when:* todos os `SoundCuePlanTests` passam.

- [x] **T7.8** [core] Testes primeiro para `SoundCatalogBuilder.Build` (`SoundCatalogBuilderTests`: chaves ordenadas ordinalmente; chave duplicada → o caminho ordinalmente primeiro vence e o outro é reportado; BGM nunca presente; `Write` reescreve só quando há mudança); `[Ignore("pending T7.9")]`; stub. (FR-1, FR-3, FR-10)
  *Done when:* o projeto compila; testes listados como ignorados.

- [x] **T7.9** [core] Implementar `SoundCatalogBuilder.Build` e `Write` (escreve `Assets/Data/Audio/SoundCatalog.asset`, criando-o quando ausente); remover os `[Ignore]`s da T7.8. (FR-1, FR-3)
  *Done when:* todos os `SoundCatalogBuilderTests` passam; um segundo `Write` com a mesma entrada deixa o timestamp do arquivo do asset inalterado.

- [x] **T7.10** [core] Implementar `SoundAddressables.Ensure` (grupos `audio` com `PackSeparately`, local, incluir no build; `audio-data` `PackTogether`, local; entradas de wav e sinal ausentes com o caminho do projeto como endereço; as duas entradas de pasta `Assets/Settings/Audio` e `Assets/Data/Audio` adicionadas quando essas pastas existem; devolve a contagem de mudanças) com `SoundAddressablesTests` (cria os dois grupos e as entradas ausentes; segunda execução devolve 0; verificações de schema; grupos existentes intocados). (FR-1, FR-11)
  *Done when:* `SoundAddressablesTests` passam; os testes existentes de `RoCatalogAddressables` ainda passam.

- [x] **T7.11** [core] Implementar `SoundCueSync` (`Run`, `Queue`, `RebuildPending`, agrupamento em `EditorApplication.delayCall` fora do callback de importação; cria só sinais ausentes ao lado do wav como `<wav>.asset` com os padrões e a categoria de `SoundSettings.FolderRule` pela primeira subpasta; nunca escreve um sinal existente; sinal apagado refeito; sinais sem wav mantidos e reportados; chama `SoundAddressables.Ensure` e reconstrói o catálogo quando o conjunto de sinais mudou), `SoundCatalogEditor.Load()` (executa antes uma reconstrução pendente), e ligar `Sync Sounds` a `Run()`. Habilitar os casos da T7.4 marcados "pending T7.11". (FR-1, FR-3, FR-11, FR-12)
  *Done when:* esses casos passam (sinal com padrões, entrada, chave, edições sobrevivem a `Run()`, sinal apagado refeito, BGM ignorado, wav corrompido listado uma vez); `SoundCatalogEditor.Load()` devolve um sinal sem cena aberta.

- [x] **T7.12** [core] Implementar `SoundMissingNames` (listener `[InitializeOnLoadMethod]` em `SoundCatalog.MissingNameRecorded`, acrescenta uma vez por nome a `Library/Uninarok/sound-missing-names.txt`) e completar `SoundCatalogLookupTests` com os casos de editor (50 pedidos dão uma linha no arquivo da Library; o sinal em tempo de editor serializado em um asset temporário ainda referencia após um recarregamento de domínio, `[UnityTest]` com `WaitForDomainReload`). (FR-3)
  *Done when:* ambos os casos passam; o arquivo da Library não é rastreado pelo git (`git status` limpo para ele).

- [x] **T7.13** [core] Implementar `SoundImportReport` e as entradas de menu `Tools/Ragnarok/Audio/Report` e `Sync Sounds` (plano §2, estilo PLAN-0002 §4.9): contagens por pasta, sinais criados e mantidos, tamanho total antes e depois, contagem e memória por bucket, ilegíveis e não suportados uma vez cada, sinais sem wav, nomes ausentes uma vez cada, mesmo estado → mesmo texto, BGM ausente; com `SoundImportReportTests` para cada ponto. (FR-1, FR-2)
  *Done when:* `SoundImportReportTests` passam, inclusive "mesmo estado dá o mesmo texto".

- [x] **T7.14** [core] Implementar `SoundSettingsEditor` (inspetor personalizado: a mensagem de validação do FR-7 de `SoundSpatial.Validate`, uma prévia das curvas de mistura e queda construídas). (FR-7, FR-12)
  *Done when:* no editor, selecionar um asset `SoundSettings` com raio 18 e pan total 16 mostra a mensagem de validação e, com os padrões, mostra ambas as curvas; um caso `SoundSettingsEditorTests` verifica o texto da mensagem para os dados inválidos e válidos.

## Fase 8: Assets de dados entregues

- [x] **T8.1** [core] Criar pelo Unity-MCP os assets feitos à mão do plano §3: `Effects.asset`, `Units.asset`, `Ui.asset` (`Id`, `Output` = grupo Master de cada mixer de categoria, `VolumeParameter`), prefabs `SoundSource3D.prefab` e `SoundSourceUi.prefab` (configurações fixas da engine do plano §4.8: sem play on awake, spread 0, doppler 0, `rolloffMode Custom`, reverb desligado, prioridade 128; UI com mistura espacial 0), `SoundSettings.asset` (referência de catálogo, `MasterMixer`, volumes padrão 1, `FolderRule` `effect` → Effects, `DefaultCategory` Units, `AlwaysPreload` vazio, prefabs ligados), e executar `Sync Sounds` para que `Assets/Data/Audio/SoundCatalog.asset` exista e `SoundAddressables.Ensure` ponha as pastas de dados em `audio-data`. (FR-5, FR-11, FR-12)
  *Done when:* os assets existem nos caminhos do plano §3; `SoundSettings` valida com o inspetor da T7.14; Addressables Groups mostra `Assets/Settings/Audio` e `Assets/Data/Audio` em `audio-data`.

- [x] **T8.2** [core] Adicionar `SoundMixerRoutingTests` (assets entregues: o `Output.audioMixer` de cada categoria expõe seu `VolumeParameter`; o `outputAudioMixerGroup` de cada mixer de categoria é o grupo Master de `Master.mixer`; `Master.mixer` expõe `MasterVolume`; uma fonte que o centro inicia com as configurações reais, loader falso e níveis de mixer falsos tem `outputAudioMixerGroup` igual ao `Output` da sua categoria). (FR-5, FR-10)
  *Done when:* `SoundMixerRoutingTests` passam.

- [x] **T8.3** [core] Adicionar `AudioMixerLevelsPlayTests` (PlayMode, editor): `AudioMixerLevels.Set` devolve true para os quatro parâmetros expostos e o teste lê cada um de volta com `GetFloat` igual ao dB escrito; um parâmetro desconhecido devolve false com um aviso; o primeiro `Tick` do centro escreve os volumes padrão das configurações (padrão de units 0,5 dá -6,02 dB). (FR-5, FR-12)
  *Done when:* `AudioMixerLevelsPlayTests` passam em uma execução PlayMode com dispositivo de áudio.

## Fase 9: Cola com o mundo

- [x] **T9.1** [core] Criar `Assets/Scripts/Audio/World/Uninarok.Audio.World.asmdef` (refs conforme plano §3) e `WorldSoundBinding` (anexado em `AfterSceneLoad` ao GameObject `WorldBootstrap`; `ISoundListenerSource`: vista própria de `Presenter.ViewOf(OwnId)` em cache por frame, `CameraFocus`, `CameraYaw`; define `SoundSystem.Game.Listener` e o limpa ao destruir; `MapChanged(null)` → `EndMapScope`; um aviso por sessão quando `map.CellSize` difere do `CellSize` das configurações). (FR-4, FR-5, FR-7)
  *Done when:* o projeto compila; `WorldSoundBindingTests` (EditMode, peças de mundo falsas onde os testes de World existentes permitirem, senão um caso PlayMode na T9.2) verificam: um `MapChanged(null)` dispara `EndMapScope` uma vez e um mapa com outro tamanho de célula registra um aviso.

- [x] **T9.2** [core] Adicionar `Uninarok.Audio` e `Uninarok.Audio.Testing` a `Uninarok.World.Tests` e `Uninarok.World.PlayTests`, e `SoundListenerPlayTests` (PlayMode, World): após o boot com o rig de câmera na cena, `FindObjectsByType<AudioListener>(FindObjectsInactive.Include)` devolve exatamente um, o do centro, posicionado em (x, 0, z) do personagem próprio (foco da câmera sem personagem) com o yaw da câmera e `up == Vector3.up` para inclinações de câmera de 30° e 60°. (FR-7, FR-10)
  *Done when:* `SoundListenerPlayTests` passam.

## Fase 10: Ferramentas de desenvolvimento (guarda dev)

- [x] **T10.1** [core] Testes primeiro para `SoundCommand` em `Assets/Tests/EditMode/World/` (`SoundCommandParseTests`: `/sound a.wav`, `/sound "a b.wav" 10 20`, `/volume units 0`, `/volume master 0.5`, valores inválidos, `/soundrange 5 10 20`, `/soundrange reset`, `/soundfalloff 0:1 1:0`, `/soundfalloff linear`, `/soundblend linear`, `/soundblend 0:0 0.3:0.7 1:1`, e as formas recusadas com seu motivo: um ponto, x não crescente, x ou y fora de [0, 1], não é um número); `[Ignore("pending T10.2")]`; stub `SoundCommand` em `Uninarok.World.Dev` com a referência a `Uninarok.Audio` adicionada. (FR-8, FR-10)
  *Done when:* o projeto compila; testes listados como ignorados.

- [x] **T10.2** [core] Implementar `SoundCommand.TryParse` e `TryParseShape` (a partir do fim como `EffectCommand`); remover os `[Ignore]`s da T10.1. (FR-8)
  *Done when:* todos os `SoundCommandParseTests` passam.

- [x] **T10.3** [core] Implementar `SoundDevCommands.Register` e chamá-lo de `WorldDevTools.Attach`: `/sound` (personagem próprio ou uma célula; mensagens para nome desconhecido, sem personagem, sem mapa, fora do mapa, "playing <key> (priority n)"), `/volume`, `/soundrange` (com `reset`), `/soundfalloff`, `/soundblend` (cada um editando uma cópia de `SpatialInForce` e chamando `SetSpatialOverride`), `/soundpreload`, `/soundrelease`; definir as linhas da seção 1.6 de `docs/devtools-commands.md` que esta tarefa codifica (não `/soundload` nem `/music`) como `implemented`, com a sintaxe como codificada. (FR-8)
  *Done when:* essas linhas estão `implemented` e coincidem com o código; no editor em um mapa carregado `/sound <name>` com um wav colocado imprime a mensagem "playing" e `/volume units 0` imprime o novo valor; `SoundDevCommandsTests` (EditMode com o centro falso no assembly com guarda dev) verificam cada caminho de mensagem.

- [x] **T10.4** [core] Implementar `SoundDebugView` (F8, texto reconstruído quatro vezes por segundo a partir de `FillDebug`: por voz sinal, categoria, lugar, distância no chão em células, volume dado, `VolumeAt` e `BlendAt` nas curvas em vigor, distância mínima e máxima da fonte, modo de rolloff, mistura lida de volta de `GetCustomCurve`, prioridade, `isVirtual` onde exposto, tipo, idade; contadores; pedidos de pré-carga abertos; sinais carregados; lista sob demanda do mais antigo com preenchimento; volumes master e de categoria guardados com o dB escrito; memória residente via `Profiler.GetRuntimeMemorySizeLong`); definir a linha F8 de `docs/devtools-commands.md` como `implemented`. (FR-8)
  *Done when:* a linha F8 está `implemented`; no editor F8 alterna a lista e, com um som tocando, mostra todo campo acima; um caso `SoundDebugViewTests` verifica que o construtor de texto inclui distância, valores de mistura e queda para um `SoundDebugInfo` dado.

- [x] **T10.5** [core] Implementar `SoundLoadDriver` (`/soundload on|off`: 300 transforms ocultos movendo-se em círculos em torno do personagem próprio, 64 pedidos mistos `PlayAt`/`PlayOn` por frame de uma lista fixa de sinais pré-carregados; `off` os destrói; trabalho próprio fora dos marcadores `Sound.*`); definir a linha `/soundload` de `docs/devtools-commands.md` como `implemented`. (FR-9, FR-8)
  *Done when:* a linha está `implemented`; `/soundload on` no editor mostra 64 pedidos por frame nos contadores do F8 e `/soundload off` não deixa transform sobrando (a contagem de `FindObjectsByType` volta ao que era antes).

- [x] **T10.6** [core] Adicionar `SoundDevPlayTests` (PlayMode, World) com todo caso do plano §6: `/sound` em uma célula 10 à direita aparece em `FillDebug` com distância, valores de curva, configurações da fonte, prioridade; `/volume units 0` escreve -80 dB só no mixer de units e um pedido de units então não toma fonte; `/soundrange 5 10 20` faz `BlendAt(10 cells)` ser 1 de imediato, lido de volta da fonte tocando; `/soundrange reset` restaura; `/soundblend 0:0 0.3:0.7 1:1` e `/soundfalloff 0:1 0.5:0.2 1:0` mudam as curvas da fonte tocando nos pontos de amostra do plano sem nova fonte; as edições se acumulam. (FR-8, FR-7)
  *Done when:* `SoundDevPlayTests` passam.

- [x] **T10.7** [core] Adicionar `AudioArchitectureTests` (`Uninarok.Audio` não referencia assembly de World, Units, CameraRig, Effects nem de editor; `.Testing` e `.Editor` são só de editor; nenhum `panStereo` e nenhum `AudioMixer.GetFloat` nas fontes do assembly de runtime; os membros dev estão dentro de `#if UNITY_EDITOR || DEVELOPMENT_BUILD`; `Uninarok.World.Dev` mantém seus `defineConstraints` dev) e executar `RoArchitectureTests`. (FR-8, FR-10)
  *Done when:* `AudioArchitectureTests` e `RoArchitectureTests.NoTypeHooksIntoImport_OrRunsOnLoad` passam.

## Fase 11: Testes de custo e execução da suíte

- [x] **T11.1** [core] Adicionar `SoundAllocationTests` (PlayMode, `NeedsData`: carga do FR-9 de 64 pedidos por frame e 300 transforms em movimento, sinais pré-carregados, `ProfilerRecorder` `GC.Alloc` em 300 frames menos uma linha de base sem o centro igual a 0 B, tempo de `Sound.Tick` registrado) e `SoundCellSizeTests` (`NeedsData`: `SoundSettings.Spatial.CellSize` igual ao `MapData.CellSize` de prt_fild08), cada um ignorado com uma mensagem enquanto não existirem wav ou dados de mapa. (FR-9, FR-7)
  *Done when:* o projeto compila; ambas as classes são listadas como ignoradas com a mensagem "needs data".

- [x] **T11.2** [quick] Executar toda a suíte EditMode e as novas suítes PlayMode; verificar `Logs/Editor.log` por novos avisos e erros dos assemblies de áudio. (FR-10)
  *Done when:* todo teste não `NeedsData` passa, os testes `NeedsData` são apenas ignorados, e o log não mostra novo aviso (contagens coladas no corpo do commit).

---

## Verificação de cobertura de FR

| FR | Tarefas |
|---|---|
| FR-1 | T7.1 a T7.5, T7.9 a T7.13 |
| FR-2 | T7.2, T7.3, T7.4, T7.5, T7.13 |
| FR-3 | T2.2, T2.3, T2.5, T7.8, T7.9, T7.11, T7.12 |
| FR-4 | T4.1 a T4.7, T5.3, T5.5, T5.8, T9.1, T10.3 |
| FR-5 | T1.1, T2.4, T2.6, T2.7, T5.3, T5.4, T5.5, T5.6, T5.8, T8.1 a T8.3, T9.1 |
| FR-6 | T2.4, T2.8, T2.9, T5.1 a T5.6 |
| FR-7 | T2.4, T3.1 a T3.5, T5.7, T5.8, T6.1, T6.2, T7.14, T9.1, T9.2, T10.6, T11.1 |
| FR-8 | T5.7, T10.1 a T10.7 |
| FR-9 | T2.5, T5.9, T10.5, T11.1 |
| FR-10 | T2.1, T2.2, T2.6, T2.8, T3.1, T3.4, T4.1 a T4.5, T5.1, T5.3, T5.9 a T5.11, T7.1, T7.2, T7.4, T7.6, T7.8, T8.2, T9.2, T10.1, T10.7, T11.2 |
| FR-11 | T2.4, T4.6, T4.7, T5.3, T5.4, T7.10, T7.11, T8.1 |
| FR-12 | T1.1, T2.4, T2.7, T3.1, T3.2, T5.4, T5.5, T5.7, T5.8, T7.11, T7.14, T8.1, T8.3 |

FRs não cobertos: nenhum.

---

## Aceitação pelo dono (não são tarefas)

Informativo. Estas não são tarefas: sem ids, sem tags, sem checkboxes, e `/sdd-exec` nunca as lê como trabalho. O dono as verifica à mão após a implementação, quando solicitado.

- De ouvido em prt_fild08 com `/sound` e F8: sensação de pan entre 5 e 16 células (4 células à direita centrado, 10 parcialmente à direita e mais baixo, 16 só ouvido direito), centramento à frente e atrás (16 células direto para cima e para baixo na tela), o salto de nível, e o giro de câmera de 180 graus (a mesma célula passa para o ouvido esquerdo).
- Primeiro build de desenvolvimento com os assets reais: os volumes de categoria e master funcionam.
- A lista de debug (F8) e os comandos de desenvolvimento estão presentes em builds de desenvolvimento e ausentes de builds de release.
- Observação de vozes com 64 sons (`/soundload on`): a contagem de vozes reais e que os sons de UI e do personagem próprio ainda são ouvidos.
- A primeira reprodução de um wav não carregado trava a thread principal por menos de 1 ms.
- O dono preenche `SoundSettings.AlwaysPreload` com os sinais de UI.

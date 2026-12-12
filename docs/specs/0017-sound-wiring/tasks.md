# TASKS-0017: Sons de unidades e de combate

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing |

**Como usar este arquivo**
- `AddressableAssetSettings.asset` e `AssetGroups/audio.asset` têm alterações locais do dono: ficam como estão e fora de todo commit. Nenhuma tarefa os toca.
- Cada tarefa roda só as classes de teste que cita. Um teste ignorado por falta de dados não conta como aprovado.
- T5.2 é executada pelo Claude. Seu commit tem só os assets do importador e a referência em `SoundSettings`.
- Não há dependência da SPEC-0016. Se ela for executada antes, os arquivos em comum (plano §7) são mesclados à mão.
- Os testes não dependem de servidor nem de dispositivo de áudio.

---

## Fase 1: Quadros e eventos das unidades

- [x] **T1.1** [core] Implementar em `UnitClock` os quadros em que a animação entrou (`Entered`, `Started`, `EnteredFrame`, `Freeze`, plano §4.1) e ampliar `UnitClockTests`, com um caso por linha da tabela de §4.1. (FR-2)
  *Done when:* `UnitClockTests` passa, com um caso para cada linha da tabela de §4.1, a da fatia incluída.

- [x] **T1.2** [core] Fazer `UnitView` emitir `FrameEvent` de todas as partes desenhadas, `PartsLoaded` e `AnimationOf` (plano §4.2), deixando de assinar `SpriteActor.FrameEvent`. `PlayFrozen` passa a usar `Freeze`. Escrever `UnitViewSoundEventTests`. (FR-1, FR-2, FR-3)
  *Done when:* `UnitViewSoundEventTests` passa: cada parte emite; três ciclos dão três eventos; quadro pulado emite; virar a unidade e trocar o visual não repetem; ficar parado não emite.

## Fase 2: Tabela de sons de acerto

- [x] **T2.1** [core] Implementar `WeaponHitSounds` (plano §4.4: `Rows`, `BareSwing`, `NonPlayerSound`, `Of`, `Cues`, `Import`, `ImportBareSwing`) e escrever `WeaponHitSoundsTests`. (FR-4, FR-6)
  *Done when:* `WeaponHitSoundsTests` passa: a reimportação mantém a edição; linha esvaziada à mão continua vazia; `Of` devolve null sem cue; `Cues` inclui `BareSwing` e `NonPlayerSound` e pula as vazias.

- [x] **T2.2** [core] Implementar `RoWeaponHitTable.TryRead` (plano §4.4), com `RoWeaponHitTableTests` (texto Lua sintético) e `RoWeaponHitTableDataTests` (dados locais). (FR-4)
  *Done when:* os dois testes passam. Os de dados mostram que o arco resolve em `_hit_arrow.wav`, e que o catálogo de `SoundSettings` resolve todo wav da tabela, os quatro `_hit_fist` e `attack_fist.wav`.

- [ ] **T2.3** [core] Adicionar `HandTypesOf` a `IWeaponTypes` e a `CatalogWeaponTypes` (plano §4.5). Os falsos de teste ganham o método no mesmo commit, para o projeto compilar. Ampliar `CatalogWeaponTypesTests`. (FR-5)
  *Done when:* `CatalogWeaponTypesTests` passa, incluindo o katar (mão sem arma usa o tipo da outra); o projeto compila com os falsos atualizados.

## Fase 3: Som de acerto no combate

- [ ] **T3.1** [core] Em `CombatTimeline`, `Add` guarda a linha de cada mão no `PendingHit`, `Show` dispara `HitShown` por número `Normal` ou `Critical` maior que zero, e golpes de skill guardam `None` (plano §4.5). Ampliar `CombatTimelineTests`. (FR-5)
  *Done when:* `CombatTimelineTests` passa nos casos: um som por número, no momento dele; duas mãos; não jogador; miss, lucky, zero, total e skill sem som.

- [ ] **T3.2** [core] Em `CombatTimeline`, `UnitMotion` ganha `BareSwing`, ligado só em `Add` para jogador com tipo 0 nas duas mãos (plano §4.6). Ampliar `CombatTimelineTests`. (FR-6)
  *Done when:* `CombatTimelineTests` passa nos casos: jogador sem arma liga `BareSwing`, também no miss; com arma, skill ou monstro, não liga.

## Fase 4: Ligação com o mundo

- [ ] **T4.1** [core] Adicionar `SoundSettings.WeaponHits`, `SoundSystem.WeaponHits` e `SoundSystem.UnitsCategory` (nulo com centro vazio, plano §4.4). `Boot` pede `WeaponHits.Cues()` em `PreloadScope.Session`. Ampliar `SoundPreloadTests`. (FR-4)
  *Done when:* `SoundPreloadTests` passa, incluindo as cues da tabela sobrevivendo a `EndMapScope`; com o centro vazio, `WeaponHits` é nulo sem erro.

- [ ] **T4.2** [core] Implementar `UnitSounds` (plano §4.3), com `OnFrameEvent`, `Preload`, `ForgetPreloads`, `PlayHit` e `PlayBareSwing`. Escrever `UnitSoundsTests`. (FR-1, FR-3, FR-5, FR-6)
  *Done when:* `UnitSoundsTests` passa: `atk` é ignorado; wav ausente fica em silêncio; a categoria é a das unidades; o preload ocorre uma vez por mapa; `PlayHit` com linha vazia, alvo nulo ou `hits` nulo fica em silêncio e o não jogador usa a sua linha; `PlayBareSwing` toca a cue `BareSwing`; zero alocação com um centro contador.

- [ ] **T4.3** [core] Ligar `UnitSounds` ao `WorldPresenter` (campo `Sounds` opcional; `NewView` assina `FrameEvent` e `PartsLoaded` com métodos do presenter; `Show` chama `Preload` e não reanima um morto; `ReleaseAll` chama `ForgetPreloads`) e ao `WorldBootstrap` (`UsePresenter` cria `UnitSounds`; `Connect` assina `HitShown` logo após `UseCombat`) (plano §4.3, §4.5). Ampliar `WorldPresenterPlayTests` e `WorldBootstrapPlayTests`. (FR-1, FR-3, FR-5)
  *Done when:* `WorldPresenterPlayTests` passa: preload ao aparecer e na view própria após troca de mapa; view pré-criada soa; morto em slot reaproveitado não cai nem soa. `WorldBootstrapPlayTests` passa: um número de dano toca o som no alvo.

- [ ] **T4.4** [core] Em `WorldPresenter`, chamar `Sounds.PlayBareSwing(view)` ao iniciar a animação de um `MotionKind.Attack` com `BareSwing` (plano §4.6). Ampliar `WorldPresenterPlayTests`. (FR-6)
  *Done when:* `WorldPresenterPlayTests` passa no caso do soco: toca ao iniciar o movimento, uma vez.

## Fase 5: Importador e dados

- [ ] **T5.1** [core] Implementar `RoWeaponHitSoundImporter` e o menu `Tools/Ragnarok/Audio/Import Weapon Hit Sounds` (plano §3 e §4.4). O importador cria `HitFist.asset` e `WeaponHitSounds.asset` se faltarem, preenche `BareSwing` com `attack_fist.wav` e preenche `SoundSettings.WeaponHits` se estiver vazio. Wav ausente vira aviso e linha vazia; tipos acima de 30 são ignorados; tabela ilegível vira aviso sem mudar o asset. Linha do menu em `docs/editor-tools.md` no mesmo commit. (FR-4, FR-5, FR-6)
  *Done when:* o projeto compila sem erros; o menu aparece em `Tools/Ragnarok/Audio`; `docs/editor-tools.md` descreve o menu. Esta tarefa não executa o menu; isso é T5.2.

- [ ] **T5.2** [quick] Executar o menu `Import Weapon Hit Sounds` e commitar, em um só commit, `HitFist.asset`, `WeaponHitSounds.asset` com seus `.meta` e a referência em `SoundSettings`. Executado pelo Claude. (FR-4, FR-6)
  *Done when:* a tabela tem 31 linhas; a linha 0 aponta para `HitFist.asset`; `BareSwing` tem cue; uma segunda execução não altera nada; o commit não tem `AddressableAssetSettings.asset` nem `audio.asset`.

---

## Acceptance by the owner (not tasks)

- Num Hercules local, em prt_fild08, uma luta com um poring: são ouvidos o movimento, o ataque, o acerto, o dano e a morte (spec §5).
- Um soco sem arma: o som de soco sorteado, depois o som do acerto; uma espada não toca o som de soco.
- Trocar o som de uma linha no inspector de `WeaponHitSounds` e ouvir a troca sem mudar código.
- Após um warp, o primeiro acerto já é ouvido.
- Uma flecha soa quando o número aparece, e um golpe com duas armas soa conforme cada uma (se houver personagem disponível).

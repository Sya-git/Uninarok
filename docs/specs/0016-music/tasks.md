# TASKS-0016: Música e som ambiente

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**Como usar este arquivo**
- `AddressableAssetSettings.asset` e `AssetGroups/audio.asset` têm alterações locais do dono: elas ficam como estão e fora de todo commit. Em T1.4, só a entrada do grupo `audio-bgm` entra no commit de `AddressableAssetSettings.asset`. T6.2 depende de T1.4.
- Cada tarefa roda só as classes de teste que cita.
- Os `.meta` dos mp3 saem no mesmo commit do grupo `audio-bgm` e de `MusicTable.asset` (T1.4, plano §7).

---

## Fase 0: Preparar

- [x] **T0.1** [quick] Criar os mixers `Music` e `Ambient` (expostos `MusicVolume` e `AmbientVolume`, saída no Master), as categorias `Music` e `Ambient` (`Id` `music` e `ambient`) e o prefab `SoundSourceAmbient`, conforme plano §3 e §4.4. (FR-5, FR-8)
  *Done when:* os quatro assets existem nos caminhos do plano §3; os mixers saem no Master; o prefab tem rolloff Linear, `minDistance` 0, doppler 0, prioridade 200, sem `loop` e curva de spatial blend de 0 a 1 até o alcance.

## Fase 1: Tabela e conversor

- [x] **T1.1** [core] Implementar `RoMp3NameTable.Parse` com `RoMp3NameTableTests` e `RoMp3NameTableDataTests` (plano §4.2, §6, D6). (FR-1)
  *Done when:* os testes passam, os de dados com o `mp3nametable.txt` local (prontera → `210.mp3`, prt_fild08 → `12.mp3`).

- [x] **T1.2** [core] Implementar `MusicTrack` e `MusicTable` com `TryForMap` e `TryResolve` (plano §4.2), e escrever `MusicTableTests`. (FR-1, FR-9)
  *Done when:* `MusicTableTests` passa (mapa, nome, número, sem diferenciar maiúsculas).

- [x] **T1.3** [core] Implementar `RoMusicConverter` e o menu `Tools/Ragnarok/Audio/Convert Music` (plano §4.2, D9). Não executar ainda. Em `docs/editor-tools.md`, tirar o `(planejado)` da linha do menu no mesmo commit. (FR-1)
  *Done when:* o projeto compila sem erros e o menu aparece em `Tools/Ragnarok/Audio` e está descrito em `docs/editor-tools.md`.

- [x] **T1.4** [core] Executar o menu Convert Music e commitar, em um só commit, os `.meta` dos mp3, o grupo `audio-bgm` e `MusicTable.asset` (plano §7). (FR-1)
  *Done when:* uma segunda execução não altera nada e o commit tem só os `.meta` dos mp3, o grupo e a tabela.

## Fase 2: Música

- [x] **T2.1** [core] Implementar `IMusicPlayer`, `IMusicClipLoader` e `MusicPlayer`, com os falsos de teste, `MusicPlayerTests` e `MusicControlTests` (plano §4.3, §5, §6). (FR-1, FR-2, FR-3, FR-4, FR-6)
  *Done when:* `MusicPlayerTests` e `MusicControlTests` passam.

- [x] **T2.2** [core] Implementar `AddressablesMusicClipLoader` (plano §4.3). (FR-1)
  *Done when:* o projeto compila sem erros. O carregamento real é testado em T6.2.

- [x] **T2.3** [core] Ligar a música ao `SoundSystem`: campos novos de `SoundSettings` (plano §4.1, inclusive os do ambiente), categoria `Music`, `SoundSystem.Music` nunca nulo, tick no `SoundCentreDriver.LateUpdate` e descarte no `Shutdown`. Volume do jogador pelo mixer e da faixa na fonte (plano §4.1, D11). (FR-2, FR-5, FR-6)
  *Done when:* a parte de música de `SoundMixerRoutingTests` passa e o `SoundSystem` vazio tem `Music` não nulo.

## Fase 3: Som ambiente

- [x] **T3.1** [core] Implementar `AmbientSource`, `IAmbientPlayer`, `AmbientPlayer` e `SoundCentre.TryGetClip`, com o falso de teste e `AmbientPlayerTests` (plano §4.4, §6, D10). (FR-7, FR-8)
  *Done when:* `AmbientPlayerTests` passa.

- [x] **T3.2** [core] Ligar o ambiente ao `SoundSystem` (`Ambient` nunca nulo, tick depois do centro, descarte no `Shutdown`) e ampliar `SoundMixerRoutingTests` com a parte do ambiente (plano §2, §4.1). (FR-5, FR-8)
  *Done when:* `SoundMixerRoutingTests` passa, incluindo os mixers novos sob o Master e `Volume` gravando só o parâmetro do mixer.

## Fase 4: Ligação com o mundo

- [x] **T4.1** [core] Expor `MapReady` e `WorldLeft` em `WorldBootstrap` e implementar as ações de `WorldSoundBinding` (plano §4.5). Ampliar `WorldSoundBindingTests`. (FR-2, FR-3, FR-4, FR-7)
  *Done when:* `WorldSoundBindingTests` passa nos casos de entrada, saída, mapa sem cena e `WorldLeft`.

## Fase 5: Comandos dev

- [x] **T5.1** [core] Criar `MusicDevCommands` (`/music <nome ou número>`, `/music stop`), incluir `music` e `ambient` em `SoundCommand` e atualizar `docs/devtools-commands.md` no mesmo commit (plano §4.6, §7). Ajustar o teste de categorias de `/volume`. (FR-9)
  *Done when:* `MusicDevCommandTests` e `SoundCommandTests` passam e `docs/devtools-commands.md` lista `/music` e o alvo `music`/`ambient` de `/volume`.

## Fase 6: Fechamento

- [x] **T6.1** [core] Escrever `MusicAmbientAllocationTests` (PlayMode): zero alocação por frame com música e ambiente tocando (plano §5, §6). (FR-1, FR-7; critério de §5 da spec)
  *Done when:* o teste passa.

- [x] **T6.2** [core] Escrever `MusicLoaderPlayTests` (PlayMode, plano §6). Depende de T1.4. (FR-1)
  *Done when:* o teste carrega e libera uma faixa de `Audio/BGM` pelo Addressables.

## Fase 7: Ajustes do dono (2026-12-11)

- [x] **T7.1** [core] `RoMp3NameTable` aceita uma ou duas barras e ignora blocos `/* */`; regenerar `MusicTable.asset`. (FR-1)
  *Done when:* os testes do leitor passam, moc_ruins aponta para `52.mp3` e 1@xm_d não está na tabela.

- [x] **T7.2** [quick] Fade padrão de 0,5 s em `SoundSettings` e no asset. (FR-2)
  *Done when:* o asset tem `MusicFadeSeconds: 0.5` e os testes do tocador passam.

---

## Acceptance by the owner (not tasks)

- Num Hercules local, ir de prontera a prt_fild08 e voltar: a música troca com fade e os sons ambiente são ouvidos.
- Conferir o roteiro de ouvido do plano §6 (fade, teleporte, stop, foco com a opção ligada).
- Build de release: `/music` e `/volume music|ambient` ausentes.
- Conferir a contagem de vozes na lista F8 e no profiler (plano §9, risco de vozes).

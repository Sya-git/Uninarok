# PLAN-0016: Música e som ambiente

| Implements | [spec.md](spec.md) | Status | Implemented | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

Base: centro de áudio do [PLAN-0013](../0013-audio/plan.md), `WorldBootstrap` do [PLAN-0010](../0010-world-session/plan.md), `MapSoundMarker` do [PLAN-0006](../0006-rsw-map-scene/plan.md). Caminhos relativos a `Uninarok-client/Assets/`.

## 1. Restrições e premissas

Base para FR-1 a FR-9.

- **Só Unity:** `AudioSource`, `AudioMixer`, `AudioImporter`, Addressables, `ObjectPool<T>`. Nenhum pacote novo.
- **Código próprio** apenas para o fade, a troca de faixa e a pausa entre repetições (D1, D4).
- **Dados atuais:** os wavs do ambiente já estão no catálogo de sons (`marker.file` resolve direto). Os mp3 de `Audio/BGM` ainda não estão no Addressables e usam `DecompressOnLoad`. `runInBackground` já é 1.
- `mp3nametable.txt` fica em `Editor/GRF Resources~/data/`, fora do build. O runtime usa um asset gerado.
- O listener do centro fica em `(x, 0, z)`. As distâncias são horizontais.
- API da Unity só na thread principal.

## 2. Arquitetura

Satisfaz FR-1 a FR-9.

```mermaid
flowchart LR
  subgraph ED["Editor"]
    TXT["mp3nametable.txt"] --> SYNC["RoMusicConverter"]
    MP3["Audio/BGM/*.mp3"] --> SYNC
    SYNC --> TAB["MusicTable.asset"]
    SYNC --> AA["Addressables audio-bgm"]
  end
  subgraph WORLD["Uninarok.Audio.World"]
    WB["WorldBootstrap<br/>MapChanged, WorldLeft"] --> BIND["WorldSoundBinding"]
  end
  subgraph RUN["Uninarok.Audio"]
    MUS["MusicPlayer<br/>1 AudioSource"]
    AMB["AmbientPlayer<br/>1 AudioSource por fonte"]
    CEN["SoundCentre<br/>catálogo, preload, volumes"]
  end
  TAB --> MUS
  AA --> MUS
  BIND --> MUS
  BIND --> AMB
  AMB --> CEN
  MUS --> MM["Music.mixer"]
  AMB --> AM["Ambient.mixer"]
  MM --> MASTER["Master.mixer"]
  AM --> MASTER
  DEV["World.Dev<br/>/music, /volume"] --> MUS
  DEV --> CEN
```

`SoundSystem` cria os dois players no boot. `SoundCentreDriver.LateUpdate` faz o tick deles depois do centro.

## 3. Assemblies e layout de arquivos

Satisfaz FR-1, FR-4, FR-5, FR-7, FR-8, FR-9. Nenhum assembly novo.

| Assembly | Arquivos |
|---|---|
| `Uninarok.Audio` | novos em `Scripts/Audio/Music/`: `MusicTable.cs`, `IMusicPlayer.cs`, `MusicPlayer.cs`, `IMusicClipLoader.cs`, `AddressablesMusicClipLoader.cs`; em `Scripts/Audio/Ambient/`: `IAmbientPlayer.cs`, `AmbientSource.cs`, `AmbientPlayer.cs`. Alterados: `SoundSettings`, `SoundSystem`, `SoundCentreDriver`, `SoundCentre` |
| `Uninarok.Audio.Testing` | `FakeMusicClipLoader.cs`, `FakeMusicPlayer.cs`, `FakeAmbientPlayer.cs` |
| `Uninarok.Audio.Editor` | `SoundAddressables.cs` (grupo `audio-bgm`) |
| `Uninarok.Audio.World` | `WorldSoundBinding.cs` |
| `Uninarok.World.View` | `WorldBootstrap.cs` (`MapReady`, `WorldLeft`) |
| `Uninarok.World.Dev` | `MusicDevCommands.cs` (novo), `SoundCommand.cs` |
| `Uninarok.RoImport.Core` | `Audio/RoMp3NameTable.cs` |
| `Uninarok.RoImport.Editor` | `Audio/RoMusicConverter.cs` |

Assets:

| Asset | Origem |
|---|---|
| `Settings/Audio/Mixers/Music.mixer`, `Ambient.mixer` (expostos `MusicVolume`, `AmbientVolume`; saída no Master) | feito no editor |
| `Settings/Audio/Categories/Music.asset`, `Ambient.asset` (`Id` = `music`, `ambient`) | feito no editor |
| `Settings/Audio/Prefabs/SoundSourceAmbient.prefab` | feito no editor |
| `Data/Audio/MusicTable.asset` | gerado, nunca editado à mão |
| Grupo `audio-bgm`: um bundle por mp3, local | gerado |

## 4. Contratos dos componentes

### 4.1 Categorias e configurações

Satisfaz FR-2, FR-5, FR-6, FR-8.

Campos novos em `SoundSettings`:

```csharp
public MusicTable MusicTable;
public SoundCategory MusicCategory, AmbientCategory;
[Min(0f)] public float MusicFadeSeconds = 0.5f;   // 0 = sem fade
public bool MuteMusicUnfocused;                 // desligado
[Min(0f)] public float AmbientStartDelayMax = 4f; // atraso inicial sorteado por fonte; 0 = juntas
public AudioSource SourceAmbient;
```

- As duas categorias entram em `SoundSettings.Categories` com volume 1.

**Regra de volume**, para música, ambiente e efeitos (D11):

| Volume | Onde age | Quem define |
|---|---|---|
| Do jogador (master, música, ambiente, efeitos, unidades, UI) | `AudioMixer` | `SetMasterVolume` e `SetCategoryVolume` do centro |
| Do asset | `AudioSource.volume` | `MusicTrack.Volume` ou `SoundCue.BaseVolume` |

- `IMusicPlayer.Volume` e `IAmbientPlayer.Volume` só repassam a `SetCategoryVolume` da sua categoria. Não há segundo estado de volume.
- Efeitos, unidades e UI já seguem a regra no centro do PLAN-0013. Nada muda neles.
- Sem `MusicTable`, categoria ou prefab: um aviso e o player correspondente fica vazio. Os demais sons seguem.

### 4.2 Tabela e conversor

Satisfaz FR-1.

```csharp
// Uninarok.RoImport.Core.Audio
public static class RoMp3NameTable
{
    public static IReadOnlyList<(string Map, string File)> Parse(string text, List<string> badLines);
}

// Uninarok.Audio
[Serializable]
public struct MusicTrack
{
    public string File;                       // "210.mp3", só para busca e log
    public AssetReferenceT<AudioClip> Clip;   // carregado sob demanda
    [Range(0f, 1f)] public float Volume;      // volume do asset; 1 na criação, preservado pelo conversor
}

public sealed class MusicTable : ScriptableObject
{
    public MusicTrack[] Tracks;               // todos os mp3 de Audio/BGM
    public string[] Maps; public int[] MapTracks;   // paralelos: "prontera" -> índice em Tracks
    public bool TryForMap(string map, out int track);
    public bool TryResolve(string nameOrNumber, out int track);   // "210", "210.mp3", "1" -> "01.mp3"
}
```

- Linha válida: `mapa.rsw#bgm\\N.mp3#`, com uma ou duas barras. Linhas `//`, vazias e o bloco de uma linha que começa com `/*` até a que contém `*/` são ignorados. Mapa repetido: vale o último. Linha ruim: aviso.
- Buscas sem diferenciar maiúsculas.
- Menu `Tools/Ragnarok/Audio/Convert Music`. Ele lê a tabela pelo `IRoSource` (texto; D6), ajusta a importação dos mp3, garante o grupo `audio-bgm` e grava `MusicTable.asset` (descrito em [editor-tools.md](../../editor-tools.md)), mantendo o `Volume` de cada faixa já existente (o único campo ajustado à mão). É idempotente.
- Importação dos mp3: `Streaming`, Vorbis 0,7, `preloadAudioData` desligado, `loadInBackground` ligado, estéreo mantido.
- Mapa que aponta para um mp3 ausente fica fora da tabela e é listado num aviso.

### 4.3 Música

Satisfaz FR-1, FR-2, FR-3, FR-4, FR-6.

```csharp
public interface IMusicPlayer
{
    string CurrentTrack { get; }            // null = nada na fonte
    float Volume { get; set; }              // 0..1: volume da categoria música, no mixer
    bool MuteWhenUnfocused { get; set; }    // inicia de SoundSettings
    bool PlayTrack(string nameOrNumber);    // dentro ou fora de mapa; false se desconhecida
    void Play();                            // faixa do mapa atual, do início
    void Stop();
    void EnterMap(string mapName);
    void LeaveMap();                        // começa o carregamento
    void CloseSession();                    // desconexão
}

public interface IMusicClipLoader
{
    void Load(AssetReferenceT<AudioClip> track);
    SoundLoadState State(AssetReferenceT<AudioClip> track);
    AudioClip Clip(AssetReferenceT<AudioClip> track);
    void Release(AssetReferenceT<AudioClip> track);
}
```

`MusicPlayer` usa uma única fonte (clone de `SourceUi`, `loop`, prioridade 0). Com uma só fonte, duas faixas nunca soam juntas. O volume do jogador fica no mixer. O da fonte é o da faixa, atenuado pelo fade.

Estado: `map`, `wanted` (faixa desejada), `playing` (faixa na fonte), `hold`, `dip`, `stopped`.

Cada tick:

1. O ganho vai a 0 se `hold`, `dip` ou `wanted != playing`; senão vai a 1. Passo: `dt / MusicFadeSeconds`, com `dt` limitado a 0,1 s para o carregamento não pular o fade.
2. No ganho 0: limpa `dip`. Se `wanted != playing`, troca quando o clipe estiver `Ready` e libera o anterior.
3. `AudioSource.volume` = `track.Volume` × ganho, ou 0 se `MuteWhenUnfocused` e a janela sem foco. Nunca há `Pause`.

Sem faixa na fonte, o ganho já é 0.

| Chamada | Efeito |
|---|---|
| `LeaveMap` | `hold = true` |
| `EnterMap`, mesmo mapa | `hold = false`; nada mais |
| `EnterMap`, outro mapa | `hold = false`; `dip = true` (completa o fade out, mesmo com a mesma faixa); `wanted` = faixa do mapa, salvo se `stopped` |
| `CloseSession` | ignorado sem mapa e sem `hold`; senão `map = null`, `hold = false`, `wanted = null` (fade out, para, libera) |
| `PlayTrack` | `stopped = false`, `hold = false`, `wanted` = faixa |
| `Stop` | `stopped = true`, `wanted = null`; para e libera na hora |
| `Play` | `stopped = false`; com mapa, para a fonte e define `wanted` = faixa do mapa |

Erros: mapa sem faixa gera um aviso por entrada e `wanted = null`. Carga falha: um aviso e silêncio. Uma carga que deixou de ser desejada é liberada.

### 4.4 Som ambiente

Satisfaz FR-7, FR-8.

```csharp
public readonly struct AmbientSource
{
    public AmbientSource(string file, Vector3 position, float volume, float range, float interval);
}

public interface IAmbientPlayer
{
    float Volume { get; set; }                          // 0..1: volume da categoria ambiente, no mixer
    void Begin(IReadOnlyList<AmbientSource> sources);   // chama End antes
    void End();
}
```

- `Begin` resolve cada `file` no catálogo (nome desconhecido: aviso do catálogo, fonte ignorada) e pede um `Preload` das cues com escopo `Session`.
- Cada fonte ganha um `AudioSource` do pool, em `(x, 0, z)` do centro, saída em `AmbientCategory`, `maxDistance = range`, `AudioSource.volume = Clamp01(volume do marcador × cue.BaseVolume)`.
- O prefab define o resto: rolloff `Linear`, `minDistance` 0, curva de spatial blend de 0 (centro) a 1 (alcance), doppler 0, prioridade 200, sem `loop`.
- Tick: se `agora >= próximo`, `Play()` e `próximo = agora + clip.length + interval`. A primeira repetição começa depois que o clipe carrega, com um atraso sorteado de 0 a `AmbientStartDelayMax` por fonte (D10). Usa o `ISoundClock` do centro e um `System.Random` recebido no construtor (testável).
- As fontes tocam mesmo fora do alcance. O motor virtualiza as vozes inaudíveis, e quem se aproxima ouve o som em andamento.
- `End` para e devolve as fontes e libera o preload.

No `SoundCentre`:

```csharp
internal bool TryGetClip(SoundCue cue, out AudioClip clip);   // true só com a cue Ready
```

### 4.5 Ligação com o mundo

Satisfaz FR-2, FR-3, FR-4, FR-7.

```csharp
// WorldBootstrap
public bool MapReady { get; }       // true após o carregamento, com ou sem cena
public event Action WorldLeft;      // fim de OnStateChanged, fora de ConnectingToMap, LoadingMap e InGame
```

`WorldSoundBinding`, além do que já faz:

| Evento | Ação |
|---|---|
| `MapChanged` com `MapReady` | `Music.EnterMap(world.MapName)`; se há `MapData`, `Ambient.Begin(...)` |
| `MapChanged` sem `MapReady` | `Music.LeaveMap()`; `Ambient.End()` |
| `WorldLeft` | `Music.CloseSession()`; `Ambient.End()` |

- Um mapa sem cena convertida toca sua música mesmo assim.
- Os marcadores vêm dos objetos raiz da cena ativa (a do mapa), lidos uma vez por entrada.
- `SoundSystem.Music` e `SoundSystem.Ambient` nunca são nulos (versão vazia, como o centro).

### 4.6 Comandos dev

Satisfaz FR-9.

- `MusicDevCommands` registra `/music <nome ou número>` e `/music stop`. Respostas: `playing <file>`, `music stopped`, `unknown track: x`.
- `/volume` já existe: `music` e `ambient` entram na lista de alvos de `SoundCommand` e na mensagem de erro.
- Tudo em `Uninarok.World.Dev`, que já tem a guarda `UNITY_EDITOR || DEVELOPMENT_BUILD` no assembly.
- `docs/devtools-commands.md` muda no mesmo commit.

## 5. Threading e ciclo de vida

Satisfaz FR-1, FR-2, FR-7.

- Tudo na thread principal. O motor faz streaming e decodificação.
- Nenhuma faixa é carregada no boot. `MusicTable` guarda textos e referências Addressables, que não carregam o clipe.
- `SoundSystem.Shutdown` descarta os dois players e libera os handles.
- O tick não aloca. Alocações acontecem só na troca de mapa ou de faixa.

## 6. Plano de testes

Satisfaz FR-1 a FR-9. Rodam sem dispositivo de áudio, com `ManualSoundClock` e loaders falsos.

| Testes | Cobrem | Dados externos |
|---|---|---|
| `RoMp3NameTableTests`: comentários, repetidos, linha ruim | FR-1 | não |
| `RoMp3NameTableDataTests`: prontera → `210.mp3`, prt_fild08 → `12.mp3` | FR-1 | sim |
| `MusicTableTests`: mapa, nome, número | FR-1, FR-9 | não |
| `MusicPlayerTests`: nada carregado no início; loop; mapa sem faixa; fade out, troca e fade in; duração configurável; mesma faixa não reinicia e chega a 0; mesmo mapa não mergulha; desconexão | FR-1, FR-2, FR-3 | não |
| `MusicControlTests`: fora de mapa; stop atravessa warp; play do início; foco | FR-4, FR-6 | não |
| `AmbientPlayerTests`: período = duração + intervalo; atraso inicial dentro do máximo, 0 = juntas; configuração da fonte; volume limitado; `End`; arquivo desconhecido | FR-7, FR-8 | não |
| `SoundMixerRoutingTests` (ampliado): novos mixers sob o Master; `Volume` dos players grava só o parâmetro do mixer e não mexe na fonte; volume da faixa vai para a fonte | FR-5, FR-8 | não |
| `WorldSoundBindingTests` (ampliado): entrada, saída, mapa sem cena, `WorldLeft` | FR-2, FR-4, FR-7 | não |
| `MusicDevCommandTests`, `SoundCommandTests` (ampliado) | FR-9 | não |
| PlayMode `MusicAmbientAllocationTests`: zero alocação por frame | critério §5 | não |
| PlayMode `MusicLoaderPlayTests`: carrega e libera uma faixa pelo Addressables | FR-1 | sim |

- **Testes junto:** cada componente e seus testes saem na mesma tarefa (dono, 2026-12-08).
- **Manual (dono):** o roteiro do §5 da spec, de ouvido. Conferir também o release sem `/music`.
- Rodar só os testes da tarefa.

## 7. Migração e compatibilidade

Satisfaz FR-1, FR-5, FR-8, FR-9.

- O conversor reescreve os `.meta` de todos os mp3. Vai num commit próprio, junto do grupo `audio-bgm` e da tabela.
- Cenas de mapa não mudam e não precisam de nova conversão.
- A importação de wav do PLAN-0013 não muda. As cues do ambiente mantêm sua categoria; o player ambiente roteia para `ambient`.
- Testes de `/volume` que comparam a lista de categorias precisam de ajuste.

## 8. Decisões

| # | Decisão | Rejeitado e motivo |
|---|---|---|
| D1 | `MusicPlayer` próprio com uma fonte e fade em `AudioSource.volume` | Snapshots do `AudioMixer`: não esperam o carregamento nem a troca de clipe, e o parâmetro de volume já é do usuário. Voz do `SoundCentre`: sem fade por handle e feito para wavs curtos |
| D2 | Mixer e categoria para música e ambiente | Volume calculado em código: duplicaria o mixer |
| D3 | (Dono, 2026-12-08) Tabela gerada em que cada faixa tem uma `AssetReferenceT<AudioClip>`; o nome fica só para busca e log | `AudioClip` direto: carregaria as 196 faixas como dependência da tabela. Carregar por endereço em texto: uma referência quebra à vista no editor, um texto só falha em jogo. Ler o `.txt` em runtime: não está no build |
| D4 | `AmbientPlayer` agenda `Play()` pelo relógio | `AudioRandomContainer` (modo Offset): sem API pública para gerá-lo dos dados do mapa. `loop` com silêncio no clipe: duplica assets. Consultar `isPlaying`: não testável sem dispositivo |
| D5 | Rolloff `Linear` do motor, por fonte | `SoundSpatial` do centro: um só alcance para todos os sons |
| D6 | `mp3nametable.txt` é lido como texto, linha a linha, como o `RoMsgStringTable` | Leitor da biblioteca GRF: o projeto não usa nenhum para tabelas de texto, e a existência de um não foi verificada. A regra "só GRF" visa formatos binários (dono, 2026-12-08) |
| D7 | Teleporte no mesmo mapa não é troca de mapa: sem fade | Mergulhar a música a cada teleporte |
| D8 | `Stop` é imediato | Fade: a spec só pede fade em troca de mapa e desconexão |
| D9 | O conversor ajusta a importação dos mp3 | Estender o postprocessor: mudar sua versão reimportaria também todos os wavs |
| D10 | (Dono, 2026-12-08) Atraso inicial aleatório e configurável por fonte | Começar todas juntas: vizinhas com o mesmo wav soam dobradas |
| D11 | (Dono, 2026-12-08) Volume do jogador no mixer, volume do asset no `AudioSource` | Aplicar o volume do jogador na fonte: não vale para o que já toca e disputa com o fade |

## 9. Riscos

- **Volume acima de 1.** Há fontes com 1,2; cortam em 1 (dono, 2026-12-08). A diferença para as de 0,8 diminui.
- **Vozes.** izlude tem cerca de 110 fontes para 32 vozes reais. A prioridade 200 protege efeitos e unidades; conferir na lista F8 e no profiler.
- **Addressables com mudanças locais.** `AddressableAssetSettings.asset` e `audio.asset` têm alterações não commitadas do dono. O grupo novo altera o primeiro.
- **Streaming em bundle.** Só se confirma num build de player.

## 10. Rastreabilidade

| FR | Seções do plano |
|---|---|
| FR-1 | 3, 4.2, 4.3, 5, 6, 7 |
| FR-2 | 4.1, 4.3, 4.5, 6 |
| FR-3 | 4.3, 4.5, 6 |
| FR-4 | 4.3, 4.5, 6 |
| FR-5 | 3, 4.1, 6, 8 (D2) |
| FR-6 | 4.1, 4.3, 6 |
| FR-7 | 4.4, 4.5, 6 |
| FR-8 | 3, 4.1, 4.4, 6, 8 (D5) |
| FR-9 | 4.6, 6 |

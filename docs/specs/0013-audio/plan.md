# PLAN-0013: Áudio

| Implements | [spec.md](spec.md) (SPEC-0013; spec aprovada pelo dono em 2026-12-01; plano escrito antes da aprovação a pedido do dono, 2026-11-30) | Status | Implemented | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

> Este arquivo define **como**. Os IDs de requisito (`FR-n`) referem-se a `spec.md`. Convenções reaproveitadas: a raiz de menu da família de importadores, o estilo de relatório e a regra "condições esperadas são avisos" do [PLAN-0002](../0002-ro-import-foundation/plan.md) (§4.9, §4.11); grupos do Addressables com endereços por caminho de projeto da D13 do PLAN-0008 e `RoCatalogAddressables` (`Assets/Editor/RoImport/Editor/Catalog/RoCatalogAddressables.cs`); a câmera (`RoCamera.Yaw`, `RoCamera.Target`) do [PLAN-0009](../0009-unit-display/plan.md) §4.7; `WorldBootstrap.MapChanged`, `WorldPresenter.ViewOf`, a linha de comando de desenvolvimento e o anexo das dev-tools do [PLAN-0010](../0010-world-session/plan.md) §4.12; os padrões de handle, driver, `[AutoStaticsCleanup]` e lista de debug do [PLAN-0012](../0012-effects/plan.md) §4.5, §4.8. Não existe documento de referência normativo para este tema; os resultados de verificação do motor medidos (Unity 6000.7.0b7, play mode do editor, 2026-11-30) estão registrados com seus números no §6 ("Verificado no editor"); as verificações não cobertas ali (tabela do §6: de ouvido, profiler, build e player) são registradas em `docs/specs/0013-audio/evidence/engine-checks.md` quando feitas e, onde alterarem um valor, como decisão no §8.

## 1. Restrições e premissas

Satisfaz FR-1, FR-2, FR-4, FR-6, FR-7, FR-9, FR-10 (restrições em que toda seção se apoia).

- **Motor primeiro (orientação do dono 2026-11-30).** Tudo o que o motor oferece é usado, não reconstruído: as configurações de som 3D do `AudioSource` (distância mínima e máxima, `AudioRolloffMode.Custom` com uma curva de rolloff customizada, uma curva de spatial blend customizada sobre a distância, spread deixado em 0, doppler level 0), o único `AudioListener`, os audio mixers do motor para volume master e de categoria (`AudioSource.outputAudioMixerGroup`, roteamento `AudioMixer.outputAudioMixerGroup`, parâmetros expostos definidos com `AudioMixer.SetFloat`), o sistema de vozes do motor (`AudioSource.priority`, vozes reais/virtuais do projeto), configurações do `AudioImporter` aplicadas por um `AssetPostprocessor`, Addressables para clipes lazy, `ScriptableObject`s para cues e configurações, `UnityEngine.Pool.ObjectPool<T>` para sources, `AudioClip.loadState` para carga em segundo plano, `Awaitable`/`AwaitableCompletionSource` para aguardar um preload. Nosso código não calcula pan, spatial blend, volume por distância nem ranking de vozes por source (spec §3).
- **Nenhum pacote novo.** `Packages/manifest.json` permanece inalterado. O Addressables 4.2.0 já é usado (PLAN-0008/0012). A aleatoriedade usa `System.Random` (uma instância por centro, com seed para testes).
- **Configurações de áudio do projeto** (`ProjectSettings/AudioManager.asset`, lido em 2026-11-30): `m_RealVoiceCount: 32`, `m_VirtualVoiceCount: 512` (o padrão do motor), `Default Speaker Mode: 2` (estéreo), `Doppler Factor: 1`. As contagens de vozes são valores do dono (spec §6: 32 vozes reais, vozes virtuais no padrão do motor) e vivem somente ali (FR-6); o arquivo as contém (verificado, §6). Nenhum código deste plano lê, define ou verifica uma contagem de vozes; o culling do motor com essas contagens é verificado no play mode do editor (§6, V8, V9). O doppler permanece global; nossos sources definem `dopplerLevel = 0`.
- **Estado dos dados de trabalho (Glob, 2026-11-30).** `Assets/Audio/` contém apenas `BGM/` (SPEC-0016). O `.gitattributes` já roteia `*.wav` (e `*.mp3`) pelo LFS (`*.wav filter=lfs`, verificado, §6). Nenhum wav foi colocado ainda; o dono coloca à mão a árvore `data/wav` do cliente (spec §6). Todo teste `NeedsData` é ignorado com uma mensagem até que existam wavs.
- **Listener hoje.** `RoCameraRig.Create` (`Assets/Scripts/CameraRig/RoCameraRig.cs`, linha 20: `output.AddComponent<AudioListener>()`) e `RoCameraRig.prefab` (o componente `AudioListener` em `Main Camera`) colocam um listener na câmera de saída. O FR-7 (1) e a revisão do FR-12 da SPEC-0009 (2026-11-30: a câmera não carrega listener) removem ambos; a mudança de código é executada por uma tarefa deste plano (§7), com seu teste, e o centro de áudio é dono do único listener (D7).
- **Regra do importador da SPEC-0002.** O PLAN-0002 §3 e `RoArchitectureTests.NoTypeHooksIntoImport_OrRunsOnLoad` proíbem `AssetPostprocessor`/`[InitializeOnLoad]` em `Uninarok.RoImport.Core`, `Uninarok.RoImport.Editor` e `Assembly-CSharp-Editor`. O FR-1 pede explicitamente a importação própria da Unity com regras por pasta, então o postprocessor de áudio vive em seu próprio assembly de editor `Uninarok.Audio.Editor` (§3), fora dessa lista; a regra do RoImport permanece intocada (D3).
- **Arquivos RO somente pelo motor ou GRF** (regra do projeto): nenhum código ou teste faz parse de bytes de wav. A duração do clipe e o número de canais vêm da importação da Unity (`AudioClip.length`, `AudioImporter`); as fixtures de teste são wavs **escritos** por um helper de teste, nunca lidos por parse.
- **Unidades.** 1 célula GAT = 0,5 unidade do motor hoje (`MapData.CellSize`, `AuthoredSampler.GatCell = 0.5f`); as configurações de som mantêm seu próprio `CellSize` (FR-7 (4)), padrão 0,5, conferido com o mapa (V7).
- **Threads.** API da Unity somente na thread principal (§5). O motor decodifica clipes com `loadInBackground` em suas próprias threads; nós apenas consultamos `AudioClip.loadState` na thread principal.
- **Código somente de desenvolvimento** (FR-8): comandos e a lista de debug em `Uninarok.World.Dev` (`defineConstraints` em nível de assembly: `UNITY_EDITOR || DEVELOPMENT_BUILD`); membros somente-dev do assembly de runtime (`FillDebug`, o override espacial ao vivo) dentro de `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.
- **Problemas da spec:** nenhum em aberto. Para um clipe mono o spread não tem efeito (§6, verificado no editor), então FR-7, FR-8, FR-10 e FR-12 nomeiam o spatial blend do motor sobre a distância e este plano constrói uma curva de spatial blend (§4.8, D9).

## 2. Arquitetura

Satisfaz FR-1 a FR-12.

```mermaid
flowchart TB
  subgraph IMP["Editor (Uninarok.Audio.Editor)"]
    WAV["Assets/Audio/**.wav<br/>(dono coloca; BGM excluído)"] --> PP["SoundImportPostprocessor<br/>OnPreprocessAudio: configurações do FR-2<br/>OnPostprocessAudio: verificação de duração"]
    RULES["SoundImportRules.asset<br/>(limiar, qualidade)"] -. custom dependency .-> PP
    PP --> SYNC["SoundCueSync<br/>(cues, entradas do Addressables)"]
    SYNC --> CUE["SoundCue &lt;name&gt;.wav.asset<br/>(ao lado do wav; edições do dono mantidas)"]
    SYNC --> AA["Addressables: audio (wavs),<br/>audio-data (cues, catálogo, configurações, prefabs)"]
    CUE --> CB["SoundCatalogBuilder"] --> CAT["SoundCatalog.asset<br/>(chave → cue)"]
    REP["SoundImportReport<br/>Tools/Ragnarok/Audio/…"] -.-> WAV
    REP -.-> CAT
    MISS["Library/Uninarok/sound-missing-names.txt"] -.-> REP
  end

  subgraph RUN["Runtime (Uninarok.Audio)"]
    SET["SoundSettings.asset<br/>(categorias, volumes padrão, conjunto de preload,<br/>atraso, tamanho do on-demand, regra de prioridade,<br/>dados espaciais, prefabs)"] --> CEN
    CAT --> CEN["SoundCentre : ISoundCentre"]
    CEN --> CT["SoundCueTable<br/>(holds, tocando, estado de carga)"]
    CT --> OD["SoundOnDemandList<br/>(circular, padrão 32)"]
    CT --> LD["ISoundClipLoader<br/>AddressablesSoundClipLoader"]
    CEN --> BUF["buffer de requisições (dedupe por frame,<br/>somente fire and forget)"]
    CEN --> POOL["ObjectPool&lt;AudioSource&gt;<br/>prefab 3D, prefab de UI"]
    CEN --> MIXV["ISoundMixerLevels<br/>SetFloat(parâmetro exposto, dB)"]
    POOL -- "outputAudioMixerGroup" --> CMIX["Effects / Units / Ui .mixer"]
    MIXV --> CMIX
    MIXV --> MMIX["Master.mixer"]
    CMIX -- "saída do mixer roteada" --> MMIX
    SP["SoundSpatial.Build<br/>(curvas de rolloff + spatial blend,<br/>distância mín/máx)"] --> POOL
    SET --> SP
    LIS["AudioListener (próprio)<br/>pose de ISoundListenerSource"] --> CEN
    DRV["SoundCentreDriver<br/>LateUpdate ordem 960"] --> CEN
  end

  subgraph GLUE["Uninarok.Audio.World"]
    WSB["WorldSoundBinding<br/>posição própria no chão / foco da câmera, yaw;<br/>MapChanged(null) → EndMapScope"]
  end
  WSB --> LIS
  WSB --> CEN

  DEV["World.Dev (guarda dev)<br/>/sound, /volume, /soundrange, /soundfalloff,<br/>/soundblend, /soundpreload, /soundload, lista F8"] --> CEN
  FAKE["Uninarok.Audio.Testing<br/>FakeSoundCentre (testes de consumidores)"] -. implementa .-> IF["ISoundCentre / ISoundLookup"]
  CEN -. implementa .-> IF
```

**Fluxo de um wav colocado pelo dono** (`Assets/Audio/effect/ef_fire.wav`): a Unity o importa; `OnPreprocessAudio` aplica as configurações do FR-2 para o bucket guardado no `userData` do importador (primeira importação: o bucket longo); `OnPostprocessAudio` lê `clip.length` e, se o bucket estiver errado, registra a duração e enfileira uma reimportação (§4.3); `OnPostprocessAllAssets` enfileira o caminho para o `SoundCueSync`, que (em `EditorApplication.delayCall`, em lote) cria `ef_fire.wav.asset` se faltar, adiciona as entradas do Addressables se faltarem e reconstrói `SoundCatalog.asset` quando o conjunto de cues mudou.

**Fluxo de uma reprodução** (`centre.PlayOn(cue, unitTransform)` de um consumidor em `LateUpdate`, fire and forget): a requisição entra no buffer do frame (mesclada com uma requisição anterior do mesmo cue neste frame, FR-6 (b)); em `SoundCentreDriver.LateUpdate` (ordem 960, depois da câmera e das views de unidades) o centro posiciona o listener e descarrega o buffer: descarta se o volume dado for 0, se o volume master ou de categoria armazenado for 0, se o lugar estiver na distância silenciosa ou além dela, ou se o cue já toca suas cópias máximas; se os clipes do cue estiverem carregados (verificado nesta reprodução, D19) ele pega um source 3D do pool roteado para o grupo de mixer da categoria, define clipe, volume, pitch, prioridade e posição, e toca; se não, inicia a carga (o cue entra na lista on-demand, D10) e estaciona a requisição até o atraso de carga; depois move os sources seguidos para a posição no chão da unidade deles e devolve ao pool os one-shots terminados. O motor faz o pan (sua intensidade definida pela curva de spatial blend sobre a distância), a atenuação, a mixagem master e de categoria e o culling de vozes.

## 3. Assemblies e layout de arquivos

Satisfaz FR-1, FR-5, FR-7 (listener do rig de câmera), FR-8, FR-10, FR-11, FR-12.

| Assembly | Caminho | Referências | Conteúdo |
|---|---|---|---|
| `Uninarok.Audio` (novo, runtime, todas as plataformas, `autoReferenced: true`) | `Assets/Scripts/Audio/` | `Unity.Addressables`, `Unity.ResourceManager` (nada de World, Units, CameraRig, Effects ou qualquer assembly de editor; verificado por `AudioArchitectureTests`) | `Data/SoundCue.cs`, `Data/SoundCategory.cs`, `Data/SoundSettings.cs` (com `SoundSpatialData`, `SoundPriorityRule`, `CategoryVolume`, `FolderCategory`), `Data/SoundCatalog.cs`; `Catalog/SoundKey.cs` (`SoundKey`, `SoundKeyComparer`), `Catalog/ISoundLookup.cs`; `Centre/ISoundCentre.cs`, `SoundHandle.cs`, `PreloadHandle.cs`, `PreloadScope.cs`, `SoundCentre.cs`, `SoundCentreDriver.cs`, `SoundSystem.cs`, `SoundPriority.cs`, `SoundRequestBuffer.cs`, `SoundCueTable.cs`, `SoundOnDemandList.cs`, `SoundVoices.cs` (pools, vozes ativas); `Mixing/SoundMixerLevel.cs` (mapeamento 0..1 → dB), `Mixing/ISoundMixerLevels.cs`, `Mixing/AudioMixerLevels.cs` (adaptador de `AudioMixer.SetFloat`); `ISoundClipLoader.cs`, `AddressablesSoundClipLoader.cs`, `ISoundClock.cs`, `ISoundListenerSource.cs`, `SoundListenerRule.cs`, `SoundCounters.cs`, `SoundDebugInfo.cs` (guarda dev); `Spatial/SoundSpatial.cs`, `Spatial/SoundSpatialCurves.cs`, `Spatial/SoundSourceConfig.cs`; `AssemblyInfo.cs` (`InternalsVisibleTo`: `Uninarok.Audio.Tests`, `Uninarok.Audio.PlayTests`, `Uninarok.Audio.Testing`, `Uninarok.Audio.Editor`, `Uninarok.World.Dev`) |
| `Uninarok.Audio.Editor` (novo, `includePlatforms: [Editor]`) | `Assets/Scripts/Audio/Editor/` | `Uninarok.Audio`, `Unity.Addressables`, `Unity.Addressables.Editor`, `Unity.ResourceManager` (nenhum assembly RoImport, nenhuma DLL do GRF) | `SoundImportRules.cs` (ScriptableObject + `Choose` puro), `SoundImportPostprocessor.cs`, `SoundCuePlan.cs` (puro: quais cues criar, manter, reportar), `SoundCueSync.cs`, `SoundCatalogBuilder.cs`, `SoundCatalogEditor.cs` (acesso ao catálogo em tempo de editor), `SoundAddressables.cs` (`Ensure`, idempotente), `SoundMissingNames.cs` (o armazenamento em Library, hook `[InitializeOnLoadMethod]`), `SoundImportReport.cs`, `SoundMenu.cs`, `SoundSettingsEditor.cs` (inspetor: mensagem de validação e pré-visualização da curva construída) |
| `Uninarok.Audio.Testing` (novo, `includePlatforms: [Editor]`, `defineConstraints: [UNITY_INCLUDE_TESTS]`) | `Assets/Scripts/Audio/Testing/` | `Uninarok.Audio`, `Unity.Addressables`, `Unity.ResourceManager` (o loader falso e o kit de testes usam tipos do Addressables) | `FakeSoundCentre.cs`, `SoundCall.cs`, `FakeSoundClipLoader.cs`, `FakeSoundMixerLevels.cs`, `ManualSoundClock.cs`, `WavFixture.cs` (escreve wavs PCM sintéticos para testes de importação; nunca lê) |
| `Uninarok.Audio.World` (novo, runtime) | `Assets/Scripts/Audio/World/` | `Uninarok.Audio`, `Uninarok.World`, `Uninarok.World.View`, `Uninarok.CameraRig`, `Uninarok.Units`, `Uninarok.Map` | `WorldSoundBinding.cs` (fonte do listener e hook de troca de mapa, anexado em `AfterSceneLoad` como o `WorldDevTools`) |
| `Uninarok.World.Dev` (alterado, guarda dev) | `Assets/Scripts/World/Dev/` | + `Uninarok.Audio` | `SoundDevCommands.cs`, `SoundCommand.cs` (parse), `SoundDebugView.cs` (F8), `SoundLoadDriver.cs` (carga sintética do FR-9); `WorldDevTools.Attach` os adiciona |
| `Uninarok.CameraRig` (alterado; revisão do FR-12 da SPEC-0009, executada aqui) | `Assets/Scripts/CameraRig/RoCameraRig.cs`, `RoCameraRig.prefab` | — | linha 20 `output.AddComponent<AudioListener>()` removida e o componente `AudioListener` do prefab apagado (D7); teste `RoCameraRigListenerTests` em `Assets/Tests/EditMode/CameraRig/` |
| Testes | `Assets/Tests/EditMode/Audio/` (novo `Uninarok.Audio.Tests`: Editor, `UNITY_INCLUDE_TESTS`; refs Audio, Audio.Editor, Audio.Testing, Addressables, Addressables.Editor, ResourceManager); `Assets/Tests/PlayMode/Audio/` (novo `Uninarok.Audio.PlayTests`: `UNITY_INCLUDE_TESTS`, `UNITY_EDITOR`; refs Audio, Audio.Testing, Addressables, ResourceManager, Addressables.Editor); `Uninarok.World.Tests` e `Uninarok.World.PlayTests` ganham `Uninarok.Audio`, `Uninarok.Audio.Testing` | — | §6 |

Assets de dados:

| Asset | Caminho | Tipo | Addressables |
|---|---|---|---|
| Configurações de som | `Assets/Settings/Audio/SoundSettings.asset` | feito à mão | `audio-data` (entrada de pasta `Assets/Settings/Audio`) |
| Categorias | `Assets/Settings/Audio/Categories/Effects.asset`, `Units.asset`, `Ui.asset` | `SoundCategory` feito à mão | mesma entrada de pasta |
| Prefabs de source | `Assets/Settings/Audio/Prefabs/SoundSource3D.prefab`, `SoundSourceUi.prefab` | feito à mão | mesma entrada de pasta |
| Mixers | `Assets/Settings/Audio/Mixers/Master.mixer` (exposto `MasterVolume`), `Effects.mixer`, `Units.mixer`, `Ui.mixer` (expostos `EffectsVolume`, `UnitsVolume`, `UiVolume` no grupo Master deles; a saída de cada mixer roteada para o grupo Master do `Master.mixer`) | feito à mão (D2) | mesma entrada de pasta |
| Catálogo | `Assets/Data/Audio/SoundCatalog.asset` | gerado pelo `SoundCatalogBuilder` (nunca editado à mão) | `audio-data` (entrada de pasta `Assets/Data/Audio`) |
| Cues de som | `Assets/Audio/<subpasta>/<name>.wav.asset`, ao lado do wav (extensão mantida, como o `firewall.str.asset` do PLAN-0012) | gerado uma vez, depois editado pelo dono | `audio-data`, uma entrada por cue, endereço = caminho do projeto |
| Wavs | `Assets/Audio/**.wav` exceto `Assets/Audio/BGM/**` | colocado pelo dono | `audio`, uma entrada por wav, endereço = caminho do projeto |
| Regras de importação | `Assets/Editor/Audio/SoundImportRules.asset` | feito à mão, somente editor | nenhum |
| Nomes ausentes | `Library/Uninarok/sound-missing-names.txt` | escrito pelo editor, não commitado | nenhum |

Grupos do Addressables (D4): `audio` (wavs; `BundledAssetGroupSchema` com `BundleMode = PackSeparately`, caminhos de build e carga locais, incluído no build) e `audio-data` (cues, catálogo, configurações, categorias, prefabs; `PackTogether`, local). Nenhum está sob `Assets/Audio/BGM`.

## 4. Contratos dos componentes

### 4.1 Dados: `SoundCue`, `SoundCategory`, `SoundSettings`

Satisfaz FR-4, FR-5, FR-6, FR-7, FR-11, FR-12.

```csharp
namespace Uninarok.Audio
{
    [CreateAssetMenu(menuName = "Uninarok/Audio/Sound Cue")]
    public sealed class SoundCue : ScriptableObject
    {
        public AssetReferenceT<AudioClip>[] Clips;   // lazy: carregar o cue não carrega nenhum clipe (FR-11)
        [Range(0f, 1f)] public float BaseVolume = 1f;
        [Range(0f, 0.5f)] public float PitchVariation;            // ± fração; 0.05 → pitch em [0.95, 1.05]
        public SoundCategory Category;                            // gerado: por regra de pasta (FR-11, FR-12)
        [Range(0, 256)] public int Priority = 128;                // escala do motor, 0 mais importante; 128 = padrão do motor
        [Min(1)] public int MaxCopies = 4;
    }

    [CreateAssetMenu(menuName = "Uninarok/Audio/Sound Category")]
    public sealed class SoundCategory : ScriptableObject
    {
        public string Id;                                         // "effects", "units", "ui"; /volume compara com Id, sem diferenciar maiúsculas
        public AudioMixerGroup Output;                            // o grupo Master do mixer da categoria; todo source da categoria é roteado para cá (FR-5)
        public string VolumeParameter;                            // parâmetro exposto de Output.audioMixer: "EffectsVolume", "UnitsVolume", "UiVolume"
    }

    [CreateAssetMenu(menuName = "Uninarok/Audio/Sound Settings")]
    public sealed class SoundSettings : ScriptableObject
    {
        public SoundCatalog Catalog;                              // referência direta (ambos em audio-data)
        public AudioMixer MasterMixer;                            // Master.mixer; os mixers de categoria roteiam para o grupo Master dele (D2)
        public string MasterVolumeParameter = "MasterVolume";
        [Range(0f, 1f)] public float MasterVolume = 1f;           // volume master padrão (FR-12)
        public CategoryVolume[] Categories;                       // volumes de categoria padrão { Effects 1, Units 1, Ui 1 } (FR-5, FR-12)
        public FolderCategory[] FolderRule;                       // { "effect" → Effects } (FR-11)
        public SoundCategory DefaultCategory;                     // Units
        public SoundCue[] AlwaysPreload;                          // padrão: os cues de UI que o dono lista (FR-4 (4))
        public float LoadingDelayMs = 100f;                       // FR-4 (3)
        [Min(1)] public int OnDemandCapacity = 32;                // FR-4 (6): tamanho da lista on-demand circular
        public SoundPriorityRule Priority = SoundPriorityRule.Default;
        public SoundSpatialData Spatial = SoundSpatialData.Default;
        // Ligações com o motor (não são regras): prefabs de source e tamanhos de aquecimento do pool.
        public AudioSource Source3D, SourceUi;
        public int Warm3D = 64, WarmUi = 8;
        public event Action Changed;                               // disparado por OnValidate (editor); o centro reconstrói
    }

    [Serializable] public struct CategoryVolume { public SoundCategory Category; [Range(0f, 1f)] public float Volume; }
    [Serializable] public struct FolderCategory { public string Folder; public SoundCategory Category; }   // primeira subpasta sob Assets/Audio, sem diferenciar maiúsculas

    [Serializable] public struct SoundPriorityRule
    {
        public int UiPriority;            // 0: o topo do motor
        public int OwnCharacterBoost;     // 64 passos mais importante
        public int MostImportantNonUi;    // 1: limite para que somente a UI alcance o topo
        public static SoundPriorityRule Default => new SoundPriorityRule { UiPriority = 0, OwnCharacterBoost = 64, MostImportantNonUi = 1 };
    }

    [Serializable] public struct SoundSpatialData
    {
        public float BothEarsRadiusCells;     // 5
        public float FullPanCells;            // 16 (faixa do dono 15..17)
        public float SilentCells;             // 20
        public AnimationCurve FallOff;        // normalizada: x 0 = raio, 1 = silêncio; y volume 1 → 0
        public AnimationCurve BlendShape;     // normalizada: x 0 = raio, 1 = pan total; y spatial blend 0 (2D, ambos os ouvidos) → 1 (totalmente 3D, um ouvido ao lado)
        public float CellSize;                // 0,5 unidade do motor por célula
        public static SoundSpatialData Default { get; }   // os valores acima; FallOff e BlendShape lineares
    }
}
```

- Todo padrão acima é o padrão da spec. Não há campo de spread: o spread permanece 0 no prefab 3D (não tem efeito num clipe mono, §6 "Verificado no editor"; D9). Os prefabs de source são ligação com o motor; não carregam nenhuma regra nova.
- `SoundSettings` é carregado uma vez no boot (§4.6); `Changed` existe para que uma edição em play mode no editor reconstrua as curvas espaciais e os volumes (FR-12 "sem mudança de código"). Nos players o asset nunca muda.
- Os volumes de categoria, o volume master e o conjunto de preload sempre ativo são **valores iniciais**: o runtime guarda suas próprias cópias (`SetMasterVolume`, `SetCategoryVolume`, preloads da sessão), então código e ferramentas de dev nunca escrevem no asset (spec §3: sem salvar entre sessões). As cópias armazenadas são o que o FR-6 (d) verifica; os mixers só são escritos, nunca relidos (§4.7).
- Uma categoria sem `Output` (um asset que um consumidor adiciona e ainda não ligou) é roteada para o grupo Master do mixer master (assim o master ainda se aplica; seu próprio volume é então apenas o nosso valor armazenado, usado pelo FR-6 (d)) e registra um aviso por categoria por sessão; `SoundMixerRoutingTests` mantêm as três categorias entregues ligadas.

### 4.2 Catálogo: `SoundKey`, `SoundCatalog`, `ISoundLookup`

Satisfaz FR-3, FR-10.

```csharp
public interface ISoundLookup { bool TryResolve(string name, out SoundCue cue); }

public static class SoundKey
{
    public static bool TryFromAssetPath(string assetPath, out string key);   // "Assets/Audio/Effect/EF_Fire.wav.asset" → "effect/ef_fire"; false para BGM ou fora da raiz
    public static readonly SoundKeyComparer Comparer;                          // IEqualityComparer<string>, sem alocação
}

public sealed class SoundCatalog : ScriptableObject, ISoundLookup
{
    public string[] Keys;           // canônicas, ordenadas ordinalmente
    public SoundCue[] Cues;         // paralelo, referências diretas
    public bool TryResolve(string name, out SoundCue cue);
    public static event Action<string> MissingNameRecorded;   // primeira falta de um nome nesta sessão
    internal int MissingCount { get; }
}
```

- **Forma canônica**, aplicada na hora pelo `SoundKeyComparer` (nenhuma string é construída): caracteres lidos com `'\'` → `'/'`, `char.ToLowerInvariant`, separadores iniciais ignorados, um `.wav` final (qualquer caixa) ignorado. `Equals` percorre as duas strings na forma canônica; `GetHashCode` é FNV-1a sobre os caracteres canônicos. Assim `poring_attack.wav`, `PORING_ATTACK`, `\poring_attack.WAV` e `effect\ef_fire.wav` vs `Effect/EF_FIRE` caem numa só entrada. Nomes coreanos são comparados como unidades de código UTF-16 conforme os dados do cliente os decodificam (decodificação da SPEC-0002; NFC, R5).
- `TryResolve` constrói um `Dictionary<string, int>(SoundKey.Comparer)` no primeiro uso (`OnEnable`, alocação uma vez), depois `TryGetValue` não aloca nada (teste de 1.000 consultas, FR-3).
- **Nome desconhecido:** retorna false, `cue = null`; na primeira vez que um nome falha numa sessão (um `HashSet<string>` com o mesmo comparer; alocação somente nessa primeira falha) registra um `Debug.LogWarning("[Audio] no sound for '<name>'")` e dispara `MissingNameRecorded`. No editor (edit e play mode) o `SoundMissingNames` escuta (`[InitializeOnLoadMethod]`) e acrescenta o nome, uma vez, a `Library/Uninarok/sound-missing-names.txt`; o relatório do FR-1 lista esse arquivo (D11).
- **Tempo de importação no editor** (FR-3): `SoundCatalogEditor.Load()` retorna o asset do catálogo por `AssetDatabase.LoadAssetAtPath` (sem cena, sem play mode); se o `SoundCueSync` tiver uma reconstrução pendente, ele a executa primeiro, de modo que um importador consumidor chamado logo depois de wavs adicionados os enxergue. O cue que retorna é uma referência de asset que um consumidor pode serializar; permanece válida após um domain reload (teste).
- **Runtime:** o catálogo vem com `SoundSettings.Catalog`; os consumidores usam `SoundSystem.Centre` (um `ISoundLookup`) quando seus dados carregam ou um pacote chega, nunca a cada reprodução.
- O código que escrevemos (UI, dev tools exceto texto digitado) guarda referências `SoundCue`, nunca nomes.

### 4.3 Importação: `SoundImportRules`, `SoundImportPostprocessor`

Satisfaz FR-1, FR-2.

```csharp
public enum SoundBucket : byte { Short, Long }
public sealed class SoundImportRules : ScriptableObject
{
    public float ShortUnderSeconds = 1f;           // limiar do FR-2
    [Range(0f, 1f)] public float LongQuality = 0.7f;
    public SoundBucket Choose(float lengthSeconds);              // puro: < limiar → Short
    public void Apply(AudioImporter importer, SoundBucket bucket);   // escreve as configurações abaixo (preloadAudioData pelas sample settings, nunca o obsoleto AudioImporter.preloadAudioData)
    public Hash128 RulesHash { get; }                             // registrado como custom dependency "Uninarok/SoundImportRules"
    public static SoundImportRules Load();                        // o único asset em Assets/Editor/Audio/; padrões se ausente (um aviso)
}
sealed class SoundImportPostprocessor : AssetPostprocessor
{
    public override uint GetVersion();   // incrementada quando Apply muda
    void OnPreprocessAudio();
    void OnPostprocessAudio(AudioClip clip);
    static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom);
}
```

- **Escopo:** caminhos sob `Assets/Audio/` terminando em `.wav` (sem diferenciar maiúsculas), excluindo `Assets/Audio/BGM/` (FR-1); todo o resto é ignorado pelo postprocessor.
- **Configurações (FR-2)** escritas em `OnPreprocessAudio` em **toda** importação (assim uma mudança manual é desfeita na próxima importação, FR-1): `forceToMono = true`; `loadInBackground = true`; sample settings padrão `sampleRateSetting = PreserveSampleRate` (nunca elevada) e `preloadAudioData = true` (um campo por plataforma de `AudioImporterSampleSettings`, escrito em `defaultSampleSettings`; `AudioImporter.preloadAudioData` é obsoleto e nunca usado), de modo que o motor começa a carregar os dados do clipe por conta própria quando o carregamento do Addressables termina (medido, §6 V18: na conclusão do handle um clipe PCM está `Loaded`, um clipe Vorbis `Loading`; o loader ainda consulta `loadState`, §4.5); Short → `loadType = DecompressOnLoad`, `compressionFormat = PCM`; Long → `loadType = CompressedInMemory`, `compressionFormat = Vorbis`, `quality = LongQuality`; nunca `Streaming`. Sem overrides por plataforma (os encontrados são limpos). `context.DependsOnCustomDependency("Uninarok/SoundImportRules")`, de modo que mudar o limiar (o inspetor das regras registra novamente o hash com `AssetDatabase.RegisterCustomDependency` ao salvar) reimporta todos os wavs sozinho.
- **A duração só é conhecida após a importação.** O bucket usado no preprocess vem do `userData` do importador (`len=<segundos>`); sem ele (primeira importação) usa-se o bucket Long. A verificação de duração roda em `OnPostprocessAllAssets` (como construído: a importação de áudio roda em um processo separado, então o estado enfileirado por `OnPostprocessAudio` nunca chega ao domínio principal): para cada wav importado lê a duração do `AudioClip`, compara `Choose(length)` com o bucket recém-aplicado e, se diferirem, escreve `len=` no `userData` e enfileira o caminho, que é reimportado uma vez (`AssetDatabase.ImportAsset`, dentro de `StartAssetEditing`/`StopAssetEditing` em `delayCall`). Uma reimportação cujo bucket já confere não enfileira nada, então o ciclo termina em no máximo duas importações por wav (D5). O V13 verifica que as mudanças do preprocess persistem no `.meta`.
- **Fontes estéreo** (FR-2): `forceToMono` faz o motor misturá-las para mono na importação; nada lê ou reporta o número de canais da fonte, e nenhum byte de wav é lido.
- **Ilegível ou não suportado** (FR-1): um `.wav` cujo `AudioClip` falha ao carregar após a importação, ou tem duração 0, é listado uma vez como ilegível (o log de importação do próprio motor permanece como está); qualquer outro tipo de arquivo sob `Assets/Audio/` (não `.meta`, não um `.asset` de cue, não sob BGM) é listado uma vez como não suportado. Nenhum dos dois interrompe o restante.

### 4.4 Cues, entradas do Addressables e o catálogo: `SoundCuePlan`, `SoundCueSync`, `SoundAddressables`, `SoundCatalogBuilder`

Satisfaz FR-1, FR-3, FR-11, FR-12.

```csharp
public readonly struct SoundCuePlanResult { public IReadOnlyList<string> Make, Keep, Orphans; }   // caminhos de wav para os quais criar um cue; cues mantidos; cues cujo wav sumiu
public static class SoundCuePlan { public static SoundCuePlanResult Decide(IEnumerable<string> wavPaths, IEnumerable<string> cuePaths); }   // puro, ordem ordinal
public static class SoundCueSync
{
    public static SoundSyncResult Run(IEnumerable<string> wavPaths = null);   // null = todo wav sob Assets/Audio (não BGM)
    internal static void Queue(string path);                                  // do postprocessor; descarregado em delayCall
    internal static bool RebuildPending { get; }
}
public static class SoundAddressables
{
    public const string ClipGroup = "audio", DataGroup = "audio-data";
    public static int Ensure(AddressableAssetSettings settings, IEnumerable<string> wavPaths, IEnumerable<string> cuePaths);   // somente grupos/entradas ausentes; retorna as mudanças (0 numa segunda execução)
}
public static class SoundCatalogBuilder
{
    public static SoundCatalogBuildResult Build(IEnumerable<(string cuePath, SoundCue cue)> cues);   // puro: chaves, ordenadas, duplicatas (o primeiro caminho ordinal vence, os outros reportados)
    public static bool Write(SoundCatalogBuildResult result);                                         // reescreve SoundCatalog.asset somente quando chaves ou cues mudaram
}
```

- **Caminho do cue** = caminho do wav + `.asset` (`Assets/Audio/effect/ef_fire.wav.asset`). Um cue novo: `Clips = { AssetReferenceT<AudioClip>(GUID do wav) }`, `BaseVolume 1`, `PitchVariation 0`, `Category` de `SoundSettings.FolderRule` pela primeira subpasta sob `Assets/Audio` (`effect` → Effects, um wav na raiz ou qualquer outra pasta → `DefaultCategory` Units), `Priority 128`, `MaxCopies 4`.
- **Edições do dono mantidas** (FR-1, FR-11): `SoundCueSync` cria somente cues que não existem; nunca escreve num cue existente. Um cue apagado pelo dono é recriado com os padrões na próxima sincronização (a lista `deleted` do `OnPostprocessAllAssets` enfileira seu wav, e `Sync Sounds` verifica todos). Um cue cujo wav sumiu é mantido e reportado ("cues sem wav"), nunca apagado.
- **Entradas:** cada wav recebe uma entrada em `audio`, cada cue uma entrada em `audio-data` (endereço = caminho do projeto), somente quando faltam; os grupos são criados com `BundledAssetGroupSchema` + `ContentUpdateGroupSchema` como o `RoCatalogAddressables.Ensure`, depois `audio` é definido como `PackSeparately` (D4). As entradas de pasta `Assets/Settings/Audio` e `Assets/Data/Audio` vão para `audio-data`.
- **Catálogo** reconstruído (em `delayCall`, coalescido) sempre que cues foram criados, apagados ou movidos: chaves de `SoundKey.TryFromAssetPath(cuePath)` (o caminho do cue representa o do seu wav, menos `.wav.asset`), ordenadas; uma chave duplicada (dois arquivos que diferem só por caixa ou barra) mantém o primeiro caminho ordinal e é listada no relatório. O BGM nunca aparece (FR-1).

### 4.5 Carga e preload: `ISoundClipLoader`, `AddressablesSoundClipLoader`, `SoundCueTable`, `PreloadHandle`

Satisfaz FR-4, FR-11.

```csharp
public enum SoundLoadState : byte { Unloaded, Loading, Ready, Failed }
public interface ISoundClipLoader
{
    void Load(SoundCue cue);                     // inicia todos os clipes do cue; nunca bloqueia
    SoundLoadState State(SoundCue cue);          // consultado; sem alocação; Ready somente enquanto todo clipe ainda estiver carregado (D19)
    AudioClip Clip(SoundCue cue, int index);     // válido quando Ready
    void Unload(SoundCue cue);
}
internal sealed class SoundOnDemandList          // FR-4 (6): anel fixo de linhas de cue, sem alocação após a construção
{
    public SoundOnDemandList(int capacity);      // SoundSettings.OnDemandCapacity
    public int Count { get; }  public int Capacity { get; }
    public bool Contains(int row);
    public bool Add(int row, out int evicted);   // cheia → remove a mais antiga (retornada), depois adiciona; false se já presente
    public bool Remove(int row);                 // um cue pré-carregado depois sai da lista
    public void Clear(List<int> evictedInto);    // EndMapScope
}
public interface ISoundClock { double NowSeconds { get; } }   // jogo: Time.unscaledTimeAsDouble

public enum PreloadScope : byte { Map, Session }
public readonly struct PreloadHandle : IEquatable<PreloadHandle> { internal readonly int Slot, Generation; public bool IsValid => Generation != 0; }
```

- **`AddressablesSoundClipLoader`**: **exatamente um handle por clipe de um cue, de propriedade do loader**: por cue um `AsyncOperationHandle<AudioClip>[]` de `Addressables.LoadAssetAsync<AudioClip>(cue.Clips[i].RuntimeKey)` (não `AssetReference.LoadAssetAsync`, que recusa uma segunda carga numa mesma referência), criado uma vez por `Load` e liberado uma vez por `Unload`. Os requisitantes nunca obtêm nem liberam handles do Addressables: a contagem de referências é nossa (`SoundCueTable`: holds, entrada on-demand, vozes tocando), e a tabela chama `Load` no primeiro motivo para o cue estar carregado e `Unload` quando sua contagem chega a 0, nunca por requisitante (D19; verificado, §6: duas cargas de uma mesma chave dão dois handles sobre uma operação, e liberar um enquanto o outro está vivo deixa **ambos** `IsValid()`, então handles por requisitante não distinguiriam um cue liberado de um mantido). `Load` num cue que o loader já mantém não faz nada. `Unload` chama `Addressables.Release` uma vez por handle guardado (somente se `IsValid()`) e depois limpa os handles guardados (`default`), de modo que o estado do próprio loader, e não o handle, diz "liberado"; com `PackSeparately` o bundle do wav e a memória do clipe vão junto (D4). Um `Load` posterior cria novos handles (os antigos permanecem inválidos, verificado). **Todo acesso** a `Status`, `IsDone` ou `Result` de um handle é protegido antes por `IsValid()`: num handle inválido eles lançam exceção (verificado, §6). `State` = `Ready` quando todo handle está `IsValid()`, `IsDone` com `Succeeded`, seu `Result` não é um objeto destruído (Unity `!= null`) **e** `clip.loadState == AudioDataLoadState.Loaded` (`loadInBackground` decodifica fora da thread principal, V14). O loader nunca presume `Loaded` na conclusão do handle: consulta `clip.loadState` a cada chamada de `State`, `Loading` → reporta `Loading` (não pronto), `Loaded` → conta como pronto (medido, §6 V18: com `preloadAudioData = true` um clipe PCM está `Loaded` na conclusão do handle, um clipe Vorbis `Loading` por até cerca de 0,02 s); um clipe bem-sucedido cujo `loadState` é `Unloaded` (o que um clipe importado com `preloadAudioData = false` mostra, V18) recebe uma chamada `clip.LoadAudioData()` do loader (uma vez por carga; mantida apenas como rede de segurança para o preload do próprio motor, não um segundo caminho de carga; medido: retorna true e o clipe fica `Loaded` após cerca de 0,29 s para PCM na primeira carga, 0,03 s para Vorbis) e reporta `Loading`; `Failed` se algum handle falhou ou o estado de um clipe é `Failed` (um aviso por cue por sessão); `Unloaded` se o loader não mantém handles para o cue, um handle deixou de ser válido ou seu clipe foi destruído (D19, V15). A verificação do handle mais a do clipe destruído cobre ambos os scripts de play mode: em "Use Asset Database" o objeto do clipe sobrevive a uma liberação completa (verificado), num build empacotado a descarga do bundle o destrói (não medido; a verificação `== null` cobre).
- **`SoundCueTable`** (uma linha por cue visto; `Dictionary<SoundCue, int>` para um array de linhas que só cresce no aquecimento): `Holds` (requisições de preload), `OnDemand` (na lista on-demand), `Playing` (todas as vozes ativas), `Copies` (vozes fire-and-forget ativas, FR-6 (c)), `Always` (no conjunto da sessão), `State`. Um cue carrega quando ganha seu primeiro hold ou entra na lista on-demand, e descarrega quando `Holds == 0 && !OnDemand && Playing == 0` (FR-4 (1)); um cue ainda tocando descarrega quando sua última voz termina.
- **Preload** (`ISoundCentre.Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope = Map)`): pega um slot do pool, copia os cues para a própria `List<int>` de linhas do slot (a capacidade cresce no aquecimento), adiciona um hold por cue distinto e conta `Remaining` = cues não `Ready`. A cada frame o centro avança as linhas `Loading`; quando uma linha vira `Ready` ele decrementa o `Remaining` dos slots que a aguardam (cada linha mantém uma pequena lista de espera). `IsDone(h)` lê `Remaining == 0` (sem alocação). `WaitAsync(h)` retorna um `Awaitable` de um `AwaitableCompletionSource` criado nessa chamada e completado quando pronto (alocação apenas na requisição). `Release(h)` remove os holds e invalida o handle; liberar duas vezes é ignorado. Liberar é tarefa do requisitante (FR-4 (1)): o centro nunca libera uma requisição por conta própria, exceto em `EndMapScope` para requisições `Map`; um consumidor cujo conteúdo some no meio do mapa (uma unidade invocada que morre) libera o próprio handle, e os cues que ele mantinha e que nada mais mantém descarregam (quando sua última voz termina).
- **Escopos** (FR-4 (2), (4), (5)): uma requisição `Map` pertence ao escopo de mapa atual; requisições `Session` (o conjunto always-preload das configurações no boot, e um conjunto residente de um consumidor como os cues de acerto da SPEC-0017) vivem até o centro ser descartado. `EndMapScope()` libera todo slot `Map`, esvazia a lista on-demand, para os loops com handle (FR-5) e assim descarrega todo cue fora do conjunto da sessão que não esteja tocando; one-shots ainda tocando mantêm seu cue até terminarem.
- **Reprodução sem preload** (FR-4 (3), (6); D10): uma reprodução de um cue que nenhum preload mantém e que não está `Ready` coloca o cue na lista on-demand (se ainda não estiver) e inicia sua carga; a requisição é estacionada com um prazo `now + LoadingDelayMs`. A cada frame uma requisição estacionada toca quando seu cue vira `Ready` antes do prazo; passado o prazo (ou em `Failed`) é descartada e `Counters.DroppedLoads` sobe. Nada espera de forma síncrona por um loader. Um cue mantido por um preload mas ainda não `Ready` é estacionado do mesmo modo sem entrar na lista. Uma requisição estacionada é consultada com o `State(cue)` somente leitura da tabela (D22); quando é retomada, o limite de cópias é verificado de novo e requisições estacionadas de um mesmo cue retomadas num frame iniciam uma voz (D23); `EndMapScope` descarta as requisições estacionadas cujo cue ele descarregou.
- **Lista on-demand** (FR-4 (6), D10): `SoundOnDemandList`, um anel de `OnDemandCapacity` linhas. Adicionar a uma lista cheia remove primeiro a entrada mais antiga: seu flag `OnDemand` é limpo e ela descarrega agora, ou quando sua última voz termina se um one-shot ainda a toca (um cue removido ainda carregando para uma requisição estacionada descarrega e essa requisição é descartada, `DroppedLoads`). A ordem é por entrada (primeiro a entrar, primeiro a sair); tocar um cue já na lista não o move. Um cue na lista que depois recebe uma requisição de preload sai da lista (a requisição agora o possui), então um cue pré-carregado nunca está nela; cues do conjunto always-preload nunca entram nela. `EndMapScope` a limpa.
- **Validade em toda reprodução** (FR-4 (6), D19): antes de uma voz iniciar, o flush pergunta `loader.State(cue)`; uma linha que a tabela acredita `Ready` e cujo loader reporta `Unloaded` (handles liberados e limpos, um handle inválido, clipe destruído) é redefinida para `Unloaded` e passa pelo caminho sem preload acima (carregada de novo: contagem de cargas 2), de modo que uma requisição nunca toca a partir de um clipe liberado.
- **Clipes nunca são carregados ao carregar um cue** (FR-11): o cue guarda apenas `AssetReferenceT`s; o V12 verifica que o bundle `audio-data` não tem dependência de bundles `audio` (regra de análise "Check Bundle Dupe Dependencies" do Addressables mais o relatório de build layout).

### 4.6 Centro: `ISoundCentre`, `SoundCentre`, `SoundSystem`, `SoundCentreDriver`

Satisfaz FR-4, FR-5, FR-6, FR-9, FR-10, FR-11, FR-12.

```csharp
public readonly struct SoundHandle : IEquatable<SoundHandle> { internal readonly int Slot, Generation; public bool IsValid => Generation != 0; }

public interface ISoundCentre : ISoundLookup
{
    // Fire and forget (FR-5): one-shots, sem handle; mesclados por frame e limitados pelas cópias do cue (FR-6 (b), (c)).
    void PlayAt(SoundCue cue, Vector3 position, SoundCategory category = null, float volume = 1f);
    void PlayOn(SoundCue cue, Transform unit, SoundCategory category = null, float volume = 1f);
    void PlayUi(SoundCue cue, SoundCategory category = null, float volume = 1f);
    // Com handle (FR-5): loops ou sons que o chamador deve parar; nunca mesclados, não contados nas cópias do cue. Nenhum consumidor hoje.
    SoundHandle StartAt(SoundCue cue, Vector3 position, bool loop, SoundCategory category = null, float volume = 1f);
    SoundHandle StartOn(SoundCue cue, Transform unit, bool loop, SoundCategory category = null, float volume = 1f);
    SoundHandle StartUi(SoundCue cue, bool loop, SoundCategory category = null, float volume = 1f);
    void Stop(SoundHandle handle);
    bool IsPlaying(SoundHandle handle);
    PreloadHandle Preload(IReadOnlyList<SoundCue> cues, PreloadScope scope = PreloadScope.Map);
    bool IsDone(PreloadHandle handle);
    Awaitable WaitAsync(PreloadHandle handle);
    void Release(PreloadHandle handle);
}

public sealed class SoundCentre : ISoundCentre, IDisposable
{
    public SoundCentre(SoundSettings settings, ISoundClipLoader loader, ISoundMixerLevels mixers, ISoundClock clock, Transform root, int randomSeed = 0);
    public ISoundListenerSource Listener { get; set; }        // null: listener na origem, yaw 0
    public float MasterVolume { get; }  public void SetMasterVolume(float v);              // armazenado, limitado a 0..1, escrito no mixer master
    public float VolumeOf(SoundCategory c); public void SetCategoryVolume(SoundCategory c, float v);   // armazenado, escrito somente no mixer dessa categoria
    public AudioMixerGroup MasterGroup { get; }               // grupo Master do Master.mixer; a SPEC-0016 pode rotear a música para cá
    public event Action VolumesChanged;
    public void EndMapScope();
    public void Tick();                                       // o driver o chama uma vez por frame
    public SoundCounters Counters { get; }                    // DroppedLoads, DroppedCopies, DroppedSilent, DroppedZeroVolume, DroppedMuted, LoadFailures
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public void FillDebug(List<SoundDebugInfo> into);
    public bool SetSpatialOverride(in SoundSpatialData data); // somente na sessão; validado; os dados espaciais inteiros em vigor: distâncias, FallOff, BlendShape, CellSize (FR-8)
    public SoundSpatialData SpatialInForce { get; }           // o override se definido, senão os dados (validados) das configurações; os comandos dev editam uma cópia dele
    public void ClearSpatialOverride();
#endif
}

[AutoStaticsCleanup] public static class SoundSystem
{
    public static ISoundCentre Centre { get; }                // nunca null: um centro vazio até o boot terminar
    internal static SoundCentre Game { get; }
}
```

- **Boot** (`SoundSystem`, `[RuntimeInitializeOnLoadMethod(BeforeSceneLoad)]`): cria a raiz oculta `DontDestroyOnLoad` `[Uninarok Audio]` com `SoundCentreDriver` (`[DefaultExecutionOrder(960)]`, depois de `WorldBootstrap` 10, `RoCamera` 50, `CinemachineBrain` 100, `UnitSystemDriver` 900, `EffectSystemDriver` 950) e o filho listener (`AudioListener`, §4.8). Carrega `SoundSettings` pelo seu endereço com `Addressables.LoadAssetAsync(...).WaitForCompletion()` (um pequeno bundle local, antes da primeira cena; D8), constrói o centro (com `AudioMixerLevels` sobre `MasterMixer` e os mixers das categorias), escreve os volumes master e de categoria padrão nos mixers em seu primeiro `Tick` (em tempo de execução, uma vez que os mixers estejam carregados: `SetFloat` retorna false em edit mode, verificado no editor, §6; nunca a partir de `Awake` ou de um passo de editor, e nada escreve os volumes nos assets de mixer) e emite o preload `Session` de `AlwaysPreload` (assíncrono). Um asset de configurações ausente registra um aviso e deixa um centro vazio (não resolve nada, não toca nada, não registra erro). Assim um cue de UI toca na tela de título sem mapa (FR-5).
- **Requisição fire-and-forget** (`PlayAt`/`PlayOn`/`PlayUi`): `cue == null` → nada. Caso contrário a requisição (cue, categoria = argumento ou `cue.Category`, tipo de lugar, posição ou transform, escala de volume) entra no `SoundRequestBuffer`, um array pré-alocado indexado por cue (`Dictionary<SoundCue, int>` limpo a cada frame, sem alocação após o aquecimento). Uma segunda requisição para o mesmo cue no mesmo frame é mesclada (FR-6 (b)): volume = o maior volume dado; lugar = o mais próximo do listener (distância no chão; um lugar de UI conta como distância 0). Nada é retornado, então nenhum chamador pode parar um one-shot (D18).
- **Requisição com handle** (`StartAt`/`StartOn`/`StartUi`): `cue == null` → handle inválido. Caso contrário um slot de voz é reservado e seu handle retornado de imediato; a requisição entra numa lista pré-alocada separada do buffer, descarregada na mesma passagem mas nunca mesclada e nunca sujeita ao limite de cópias (FR-6 (b), (c)). `Stop` num handle ainda no buffer o cancela; `Stop` num que está tocando para e devolve ao pool seu source; `IsPlaying` é false para um descartado, parado ou terminado. Loops com handle param em `EndMapScope` (FR-5). Nenhum consumidor desta spec os usa (spec §3).
- **Flush** (em `Tick`, depois de posicionar o listener), por requisição fire-and-forget mesclada e por requisição com handle:
  1. volume dado `g = clamp01(cue.BaseVolume) × clamp01(volume)` (FR-5: base do cue × requisição; master e categoria são dos mixers); `g == 0` → descarta, `DroppedZeroVolume`.
  2. o volume master armazenado ou o volume armazenado da categoria da requisição é 0 (nossos valores, nunca lidos de um mixer) → descarta, `DroppedMuted` (FR-6 (d)).
  3. lugar 3D: distância no chão (x, z) do listener ≥ `SilentCells × CellSize` → descarta, `DroppedSilent` (FR-6 (d)).
  4. somente fire and forget: `Copies(cue) ≥ cue.MaxCopies` → descarta, `DroppedCopies` (FR-6 (c)).
  5. `loader.State(cue)` é `Ready` (verificado nesta reprodução, validade do §4.5) → inicia uma voz; senão o caminho do FR-4 (3) (§4.5).
- **Iniciar uma voz:** `ObjectPool<AudioSource>.Get()` do pool 3D ou de UI; define `outputAudioMixerGroup = category.Output` (roteamento do FR-5; definido a cada reprodução porque os sources do pool servem a todas as categorias, uma escrita de campo), `clip` (índice do clipe `random.Next(count)`), `volume = g`, `pitch = 1 + aleatório em [−PitchVariation, +PitchVariation]` (FR-11), `priority = SoundPriority.Of(...)` (§4.7), `loop` (somente com handle; one-shots nunca fazem loop), `transform.position` (3D: x, 0, z, §4.8); `Play()`. Nada mais é definido por reprodução: a configuração 3D vive no source do pool (§4.8). O registro da voz (slot, generation, linha do cue, categoria, lugar, transform da unidade, volume dado, hora de início, hora de fim = início + clip.length / pitch para um one-shot) vai para um array ativo pré-alocado.
- **Por frame após o flush:** requisições estacionadas (§4.5); vozes seguidas: se o transform da unidade foi destruído ou está `!activeInHierarchy` a voz para de seguir e fica onde está (FR-5), senão sua posição é definida como a da unidade (x, 0, z); one-shots além da hora de fim (o tempo do relógio, para valer com o áudio desativado e para vozes virtuais: uma voz virtual continua correndo e retoma, sem reiniciar, quando o motor a torna real de novo, verificado §6 V8, então sua hora de fim não se move) são parados e devolvidos ao pool, `Playing` (e `Copies` para fire and forget) decrementados, o cue descarregado se nenhum hold permanece e ele não está na lista on-demand. Nada mais roda por frame (FR-9).
- **Volumes** (FR-5, FR-12): os valores de runtime master e por categoria partem dos padrões das configurações; `SetMasterVolume(v)` armazena `v` e chama `mixers.Set(MasterMixer, MasterVolumeParameter, SoundMixerLevel.ToDecibels(v))`; `SetCategoryVolume(c, v)` armazena `v` e define somente o `c.VolumeParameter` de `c.Output.audioMixer` do mesmo modo; depois `VolumesChanged` é disparado. As vozes ativas não são tocadas: os mixers aplicam a mudança a tudo que já está tocando. Um volume de categoria desconhecido é 1.
- **Pools** (FR-6 (e)): dois `UnityEngine.Pool.ObjectPool<AudioSource>` (`createFunc` = `Object.Instantiate(prefab, root)`, + configuração espacial somente para o pool 3D (o prefab de UI permanece em spatial blend 0 sem curva customizada), `actionOnGet`/`actionOnRelease` ativam/desativam o GameObject, `collectionCheck: false`, `maxSize` 512 / 32); aquecidos no boot por gets e releases de `Warm3D`/`WarmUi`. Após o aquecimento uma reprodução não cria nada, a menos que haja mais vozes ativas ao mesmo tempo do que nunca antes.
- **Erros:** nenhuma exceção escapa de `Tick` por condições esperadas; um source do pool destruído (desmontagem de cena) é substituído pelo pool com um aviso.
- **Marcadores do profiler:** `Sound.Tick`, `Sound.Flush`, `Sound.Follow` (FR-9).

### 4.7 Níveis de mixer e prioridade: `SoundMixerLevel`, `ISoundMixerLevels`, `SoundPriority`

Satisfaz FR-5, FR-6, FR-8, FR-12.

```csharp
public static class SoundMixerLevel
{
    public const float SilentDecibels = -80f;                 // o piso do mixer
    public static float ToDecibels(float volume);             // ≤ 0 → -80; senão max(-80, 20·log10(min(volume, 1))); 1 → 0 dB, 0.5 → -6.02 dB
}
public interface ISoundMixerLevels { bool Set(AudioMixer mixer, string exposedParameter, float decibels); }   // false: parâmetro não exposto
public sealed class AudioMixerLevels : ISoundMixerLevels { /* mixer.SetFloat; um aviso por parâmetro em false */ }
public static class SoundPriority
{
    public static int Of(in SoundPriorityRule rule, int cuePriority, bool ui, bool ownCharacter);
    // ui → rule.UiPriority; ownCharacter → clamp(cuePriority − OwnCharacterBoost, MostImportantNonUi, 256);
    // caso contrário clamp(cuePriority, MostImportantNonUi, 256)
}
```

- **Layout dos mixers** (D2): quatro assets de mixer. `Master.mixer` tem um grupo Master com o `MasterVolume` exposto (atenuação, dB). `Effects.mixer`, `Units.mixer`, `Ui.mixer` têm cada um um grupo Master com seu volume de categoria exposto, e a saída própria de cada mixer (`AudioMixer.outputAudioMixerGroup`, o "alvo de roteamento" do motor, definido na janela Audio Mixer e salvo no asset) é o grupo Master do `Master.mixer`. Um source roteado para `Units.mixer` é assim ouvido em units × master. Uma categoria que um consumidor adiciona traz seu próprio mixer roteado do mesmo modo. A cadeia entre assets separados funciona no play mode do editor e o roteamento persiste após salvar e reimportar (§6 "Verificado no editor": master −20 dB → ×0,1, effects −20 dB → ×0,1, ambos → ×0,01), e funciona num build de player de desenvolvimento (Windows x64; §6 V16: roteamento mantido, `SetFloat` true em tempo de execução, effects −20 dB → ×0,1, master −20 dB → ×0,1, ambos → −40 dB, −80 dB silencioso). Somente os mixers carregados pelo Addressables num player não foram medidos (os mixers da sonda eram referenciados pela cena dela): um risco residual baixo que a aceitação do dono do primeiro build de desenvolvimento (tarefa T11.9) cobre por observação; o fallback de um só asset da D2 é decidido apenas se isso falhar.
- **Criação dos quatro assets de mixer** (D20): o motor não tem API pública para criar um mixer ou expor um parâmetro. A tarefa que os adiciona executa um script de editor avulso pelo Unity-MCP, não commitado: `AudioMixerController.CreateMixerControllerAtPath(path)` (interno, por reflection) por asset; para o volume do grupo Master um `AudioGroupParameterPath` passado a `AudioMixerController.AddExposedParameter`, depois o nome exposto definido por um `SerializedObject` em `m_ExposedParameters[i].name` (`MasterVolume`, `EffectsVolume`, `UnitsVolume`, `UiVolume`); o `outputAudioMixerGroup` de cada mixer de categoria (setter público) definido como o grupo Master do `Master.mixer`; `AssetDatabase.SaveAssets`. Essas chamadas funcionaram na 6000.7.0b7 (§6). Se alguma falhar no editor em uso, o dono cria os mesmos assets à mão na janela Audio Mixer (o fallback, mesmo resultado). Os assets commitados são o que `SoundMixerRoutingTests` verificam, de qualquer modo que tenham sido feitos.
- **Mapeamento** (FR-5, FR-12): os volumes dos dados são 0..1, os parâmetros do mixer são atenuação em dB; `ToDecibels` é o único mapeamento, 0 = silêncio (−80 dB). Nada no runtime lê um mixer de volta (`GetFloat` nunca é usado): o FR-6 (d) verifica nossos valores armazenados, e a lista de debug mostra os valores armazenados e os dB escritos.
- **Offline** o centro recebe `FakeSoundMixerLevels` (registra mixer, parâmetro, dB); o jogo passa `AudioMixerLevels`. Assim o mapeamento e "definir units escreve somente o mixer units" são testados sem áudio (FR-10). O `AudioMixerLevels` em si não pode ser testado offline: `AudioMixer.SetFloat` e `GetFloat` retornam false em edit mode (§6), então seu teste é um teste PlayMode de editor (`AudioMixerLevelsPlayTests`).
- "UI" = uma requisição feita com `PlayUi`/`StartUi` (lugar UI, D12). "Personagem próprio" = `PlayOn`/`StartOn` cujo transform é `Listener.OwnCharacter` (o centro conhece essa unidade pela sua fonte de listener; a requisição não carrega nenhum campo). Um som posicionado com `PlayAt` nunca é elevado, mesmo na célula do personagem próprio (FR-6 (a): sem sons direcionados).
- Com os padrões, um cue de prioridade 128 no personagem próprio recebe 64, num monstro 128; um cue de prioridade 30 no personagem próprio recebe 1, ainda abaixo do 0 da UI (aceitação do FR-6).
- O motor respeita esses números com as 32 vozes reais / 512 virtuais do projeto (verificado, §6 V8, V9): de 64 sources em loop exatamente 32 são reais, os 32 menores números de prioridade; as prioridades 0 e 64 permaneceram reais e audíveis entre sources de prioridade 100..255; em prioridade igual os mais próximos (mais audíveis) são reais.
- A atenuação espacial **não** faz parte do volume dado; o motor a aplica.

### 4.8 Espacial: `SoundSpatial`, `SoundSpatialCurves`, `SoundSourceConfig`, listener

Satisfaz FR-7, FR-9, FR-12.

```csharp
public sealed class SoundSpatialCurves
{
    public float MinDistance, MaxDistance;     // unidades do motor
    public AnimationCurve Rolloff, Blend;      // x = distância / MaxDistance (convenção do motor, verificado §6); Blend y 0 (2D) .. 1 (3D)
}
public static class SoundSpatial
{
    public static bool Validate(in SoundSpatialData d, out string reason);           // raio < pan total ≤ silêncio, todos > 0, CellSize > 0
    public static SoundSpatialData OrDefaults(in SoundSpatialData d);                // inválido → um aviso, Default
    public static SoundSpatialCurves Build(in SoundSpatialData d);                   // aloca; chamado somente no carregamento ou numa mudança
    public static float VolumeAt(SoundSpatialCurves c, float distanceUnits);         // somente para testes e a lista de debug
    public static float BlendAt(SoundSpatialCurves c, float distanceUnits);          // idem
}
public static class SoundSourceConfig { public static void Apply(AudioSource source, SoundSpatialCurves c); }   // MinDistance, MaxDistance, SetCustomCurve(CustomRolloff / SpatialBlend)
public interface ISoundListenerSource
{
    bool TryGetOwnGround(out Vector3 position);   // posição no chão do personagem próprio
    Vector3 CameraFocus { get; }                   // RoCamera.Target
    float CameraYaw { get; }                       // RoCamera.Yaw, graus, 0 = +Z
    Transform OwnCharacter { get; }                // para a regra de prioridade
}
public static class SoundListenerRule { public static Pose Pose(ISoundListenerSource s); }   // (x, 0, z) do próprio ou do foco; rotação Euler(0, yaw, 0)
```

**Mapeamento das distâncias da spec para as 3D Sound Settings do motor** (r = raio de ambos os ouvidos, p = distância de pan total, s = distância silenciosa, todos × `CellSize`; padrões r 2,5 u, p 8 u, s 10 u):

| Spec (FR-7) | Propriedade do AudioSource | Valor construído | Verificar |
|---|---|---|---|
| um lugar ou unidade é 3D (pan e atenuação pelo motor) | `SetCustomCurve(AudioSourceCurveType.SpatialBlend, …)` nos sources do prefab 3D | a curva das próximas duas linhas; propriedade `spatialBlend` 1 no prefab (sem uso enquanto a curva customizada está definida) | verificado (§6) |
| UI totalmente 2D | `spatialBlend` | 0 (prefab de UI, sem curva customizada) | — |
| centralizado em ambos os ouvidos dentro de r | mesma curva de spatial blend | (0, 0), (r/s, 0) | verificado: pan 0,00 a 5 células (§6) |
| subindo até um ouvido em p, um ouvido além | mesma curva de spatial blend | chaves de `BlendShape` remapeadas de [0, 1] para [r/s, p/s] (tangentes escaladas por s / (p − r)), primeira chave forçada a (r/s, 0), última a (p/s, 1); depois (1, 1) | verificado com padrões 5/16/20 e forma linear: pan 0,14 a 8, 0,35 a 10, 0,76 a 13, 1,00 a 16 células (§6); a sensação entre r e p de ouvido (V1) |
| raio de ambos os ouvidos = volume total | a curva de rolloff abaixo, plana (1) até r/s; `minDistance` definido como r mesmo assim | r | verificado: com rolloff `Custom` o `minDistance` não altera o nível (ouvido direito 0,1577 / 0,1566 / 0,1569 para `minDistance` 1 / 5 / 10 a 10 células, §6); a curva sozinha decide, `minDistance` só importa para modos não customizados |
| distância silenciosa, volume zero | `maxDistance` | s | verificado (§6) |
| atenuação entre r e s | `rolloffMode = Custom`, `SetCustomCurve(CustomRolloff, …)` | chaves: (0, 1), (r/s, 1), depois as chaves de `FallOff` das configurações remapeadas de [0, 1] para [r/s, 1] (tangentes escaladas por 1 / (1 − r/s)), última chave forçada a (1, 0) | verificado: x é distância / distância máxima, nível 0,0012 a 19,5 células e 0 a 21 (§6); nível ouvido enquanto o blend está abaixo de 1: medido dentro de cerca de 0 a 17 % da curva sozinha (§6, V17), aceito (R13) |
| spread | `spread` | 0 (prefab; nunca definido por código) | verificado: sem efeito num clipe mono (§6) |
| sem doppler | `dopplerLevel` | 0 (prefab) | — |
| sem reverb zones | `reverbZoneMix` 0, `bypassReverbZones` true (prefab) | — | — |

Com os padrões (tamanho de célula 0,5): r/s = 0,25, p/s = 0,8; a curva de blend é (0, 0), (0,25, 0), linear até (0,8, 1), (1, 1).

- **Prefabs** guardam apenas as configurações fixas do motor (`playOnAwake` false, `spatialBlend`, `spread` 0, `dopplerLevel`, `rolloffMode = Custom`, reverb desligado, `priority` 128 provisório); as distâncias e as duas curvas (rolloff, spatial blend) vêm de `SoundSettings` por `SoundSourceConfig.Apply`, chamado **uma vez** quando o pool cria um source e **uma vez por source** quando as configurações (ou o override dev) mudam, sources ociosos e tocando igualmente (D6). Nunca por reprodução, nunca por frame (FR-7 (3)).
- **Validação** (FR-7 (5), FR-12): `r < p ≤ s`, todos positivos, `CellSize > 0`; caso contrário `OrDefaults` registra um aviso e os padrões são usados. Um raio de 18 com pan total 16 é recusado.
- **Altura** (spec §3, D13): o listener e todo source 3D vivem em y = 0 no espaço de áudio: posições recebidas são achatadas para (x, 0, z), unidades seguidas são copiadas como (x, 0, z) a cada frame, e o listener é posicionado em (x, 0, z). Assim a distância do motor é a distância no chão, e a altura do terreno nunca altera volume ou pan. O achatamento é exigido, não cosmético: um source a +8 de altura acima do plano do listener a 10 células faz pan de 0,51 em vez de 0,35 e fica mais baixo (§6, V4).
- **Listener** (FR-7 (1), (6)): o único `AudioListener` da cena é o do centro (filho de `[Uninarok Audio]`; o rig de câmera não carrega nenhum, §7), posicionado a cada `Tick` por `SoundListenerRule.Pose` sobre o personagem próprio: sua posição no chão (x, 0, z), e enquanto não há personagem próprio o ponto de foco da câmera (`RoCamera.Target`), de modo que segue o foco; rotação `Quaternion.Euler(0, CameraYaw, 0)`: somente o yaw da câmera, seu up sempre `Vector3.up` seja qual for a inclinação da câmera (nenhum pitch ou roll jamais o alcança). Um yaw de 180° troca os lados e sources diretamente à frente ou atrás permanecem centrados (§6); um pitch de 45° do listener não alterou o pan lateral na medição, mas up = up do mundo é mantido como o FR-7 (1) afirma, de modo que nenhum estado da câmera pode alcançar o pitch do listener. Sem uma fonte (tela de título) ele fica na origem com yaw 0; sons de UI são 2D e não são afetados.

### 4.9 Cola com o mundo: `WorldSoundBinding`

Satisfaz FR-4, FR-5, FR-7.

- `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` encontra o `WorldBootstrap` (como `WorldDevTools.Boot`) e anexa um componente `WorldSoundBinding` ao seu GameObject (sem edição de cena, D14). Implementa `ISoundListenerSource`: transform próprio de `world.Presenter.ViewOf(world.Session.Model.OwnId)` (em cache por frame, atualizado quando a view própria do presenter muda), `CameraFocus = world.CameraRig.Target`, `CameraYaw = world.CameraRig.Yaw`. Define `SoundSystem.Game.Listener = this` e o limpa ao ser destruído.
- **Troca de mapa:** `world.MapChanged += map => { if (map == null) centre.EndMapScope(); }`. `WorldBootstrap.LeaveMap` dispara `MapChanged(null)` antes de qualquer novo mapa carregar (warp, troca de map-server, desconexão), de modo que preloads feitos enquanto o próximo mapa carrega caem no novo escopo. A primeira entrada vinda do título não dispara evento nulo: as requisições feitas no título (na prática só sons de UI e de sessão) vivem até a primeira saída.
- **Verificação do tamanho de célula:** em `MapChanged(map != null)`, se `map.CellSize` difere do `CellSize` do centro, um aviso por sessão (o valor das configurações permanece em vigor: são dados, FR-7 (4); V7).

### 4.10 Dev tools: comandos, lista F8, carga sintética

Satisfaz FR-8, FR-9.

- **Referência normativa:** a sintaxe de todo comando e da tecla F8 é `docs/devtools-commands.md` (compartilhado por todas as specs; seção 1.6 e a linha F8), atualizado na mesma tarefa que o código (T10.3 para os comandos, T10.4 para a tecla). O texto abaixo é o design; onde os dois diferirem, corrija-se, nessa tarefa, o que estiver errado.
- `SoundDevCommands.Register(DevCommandLine line, WorldBootstrap world)` a partir de `WorldDevTools.Attach`. O parse é puro e feito test-first (`SoundCommand.TryParse`, a partir do fim como `EffectCommand`: dois inteiros finais são uma célula, o resto é o nome, aspas permitidas):
  - `/sound <name>` → `TryResolve` e depois `PlayOn(transform próprio)`; `/sound <name> <x> <y>` → `PlayAt(world.Map.CellCenter(x, y))`; mensagens: nome desconhecido (também o aviso do FR-3), sem personagem, sem mapa, fora do mapa, "playing <key> (priority n)".
  - `/volume <category|master> <0..1>` → `SetCategoryVolume` / `SetMasterVolume`: define o volume desse mixer para a sessão (o asset não é escrito).
  - Edições espaciais ao vivo (FR-8: as distâncias do FR-7, a forma do spatial blend e a curva de atenuação, para a sessão, o asset de configurações nunca escrito): `/soundrange <radius> <fullpan> <silent>`, `/soundfalloff linear|<x:y> <x:y> …` e `/soundblend linear|<x:y> <x:y> …` tomam cada um uma cópia de `SpatialInForce`, substituem somente sua parte (as três distâncias, `FallOff`, `BlendShape`) e a passam a `SetSpatialOverride` (validado; recusado com o motivo, mantendo os dados em vigor); assim as edições se acumulam num único override. `/soundrange reset` → `ClearSpatialOverride` (de volta às distâncias, atenuação e forma de blend das configurações). Argumentos de forma (ambos os comandos, um parser `SoundCommand.TryParseShape`): `linear` = chaves (0, 0) a (1, 1) para o blend e (0, 1) a (1, 0) para a atenuação; caso contrário pelo menos dois pontos `x:y`, x em [0, 1] estritamente crescente, y em [0, 1], chaves com tangentes lineares; qualquer outra coisa é recusada com o motivo. A construção ainda força as chaves das pontas (§4.8), então uma forma cujas pontas diferem é aceita e mostrada com suas pontas forçadas. Uma edição reconstrói as curvas de rolloff e spatial blend uma vez e as reaplica a todo source 3D do pool, inclusive os que tocam (FR-7 (3), FR-8, D6).
  - `/soundpreload <name> …` e `/soundrelease` (os handles que as dev tools abriram; gancho da spec §5); `/soundload on|off` (FR-9).
- **`SoundDebugView`** (F8; F9 a F11 estão ocupadas; texto de canvas reconstruído 4 vezes por segundo como o `EffectDebugView`) lê `SoundCentre.FillDebug`: por voz o nome do cue, categoria, lugar (ponto, nome da unidade, UI), distância no chão em células, volume dado, `VolumeAt`/`BlendAt` nessa distância nas curvas em vigor (as do override dev quando há um, de modo que uma edição de `/soundrange`, `/soundfalloff` ou `/soundblend` aparece de imediato), `minDistance`, `maxDistance`, `rolloffMode` do source, valor de spatial blend lido de volta de `GetCustomCurve(SpatialBlend)` nessa distância, `priority`, `isVirtual` onde o motor o expõe, fire and forget ou handle, idade; depois os contadores, requisições de preload abertas (escopo, número de cues, concluída), cues carregados, a lista on-demand (entradas da mais antiga para a mais nova, preenchimento n / capacidade), os volumes master e de categoria (valor armazenado e os dB escritos em cada mixer) e a memória de som residente (`Profiler.GetRuntimeMemorySizeLong` por clipe carregado; disponível no editor e em builds de desenvolvimento).
- **`SoundLoadDriver`** (FR-9): `on` cria 300 transforms ocultos movendo-se em círculos ao redor do personagem próprio (sem unidade nem sprite) e, a cada frame, 64 requisições misturando `PlayAt` e `PlayOn` de uma lista fixa de cues (pré-carregados antes); `off` os destrói. Seu próprio trabalho fica fora dos marcadores `Sound.*`.
- Builds de release: `Uninarok.World.Dev` não existe e os membros dev do runtime são compilados fora; `AudioArchitectureTests` verifica que a superfície pública do assembly de runtime não tem `FillDebug`/`SetSpatialOverride`/`SpatialInForce` sob o define de release (reflection sobre um build com `DEVELOPMENT_BUILD` desligado é uma verificação manual, lista T).

### 4.11 Centro falso e helpers de teste: `Uninarok.Audio.Testing`

Satisfaz FR-10.

```csharp
public enum SoundCallKind : byte { PlayAt, PlayOn, PlayUi, StartAt, StartOn, StartUi, Stop, Preload, Release }
public readonly struct SoundCall
{
    public readonly SoundCallKind Kind; public readonly SoundCue Cue; public readonly SoundCategory Category;   // categoria resolvida (argumento ou a do cue)
    public readonly Vector3 Position; public readonly Transform Unit; public readonly float Volume;
    public readonly bool HasHandle, Loop; public readonly SoundHandle Handle;   // HasHandle: uma chamada Start* (e seu Stop); chamadas Play* são fire and forget
    public readonly PreloadHandle Preload; public readonly PreloadScope Scope; public readonly SoundCue[] Cues;   // Preload: cópia do conjunto
}
public sealed class FakeSoundCentre : ISoundCentre
{
    public readonly List<SoundCall> Calls = new List<SoundCall>();       // em ordem
    public readonly Dictionary<string, SoundCue> Names = new Dictionary<string, SoundCue>(SoundKey.Comparer);   // a tabela do teste
    public bool PreloadsDone = true;                                     // resposta de IsDone; WaitAsync completa quando true
    public void Clear();
}
public sealed class FakeSoundClipLoader : ISoundClipLoader { public void SetDelay(SoundCue cue, double seconds); public int LoadCount(SoundCue cue); public int UnloadCount(SoundCue cue); }   // com ManualSoundClock; clipes de AudioClip.Create
public sealed class ManualSoundClock : ISoundClock { public double NowSeconds { get; set; } }
public sealed class FakeSoundMixerLevels : ISoundMixerLevels { public readonly List<(AudioMixer mixer, string parameter, float decibels)> Sets; }   // registra, em ordem; responde true
```

- O falso não toca nada, não carrega nada e não precisa de áudio, cena ou clipe; vive num assembly somente de editor para que nenhum código de runtime de consumidor possa referenciá-lo. Os assemblies de teste dos consumidores (SPEC-0014, 0015, 0017) adicionam `Uninarok.Audio.Testing` às suas referências.

## 5. Threads e ciclo de vida

Satisfaz FR-4, FR-9, FR-10.

- Somente a thread principal. As conclusões do Addressables chegam na thread principal; o centro consulta `State` em vez de usar callbacks (sem alocação de delegate por frame). A decodificação de clipes é do motor (`loadInBackground`).
- Ordem dos frames: os consumidores requisitam durante `Update`/`LateUpdate` (≤ 950) → `SoundCentreDriver.LateUpdate` (960): pose do listener, flush, cargas estacionadas, seguir, encerrar one-shots. Uma requisição feita depois de 960 (IMGUI, o `OnGUI` da linha de comando dev) é descarregada no próximo frame.
- Tempos de vida: o centro, os pools e o listener vivem sob uma única raiz `DontDestroyOnLoad` do boot até sair; os estáticos de `SoundSystem` são redefinidos com `[AutoStaticsCleanup]` (entrar em play mode com domain reload desligado); `Dispose` para toda voz, libera todo handle e handle de loader. Escopo de mapa: §4.5, §4.9.
- Editor: o postprocessor roda dentro da importação da Unity; a criação de cues, entradas e a reconstrução do catálogo rodam em `EditorApplication.delayCall`, em lote, fora do callback de importação.
- Sem dispositivo de áudio / áudio desativado: os sources são criados, configurados e roteados para o grupo de mixer deles, `Play()` não faz nada para o motor, as horas de fim vêm do nosso relógio, as escritas de mixer passam por `ISoundMixerLevels` (um `false` de `SetFloat` dá um aviso por parâmetro, nunca um erro), nada registra erro (V10, FR-10).

## 6. Plano de testes

Satisfaz FR-1 a FR-12. NUnit EditMode, salvo indicação de PlayMode. `NeedsData` = precisa de wavs colocados pelo dono sob `Assets/Audio` (ignorado com uma mensagem caso contrário). Os testes de importação usam wavs sintéticos escritos por `WavFixture` numa pasta temporária `Assets/Audio/__soundtests/` apagada em `TearDown`.

| Classe de teste | FR | Verificações | Dados |
|---|---|---|---|
| `SoundKeyTests` | 3 | `poring_attack.wav`, `PORING_ATTACK`, `\poring_attack.WAV` são iguais; `effect\` + nome é igual a `Effect/<name>`; ida e volta de nome coreano; `TryFromAssetPath` para raiz, subpasta, BGM (false), fora da raiz (false); 1.000 consultas por `SoundCatalog.TryResolve` alocam 0 B (`GC.GetAllocatedBytesForCurrentThread`) | — |
| `SoundCatalogBuilderTests` | 1, 3 | chaves ordenadas; chave duplicada → o primeiro caminho ordinal vence, o outro é reportado; BGM nunca presente; reescrita somente na mudança | — |
| `SoundCatalogLookupTests` | 3 | `spore_move.wav` pedido 50 vezes → um aviso (`LogAssert`), nenhum cue, um `MissingNameRecorded`, uma linha no arquivo da Library; a consulta no editor sem cena aberta retorna um cue que um asset temporário serializa e que ainda referencia após um domain reload (`[UnityTest]`, `WaitForDomainReload`) | — |
| `SoundImportRuleTests` | 2 | `Choose` em 0,99 s / 1,0 s; `Apply` define mono, preservar taxa, PCM + decompress on load para Short, Vorbis + compressed in memory para Long, nunca streaming, `preloadAudioData = true` (definido e lido pelas sample settings, não pela propriedade obsoleta do importador) e `loadInBackground` true | — |
| `SoundImportPostprocessTests` | 1, 2 | um wav sintético solto recebe as configurações do FR-2 (`preloadAudioData` true lido pelas sample settings), um cue com padrões (categoria por pasta), uma entrada `audio` e uma chave de catálogo, por si só; um load type alterado à mão é restaurado na reimportação; um `BaseVolume` editado pelo dono sobrevive a uma reimportação e a `SoundCueSync.Run()`; um cue apagado é recriado com padrões; um `.wav` corrompido é listado uma vez e o resto completa; um arquivo sob `Assets/Audio/BGM/__soundtests/` não recebe cue, entrada nem chave; mudar o limiar move uma fixture de 1,5 s entre buckets | — |
| `SoundCuePlanTests` | 1 | criar somente os ausentes; manter os existentes; órfãos listados; ordem ordinal | — |
| `SoundImportReportTests` | 1, 2 | contagens por pasta, cues criados e mantidos, tamanho antes e depois, contagens de bucket e memória, ilegíveis/não suportados uma vez cada, cues sem wav, nomes ausentes uma vez; mesmo estado → mesmo texto | — |
| `SoundAddressablesTests` | 1 | `Ensure` cria os dois grupos e as entradas ausentes; segunda execução 0 mudanças; `audio` é `PackSeparately`, local, incluído no build | — |
| `SoundPreloadTests` (loader falso, relógio manual) | 4 | duas requisições num cue o carregam uma vez; liberar uma o mantém, ambas o descarregam; `IsDone` somente após o último cue; consultar `IsDone` 1.000 vezes aloca 0 B; um cue pré-carregado toca no frame pedido; uma carga de 50 ms sem preload toca, 200 ms é descartada e `DroppedLoads` +1; sem espera síncrona (o loader nunca é solicitado a completar); `EndMapScope` deixa somente o conjunto da sessão (não recarregado: `LoadCount` 1) e one-shots tocando, que descarregam quando terminam, e a lista on-demand vazia; `WaitAsync` completa; lista on-demand de 3 (`OnDemandCapacity` 3): um 4º cue tocado sem preload descarrega o cue on-demand mais antigo, um 5º o seguinte; o mais antigo pedido de novo após seu descarregamento carrega de novo (`LoadCount` 2) e toca dentro do atraso, nunca de um clipe liberado; um cue removido ainda tocando um one-shot descarrega somente quando ele termina; um cue pré-carregado nunca entra na lista, e um cue listado que recebe preload sai dela; um loader que reporta um cue `Ready` como `Unloaded` (liberado pelas costas da tabela) faz a próxima reprodução recarregá-lo; um preload de "unidade invocada" liberado no meio do mapa descarrega os cues que ele mantinha e que nenhuma outra requisição mantém e preserva um cue compartilhado com outra requisição | — |
| `SoundCentrePlayTests` (níveis de mixer falsos) | 5, 6, 11, 12 | volume dado por tipo de requisição = base do cue × requisição (sem fator master, de categoria ou espacial); o `outputAudioMixerGroup` de cada source é o `Output` da sua categoria (argumento ou do cue); `spatialBlend` do source de UI 0, lugar/unidade 1 em (x, 0, z), unidade movida → source movido, unidade desativada → source fica; base 0,5 → dado metade; `SetCategoryVolume(units, v)` escreve `ToDecibels(v)` no parâmetro units e em nenhum outro, `SetMasterVolume` somente no master; master armazenado 0 → nenhum source para qualquer requisição, `DroppedMuted` +1; units 0 → uma requisição units não pega source e uma requisição effects pega; um cue de UI sem fonte de listener e sem mapa toca; chamadas fire-and-forget não retornam nada (`void`, em tempo de compilação); um loop com handle para por seu handle e em `EndMapScope`; dois `StartAt` de um cue num frame recebem cada um um source e não contam para suas cópias; prioridade: UI 0, `PlayOn` no personagem próprio 64 vs monstro 128, `PlayAt` na posição do personagem próprio não elevado, próprio perto do topo permanece ≥ 1, edição da regra muda os valores; 30 requisições fire-and-forget num frame → um source no lugar mais próximo; a 5ª cópia fire-and-forget de um cue max-4 descartada e contada; a 25 células → nenhum source; 3 clipes × 30 reproduções (seed) usam todos os três; pitch ±0,05 dentro de [0,95, 1,05]; volume units padrão das configurações 0,5 → parâmetro units definido como `ToDecibels(0.5)` no início; lista on-demand de tamanho 2 → um 3º cue descarrega o mais antigo; atraso de 300 ms deixa a carga de 200 ms tocar; remover um cue de `AlwaysPreload` o deixa descarregado no início | — |
| `SoundMixerLevelTests` | 5, 10, 12 | `ToDecibels`: 0 → −80, negativo → −80, 1 → 0, 0,5 → −6,02 (±0,01), 0,0001 → −80, acima de 1 → 0; monotônico em 0..1 | — |
| `SoundMixerRoutingTests` | 5, 10 | os assets entregues: as categorias `Effects`, `Units`, `Ui` têm cada uma um `Output` cujo `audioMixer` expõe seu `VolumeParameter`; o `outputAudioMixerGroup` de cada mixer de categoria é o grupo Master do `Master.mixer`; `Master.mixer` expõe `MasterVolume`; um source que o centro inicia (loader falso, configurações reais) tem `outputAudioMixerGroup` igual ao `Output` da sua categoria | — |
| `AudioMixerLevelsPlayTests` (PlayMode, editor) | 5, 12 | com os mixers entregues carregados em tempo de execução: `AudioMixerLevels.Set` retorna true para `MasterVolume`, `EffectsVolume`, `UnitsVolume`, `UiVolume`, e o teste (não o runtime) lê cada valor de volta com `GetFloat` igual aos dB escritos; um parâmetro desconhecido retorna false com um aviso; o primeiro `Tick` do centro escreve os volumes padrão das configurações (units 0,5 → −6,02 dB lido de volta). O edit mode não pode cobrir isto (`SetFloat`/`GetFloat` retornam false ali, §6) | — |
| `RoCameraRigListenerTests` (CameraRig EditMode) | 7 | `RoCameraRig.Create` constrói um rig sem `AudioListener` na sua hierarquia; `RoCameraRig.prefab` não tem nenhum | — |
| `SoundListenerPlayTests` (PlayMode, World) | 7 | após o boot e com o rig de câmera na cena, `FindObjectsByType<AudioListener>(FindObjectsInactive.Include)` retorna exatamente um, o do centro; posicionado em (x, 0, z) do personagem próprio com o yaw da câmera e `up == Vector3.up` para inclinações de câmera de 30° e 60° | — |
| `SoundPoolTests` | 6 | 1.000 reproduções em sequência após o aquecimento não instanciam nada (`CountAll` do pool estável) | — |
| `SoundSpatialTests` | 7, 8, 12 | com os padrões: volume 1 e spatial blend 0 de 0 a 5 células, blend subindo entre 5 e 16 (0,5 a 10,5 células com a forma linear), blend 1 a 16 células e além, volume decrescendo de 5 a 20 e 0 a 20; chaves de blend construídas (0, 0), (0,25, 0), (0,8, 1), (1, 1); `MinDistance` 2,5, `MaxDistance` 10 com tamanho de célula 0,5; pan total 15 e 17, outra atenuação, outra forma de blend, tamanho de célula 1 mudam as curvas (um dado que difere só em `BlendShape` muda só a curva de blend, um que difere só em `FallOff` só o rolloff: as configurações e o override dev passam pelo mesmo `Build`); com um override dev definido, `SpatialInForce` o retorna e `ClearSpatialOverride` retorna os dados das configurações, e um override inválido é recusado mantendo os dados em vigor; raio 18 / pan total 16 recusado com um aviso, padrões mantidos; `Apply` num source 3D do pool define as curvas de min, max, rolloff customizado e spatial blend que são lidas de volta iguais, e deixa `spread` 0; um source de UI do pool não recebe curva customizada | — |
| `SoundListenerRuleTests` | 7 | posição própria no chão somente com yaw (pitch de uma câmera dada ignorado, y = 0, up da pose = `Vector3.up` para qualquer inclinação); foco da câmera quando não há personagem próprio, seguindo o foco conforme se move | — |
| `FakeSoundCentreSampleTests` | 10 | um consumidor de exemplo toca um cue numa unidade e pré-carrega um conjunto: o falso registra (cue, lugar, categoria) e o preload e sua liberação, em ordem, sem áudio, cena ou clipe | — |
| `SoundAudioDisabledTests` | 10 | o centro inicia, toca, pré-carrega e encerra one-shots com `LogAssert.NoUnexpectedReceived`; executado uma vez com Project Settings › Audio › Disable Unity Audio ligado (preparação manual da execução, evidência) | — |
| `AudioArchitectureTests` | 8, 10 | `Uninarok.Audio` não referencia World, Units, CameraRig, Effects nem assembly de editor; `Uninarok.Audio.Testing` e `.Editor` são somente de editor; nenhum código de pan próprio (nenhum uso de `panStereo` no runtime) e nenhuma leitura de volta do mixer (nenhum `AudioMixer.GetFloat` no runtime); o teste de hook do RoImport ainda passa (nenhum hook nos assemblies do RoImport) | — |
| `SoundCommandParseTests` (World EditMode) | 8 | `/sound a.wav`, `/sound "a b.wav" 10 20`, `/volume units 0`, `/volume master 0.5`, valores ruins, `/soundrange 5 10 20`, `/soundrange reset`, `/soundfalloff 0:1 1:0`, `/soundfalloff linear`, `/soundblend linear`, `/soundblend 0:0 0.3:0.7 1:1`; formas recusadas (um ponto, x não crescente, x ou y fora de [0, 1], não é número) com o motivo | — |
| `SoundDevPlayTests` (PlayMode, World) | 8 | `/sound` numa célula 10 à direita aparece em `FillDebug` com distância, valores de curva, configurações do source e prioridade; `/volume units 0` escreve −80 dB somente no mixer units e uma requisição units então não pega source; `/soundrange 5 10 20` faz `BlendAt(10 cells)` ser 1 de imediato, lido de volta de `GetCustomCurve(SpatialBlend)` do source tocando; `/soundrange reset` restaura as curvas das configurações no mesmo source; depois, com as distâncias padrão e formas lineares, `/soundblend 0:0 0.3:0.7 1:1` muda o blend do source tocando a 8,3 células (x da forma 0,3) de 0,3 para 0,7 e `/soundfalloff 0:1 0.5:0.2 1:0` seu rolloff a 12,5 células (x da forma 0,5) de 0,5 para 0,2, ambos lidos de volta de `GetCustomCurve` sem novo source, e a lista de debug mostra os novos valores; as edições se acumulam: um `/soundrange 5 10 20` depois delas mantém ambas as formas (blend 0,7 em x da forma 0,3, agora 6,5 células) | — |
| `AddressablesSoundClipLoaderPlayTests` (PlayMode) | 4, 11 | carregar um cue pelo Addressables não carrega nenhum `AudioClip` (`Resources.FindObjectsOfTypeAll<AudioClip>` inalterado); `Load` → `Ready` somente quando o `loadState` de todo clipe é `Loaded` (`Loading` lê-se como não pronto; `Unloaded` passa pela única rede de segurança `LoadAudioData()`); um segundo `Load` do mesmo cue não cria novo handle; `Unload` libera uma vez, e `State` então reporta `Unloaded` sem exceção (nenhum handle lido após a liberação); `Load` após `Unload` dá `Ready` de novo; um cue que compartilha seu wav com outro cue carregado: descarregar um deixa o outro `Ready` | NeedsData |
| `SoundAllocationTests` (PlayMode) | 9 | carga do FR-9 (64 requisições por frame, 300 transforms em movimento, cues pré-carregados): `ProfilerRecorder` `GC.Alloc` no frame inteiro menos uma linha de base sem o centro = 0 B em 300 frames; tempo de `Sound.Tick` registrado | NeedsData |
| `SoundCellSizeTests` | 7 | `SoundSettings.Spatial.CellSize` é igual ao `MapData.CellSize` de prt_fild08 | NeedsData (mapa) |

**Tarefas test-first:** `SoundKey`/`SoundKeyComparer`, `SoundCatalogBuilder`, `SoundCuePlan`, `SoundImportRules.Choose`, `SoundMixerLevel`, `SoundPriority`, `SoundOnDemandList`, a remoção do listener do rig de câmera (`RoCameraRigListenerTests` primeiro), `SoundSpatial` (validar, construir, amostrar), `SoundListenerRule`, `SoundRequestBuffer` (mesclar), `SoundCueTable`/preload com o loader falso, `SoundCommand.TryParse`, o teste de exemplo do centro falso.

**Verificado no editor** (Unity 6000.7.0b7, play mode do editor, 2026-11-30; sonda: um clipe mono num source 3D, `AudioListener.GetOutputData(buffer, 0/1)` RMS esquerdo e direito, pan = (R − L) / (R + L); o harness da sonda foi apagado, estes números são o registro):

- **Spread vs spatial blend (V1, V2).** Para um clipe mono, o `spread` não tem efeito: com spatial blend 1 o pan é um ouvido em toda distância testada (2 a 19,5 células), seja qual for o spread. O comportamento ambos-os-ouvidos-perto, um-ouvido-longe vem da curva de spatial blend customizada sobre a distância normalizada (x = distância / maxDistance): 0 até r/s, subindo a 1 em p/s. Com os padrões 5 / 16 / 20 células, um source diretamente ao lado faz pan de 0,00 a 5 células, 0,14 a 8, 0,35 a 10, 0,76 a 13, 1,00 (um ouvido) a 16. Sources diretamente à frente ou atrás permanecem centrados.
- **Listener (V3).** Um yaw de 180° do listener troca os lados. Um pitch de 45° do listener não alterou o pan lateral; o listener mantém up = up do mundo de qualquer modo (§4.8, FR-7 (1)).
- **Rolloff (V5).** O x da curva de rolloff customizada é normalizado 0..1 (distância / maxDistance) e o nível chega a cerca de 0 na distância máxima: 0,0012 do total a 19,5 células, 0 a 21 células.
- **Nível enquanto o blend está abaixo de 1 (V17, R13).** Com um clipe mono, os padrões 5 / 16 / 20 e o `BlendShape` linear, a potência total ouvida entre 5 e 16 células fica dentro de cerca de 0 a 17 % (cerca de 1,4 dB) da curva de atenuação sozinha: a 13 células sqrt(L² + R²) = 0,186 com a curva de blend vs 0,159 totalmente 3D (blend 1); a 8 células 0,331 vs 0,317. O motor não descarta a atenuação por distância enquanto o blend está abaixo de 1; a parte 2D também é atenuada, só um pouco mais alta no total.
- **Altura (V4).** A altura altera pan e nível: um source a altura +8 a 10 células ao lado faz pan de 0,51 (0,35 no plano do chão) e é mais baixo. Achatar listener e sources para y = 0 é exigido (D13).
- **Cadeia de mixers (V16 (a), parte do editor).** No play mode do editor, entre assets de mixer separados: `Master.mixer` a −20 dB sozinho → nível × 0,1; `Effects.mixer` a −20 dB sozinho → × 0,1; ambos → × 0,01 (−40 dB). O roteamento de um mixer (`outputAudioMixerGroup` para um grupo de outro asset) persiste após salvar e reimportar.
- **Cadeia de mixers num player de desenvolvimento (V16 (a), (c)).** Windows x64, CoreCLR, build Development; uma cena de teste cuja sonda referencia dois assets de mixer (`Effects.mixer` roteado para `Master.mixer`); tempo de build cerca de 4 min. No player o roteamento é preservado (`effects.outputAudioMixerGroup` = Master/Master) e `SetFloat` retorna true em tempo de execução. Níveis: EffectsVol −20 dB → 0,02503 (× 0,1); MasterVol −20 dB sozinho → 0,02522 (−20 dB); ambos −20 → 0,00253 (−40 dB); EffectsVol −80 dB → 0,00000 (silencioso). A primeira leitura a 0,5 s após o início leu zero (partida do áudio do player); leituras posteriores são consistentes, então uma sonda ou teste espera antes de medir. Não medido: os mixers carregados pelo Addressables (aqui a cena os referenciava) e o caso de áudio desativado (V16 (b)).
- **`loadState` de WAV pelo Addressables (V18).** Play mode do editor, "Use Asset Database"; um wav do cliente (`se_scream01.wav`: mono, 22050 Hz, 1,381 s, portanto do lado longo do limiar de 1 s do FR-2) importado com `forceToMono`, preservar taxa de amostragem, `loadInBackground` true, em duas variantes (DecompressOnLoad/PCM e CompressedInMemory/Vorbis). `preloadAudioData` é um campo por plataforma das sample settings (`AudioImporter.preloadAudioData` é obsoleto). Com `preloadAudioData = false` ambas as variantes estão `Unloaded` quando o handle do Addressables completa; `LoadAudioData()` retorna true e o clipe fica `Loaded` após cerca de 0,29 s (PCM, primeira carga) e 0,03 s (Vorbis). Com `preloadAudioData = true` o clipe PCM está `Loaded` no instante em que o handle completa e o clipe Vorbis está `Loading`, `Loaded` em até 0,02 s. Ambos tocam (`isPlaying`) depois. Todos os wavs sob os dados do cliente são mono a 22050 ou 11025 Hz, e os cinco amostrados eram todos mais longos que 1 s. Daí o §4.3 (`preloadAudioData = true` nas sample settings) e o §4.5 (consultar `loadState`; `LoadAudioData()` somente como rede de segurança para `Unloaded`).
- **Parâmetros do mixer (V16 (b), parte).** `AudioMixer.SetFloat`/`GetFloat` retornam false em edit mode; os volumes só podem ser escritos em tempo de execução, uma vez que o mixer esteja carregado, então o centro aplica seus volumes iniciais em seu primeiro `Tick` e `AudioMixerLevels` é testado no play mode do editor (`AudioMixerLevelsPlayTests`), não offline. Assets de mixer e parâmetros expostos podem ser criados por código de editor via APIs internas (`AudioMixerController.CreateMixerControllerAtPath`, `AudioGroupParameterPath` + `AddExposedParameter`, renomear por `SerializedObject` em `m_ExposedParameters[i].name`); criar os parâmetros expostos por script funcionou (D20).
- **Arquivos do projeto.** `ProjectSettings/AudioManager.asset` tem `m_RealVoiceCount: 32` e `m_VirtualVoiceCount: 512` (os valores do dono, §1); `.gitattributes` tem `*.wav filter=lfs` (e `*.mp3`), então wavs e os clipes dos cues vão para o LFS (§7).
- **Culling de vozes (V8).** 64 sources 3D em loop simultâneos (mono 440 Hz) com as contagens do projeto: exatamente 32 reais e 32 virtuais. Os reais são os 32 menores números de prioridade (os sources de prioridade 0 e 64 entre eles); com prioridade igual os 32 mais próximos (mais audíveis) são reais. Após parar 10 sources reais o motor promove virtuais (reais de volta a 32, virtuais 22); um source virtual continua correndo e retoma de onde está, não é reiniciado.
- **Ordem de prioridade (V9).** A prioridade 0 (tipo UI) e a prioridade 64 (elevação do personagem próprio) permaneceram reais e audíveis entre 64 sources cujas outras prioridades são 100..255.
- **`minDistance` com rolloff `Custom` (V5, R2).** `minDistance` não tem efeito no nível: nível do ouvido direito 0,1577 / 0,1566 / 0,1569 para `minDistance` 1 / 5 / 10 a 10 células. A curva customizada sozinha decide; `minDistance` só importa para modos não customizados, e ainda assim é definido como o raio de ambos os ouvidos (§4.8).
- **Handles do Addressables (V15)**, script de play mode "Use Asset Database", um mp3 carregado por chave: `LoadAssetAsync` duas vezes para uma chave dá dois handles sobre uma operação (mesmo clipe); `Release` de um enquanto a outra referência está viva deixa **ambos** os handles `IsValid() == true`; um handle só se torna inválido quando a última referência é liberada; o objeto do clipe permanece vivo depois disso neste modo; ler `Result` ou `Status` num handle inválido **lança exceção**; uma nova carga após a liberação completa retorna um novo handle válido e o antigo permanece inválido; o `loadState` do clipe logo após a carga é `Unloaded` (esse mp3 não foi importado com `preloadAudioData = true`; para wavs com a importação do FR-2 veja V18). Daí o §4.5: um handle por clipe de um cue, nossa própria contagem de referências, uma liberação quando chega a 0, todo acesso a handle protegido por `IsValid()`, `loadState` consultado (com uma chamada `LoadAudioData` se `Unloaded`). O script "Use Existing Build" (a descarga do bundle destrói o clipe) não foi medido: construiria todo o conteúdo do Addressables (cerca de 45.000 arquivos de efeito); a verificação `IsValid()` do loader mais a do clipe destruído (`== null`) cobre ambos os scripts.

**Verificações do motor não cobertas acima (nenhum teste offline pode cobri-las).** Os resultados vão para `evidence/engine-checks.md`; a parte de player do V16 foi medida num build de desenvolvimento (acima); seu único caso não medido (mixers carregados pelo Addressables) é observado na aceitação do dono do primeiro build de desenvolvimento (tarefa T11.9). Construir um player altera `ProjectSettings` e assets URP como efeito colateral; essas mudanças são revertidas, não commitadas, a menos que uma tarefa as peça. "Medido" = uma sonda PlayMode de editor que lê `AudioListener.GetOutputData(buffer, 0/1)` e compara o RMS esquerdo/direito (precisa de um dispositivo de áudio; não faz parte da suíte offline); "de ouvido" = dono.

| # | Verificação | Como | Condiciona |
|---|---|---|---|
| V1 | A curva de spatial blend dá centrado-a-um-ouvido para um clipe mono. **Feito** (medido, acima); restante: o julgamento de ouvido do dono sobre a sensação entre 5 e 16 células (a lei de pan nessa faixa) com o `BlendShape` linear padrão | de ouvido | `BlendShape` padrão (dado, FR-12) |
| V2 | Um clipe forçado a mono recebe pan pela posição 3D. **Feito** (medido, acima: um ouvido com blend 1, spread ignorado) | — | mapeamento do §4.8 |
| V3 | Listener somente com yaw: um yaw de 180° troca L/R. **Feito** (medido, acima); restante: de ouvido no jogo com o rig de câmera real, inclinar a câmera não muda nada (o listener nunca a recebe) | de ouvido | listener do §4.8 |
| V4 | Achatamento de altura. **Feito**: a altura altera pan e nível (medido, acima), então o achatamento é exigido; restante: a distância no chão da lista de debug é igual à do motor em prt_fild08 | lista de debug | D13 |
| V5 | Rolloff customizado: x = distância / maxDistance, nível 0 na distância máxima e além; `minDistance` não tem efeito numa curva customizada. **Feito** (medido, acima) | — | §4.8 |
| V6 | Reconstrução ao vivo da curva: após `/soundrange`, `/soundfalloff` ou `/soundblend`, os sources tocando acompanham de imediato (de ouvido e na lista de debug); frames estáveis após a edição alocam 0 B | profiler | FR-7 (3), FR-8 |
| V7 | Tamanho de célula: 1 célula = 0,5 u (`MapData.CellSize`, distância entre `CellCenter` adjacentes) | lista de debug em prt_fild08 | FR-7 (4) |
| V8 | Culling de vozes com as 32 vozes reais configuradas: 64 sources → 32 reais, 32 virtuais, os menores números de prioridade reais, os mais próximos em prioridade igual; um source virtual continua correndo e retoma (não reiniciado) quando promovido. **Feito** (medido, acima) | — | FR-6, spec §6 |
| V9 | A ordem de `AudioSource.priority` (0 mais importante) vale com 512 vozes virtuais: as prioridades 0 e 64 permanecem reais entre 100..255. **Feito** (medido, acima) | — | FR-6 |
| V10 | Áudio desativado / sem dispositivo: `Play()` num source não registra nada; `AudioClip.Create` funciona para o loader falso | execução EditMode com áudio desativado | FR-10 |
| V11 | Doppler 0 e reverb desligado no prefab não têm efeito audível quando o listener se move | de ouvido | prefab |
| V12 | `audio` e `audio-data` são conteúdo local construído com o player; o bundle `audio-data` não tem dependência de bundles `audio` (carregar um cue não puxa nenhum clipe) | build layout do Addressables + regra de análise | FR-11, spec §6 |
| V13 | As configurações de `OnPreprocessAudio` persistem no `.meta` e uma mudança manual é revertida na próxima importação | inspecionar o `.meta` | FR-1 |
| V14 | Primeira reprodução de um cue não pré-carregado: nenhum travamento da thread principal acima de 1 ms (carga do Addressables, decodificação em segundo plano) | profiler, play mode empacotado | FR-4 |
| V15 | Como é um cue liberado: um handle se torna inválido somente quando a última referência à sua operação é liberada (uma liberação com outra referência viva deixa ambos válidos); ler `Result`/`Status` num handle inválido lança exceção; em "Use Asset Database" o clipe sobrevive; `loadState` é `Unloaded` logo após a carga. **Feito** (medido, acima) para "Use Asset Database". "Use Existing Build" (clipe destruído pela descarga do bundle) não medido (exige construir todo o conteúdo do Addressables, cerca de 45.000 arquivos de efeito); desnecessário: o loader de um handle por clipe com `IsValid()` mais `== null` cobre ambos os scripts (§4.5, D19) | — | FR-4 (6), D19 |
| V16 | Mixers. (a) **Feito** (medido, acima): a cadeia entre assets multiplica (master × categoria) e o roteamento persiste após salvar e reimportar no editor, e num player de desenvolvimento (Windows x64) o roteamento é preservado e a cadeia multiplica (effects −20 → ×0,1, master −20 → −20 dB, ambos → −40 dB). Restante, baixo (R3): o mesmo com os mixers carregados pelo Addressables (o player medido os tinha referenciados pela cena), observado na aceitação do dono do primeiro build de desenvolvimento (tarefa T11.9: master em 0 silencia um source units, units em 0 deixa effects audível); o fallback da D2 é decidido somente se falhar ali (entrada do §8 primeiro). (b) **Feito** em parte: `SetFloat` retorna false em edit mode e true em tempo de execução no editor e no player; não medido: seu retorno e efeito com áudio desativado (sem efeito na nossa lógica: nossos valores armazenados decidem, R6). (c) **Feito** (medido no player): −80 dB é silencioso (0,00000). Uma sonda que lê níveis num player espera passar da partida do áudio (a primeira leitura a 0,5 s foi zero) | (a) restante: aceitação do dono do primeiro build de desenvolvimento (de ouvido; lista F8) | D2, FR-5, FR-12 |
| V17 | Nível ouvido enquanto o spatial blend está abaixo de 1 (entre r e p). **Medido** (acima): a atenuação não é removida; a potência total fica dentro de cerca de 0 a 17 % (cerca de 1,4 dB) da curva `FallOff` sozinha entre 5 e 16 células (13 células: 0,186 vs 0,159; 8 células: 0,331 vs 0,317). Restante: a verificação de ouvido do dono de que o nível entre 5 e 16 células segue a atenuação sem um solavanco audível, e uma repetição da medição (8, 10, 13 células) se os padrões, `BlendShape` ou `FallOff` mudarem muito (`/soundblend`, `/soundfalloff` no editor) | RMS medido (curva de blend ligada vs blend 1) + de ouvido | R13 |
| V18 | `AudioClip.loadState` de um wav na conclusão do handle do Addressables, por `preloadAudioData` e load type. **Feito** (medido, acima): `false` → `Unloaded` (PCM e Vorbis), `LoadAudioData()` → `Loaded` após cerca de 0,29 s (PCM, primeira carga) / 0,03 s (Vorbis); `true` → PCM `Loaded` na conclusão, Vorbis `Loading` e depois `Loaded` em até 0,02 s; ambos tocam depois | — | §4.3 (`preloadAudioData = true` nas sample settings), §4.5 (consultar `loadState`, rede de segurança `LoadAudioData()`), D4 |

**Verificações manuais (evidência, dono):** verificações de ouvido da spec §5 com `/sound` e a lista F8 salvas; preload e descarregamento ao longo de um warp (lista F8 antes e depois); a captura de carga do FR-9 (0 B, tempo de `Sound.Tick`, contagem de vozes reais); o relatório de importação e os nomes ausentes salvos; um build de desenvolvimento tem os comandos, um build de release não tem nem os comandos nem `Uninarok.World.Dev`.

## 7. Migração e compatibilidade

Satisfaz FR-1, FR-6, FR-7.

- **Rig de câmera** (revisão do FR-12 da SPEC-0009 de 2026-11-30, executada por uma tarefa própria deste plano, não por uma tarefa da SPEC-0009): `RoCameraRig.Create` não adiciona mais `AudioListener` (linha 20 removida); `RoCameraRig.prefab` perde o componente. Nenhum código o lê (Grep 2026-11-30). `RoCameraRigListenerTests` (nenhum listener no rig) e `SoundListenerPlayTests` (exatamente um listener em play mode, o do centro) o guardam (D7).
- **Configurações do projeto:** `AudioManager.asset` inalterado; já contém as contagens de vozes do dono (32 reais, 512 virtuais; verificado, §6). `Packages/manifest.json` inalterado (o audio mixer é embutido no motor).
- **Mixers:** quatro novos assets de mixer sob `Assets/Settings/Audio/Mixers/` (§3, D2), em `audio-data` com as configurações.
- **Addressables:** novos grupos `audio` e `audio-data`; grupos existentes intocados. `RoCatalogAddressables.Layout` não é estendido (o áudio tem seu próprio `SoundAddressables.Ensure`).
- **Assemblies:** novos `Uninarok.Audio`, `.Editor`, `.Testing`, `.World`; `Uninarok.World.Dev`, `Uninarok.World.Tests`, `Uninarok.World.PlayTests` ganham referências. Nenhum comportamento das SPEC-0007/0008/0009/0011 muda (somente o componente listener, acima).
- **SPEC-0016:** pode compartilhar o master roteando sua saída de música (a saída do próprio mixer, ou seus sources) para `SoundSystem.Game.MasterGroup`; o volume master então se aplica à música pelo mixer, e `/volume master` a cobre. Nada aqui presume o design dela.
- **Consumidores (SPEC-0014, 0015, 0017):** usam `ISoundLookup` na importação (`SoundCatalogEditor.Load()`), `ISoundCentre` em tempo de execução (`SoundSystem.Centre`) e `FakeSoundCentre` nos testes.
- Os wavs são commitados sob a regra de LFS já existente no repositório (`.gitattributes`: `*.wav filter=lfs`, verificado, §6); os cues são pequenos assets YAML, commitados como texto. O `.gitattributes` permanece inalterado.

## 8. Decisões

| # | Decisão | Alternativas rejeitadas |
|---|---|---|
| D1 | Som 3D do motor configurado a partir de dados; nosso código apenas posiciona sources e o listener | Nosso próprio pan e volume por distância por source (a spec §3 proíbe; custo por frame) |
| D2 | Volume pelos mixers do motor, um asset por volume: `Master.mixer` e `Effects.mixer`, `Units.mixer`, `Ui.mixer`, a saída de cada mixer de categoria roteada para o grupo Master do `Master.mixer`, de modo que master × categoria é feito pelo motor entre assets. O motor permite: um `AudioSource` envia para um `AudioMixerGroup` (`AudioSource.outputAudioMixerGroup`), e um `AudioMixer` tem seu próprio alvo de roteamento (`AudioMixer.outputAudioMixerGroup`, "Routing target", `UnityEngine.AudioModule.xml`), que pode ser um grupo de outro asset de mixer. Cada source carrega base do cue × requisição em `AudioSource.volume`; nosso código escreve níveis de mixer por parâmetros expostos com um único mapeamento 0..1 → dB (0 = −80 dB), somente em tempo de execução (`SetFloat` é false em edit mode), e verifica somente seus valores armazenados (FR-6 (d)). Verificado no play mode do editor: −20 dB master × −20 dB effects = −40 dB (× 0,01), o roteamento persiste após salvar e reimportar; medido num player de desenvolvimento (Windows x64): roteamento preservado, `SetFloat` true, os mesmos produtos, −80 dB silencioso (§6, V16). Os mixers e o `SoundSettings` permanecem em `audio-data`; somente sua carga pelo Addressables num player não foi medida (baixo, R3), observada na aceitação do dono do primeiro build de desenvolvimento (T11.9) | **Fallback, decidido somente se a T11.9 mostrar a cadeia carregada pelo Addressables falhando:** um único asset `Audio.mixer` com um grupo Master e grupos filhos Effects, Units, Ui (um mixer por categoria atendido como grupos de um asset). **Rejeitado:** mixers de categoria separados não encadeados, com o master aplicado por nosso próprio escalonamento do volume de cada source (um segundo caminho de volume no nosso código, redefinido a cada mudança de master, e a SPEC-0016 não poderia compartilhar o master); o produto de volume do source master × categoria × base × requisição sem mixer (o FR-5 agora pede os mixers do motor) |
| D3 | `AssetPostprocessor` num novo assembly `Uninarok.Audio.Editor` | Em `Uninarok.RoImport.Editor` (o FR-3 do PLAN-0002 e `RoArchitectureTests` proíbem hooks ali); um importador somente de menu sem hook (o FR-1 pede "nenhum passo manual"); Presets por pasta (não podem escolher por duração, não podem criar cues) |
| D4 | Wavs no grupo `audio`, `PackSeparately`; todo wav importado com `preloadAudioData = true` nas sample settings (com `loadInBackground` true), de modo que o motor carrega os dados junto com a carga do Addressables; o loader consulta `AudioClip.loadState` (`Loading` não pronto, `Loaded` pronto) e nunca presume `Loaded` na conclusão do handle, com um `LoadAudioData()` apenas como rede de segurança para `Unloaded`. Medido (§6, V18): com `true` um clipe PCM está `Loaded` na conclusão e um clipe Vorbis `Loading` (depois `Loaded` em até 0,02 s); com `false` ambos estão `Unloaded`. Cues, catálogo e configurações em `audio-data` | Um bundle empacotado para todos os wavs (o Addressables só libera memória de bundle quando o bundle inteiro descarrega, então o descarregamento do FR-4 não liberaria clipes); `preloadAudioData` desligado com `LoadAudioData` em toda carga (medido: o clipe está `Unloaded` na conclusão e um clipe PCM precisa de cerca de 0,29 s a mais na primeira carga, uma segunda etapa de carga no nosso código que consome o atraso de carga do FR-4 (3)); tratar a conclusão do handle como pronto (um clipe Vorbis ainda está `Loading` então, medido); definir o obsoleto `AudioImporter.preloadAudioData` |
| D5 | Importação em duas passagens para a regra de duração (`userData` guarda a duração medida; no máximo uma reimportação) | Ler a duração do cabeçalho do wav (parse manual de bytes de arquivo RO, proibido); um bucket fixo por pasta (não é a regra do FR-2) |
| D6 | Curvas e distâncias aplicadas aos sources do pool na criação e na mudança das configurações, a partir de `SoundSettings` | Embutir as curvas no prefab por um passo de editor (duas fontes de verdade; o override dev precisa de uma aplicação em runtime de qualquer jeito); configuração por reprodução (custo, FR-7 (3)) |
| D7 | O centro possui o único `AudioListener` (presente desde o boot, também no título), posicionado no personagem próprio (foco da câmera sem um), yaw da câmera, up = up do mundo; o listener do rig de câmera é removido do código e do prefab por uma tarefa deste plano (revisão do FR-12 da SPEC-0009) | Manter o listener na câmera (lugar errado e gira com a inclinação); desativar o listener da câmera em tempo de execução pela cola (acoplamento oculto; o prefab ainda o carregaria); fazer o listener filho da view do personagem próprio (carrega altura e se perde quando a view é devolvida ao pool ou o personagem muda) |
| D8 | `SoundSettings` carregado de forma síncrona no boot (`WaitForCompletion`, antes da primeira cena); cues e catálogo vêm com ele | Boot assíncrono com um centro "não pronto" (todo consumidor teria de tratar requisições antes da prontidão) |
| D9 | Ambos os ouvidos perto, um ouvido longe, pela curva customizada de **spatial blend** do motor sobre a distância normalizada em todo source 3D: 0 (2D, centrado) até r/s, subindo pelo `BlendShape` das configurações até 1 (totalmente 3D) em p/s, 1 além; o spread permanece 0 e nunca é definido. Medido no editor com 5 / 16 / 20: pan 0,00 a 5 células, 0,14 a 8, 0,35 a 10, 0,76 a 13, 1,00 a 16 (§6) | Uma curva de spread sobre a distância, aberta dentro de r e fechando a 0° em p (sem efeito num clipe mono: um ouvido em toda distância de 2 a 19,5 células com blend 1, medido; todo wav é mono, FR-2); calcular nós mesmos um pan por source com `panStereo` (a spec §3 proíbe matemática de pan própria; custo por frame) |
| D10 | Cues carregados por uma reprodução sem preload entram numa lista on-demand circular limitada (`OnDemandCapacity`, padrão 32), primeiro a entrar, primeiro a sair; uma lista cheia descarrega sua entrada mais antiga (após seu último one-shot terminar); `EndMapScope` a esvazia; cues pré-carregados e de always-preload nunca entram nela | Um hold implícito até a troca de mapa (ilimitado dentro de um mapa); descarregar logo após o fim da reprodução (cada reprodução posterior carregaria de novo e provavelmente perderia o atraso); mantê-lo pela sessão (memória ilimitada); ordem por menos recentemente tocado (o FR-4 (6) nomeia a entrada mais antiga; reordenar a cada reprodução adiciona trabalho por reprodução) |
| D11 | Nomes ausentes registrados num arquivo da `Library` por um hook de editor em `SoundCatalog.MissingNameRecorded` | Um asset commitado (ruído de merge, escrito durante o play); somente em memória (perdido antes de o relatório rodar) |
| D12 | "Som de UI" para a regra de prioridade = `PlayUi`/`StartUi` (o lugar), não a categoria | Por categoria (um cue de categoria UI tocado no mundo superaria tudo) |
| D13 | Espaço de áudio achatado em y = 0 para listener e sources (exigido: medido, um source a altura +8 a 10 células faz pan de 0,51 em vez de 0,35 e é mais baixo, §6) | Alturas reais (o terreno altera volume e pan; a spec §3 diz que altura não faz parte das regras); fazer os sources filhos das unidades (carrega altura; uma view de unidade do pool arrastaria um source) |
| D14 | Cola com o mundo em seu próprio assembly `Uninarok.Audio.World`, anexada em `AfterSceneLoad` | Áudio referenciando World (consumidores em Units criariam um ciclo); editar `WorldBootstrap` ou a cena Bootstrap |
| D15 | `ISoundCentre` estende `ISoundLookup`; um falso implementa ambos | Contratos separados (o FR-10 pede um contrato); importadores de editor dependendo do centro completo |
| D16 | Requisições em buffer por frame e descarregadas na ordem 960 (o dedupe precisa do frame inteiro) | Tocar de imediato na requisição (dedupe do FR-6 (b) impossível) |
| D17 | `System.Random` por centro para escolha de clipe e pitch | `UnityEngine.Random` (estado global compartilhado com outros; sem seed por centro); `Unity.Mathematics.Random` (hoje apenas um pacote transitivo) |
| D18 | Duas famílias de requisição: `PlayAt`/`PlayOn`/`PlayUi` retornam `void` (fire and forget, mescladas, limitadas por cópias); `StartAt`/`StartOn`/`StartUi` retornam um `SoundHandle` (loops, interrompíveis; nunca mescladas, não contadas nas cópias) | Um `Play*` retornando handle para tudo (one-shots mesclados compartilhariam um handle, então parar um pararia outros; todo chamador pagaria por um handle que nunca usa); um flag `loop` nas chamadas fire-and-forget (um loop sem handle só poderia parar na troca de mapa) |
| D19 | O loader mantém exatamente um handle do Addressables por clipe de um cue e o libera uma vez quando nossa própria contagem do cue (holds, entrada on-demand, vozes tocando; `SoundCueTable`) chega a 0, depois o limpa; os requisitantes nunca tocam em handles do Addressables. O estado carregado de um cue é reverificado pelo loader a cada reprodução: handles presentes, cada um `IsValid()` (verificado antes de qualquer leitura de `Status`/`Result`, que lançam exceção num handle inválido), seu clipe não destruído, `loadState` `Loaded` (consultado, `Loading` não é pronto; V18); uma verificação que falha redefine a linha e recarrega pelo caminho sem preload. Base (V15, verificado §6): duas cargas de uma chave compartilham uma operação e uma liberação com outra referência viva deixa ambos os handles válidos; o clipe sobrevive em "Use Asset Database"; a verificação de clipe destruído cobre o script empacotado (não medido) | Um handle do Addressables por requisitante, liberado por requisitante (um handle liberado permanece `IsValid()` enquanto a referência de outro requisitante vive, então a validade não distinguiria liberado de mantido, e uma liberação esquecida ou dupla desequilibra a contagem do Addressables); confiar no próprio flag `Ready` da tabela (uma remoção correndo contra uma requisição estacionada tocaria um clipe liberado); somente a verificação de clipe nulo (em "Use Asset Database" um objeto de clipe liberado sobrevive, V15); medir "Use Existing Build" antes de planejar (constrói todo o conteúdo do Addressables, cerca de 45.000 arquivos de efeito, para um caso que as duas verificações já cobrem) |
| D20 | Os quatro assets de mixer são criados uma vez por um script de editor avulso executado pelo Unity-MCP e não commitado (internos `AudioMixerController.CreateMixerControllerAtPath`, `AudioGroupParameterPath` + `AddExposedParameter`, renomeação do nome exposto por `SerializedObject`, `AudioMixer.outputAudioMixerGroup` público para o roteamento; funcionou na 6000.7.0b7, §6); se falhar no editor em uso, o dono os cria à mão na janela Audio Mixer. Os assets commitados são guardados por `SoundMixerRoutingTests` | Um menu de editor commitado chamando as APIs internas (reflection em tipos internos quebra silenciosamente numa atualização do motor, para um passo executado uma vez); criação manual apenas pelo dono como o plano (mais lenta e propensa a erros para quatro assets e quatro nomes; mantida como fallback) |
| D21 | Um override de sessão contendo todo o `SoundSpatialData` (distâncias, `FallOff`, `BlendShape`, tamanho de célula), editado parte por parte por `/soundrange`, `/soundfalloff` e `/soundblend` a partir de uma cópia dos dados em vigor e limpo por `/soundrange reset`; a forma de blend e a atenuação compartilham uma sintaxe de forma (`linear` ou pontos `x:y`) e um parser (FR-8: distâncias, forma do spatial blend e curva de atenuação editáveis ao vivo) | Manter o `BlendShape` das configurações sob o override (o FR-8 pede a forma ao vivo; ajustar a lei de pan, R1, exigiria uma edição de asset e um domain reload por tentativa); um único comando `/soundspatial` recebendo todas as partes de uma vez (linhas longas para mudar uma parte); escrever as edições no asset de configurações (FR-8: somente na sessão, configurações inalteradas) |
| D22 | (auditoria da T4.5, 2026-12-01) **Estava errado:** o §4.5 decrementava o `Remaining` de um preload somente quando uma linha vira `Ready`, então um cue cuja carga falha (um wav corrompido ou ausente) deixava seu handle nunca concluído e um consumidor aguardando-o (o conteúdo de um mapa durante o carregamento) travava para sempre; o `WaitAsync` pendente de uma requisição liberada e as entradas de espera de suas linhas não estavam especificados. **Alterado** (somente `SoundCueTable`): uma linha que vira `Ready` **ou `Failed`** conta como terminada para toda requisição que a aguarda (aceitação do FR-4: concluído quando o último cue "termina"; a falha continua sendo o único aviso do loader e o descarte do centro na reprodução); as entradas de espera carregam a generation do slot, de modo que um slot liberado e reutilizado por uma nova requisição nunca é decrementado por uma entrada antiga; `Release` (e `EndMapScope`) completa os aguardadores pendentes da requisição; `IsDone` de um handle liberado ou inválido é true (nada resta a esperar); as conclusões de `WaitAsync` só rodam depois que a tabela está consistente, porque uma continuação pode chamar de volta a tabela de forma síncrona. A tabela também expõe um `State(cue)` somente leitura para requisições estacionadas, que nunca carrega nem lista um cue (de modo que um cue removido durante a carga permanece descarregado e sua requisição estacionada é descartada, §4.5), e `VoiceStarted`/`VoiceEnded` recebem um flag `fireAndForget` para `Copies` | Contar somente `Ready` (trava numa carga falha); falhar o aguardador com uma exceção (todo consumidor precisaria de um try/catch para uma condição esperada) |
| D23 | (auditoria da T5.5, 2026-12-01) **Estava errado:** o flush verificava o limite de cópias (regra 4) somente quando uma requisição era pedida; requisições estacionadas por um cue carregando em vários frames passavam cada uma por ela enquanto `Copies` era 0 e todas iniciavam no frame em que o cue virou `Ready`, de modo que mais de `MaxCopies` cópias podiam tocar ao mesmo tempo (FR-6 (c)), empilhadas no mesmo frame; e requisições estacionadas de um cue descarregado por `EndMapScope` ficavam esperando, de modo que uma recarga no mapa seguinte podia tocar a requisição do mapa antigo. **Alterado** (somente `SoundCentre`): uma requisição estacionada retomada verifica `Copies(cue) < MaxCopies` de novo (`DroppedCopies` caso contrário) e se mescla a uma voz fire-and-forget do mesmo cue já iniciada nesse frame (FR-6 (b), não contada); toca somente enquanto `now ≤ deadline` e o loader confirma `Ready`; `EndMapScope` descarta (`DroppedLoads`) as requisições estacionadas cujo cue ele deixou `Unloaded`. As regras 2 e 3 (mudo, silencioso) permanecem no momento do pedido, como diz o FR-6 (d). `LoadFailures` conta cada carga que a tabela vê virar `Failed` | Verificar toda regra somente quando pedida (excede o limite de cópias); reverificar mudo e distância silenciosa na retomada (o FR-6 (d) as julga quando pedidas); mesclar requisições estacionadas no momento de estacionar (uma requisição posterior herdaria um prazo anterior) |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| R1 Resolvido em parte: o spread é rejeitado para clipes mono e a curva de spatial blend dá centrado dentro de r e um ouvido em p (medido, §6, D9). Restante: a lei de pan entre r e p (0,14 a 8, 0,35 a 10, 0,76 a 13 células com a forma linear) pode não soar certa de ouvido | `BlendShape` é dado (FR-12), então o dono ajusta a subida sem mudança de código; V1 de ouvido; se nenhuma forma soar certa, **decisão humana** (aceitar a lei de pan do motor) |
| R2 **Fechado.** Com rolloff `Custom` o motor ignora `minDistance` para o nível (medido, §6: 0,1577 / 0,1566 / 0,1569 para 1 / 5 / 10 a 10 células) | A curva é construída plana (1) até r/s, de modo que o volume total dentro de r vem só da curva; `minDistance` ainda é definido como r (inofensivo, e correto se um modo não customizado for usado um dia) |
| R3 **Fechado, medido e aceito.** A cadeia entre assets funciona no editor (multiplica, o roteamento persiste após salvar e reimportar) e num player de desenvolvimento (roteamento preservado, `SetFloat` true, produtos como no editor, −80 dB silencioso; §6, V16). Restante, baixo: a cadeia com os mixers carregados pelo Addressables num player (o player medido os referenciava a partir da cena) | Os mixers e o `SoundSettings` permanecem em `audio-data`; a aceitação do dono do primeiro build de desenvolvimento (tarefa T11.9: master em 0 silencia um source units, units em 0 deixa effects audível) o observa; nenhuma decisão de fallback é necessária a menos que isso falhe (então o fallback de um asset da D2, entrada do §8 primeiro); `SoundMixerRoutingTests` impedem que o roteamento quebre silenciosamente |
| R4 Uma view de unidade do pool reutilizada para outra unidade no mesmo frame mantém anexado um som seguido | O seguimento para na desativação; a reutilização dentro de um frame é rara; a SPEC-0017 pode parar os loops de uma unidade ao sumir |
| R5 Normalização Unicode de nomes de arquivo coreanos (NFC vs NFD) entre o sistema de arquivos e os dados decodificados do cliente | `SoundKeyTests` incluem um nome coreano; o relatório lista nomes pedidos e ausentes, de modo que uma divergência fica visível |
| R6 Peculiaridades do `AudioMixer.SetFloat`: retorna false em edit mode (verificado, §6), um parâmetro uma vez definido sai do controle de snapshots, e com o áudio desativado o efeito da chamada não pode ser observado | Níveis escritos somente em tempo de execução, no primeiro `Tick` e em cada mudança; nenhum snapshot é usado; o FR-6 (d) e a lista de debug dependem dos nossos valores armazenados, nunca de `GetFloat`; os testes offline usam `FakeSoundMixerLevels`, e `AudioMixerLevels` é coberto por `AudioMixerLevelsPlayTests` no play mode do editor; o caso de áudio desativado (V16 (b)) não é medido e não altera nenhuma lógica: nossos valores armazenados decidem, e um retorno `false` dá um aviso |
| R7 Uma cena ou teste que constrói o rig de câmera sem o boot de áudio fica sem listener (o aviso "no audio listener" da Unity), ou um listener perdido reaparece (uma variante de prefab, uma câmera de cena) | O listener do centro existe desde `BeforeSceneLoad` em toda sessão de play; `SoundListenerPlayTests` afirma exatamente um listener com o rig presente; `RoCameraRigListenerTests` falha se o rig ganhar um de novo; testes EditMode não tocam áudio |
| R8 A importação em duas passagens dobra o tempo da primeira importação de ~2.500 wavs | Somente uma vez; importações posteriores conferem com a duração armazenada |
| R9 2.500 bundles em `audio` (um por wav) | Somente bundles locais; o V12 mede o tamanho do catálogo e o tempo de carga; fallback: empacotar por subpasta com `UnloadAudioData` na liberação (entrada do §8 primeiro) |
| R10 O FR-6 (d) descarta um loop com handle requisitado além da distância silenciosa, ou enquanto o master ou o volume de sua categoria é 0: ele nunca inicia quando o listener se aproxima ou o volume é elevado de novo (seu handle reporta não tocando) | Conforme a spec; `IsPlaying` permite a um chamador ver; anotado para a futura spec de sons de mapa e para o dono do pacote de som do servidor |
| R11 `WaitForCompletion` no boot trava o primeiro frame | Somente configurações, categorias, catálogo e SOs de cue (nenhum clipe); medido na captura do V14 |
| R12 Um mapa com mais de `OnDemandCapacity` cues distintos não pré-carregados em uso intenso os remove e recarrega em sequência (reproduções descartadas além do atraso de carga) | O tamanho é dado (FR-12); a lista F8 mostra o preenchimento e `DroppedLoads`; os consumidores pré-carregam o que mostram (FR-4 (2)) |
| R13 **Aceito, pequeno.** Enquanto o spatial blend está abaixo de 1 (entre r e p) o som é ouvido um pouco mais alto que a curva `FallOff` sozinha: medido (§6, V17; clipe mono, padrões 5 / 16 / 20, forma linear) dentro de cerca de 0 a 17 % (cerca de 1,4 dB) da curva, por exemplo 0,186 vs 0,159 a 13 células e 0,331 vs 0,317 a 8 células; o motor mantém a atenuação enquanto blend < 1 (em r o blend é 0 e o nível 1 de qualquer modo; de p em diante o blend é 1 e a curva vale exatamente) | Aceito como a atenuação do motor; as curvas construídas (verificações offline do FR-7) não são afetadas; o V17 permanece como verificação de ouvido e medida (repetir se os padrões ou formas mudarem muito). **Fallback** se o dono ouvir um solavanco: pré-compensar a curva de rolloff onde o blend está abaixo de 1 (uma mudança de curva em tempo de construção em `SoundSpatial.Build`, ainda sem matemática por source; entrada do §8 primeiro) |
| R14 Os assets de mixer são feitos com APIs internas de editor (D20) que uma versão posterior do motor pode mudar | Executado uma vez, script não commitado; os próprios assets usam somente o formato público; a criação manual pelo dono é o fallback |

## 10. Rastreabilidade

| FR | Seções do plano |
|---|---|
| FR-1 | 1, 2, 3, 4.3, 4.4, 4.2 (nomes ausentes), 6 (`SoundImportPostprocessTests`, `SoundCuePlanTests`, `SoundCatalogBuilderTests`, `SoundImportReportTests`, `SoundAddressablesTests`, V13), 7, D3, D4, D5, D11, R8 |
| FR-2 | 1, 4.3 (configurações, `preloadAudioData` nas sample settings, mix-down mono do motor), 6 (`SoundImportRuleTests`, `SoundImportPostprocessTests`, `SoundImportReportTests`, V18), D4, D5 |
| FR-3 | 2, 4.2, 4.4, 4.10 (nomes digitados), 6 (`SoundKeyTests`, `SoundCatalogLookupTests`, `SoundCatalogBuilderTests`), D11, D15, R5 |
| FR-4 | 2, 4.1 (`OnDemandCapacity`), 4.5 (preload, liberação pelo requisitante, lista on-demand, validade), 4.6, 4.9, 5, 6 (`SoundPreloadTests`, `AddressablesSoundClipLoaderPlayTests`, V14, V15, V18), D4, D8, D10, D19, R11, R12 |
| FR-5 | 2, 3 (mixers), 4.1 (saída de categoria, volumes padrão), 4.6 (requisições fire-and-forget e com handle, roteamento, volumes), 4.7 (layout dos mixers, criação, mapeamento), 4.8 (UI 2D, seguir), 4.9, 6 (`SoundCentrePlayTests`, `SoundMixerLevelTests`, `SoundMixerRoutingTests`, `AudioMixerLevelsPlayTests`, resultados de mixer verificados no editor, V16), 7 (mixers, SPEC-0016), D2, D12, D18, D20, R3, R4, R6, R14 |
| FR-6 | 1 (contagens de vozes nas configurações do projeto), 4.5 (cópias), 4.6 (descartes do flush, mesclagem somente para fire and forget), 4.7 (prioridade, personagem próprio por identidade de unidade), 6 (`SoundCentrePlayTests`, `SoundPoolTests`, V8, V9), D12, D16, D18, R10 |
| FR-7 | 1, 2, 3 (rig de câmera), 4.1 (`SoundSpatialData` com `BlendShape`), 4.6 (configuração do pool 3D), 4.8 (curvas de spatial blend e rolloff, achatamento, listener), 4.9, 6 (`SoundSpatialTests`, `SoundListenerRuleTests`, `SoundListenerPlayTests`, `RoCameraRigListenerTests`, `SoundCellSizeTests`, resultados espaciais verificados no editor, V1 a V7, V11, V17), 7 (rig de câmera), D1, D6, D7, D9, D13, R1, R2, R7, R13 |
| FR-8 | 2 (comandos dev), 3, 4.6 (membros dev: `SetSpatialOverride` carregando distâncias, `FallOff` e `BlendShape`, `SpatialInForce`), 4.7 (volumes armazenados), 4.10 (`/volume` nos mixers, `/soundrange`, `/soundfalloff` e `/soundblend` reconstruindo as curvas de rolloff e blend nos sources tocando, parser de forma, lista de debug com valores de blend e atenuação nas curvas em vigor, preenchimento on-demand e volumes de mixer), 6 (`SoundCommandParseTests`, `SoundDevPlayTests`, casos de override de `SoundSpatialTests`, V6, manual), D6, D9, D21 |
| FR-9 | 1, 4.6 (trabalho por frame, marcadores), 4.8, 4.10 (`SoundLoadDriver`), 5, 6 (`SoundAllocationTests`, caso de alocação de `SoundKeyTests`, caso de consulta de `SoundPreloadTests`, captura manual) |
| FR-10 | 1, 3, 4.7 (`ISoundMixerLevels`; `AudioMixerLevels` não testável offline, `SetFloat` false em edit mode), 4.8 (curvas em distâncias dadas), 4.11 (centro falso registrando fire and forget ou handle, loop, stop; `FakeSoundMixerLevels`), 5, 6 (todos os testes EditMode, `SoundSpatialTests`, `SoundMixerLevelTests`, `SoundMixerRoutingTests`, `FakeSoundCentreSampleTests`, `SoundAudioDisabledTests`, `AudioArchitectureTests`, V10), D15 |
| FR-11 | 4.1, 4.4, 4.5, 4.6 (escolha de clipe e pitch, cópias fire-and-forget), 6 (`SoundCentrePlayTests`, `AddressablesSoundClipLoaderPlayTests`, V12), D4, D17, D18 |
| FR-12 | 4.1 (volumes padrão, tamanho on-demand, dados espaciais: distâncias, `FallOff`, `BlendShape`, tamanho de célula), 4.6 (volumes no início, primeiro `Tick`), 4.7 (mapeamento), 4.8 (validação), 6 (`SoundCentrePlayTests`, `SoundMixerLevelTests`, `SoundSpatialTests`, `AudioMixerLevelsPlayTests`), D2, D6, D9, D10, R1 |

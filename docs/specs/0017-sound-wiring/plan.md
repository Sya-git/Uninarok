# PLAN-0017: Sons de unidades e de combate

| Implements | [spec.md](spec.md) | Status | Implementing | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

Base: centro de áudio do [PLAN-0013](../0013-audio/plan.md), `UnitView` do [PLAN-0009](../0009-unit-display/plan.md), `CombatTimeline` do [PLAN-0011](../0011-combat/plan.md), leitura de tabelas do [PLAN-0008](../0008-sprite-catalog/plan.md). Caminhos relativos a `Uninarok-client/Assets/`.

## 1. Restrições e premissas

Base para FR-1 a FR-6.

- **Só Unity e o que já existe:** o centro de áudio toca, junta sons iguais do mesmo instante, carrega e libera. Nenhum pacote novo.
- **Código próprio** apenas para saber em que quadros a animação entrou (D1). As unidades não usam `Animator` nem `AnimationEvent`.
- O catálogo resolve o nome do evento direto (com ou sem `.wav`, sem diferenciar maiúsculas). Nome ausente gera um aviso e silêncio.
- O centro e o importador usam o catálogo de `SoundSettings`, que é `Data/Audio/SoundCatalog.asset` (o que o sync de sons gera).
- `weapontable.lub` é bytecode. É lido só por `RoLubReader`. A tabela atual tem uma linha para cada tipo de 0 a 30. Para a mão nua ela diz `_hit_mace.wav`, que não é usado (D7).
- Um `SoundCue` já aceita vários clipes e o centro sorteia um a cada vez que toca.
- A animação de ataque de mão vazia não nomeia som em nenhum corpo de jogador; o som do golpe vem da tabela (FR-6).
- API da Unity só na thread principal.

## 2. Arquitetura

Satisfaz FR-1 a FR-6.

```mermaid
flowchart LR
  subgraph ED["Editor"]
    LUB["weapontable.lub"] --> IMP["RoWeaponHitSoundImporter"]
    IMP --> TAB["WeaponHitSounds.asset"]
  end
  subgraph RUN["Runtime"]
    CLK["UnitClock<br/>quadros em que entrou"] --> VIEW["UnitView<br/>FrameEvent, PartsLoaded"]
    VIEW --> US["UnitSounds"]
    TL["CombatTimeline<br/>HitShown"] --> US
    US --> CEN["SoundCentre"]
  end
  TAB --> SET["SoundSettings"]
  SET -->|"preload de sessão"| CEN
  SET --> US
```

## 3. Assemblies e layout de arquivos

Satisfaz FR-1 a FR-6. Nenhum assembly nem referência nova.

| Assembly | Arquivos |
|---|---|
| `Uninarok.Units` | `UnitClock.cs`, `UnitView.cs` |
| `Uninarok.Audio` | novo `Scripts/Audio/Data/WeaponHitSounds.cs`; `SoundSettings`, `SoundSystem` |
| `Uninarok.World` | `Combat/CombatTimeline.cs` |
| `Uninarok.World.View` | novo `Scripts/World/View/Sounds/UnitSounds.cs`; `WorldPresenter`, `WorldBootstrap`, `Combat/CatalogWeaponTypes` |
| `Uninarok.RoImport.Core` | novo `Core/Catalog/Tables/RoWeaponHitTable.cs` |
| `Uninarok.RoImport.Editor` | novo `Editor/Audio/RoWeaponHitSoundImporter.cs` (em `Editor/RoImport/`) |

Assets: `Settings/Audio/WeaponHitSounds.asset` e `Settings/Audio/HitFist.asset`, criados pelo importador e **editáveis à mão**. A pasta já está no grupo `audio-data`.

## 4. Contratos dos componentes

### 4.1 Quadros em que a animação entrou

Satisfaz FR-2.

```csharp
// UnitClock, válidos após cada Advance (a assinatura dele não muda)
public int Entered { get; }          // posições atravessadas, no máximo um ciclo
public bool Started { get; }         // inclui a primeira posição após Play
public int EnteredFrame(int k);      // quadro do corpo da k-ésima posição, 0 = a atual
public void Freeze(int frame);       // pose de cast: congela sem anular a entrada
```

| Situação | `Entered` |
|---|---|
| Primeiro `Advance` após `Play` | conta a posição inicial |
| `Loop` | uma por quadro passado, inclusive a volta (loop de um quadro também) |
| `OnceHold`, `OnceEnd` | até o último quadro; parado nele, 0 |
| `FitMs` | pelo tempo, com a contagem da ação atual; virar não cria entrada |
| Após `SetFrame` | 0 (quem já morreu ao aparecer não soa) |
| Fatia da ação (`SliceFirst`, `SliceCount`) | só os quadros da fatia; `EnteredFrame` já soma `SliceFirst` |

### 4.2 Eventos da unidade

Satisfaz FR-1, FR-2, FR-3.

```csharp
// UnitView
public event Action<UnitView, string> FrameEvent;   // agora de todas as partes desenhadas
public event Action<UnitView> PartsLoaded;          // fim de OnLoaded
public SpriteAnimation AnimationOf(PartSlot slot);  // null sem a parte
```

- `Step` emite os eventos depois de compor e antes de `AnimationEnded`.
- `PlayFrozen` passa a usar `Freeze` no lugar de `SetFrame`.
- Para cada posição de 4.1 e cada parte desenhada, o quadro da parte vem de `UnitClock.PartFrame`. O `EventId` dele é emitido.
- Jogador parado ou sentado (quadro = direção da cabeça): as partes emitem só quando `Started`. Headgear animado emite a cada tick.
- `UnitView` deixa de assinar `SpriteActor.FrameEvent`. Assim, mudança de direção, câmera ou visual não emite nada.
- Nada aloca.

### 4.3 `UnitSounds`

Satisfaz FR-1, FR-3, FR-5.

```csharp
public sealed class UnitSounds
{
    public UnitSounds(ISoundCentre centre, SoundCategory category, WeaponHitSounds hits);
    public void OnFrameEvent(UnitView view, string name);
    public void Preload(UnitView view);
    public void ForgetPreloads();
    public void PlayHit(UnitView target, int hit);      // target nulo: nada
    public void PlayBareSwing(UnitView attacker);       // FR-6
}
```

- `hits` nulo (centro vazio): `PlayHit` e `PlayBareSwing` não fazem nada.
- `OnFrameEvent`: só nomes terminados em `.wav` (comparação ordinal, sem diferenciar maiúsculas); `TryResolve`; `PlayOn(cue, view.transform, category)`. Sons iguais no mesmo instante o centro já junta.
- `Preload`: junta os `.wav` de `Events` das partes e pede `PreloadScope.Map`. Cada `SpriteAnimation` é pedida uma vez por mapa. Ninguém espera a carga.
- `ForgetPreloads`: limpa esse registro. A liberação é do `EndMapScope`, já ligado na troca de mapa.

Ligação:

- `WorldPresenter.Sounds` (opcional). `NewView` assina os dois eventos da view com métodos do próprio presenter, que leem `Sounds` na hora da chamada: 64 views nascem no construtor, antes de `Sounds` existir.
- `Show` de uma unidade sem movimento em curso (`Kind` `None`) guarda em `_motionVersions[slot]` a versão atual da timeline, e não 0. Sem isso, um morto num slot reaproveitado cai de novo e soa.
- `Show` chama `Preload`, porque a view própria é mantida entre mapas e não recarrega.
- `ReleaseAll` chama `ForgetPreloads`.
- `WorldBootstrap.UsePresenter` cria `UnitSounds(SoundSystem.Centre, SoundSystem.UnitsCategory, SoundSystem.WeaponHits)`.

### 4.4 Tabela de sons de acerto

Satisfaz FR-4.

```csharp
// Uninarok.Audio
public sealed class WeaponHitSounds : ScriptableObject
{
    public const int None = -1, NonPlayer = -2, Types = 31;   // tipos 0..30; 0 = mão nua

    [Serializable]
    public struct Row
    {
        public string Name;          // "WEAPONTYPE_SWORD": rótulo no inspector
        public SoundCue Sound;       // o que toca; editável
        public SoundCue Imported;    // o que a última importação trouxe
    }

    public Row[] Rows;                     // índice = tipo
    public SoundCue NonPlayerSound;        // vazia; o importador não toca nela
    public Row BareSwing;                  // golpe de mão vazia (FR-6)
    public SoundCue Of(int hit);           // null: silêncio
    public IReadOnlyList<SoundCue> Cues(); // as não nulas, BareSwing e NonPlayerSound incluídas
    public void Import(int type, string name, SoundCue fresh);
    public void ImportBareSwing(SoundCue fresh);   // mesma regra de Import
}

// Uninarok.RoImport.Core.Catalog.Tables
public static class RoWeaponHitTable
{
    public static bool TryRead(string lua, out IReadOnlyList<(int Type, string Name, string Wav)> rows, out string reason);
}
```

- `Import`: se `Sound == Imported`, a linha não foi editada e recebe `fresh`. `Imported = fresh` sempre. Uma linha esvaziada à mão continua vazia.
- Menu `Tools/Ragnarok/Audio/Import Weapon Hit Sounds`. Lê `Weapon_IDs` e `WeaponHitWaveNameTable` pelo `IRoSource` e `RoLubReader` (cp949), e resolve cada wav no `SoundCatalog`.
- Linha 0 (mão nua): recebe a cue `Settings/Audio/HitFist.asset`, com os clipes `_hit_fist1.wav` a `_hit_fist4.wav` e a categoria das unidades. O importador cria a cue se faltar e não a regrava.
- `BareSwing` recebe a cue de `attack_fist.wav`, resolvida no `SoundCatalog`.
- Cria o asset se faltar e preenche `SoundSettings.WeaponHits` se estiver vazio. Rodar de novo sem mudanças não altera nada. Linha em [editor-tools.md](../../editor-tools.md) no mesmo commit.
- Tipo sem entrada ou wav ausente: linha vazia, com aviso para o wav. Tipos acima de 30 são ignorados. Tabela ilegível: um aviso e o asset não muda.

No áudio:

```csharp
// SoundSettings
public WeaponHitSounds WeaponHits;
// SoundSystem (null com o centro vazio)
public static WeaponHitSounds WeaponHits { get; }
public static SoundCategory UnitsCategory { get; }    // SoundSettings.DefaultCategory
```

`SoundSystem.Boot` pede `WeaponHits.Cues()` em `PreloadScope.Session`. Uma linha trocada com o jogo rodando carrega sob demanda.

### 4.5 Som de acerto

Satisfaz FR-5.

```csharp
// IWeaponTypes
void HandTypesOf(int job, int right, int left, out int first, out int second);
// CombatTimeline
public event Action<uint, int> HitShown;   // alvo, linha da tabela
```

`Add` decide a linha de cada mão no momento do golpe e a guarda no `PendingHit`:

| Atacante | Primeira mão | Segunda mão |
|---|---|---|
| Jogador | tipo da arma direita; sem ela, o da esquerda; sem ambas, 0 | tipo da arma esquerda; sem ela, o da primeira (D5) |
| Não jogador | `NonPlayer` | `NonPlayer` |
| Desconhecido | `None` | `None` |

- `Show` dispara `HitShown` só para número `Normal` ou `Critical` com valor maior que 0. `Total`, `Miss`, `Lucky` e `Heal` não soam.
- Golpes de skill (`AddSkillBlow`, `HoldSkillBlow`) guardam `None`.
- Flecha: o som sai com o número, porque nasce em `Show`.
- Sem catálogo de sprites, o jogador usa a linha 0.
- `WorldBootstrap.Connect` assina `HitShown` logo após `UseCombat`. O presenter ainda não existe ali: o handler o lê na hora da chamada e faz `PlayHit(presenter.ViewOf(alvo), linha)` por `presenter.Sounds`.

### 4.6 Som do golpe de mão vazia

Satisfaz FR-6.

- `CombatTimeline`: `UnitMotion` ganha `bool BareSwing`. Só `Add` (ataque normal) o liga, quando o atacante é jogador e o tipo das duas mãos é 0. Os movimentos de skill ficam com `false`.
- `WorldPresenter`: ao iniciar a animação de um `MotionKind.Attack` com `BareSwing`, chama `Sounds.PlayBareSwing(view)`.
- O som sai no início do movimento, acertando ou errando.

## 5. Threading e ciclo de vida

Satisfaz FR-3, FR-4.

- Tudo na thread principal. A carga dos clipes é a assíncrona do Addressables.
- Sons de animação vivem no escopo `Map`. Sons da tabela vivem no escopo `Session`.
- Um som já tocando segue até o fim, mesmo que a unidade saia.
- Nada aloca por frame. Há alocação só ao carregar uma animação nova no mapa.

## 6. Plano de testes

Satisfaz FR-1 a FR-6. Rodam sem servidor e sem dispositivo de áudio. Um teste ignorado por falta de dados não conta como aprovado.

| Testes | Cobrem | Dados externos |
|---|---|---|
| `UnitClockTests` (ampliado): cada linha da tabela de 4.1 | FR-2 | não |
| `UnitViewSoundEventTests`: todas as partes; três ciclos, três eventos; quadro pulado; virar e trocar visual não repetem; parado | FR-1, FR-2 | sim (catálogo de sprites) |
| `UnitSoundsTests`: `atk` ignorado; ausente em silêncio; categoria; preload uma vez por mapa; `PlayHit` com linha vazia, alvo nulo, `hits` nulo e não jogador; zero alocação com um centro contador | FR-1, FR-3, FR-5 | só o preload (catálogo de sprites) |
| PlayMode `WorldPresenterPlayTests` (ampliado): preload ao aparecer, também da view própria após troca de mapa; view pré-criada soa; morto em slot reaproveitado não cai nem soa | FR-1, FR-3 | sim (catálogo de sprites) |
| PlayMode `WorldBootstrapPlayTests` (ampliado): um número de dano toca o som no alvo, num centro falso | FR-5 | sim (catálogo de sprites) |
| `RoWeaponHitTableTests`: texto Lua sintético | FR-4 | não |
| `RoWeaponHitTableDataTests`: arco → `_hit_arrow.wav`, no catálogo de `SoundSettings` resolvem todo wav da tabela, os quatro `_hit_fist` e `attack_fist.wav` | FR-4, FR-6 | sim |
| `WeaponHitSoundsTests`: reimportação mantém edição e linha esvaziada; `Of`; `Cues` | FR-4 | não |
| `SoundPreloadTests` (ampliado): cues da tabela sobrevivem a `EndMapScope` | FR-4 | não |
| `CombatTimelineTests` (ampliado): um por número, no momento dele; duas mãos; não jogador; miss, lucky, zero, total e skill sem som | FR-5 | não |
| `CatalogWeaponTypesTests` (ampliado): `HandTypesOf`, incluindo katar | FR-5 | sim |
| `CombatTimelineTests` (ampliado): `BareSwing` no jogador sem arma, também no miss; não com arma, skill ou monstro | FR-6 | não |
| PlayMode `WorldPresenterPlayTests` (ampliado): o soco toca ao iniciar o movimento, uma vez | FR-6 | sim (catálogo de sprites) |

- **Testes junto:** cada componente e seus testes saem na mesma tarefa.
- **Manual (dono):** a luta com o poring em prt_fild08, de ouvido.
- Rodar só os testes da tarefa.

## 7. Migração e compatibilidade

Satisfaz FR-1, FR-4, FR-5, FR-6.

- Sprites, cenas e cues não mudam. Nada precisa de reconversão.
- Os fakes de `IWeaponTypes` nos testes ganham `HandTypesOf`.
- O asset e a referência em `SoundSettings` vão num commit próprio, após rodar o importador.
- **PLAN-0016** também altera `SoundSettings`, `SoundSystem`, `WorldBootstrap`, `Editor/RoImport/Editor/Audio/` e `editor-tools.md`. As mudanças só somam campos e membros; vale qualquer ordem, com merge manual.

## 8. Decisões

| # | Decisão | Rejeitado e motivo |
|---|---|---|
| D1 | Os eventos saem do `UnitClock`, pelo tempo | Ampliar `SpriteActor.ShowFrame`: ele só vê o quadro desenhado, perde os pulados e repete ao trocar os dados. `AnimationEvent`: as unidades não usam `Animator` |
| D2 | Juntar sons iguais fica com o centro (uma vez por frame) | Deduplicar na `UnitView`: duplicaria o centro |
| D3 | Tabela e categoria chegam pelo `SoundSettings` | Referência direta em `CombatSettings` ou `WorldSettings`: no build, a cena levaria uma cópia da categoria, do mixer e das cues, fora do bundle, e o volume não valeria nela |
| D4 | A linha guarda o som atual e o importado | Marcar "editado" à mão: fácil de esquecer. Guardar a tabela no job de composição: ele regrava o asset inteiro |
| D5 | (Dono, 2026-12-08) Mão sem arma usa o tipo da arma que existe; no katar, o segundo número usa o tipo do katar | Linha 0: o segundo número de um katar soaria como soco |
| D6 | `Total` não soa | Contá-lo: é a soma dos números, não um golpe, e nasce junto deles |
| D7 | (Dono, 2026-12-08) A mão nua usa uma cue com os quatro sons de soco, sorteados | `_hit_mace.wav` da tabela do cliente: os sons de soco existem nos dados e o roBrowserLegacy os sorteia. Sortear na tabela de acerto: o `SoundCue` já faz isso |
| D8 | (Dono, 2026-12-08) O soco toca `attack_fist.wav` no início do movimento | No quadro do impacto: pediria um agendamento só para este som. Evento na animação: os ACT não têm e não são editados |

## 9. Riscos

- **Limite do centro.** Muitos monstros iguais ficam limitados a `MaxCopies` por cue (4).

## 10. Rastreabilidade

| FR | Seções do plano |
|---|---|
| FR-1 | 4.2, 4.3, 6, 8 (D1, D2) |
| FR-2 | 4.1, 4.2, 6, 8 (D1) |
| FR-3 | 4.2, 4.3, 5, 6 |
| FR-4 | 3, 4.4, 5, 6, 7, 8 (D3, D4, D7) |
| FR-5 | 4.3, 4.5, 6, 7, 8 (D5, D6) |
| FR-6 | 4.3, 4.4, 4.6, 6, 8 (D8) |

# PLAN-0009: Exibição de Unidades e Câmera

| | |
|---|---|
| **Implements** | [spec.md](spec.md) (SPEC-0009, aprovada em 2026-11-21; revisões de 2026-11-23 aprovadas em 2026-11-23: FR-1 e FR-15 alterados, FR-17 e FR-18 adicionados) |
| **Status** | Implemented (revisão 2026-11-23, aprovada pelo dono em 2026-11-23: §4.11 duas mãos, §4.12 presets do compositor, D31 a D40, R12 a R17, as notas marcadas "Revisão 2026-11-23"); o restante Implemented (2026-11-22; aprovado pelo dono em 2026-11-21; §4.10, FR-16, aprovado em 2026-11-22) |
| **Audience** | Arquitetos, desenvolvedores seniores, agentes de IA |

> Este arquivo define **como**. Os IDs de requisitos (`FR-n`) referem-se a `spec.md`. Um sprite (sheets, animações, paletas, `SpriteActor`, `SpriteSystem`, `Uninarok/RoSprite`) é o [PLAN-0007](../0007-spr-act-pal-sprites/plan.md); encontrar sprites por id (`SpriteCatalog`, entradas, o leitor de lub) é o [PLAN-0008](../0008-sprite-catalog/plan.md); cenas de mapa e `MapData` são o PLAN-0005/0006. Este plano adiciona a camada acima deles: **uma aparência (ids) → partes carregadas → uma unidade composta, voltada para a câmera**, mais a câmera que olha para ela. As regras de composição tiradas das tabelas do cliente estão documentadas em [composition-reference.md](composition-reference.md) (escrito em T0.2, normativo para o seu tópico, atualizado no mesmo commit do código que o usa).

## 1. Restrições e premissas

- **Um pacote novo, nenhuma biblioteca de terceiros.** `com.unity.cinemachine` (3.x, decisão do dono 2026-11-21; a versão exata é a mais nova do registro que resolve e compila sem warnings no Unity 6000.7.0b7, verificada em T0.1, como o PLAN-0008 fez para o Addressables) controla a câmera (§4.7, D8). **Resultado de T0.1 (2026-11-22):** 6.7.0, a única versão que o registro oferece para este editor: a API do Cinemachine 3 sob o número de versão do editor (`CinemachineCamera`, `CinemachineOrbitalFollow`, namespace `Unity.Cinemachine`); compila sem warnings (D14). A entrada usa `com.unity.inputsystem` 6.7.0 (já no manifest); a renderização continua sendo sprites URP com `Uninarok/RoSprite`.
- **O runtime nunca lê arquivos lub.** As tabelas de composição do cliente (ordem de desenho, offsets, correções de montaria, prioridades de headgear, escalas de sombra) são lidas em tempo de importação pelo leitor do PLAN-0008 e escritas em um único asset (§4.1). O jogo lê apenas esse asset e o catálogo.
- **Redação da spec a alinhar (dono):** a spec §6 diz "esta spec não adiciona nenhuma importação nova". As tabelas de composição precisam vir de algum lugar em tempo de execução, então este plano adiciona uma pequena importação de tabelas (um asset, segundos de execução, D1). Nenhum sprite é importado. A leitura pretendida é "nenhuma importação nova de sprite"; o dono confirma antes de a spec ser aprovada.
- **Regras puras, componentes finos.** Direção, ordem de desenho, anexação e relógios são C# puro (núcleo de `Uninarok.Units`, sem `MonoBehaviour`) e testados em EditMode com dados sintéticos. Os componentes apenas copiam resultados para os renderers.
- **Um único loop de atualização para todas as unidades**, como o `SpriteSystem` (PLAN-0007 D4): nenhum `Update` por unidade ou por parte.
- **Fatos usados** (sprite-catalog.md §1, lidos em 2026-11-21 com um dump de bytecode, a confirmar em T0.2): `tb_layer_priority.lub` dá uma prioridade de desenho por view id de headgear (`Default_Mid 100`, `Default_Top 200`, `Default_Bottom 300`, `Default_Robe 400`, por item `Default`, opcionalmente por `Direction`, `isIgnoreRiding`); `spreditinfo/*layerdir_*.lub` dão, por job e índice de action do arquivo, listas de números de frame (os frames em que uma camada troca); `_2dlayer_headtobody.lub` guarda linhas de 5 números (sexo, job, action, …); `ridingspreditinfo.lub` é uma lista de chamadas `SetHeadSprEditInfo(job, firstAction, lastAction, …, dx, dy)` e `SetBodySprEditInfo(...)`; `offsetitempos.lub` são chamadas `OffsetItemPos.AddOffset…(viewId, direction, {x, y})` com uma variante Doram; `transparentitem.lub` tem linhas de (view id, r, g, alpha); `spriterobename.lub` guarda `RobeTopLayer`; `shadowtable.lub` dá a 987 job ids uma escala de sombra (`ReqshadowFactor` retorna −1 para um id não listado, o que significa o padrão 1). O significado exato de cada coluna é trabalho de T0.2; o plano fixa a forma dos dados, não os números do cliente.
- **Direções.** A direção no mundo é `UninarokDirection`. A direção de action do sprite é a direção mostrada (§4.3). O deslocamento entre a direção de rede 0 e a frente do sprite (a action de direção 0 fica de frente para o observador, preview do PLAN-0007) é verificado em T0.3 contra uma captura real e o cliente original, e registrado em `UninarokPosition.md` (R1).
- **Decidido pelo dono (spec §7):** o relógio do corpo conduz todas as partes (OQ-4); setores de 45° com bordas em ±22.5° (OQ-2); câmera em perspectiva a 15° (OQ-6); controles do roBrowser, valores do cliente medidos lado a lado (OQ-1); orçamento de 100 jogadores + 200 monstros ≤ 2 ms (OQ-3); doram e montarias no conjunto de referência (OQ-5).
- Escala: um cubo de chão = 1 unidade Unity (SPEC-0002 FR-7); uma célula é 0.5 u; uma unidade de mundo do Ragnarok é 0.1 u. Os pixels do sprite usam o `PixelsPerUnit` da animação (PLAN-0007).
- **Revisão 2026-11-23 (FR-1, FR-15, FR-17, FR-18).** As seções implementadas não são reescritas: a revisão está na nova §4.11 (duas mãos) e §4.12 (presets do compositor), em notas marcadas "Revisão 2026-11-23" nas seções que ela altera, e em D31 a D40. Fatos em que ela se apoia: o Hercules envia a mão direita como a view da arma e a esquerda como a view do escudo, cada uma sendo o `View` do item se sua linha de item_db tiver um, senão o id do item (`clif_get_weapon_view`; Knife 1201, Javelin 1401 e Rod 1601 não têm `View` em `db/pre-re/item_db.conf`, então chegam como ids de item). O catálogo já importa os sprites de duas armas do assassino (`어세신_남_단검_단검`, `_검_검`, `_도끼_도끼`, `_단검_검`, … no ledger do catálogo), uma entrada de arma por view id 25 a 30 (`WeaponNameTable`, sprite-catalog §3.8). A regra de tipo de arma que o combate (SPEC-0011 FR-15) e a exibição (FR-17) compartilham é definida uma só vez, em `Uninarok.Units` (§4.11, D31), o assembly mais baixo que ambos alcançam. A revisão do PLAN-0011 faz o combate chamá-la; este plano não altera a escolha de movimento do combate.

## 2. Arquitetura

Satisfaz FR-1 a FR-15; revisão 2026-11-23: FR-17 (as duas mãos resolvidas por `WeaponHands` antes de `UnitLoader` escolher os sprites de arma e escudo, §4.11) e FR-18 (presets do compositor, somente editor, §4.12). O diagrama não muda: ambos vivem dentro das caixas `UnitLoader` e `RoUnitComposerWindow`.

```mermaid
flowchart TB
  subgraph IMP["Tempo de importação (editor)"]
    LUB["tabelas lub"] --> LR["RoLuaReader (+ chamadas, D4)"]
    LR --> CTB["RoCompositionTablesBuilder"]
    CTB --> CT["CompositionTables (um asset)"]
  end

  subgraph RUN["Tempo de execução"]
    LOOK["UnitLook (ids)"] --> LOADER["UnitLoader<br/>(IUnitAssetSource: Addressables / AssetDatabase, com contagem de referências)"]
    LOADER --> PARTS["UnitParts<br/>(animações carregadas, paletas, offsets, flags)"]
    CT --> RULES["CompositionRules<br/>(puro: ordem, offsets, prioridade, sombra)"]
    CAM["RoCamera (Cinemachine)<br/>+ RoCameraInput (Input System)"] -- "setor de yaw" --> TICK["UnitSystem.Tick"]
    PARTS --> TICK
    TICK -- "por unidade: o relógio do corpo dá o frame;<br/>direção mostrada = f(direção no mundo, setor da câmera)" --> COMPOSE["UnitComposer.Compose<br/>(só se frame, direção ou aparência mudaram)"]
    RULES --> COMPOSE
    COMPOSE -- "PartPlacement[]: sprite, ordem, offset, tint" --> VIEW["UnitView<br/>(raiz + SpriteActors das partes, conduzidos)"]
    VIEW --> REND["renderers<br/>billboard: rotação completa da câmera, só quando mudou<br/>chão: depth bias em Uninarok/RoSprite (D7)"]
  end

  SANDBOX["Entity Sandbox (cena dev)"] -- spawns --> VIEW
  COMPOSER["RoUnitComposerWindow (editor)<br/>câmera de preview própria, fonte AssetDatabase"] -- "constrói um" --> VIEW
```

Fluxo de dados por frame: `UnitSystem.Tick(dt)` lê a câmera uma vez (setor de yaw, rotação mudou?), depois, para cada unidade, avança o relógio do corpo, deriva frame e direção mostrada, recompõe somente quando um deles, a aparência ou a direção da cabeça mudou, e escreve os renderers das partes pelo `SpriteActor` existente (modo conduzido, §4.4). Sem alocação.

## 3. Assemblies e layout de arquivos

Satisfaz FR-13, FR-15 (posicionamento) e a regra de somente-dev.

| Assembly | Caminho | Referências | Conteúdo |
|---|---|---|---|
| `Uninarok.Units` (novo) | `Assets/Scripts/Units/` | `Uninarok.Sprites`, `Uninarok.SpriteCatalog`, `Uninarok.Networking` (enums de dados), `Uninarok.Map`, Addressables | `UnitLook`, `CompositionTables`, `CompositionRules`, `UnitComposer`, `UnitFacing`, `UnitClock`, `UnitLoader`, `IUnitAssetSource`, `AddressablesUnitAssetSource`, `UnitView`, `UnitSystem`, `UnitShadow` |
| `Uninarok.CameraRig` (novo) | `Assets/Scripts/CameraRig/` | `Unity.Cinemachine`, `Unity.InputSystem` | `RoCamera`, `RoCameraSettings` (asset), `RoCameraInput`, `RoCameraRig.prefab` |
| `Uninarok.Units.Dev` (novo) | `Assets/Scripts/Units/Dev/` | Units, CameraRig, Map | `EntitySandbox`, `EntitySandboxStress`, `EntitySandboxPanel` (IMGUI). Todo arquivo envolvido em `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD`, como o código dev da SPEC-0001 (D11) |
| `Uninarok.Units.Editor` (novo, somente editor) | `Assets/Scripts/Units/Editor/` | Units, CameraRig, SpriteCatalog, `Uninarok.RoImport.Editor` (paths do catálogo, `RoCatalogLookupWindow.LoadInEditor`) | `RoUnitComposerWindow`, `AssetDatabaseUnitAssetSource`, `UnitPreviewStage` |
| `Uninarok.RoImport.Core` / `.Editor` (alterado) | `Assets/Editor/RoImport/…/Catalog/` | — | captura de chamadas em `RoLuaReader` (D4), `RoCompositionTablesBuilder` (Core, puro), `RoCompositionTablesConverter` e uma entrada **Composition** no menu de importação do catálogo (Editor) |
| `Uninarok.Sprites` (alterado) | `Assets/Scripts/Sprites/` | — | modo conduzido do `SpriteActor` (§4.4), depth bias de `Uninarok/RoSprite` (D7) |
| Testes | `Assets/Tests/EditMode/Units/`, `Assets/Tests/EditMode/CameraRig/`, `Assets/Tests/EditMode/RoImport/Catalog/Composition/`, `Assets/Tests/PlayMode/Units/` | — | §6 |

Dados e cenas:

- `Assets/Art/Imported/catalog/composition.asset` (`CompositionTables`, chave Addressables `catalog/composition`, escrito pela importação; gerado: nunca editado à mão).
- `Assets/Settings/Units/RoCameraSettings.asset` (padrões e limites, preenchidos a partir da medição de T6.4).
- `Assets/Scenes/Dev/EntitySandbox.unity` (novo; carrega `Scenes/Maps/prontera.unity` de forma aditiva). Fora da lista de cenas do build; builds de release nunca o contêm (D11).
- `docs/specs/0009-unit-display/composition-reference.md` (T0.2).

**Revisão 2026-11-23** (FR-17, FR-18): arquivos novos e alterados.

| Assembly | Caminho | Mudança |
|---|---|---|
| `Uninarok.Units` | `Assets/Scripts/Units/Rules/WeaponHands.cs` (novo) | `HandKind`, `Hand`, `WeaponSource`, `HandsResult`, `WeaponHands`: a regra compartilhada das duas mãos (§4.11) |
| `Uninarok.Units` | `Assets/Scripts/Units/Rules/JobFamilies.cs` (novo) | `JobFamilies.IsAssassinFamily` (§4.11; a revisão do PLAN-0011 pode adicionar as outras famílias à mesma classe) |
| `Uninarok.Units` | `Assets/Scripts/Units/Loading/UnitLoader.cs`, `UnitLook.cs`, `UnitParts.cs` (alterados) | mãos resolvidas por `WeaponHands`; `UnitLook.RightValue`/`LeftValue`; `LoadReport.Hands` |
| `Uninarok.World` | `Assets/Scripts/World/View/Combat/CatalogWeaponTypes.cs`, `Assets/Scripts/World/View/EntityLookMapping.cs` (alterados) | delegam a `WeaponHands` (mesmo comportamento); `CatalogWeaponTypes.HandsOf` |
| `Uninarok.Units.Editor` | `Assets/Scripts/Units/Editor/RoUnitComposerWindow.cs` (alterado), `UnitComposerPreset.cs`, `UnitComposerPresetStore.cs` (novos) | entradas das mãos direita e esquerda, linha de mãos, presets (§4.12) |
| `Uninarok.Units.Editor` | `Assets/Scripts/Units/Editor/Presets/UnitComposerStarterPresets.json` (novo, commitado) | os quatro presets iniciais; dentro de uma pasta `Editor`, portanto nunca em um build |
| — | `Uninarok-client/UserSettings/Uninarok/UnitComposerPresets.json` (por usuário, não commitado: `UserSettings/` está no `.gitignore`) | presets do usuário |
| Testes | `Assets/Tests/EditMode/Units/WeaponHandsTests.cs`, `UnitLoaderHandsTests.cs`, `UnitComposerPresetStoreTests.cs`; `Assets/Tests/EditMode/World/Combat/CatalogWeaponTypesTests.cs` (estendido) | §6 |

## 4. Contratos dos componentes

### 4.1 Tabelas de composição: `CompositionTables`, `RoCompositionTablesBuilder`

Satisfaz FR-3, FR-4, FR-8, FR-11.

```csharp
namespace Uninarok.Units
{
    public sealed class CompositionTables : ScriptableObject   // escrito pela importação, somente leitura em tempo de execução
    {
        // Prioridade de desenho de headgear (tb_layer_priority): por view id um padrão e valores opcionais por direção.
        public int DefaultTop = 200, DefaultMid = 100, DefaultBottom = 300, DefaultRobe = 400;
        public HeadgearPriority[] Priorities;        // ordenado por ViewId
        public int[] RobeTopLayer;                   // view ids de garment desenhados acima do corpo, ordenado
        public LayerSwapList[] LayerSwaps;           // ordenado por (Sex, Size, Job, FileAction)
        public HeadToBodyRow[] HeadToBody;           // linhas de _2dlayer_headtobody, ordenado
        public SprEdit[] HeadEdits, BodyEdits;       // correções de montaria / corpo: (Job, FirstAction, LastAction, Dx, Dy, …)
        public ItemOffset[] ItemOffsets;             // (ViewId, Direction, Race, Dx, Dy)
        public ItemTint[] Transparency;              // (ViewId, Colour32)
        public int[] ShadowJobIds; public float[] ShadowScales;   // paralelos, ordenados; id ausente = 1 (FR-11)

        public float ShadowScaleOf(int jobId);       // busca binária, padrão 1
        public int PriorityOf(int viewId, int shownDirection, bool riding, int defaultForSlot);
        public bool TryGetItemOffset(int viewId, int shownDirection, SpriteRace race, out Vector2Int offset);
        // … um TryGet por tabela; todos O(log n) ou O(1), sem alocação (D5).
    }
}
```

- Os campos das structs espelham as colunas das tabelas que T0.2 confirma; o plano fixa que **toda tabela é composta de arrays planos ordenados com busca binária** (D5).
- `RoCompositionTablesBuilder.Build(RoCatalogTables, IReadOnlyList<RoLuaChunk>) → (CompositionTablesData, gaps)` é puro (dados simples no Core); `RoCompositionTablesConverter` escreve o asset pelo writer e ledger do PLAN-0002, de modo que a reimportação é estável (entrada inalterada = "skipped").
- Uma tabela cujo arquivo está ausente ou ilegível gera um warning e uma tabela vazia; a unidade então usa a regra padrão da §4.5 (a regra "parte ausente → warning, o resto aparece" do FR-1 aplicada às regras).
- **Menu de importação:** `Tools/Ragnarok/Import Catalog…` ganha mais uma categoria, **Composition**, que também roda quando Bodies ou qualquer categoria de equipamento roda (leva segundos; D1).

### 4.2 Aparência e carregamento: `UnitLook`, `UnitLoader`, `IUnitAssetSource`

Satisfaz FR-1, FR-2, FR-9.

```csharp
public enum UnitKind : byte { Player, Unit }      // Unit = monstro / NPC / homúnculo / mercenário por job id

[Serializable] public struct UnitLook : IEquatable<UnitLook>
{
    public UnitKind Kind; public int JobId;        // valor de PlayerJob para jogadores
    public AccountSex Sex; public int BodyStyle;   // estilo de traje → BodyVariantKind
    public int HairStyle, HairColour, ClothColour;
    public int HeadTop, HeadMid, HeadBottom, Garment;      // view ids, 0 = nenhum
    public int Weapon, Shield;                             // view ids (0 = nenhum)
    public int WeaponItem, ShieldItem;                     // item ids, opcionais, para arquivos nomeados por item (PLAN-0008 D10)
    public static UnitLook ForJob(int jobId);
}

public interface IUnitAssetSource      // de onde vêm os assets carregados
{
    SpriteCatalog Catalog { get; }
    CompositionTables Tables { get; }
    void Acquire<T>(AssetReference reference, Action<T> done) where T : Object;   // compartilhado, com contagem de referências
    void Release(AssetReference reference);
}

public sealed class UnitLoader
{
    public UnitLoader(IUnitAssetSource source);
    // Resolve cada parte da aparência pelo catálogo, adquire o que não está retido, depois chama done uma vez com as
    // partes. Um Load mais novo para a mesma view substitui um mais antigo ainda em andamento (só o mais novo é aplicado).
    public void Load(in UnitLook look, UnitParts into, Action<UnitParts, LoadReport> done);
    public void Release(UnitParts parts);
}
```

- **Ordem de resolução** (catálogo, PLAN-0008): corpo `TryFindBody(job)` → `TryGetVariant(job, sex)` (montaria por job id, traje por `BodyStyle`); cabeça `TryFindHead(style)` → `TryGetVariant(sex, race)`; equipamento `TryFindEquipment(kind, viewId, itemId)` → `TryResolve(job, sex, classes)` (+ rastro para armas); paletas `PaletteSet.TryGet(colour)`; unidades `TryGetUnit(jobId)`, escala vinda do registro.
- **Classes sem corpo** (FR-1, D24): quando o catálogo não tem corpo para o job, cada parte é procurada como o job do qual ela herda (`CompositionTables.TryGetBaseJob`); uma classe baby recebe a escala de exibição `UnitLook.BabyScale` (0.8).
- **Job id de classe de jogador em um NPC** (FR-2): `UnitLook.ForJob` com um job id abaixo das faixas de unidades (PLAN-0008 §3.1) dá `Kind = Player` com aparência padrão (cabelo 0…), de modo que esses NPCs aparecem como jogadores.
- **Mostrado como nada** (FR-2): um job id cujo registro está vazio, ou que `CompositionTables` / T0.2 marca como oculto (NPC de warp 45, NPCs ocultos 111/139 e os ids `JT_HIDDEN_*`), dá uma unidade sem partes e sem sombra; isso não é um warning.
- `LoadReport` lista por parte: encontrada (e como: "view id 2220 → `_고글`, qualquer classe humano masculino") ou ausente (e por quê). A janela do compositor o mostra (FR-15); o jogo registra um `LogWarning` por parte ausente (FR-1).
- **Compartilhamento** (FR-14): `AddressablesUnitAssetSource` mantém um handle por `RuntimeKey` com uma contagem, de modo que 300 unidades compartilham cada animação e paleta uma única vez. `AssetDatabaseUnitAssetSource` (editor) carrega de forma síncrona e conta do mesmo jeito.
- **Mudança ao vivo** (FR-9): `UnitView.SetLook(newLook)` compara a aparência antiga e a nova por parte; só as partes alteradas são adquiridas; o asset antigo de uma parte é liberado depois que o novo é aplicado. O relógio, a animação e a posição da unidade não mudam.
- **Revisão 2026-11-23 (FR-1, FR-17).** `Weapon`/`WeaponItem` são a **mão direita** e `Shield`/`ShieldItem` a **mão esquerda**, como o servidor as envia (nomes de campos mantidos, D34). As duas chamadas `Equipment(PartSlot.Weapon…)` / `Equipment(PartSlot.Shield…)` de `UnitLoader.Player()` são substituídas pela resolução de mãos da §4.11; um item esquerdo que é uma arma deixa de ser "missing: is a Weapon". Todo o resto desta seção permanece.

### 4.3 Direção: `UnitFacing`

Satisfaz FR-6, FR-8.

```csharp
public static class UnitFacing
{
    public const int Directions = 8;
    // Giro da câmera (graus, qualquer valor) → setor 0..7, bordas em ±22.5° (OQ-2): floor((yaw + 22.5) / 45) mod 8.
    public static int CameraSector(float yawDegrees);
    // Direção no mundo + setor da câmera → a direção de action do sprite (0 = de frente para o observador):
    // (FrontOffset - world - sector) mod 8, FrontOffset = 4 (T0.3, D15).
    public const int FrontOffset = 4;
    public static int Shown(UninarokDirection world, int cameraSector);
}
```

- Funções puras; `UnitSystem` calcula o setor da câmera **uma vez por tick** e toda unidade usa o mesmo valor, de modo que todas as unidades e todas as partes de uma unidade trocam de setor no mesmo frame (FR-6).
- O sinal (girar a câmera para a direita diminui a direção mostrada) e `FrontOffset = 4` vêm de T0.3 ([UninarokPosition](../../data/UninarokPosition.md)) e são cobertos pelos testes de FR-6 em 0°, 22°, 23°, 90°, 180°.
- **Giro do corpo e da cabeça** (FR-6, FR-8). No RO um jogador gira o corpo (direção no mundo, 8 direções) e a cabeça separadamente (reta, esquerda, direita do corpo), com shift + clique no mapa, ou com comandos como `/doridori` (cabeça esquerda–direita repetidamente) e `/bangbang` (corpo girando em volta). O servidor envia ambos como uma única mudança de direção (direção do corpo + direção da cabeça). Esta spec apenas os **mostra**: `UnitView.Facing` (corpo) e `UnitView.HeadFacing` (cabeça) podem mudar a qualquer momento, a cada frame se preciso, e o próximo tick os mostra; emiti-los a partir de entrada ou comandos de chat é trabalho da spec de mundo.
  - `HeadFacing { Straight, Right, Left }`. Em `Idle` e `Sit` as actions do jogador não são animadas no tempo: as actions de corpo e cabeça têm 3 frames, um por direção da cabeça, e o frame mostrado **é** a direção da cabeça (candidato do roBrowser, confirmado em T0.2 contra o visualizador de referência, R3). Assim o giro da cabeça é uma escolha de frame, não uma animação, e corpo e cabeça o usam (o frame do corpo mostra a leve virada de ombro). `UnitClock` mantém o frame em `(int)headFacing` para essas duas animações em vez de avançar (D9). Os headgears seguem o frame da cabeça.
  - Em toda outra animação (andar, atacar, …) a cabeça olha reto, como no cliente; a direção da cabeça é mantida e aparece de novo ao voltar para idle ou sit.
  - Um giro do corpo mantém o frame atual em toda parte (FR-5); um giro da cabeça muda apenas o frame de cabeça e headgears em idle/sit, e com ele a pose de 3 frames do corpo.

### 4.4 Partes e relógio: `UnitParts`, `UnitClock`, modo conduzido do `SpriteActor`

Satisfaz FR-5, FR-7.

```csharp
public enum PartSlot : byte { Shadow, Body, Head, HeadBottom, HeadMid, HeadTop, Garment, Weapon, WeaponTrail, Shield }

public enum PlayMode : byte { Loop, OnceHold, OnceEnd }

public struct UnitClock
{
    public int Animation; public PlayMode Mode; public float Speed;   // Speed: specs posteriores (velocidade de andar/atacar)
    // Avança pelo tempo de frame da action do CORPO; retorna o índice do frame (FR-5, OQ-4). OnceHold para no último frame;
    // OnceEnd reporta Ended uma vez. Mantém o tempo decorrido pequeno (sem deriva de float em loops longos, como o SpriteActor faz).
    public int Advance(float deltaMs, in SpriteAnimation.ActionData body, out bool ended);
}
```

- **O corpo conduz** (FR-5): o índice de frame de toda outra parte é o índice de frame do corpo. Uma parte cuja action tem menos frames mostra `frame % sua contagem` (T0.2 confirma contra o visualizador de referência; R2). O tempo de frame próprio de uma parte é ignorado. Unidades (monstros, NPCs) têm apenas um corpo, então a regra é trivial para elas.
- **Modo conduzido do `SpriteActor`** (mudança no código do PLAN-0007): `public bool Driven;` e `public void ShowFrame(int animation, int direction, int frame)`. Um actor conduzido não é avançado pelo `SpriteSystem` (que o pula em `Tick`) e escreve seus renderers somente quando `(unique action, frame)` muda. Seu `FrameEvent` ainda dispara para o corpo (o evento de ataque `atk` é o gancho da spec de combate). A flag billboard fica desligada para as partes: a raiz da unidade gira (§4.6).
- **Animações ausentes** (FR-7): corpo e unidades usam `SpriteMissingAction.Fallback`; equipamento `DrawNothing` (`SpriteCatalog.MissingActionOf`). Um NPC de uma animação só, solicitado a andar, recorre ao idle.
- **Nomes de animação**: os enums `PcAnimation` e `MonsterAnimation` (valores de [SpriteAction](../../data/SpriteAction.md); o doc de dados registra o namespace `Uninarok.Units`). `UnitView.Play(PcAnimation…)` / `Play(MonsterAnimation…)`; uma animação exclusiva de jogador pedida a uma unidade é mapeada por nome onde existir (Attack1/2/3 → Attack, Dead → Die, Hurt → Hurt), senão idle.

### 4.5 Composição: `CompositionRules`, `UnitComposer`

Satisfaz FR-3, FR-4, FR-10 (profundidade de camada), FR-11 (posicionamento da sombra).

```csharp
public struct PartPlacement { public PartSlot Slot; public int Order; public Vector2 OffsetPx; public Color32 Tint; public bool Visible; }

public static class UnitComposer
{
    // Puro. Escreve os posicionamentos das partes visíveis, ordenados de trás para frente; retorna a contagem. Sem alocação.
    public static int Compose(in ComposeInput input, CompositionTables tables, PartPlacement[] into);
}

public readonly struct ComposeInput
{
    // job, sexo, raça, montado, direção mostrada, índice de action do arquivo (animação × 8 + direção), frame,
    // âncora do corpo do frame, âncora da cabeça do frame (por parte), os view ids da aparência.
}
```

- **Ordem** (FR-3), aplicada nesta sequência:
  1. Ordem padrão por direção mostrada: sombra, (garment se desenhado atrás), corpo, cabeça, headgears (por prioridade), (garment se na frente), arma, rastro da arma, escudo, com a regra frente/trás do cliente para arma e escudo (quais direções os desenham atrás do corpo; valores registrados em composition-reference.md).
  2. Prioridades de headgear de `tb_layer_priority` (por direção quando dada, ignoradas quando montado se `isIgnoreRiding`).
  3. Trocas de frame de `LayerSwaps` (`_new_biglayerdir_*`: por sexo, job, action do arquivo): para um job com tabela o garment fica na frente exceto nos frames listados, onde fica atrás (D16).
  4. Um garment na frente recebe prioridade 400 (`Default_Robe`); um em `RobeTopLayer` vai acima de todo headgear (D16). Enquanto a view mostra o rosto ele vai acima do corpo e abaixo da cabeça (D26).
  5. Linhas de `HeadToBody` por último: o garment vai acima do corpo e abaixo da cabeça (D16).
- **Anexação** (FR-4): a origem da cabeça é posicionada de modo que sua âncora 0 encontre a âncora 0 do corpo no frame atual (a regra do cliente: `bodyAnchor − headAnchor`); os headgears se anexam à cabeça do mesmo modo. Depois `ItemOffsets` (por view id, direção, raça) e as correções de montaria / corpo (`HeadEdits`, `BodyEdits` por job e faixa de actions) somam seus offsets em pixels.
- **Profundidade**: cada posicionamento recebe uma `Order`; `UnitView` a transforma em `SpriteRenderer.sortingOrder` dentro da unidade e um pequeno passo local de z (como `SpriteActor.LayerDepthStep`), de modo que as partes nunca sofrem z-fighting e a ordem é exata.
- **Tint**: linhas de `Transparency` definem o alfa dos garments listados (D18); o tint próprio da camada (ACT) ainda multiplica.
- **Sem tabela**: todo passo cuja tabela está vazia é pulado; o passo 1 sozinho dá um resultado razoável.

### 4.6 Componente de unidade e loop: `UnitView`, `UnitSystem`, `UnitShadow`

Satisfaz FR-5, FR-6, FR-7, FR-9, FR-10, FR-11, FR-14.

```csharp
[DisallowMultipleComponent] public sealed class UnitView : MonoBehaviour
{
    public UnitLook Look { get; }
    public UninarokDirection Facing { get; set; }
    public HeadFacing HeadFacing { get; set; }
    public void SetLook(in UnitLook look);                       // assíncrono via UnitLoader; FR-9
    public void Play(PcAnimation a, PlayMode mode = PlayMode.Loop);
    public void Play(MonsterAnimation a, PlayMode mode = PlayMode.Loop);
    public event Action<UnitView> AnimationEnded;               // PlayMode.OnceEnd
    public event Action<UnitView, string> FrameEvent;           // eventos do corpo (atk, sons)
    public void PlaceOn(MapData map, Vector3 position);          // pés na altura do chão (MapData.TryGetHeight)
}

public static class UnitSystem        // [AutoStaticsCleanup], como o SpriteSystem
{
    public static RoCamera Camera { get; set; }                 // null → Camera.main sem mudança de setor
    internal static void Tick(float deltaSeconds);              // a partir do LateUpdate de um driver oculto (ordem de execução 900,
                                                                 //  depois do LateUpdate da câmera, antes dos 1000 do SpriteSystem)
}
```

- `UnitView` possui um `SpriteActor` filho por `PartSlot` (criado sob demanda, `Driven = true`, `Billboard = false`) e um filho `Pivot` que o sistema gira.
- **Billboard** (FR-10): o pivot assume a **rotação completa da câmera** (yaw e pitch), não só o yaw, de modo que os sprites nunca são achatados pela inclinação; escrito somente quando a rotação da câmera mudou (uma comparação de `Quaternion` por tick) ou a unidade é nova.
- **Chão** (FR-10, variante E aprovada): os sprites mantêm a origem do ACT no ponto do chão; `Uninarok/RoSprite` ganha um **depth bias no espaço de clip** (`_DepthBias`, unidades de mundo em direção à câmera, padrão 0.5 u, D7): o vértice é movido em direção à câmera **somente em profundidade** (o valor do teste de profundidade), não no espaço. O sprite é portanto desenhado exatamente onde e exatamente do tamanho que seria sem o bias; o bias apenas decide se o chão esconde seus pixels inferiores. A unidade é um objeto normal na vista em perspectiva: afastar a câmera a torna menor na tela, como o mapa. Resultado: os pés não são cortados pelo chão e a unidade não flutua. As unidades ainda ordenam corretamente atrás de construções porque 0.5 u é menos que uma célula.
- **Sombra** (FR-11): `UnitShadow` usa `CompositionTables.Shadow` (o `sprite/shadow` do cliente, D20), desenhada plana no chão (sem billboard) sob o pivot, escalada por `CompositionTables.ShadowScaleOf(jobId)` × a escala de exibição da unidade; escala 0 a desativa. Unidades ocultas não têm.
- **Loop** (FR-14): `Tick` lê a câmera uma vez, depois para cada unidade: avança `UnitClock`; se (frame, direção mostrada, versão da aparência, direção da cabeça) difere do último tick, `UnitComposer.Compose` e escreve `ShowFrame`/transform/sortingOrder das partes alteradas. `PartPlacement[10]` pré-alocado por unidade; sem LINQ, sem closures, sem boxing no loop.

### 4.7 Câmera: `RoCamera`, `RoCameraSettings`, `RoCameraInput`

Satisfaz FR-12.

A câmera é um rig **Cinemachine 3** (decisão do dono, D8): um `CinemachineBrain` na câmera Unity e uma `CinemachineCamera` com
- **Lente:** perspectiva, campo de visão vertical de 15° (OQ-6), near 1, far 150 (10 e 1500 unidades de mundo, research lab);
- **Posição:** `CinemachineOrbitalFollow` em modo *Sphere* em torno do alvo de rastreamento: `HorizontalAxis` = giro (wrap, ilimitado na prática: faixa −180…180 com `Wrap = true`), `VerticalAxis` = inclinação, `RadialAxis` = distância. A inclinação é uma **órbita** vertical real: a câmera sobe e desce na esfera em torno do jogador (sobe conforme olha mais para baixo), dentro da pequena faixa do cliente de 50° a 65° abaixo do horizonte (abaixo); a distância é limitada a 23–40 u;
- **Rotação:** `CinemachineRotationComposer` com amortecimento zero e o alvo no centro da tela (os pés da unidade ficam onde o RO os coloca);
- **Alvo de rastreamento:** um transform `CameraTarget` que o `RoCamera` move (para um ponto, ou seguindo uma unidade, FR-12).

```csharp
[CreateAssetMenu] public sealed class RoCameraSettings : ScriptableObject
{
    public float FieldOfView = 15f;                       // vertical, graus (perspectiva, OQ-6)
    // Limites: os padrões do cliente para um mapa sem linha em viewpointtable (cabeçalho do arquivo, veja a tabela abaixo).
    public float MinDistance = 23f, MaxDistance = 40f;        // range 230, range + scope 400 unidades de mundo
    public float MinPitch = 50f, MaxPitch = 65f;              // altitudeFrom −50, altitudeTo −65 (graus abaixo do horizonte)
    public float DefaultDistance, DefaultPitch;               // valores ao entrar em um mapa: não estão no cabeçalho, T6.4
    public float DefaultYaw = 0f;                             // rotation_IN para o padrão; rotation −360…360 = livre
    // Suavização: o amortecimento do Cinemachine, com tempos de amortecimento escolhidos para igualar o easing do roBrowser (D8, abaixo).
    public float TurnDampTime = 0.384f, TiltDampTime = 0.384f, ZoomDampTime = 0.384f;   // roBrowser 0.012 por ms
    public float FollowDampTime = 0.768f;                     // suavização de posição do roBrowser 0.006 por ms
    public float TurnDegreesPerScreenWidth = 720f, PitchDegreesPerScreenHeight = 300f;
    public float WheelStep, CtrlDragZoomPerScreenHeight;      // de T6.4 (research lab: cerca de 25 unidades de mundo = 2.5 u por passo da roda)
    public float NearClip = 1f, FarClip = 150f;
}

public sealed class RoCamera : MonoBehaviour     // no rig; possui a CinemachineCamera e seu OrbitalFollow
{
    public RoCameraSettings Settings;
    public CinemachineCamera Camera; public CinemachineOrbitalFollow Orbit; public Transform CameraTarget;
    public Vector3 Target { get; set; }           // ponto do chão em torno do qual orbita (FR-12 "segue um ponto alvo")
    public Transform Follow;                       // opcional; Target o segue a cada frame
    public float Yaw { get; } public float Pitch { get; } public float Distance { get; }   // valores atuais (suavizados)
    public void Turn(float degrees); public void Tilt(float degrees); public void Zoom(float units);
    public void ResetTurn(); public void ResetTilt(); public void ResetZoom();
    public void SnapToTarget();                    // salta para Target/Follow agora, sem amortecimento (troca de mapa, teleporte; D13)
    public int Sector { get; }                     // UnitFacing.CameraSector do yaw da câmera de saída do brain
    // Update: limita os valores desejados, amortece atual → desejado com o Damper do Cinemachine (tempos de amortecimento acima), escreve
    // Orbit.HorizontalAxis/VerticalAxis/RadialAxis.Value, move CameraTarget (seguido com o amortecimento de posição do Orbit).
    // As configurações são aplicadas à lente, às faixas dos eixos e ao amortecimento no enable e no validate.
}

public sealed class RoCameraInput : MonoBehaviour   // lê o Input System, chama RoCamera; sem lógica própria
```

- **Por que nossa própria entrada em vez de `CinemachineInputAxisController`:** os controles do RO dependem de modificadores (shift inclina, ctrl dá zoom) e de resets com duplo clique com modificadores; um pequeno componente de entrada os mapeia nos três eixos, e o Cinemachine cuida do rig e da suavização.
- **Controles** (OQ-1, roBrowser): arrastar com o botão direito → `Turn`; shift + arrastar com o botão direito → `Tilt`; roda e ctrl + arrastar com o botão direito → `Zoom`; clique direito duplo (duas pressões < 500 ms, < 10 px de distância) → `ResetTurn`, com shift `ResetTilt`, com ctrl `ResetZoom`. Vinculados em um novo action map `Camera` em `InputSystem_Actions.inputactions`.
- **Suavização com Cinemachine, comportando-se como o roBrowser.** O roBrowser move cada valor uma fração `min(1, 0.012 × dtMs)` da distância restante por frame (giro, inclinação, zoom; 0.006 para a posição seguida). Isso é uma aproximação exponencial com taxa k = 12 por segundo (6 para a posição). O `Damper.Damp(remaining, dampTime, dt)` do Cinemachine também é uma aproximação exponencial, `remaining × (1 − e^(−4.605 × dt / dampTime))` (4.605 = −ln 0.01: o tempo de amortecimento é quando 99 % é atingido). Curvas iguais exigem 4.605 / dampTime = k, portanto **dampTime = 0.384 s** para giro, inclinação e zoom e **0.768 s** para o alvo seguido. O `RoCamera` amortece os três valores de eixo com `Damper.Damp` e deixa o amortecimento de posição do `OrbitalFollow` seguir o alvo; o recentramento de eixo próprio do Cinemachine fica desligado (os resets são nossos). A forma do Cinemachine é independente da taxa de frames, a do roBrowser só aproximadamente (a 60 fps as duas diferem em menos de 1 % do passo); essa é a melhoria pretendida. O código-fonte instalado (T0.1, `Runtime/Core/Predictor.cs`) tem `public static float Damper.Damp(float initial, float dampTime, float deltaTime)` retornando `initial × (1 − e^(−4.605170186 × dt / dampTime))`, a parte que tem efeito, como suposto, então os tempos de amortecimento permanecem; um teste compara as duas curvas.
- O yaw é mantido ilimitado internamente e envolvido (wrap) quando escrito no eixo.
- **Setor**: lido da rotação da câmera de saída do brain depois que o Cinemachine atualizou (§5), de modo que uma mistura (blend) ou qualquer outra câmera Cinemachine posterior ainda dá a direção correta.
- **Giro livre em todo mapa** (spec §6): sem limites por mapa.
- **Limites e padrões** são dados (`RoCameraSettings`). Os **limites** vêm da própria tabela de câmera do cliente, `data/viewpointtable.txt`: seu cabeçalho dá os valores usados em um mapa sem linha própria (prontera, izlude e prt_fild08 não têm):

  | Valor do cabeçalho | Significado | Unidades de mundo / graus | Unity |
  |---|---|---|---|
  | range 230 | distância mais próxima | 230 | 23 u |
  | scope 170 | quanto mais longe ainda pode afastar o zoom | 230 + 170 = 400 | 40 u |
  | rotationFrom −360, rotationTo 360 | faixa de giro | livre | livre |
  | altitudeFrom −50, altitudeTo −65 | faixa de inclinação (órbita vertical) | 50° a 65° abaixo do horizonte | igual |
  | −25 | limite absoluto que qualquer linha de mapa pode usar (comentário, parcialmente ilegível) | — | não usado |

  Mapas com uma linha sobrescrevem esses valores (por exemplo abbey01 −50…−70, eclage −25…−60 com giro fixo 10°…80°); linhas por mapa continuam fora de escopo (spec §6). A faixa de distância concorda com os níveis de zoom do research lab (225 a 400 unidades de mundo no cliente clássico). Os **valores ao entrar em um mapa** (`range_IN`, `rotation_IN`, `altitude_IN` do padrão) não estão no cabeçalho, então a distância padrão e a inclinação padrão ainda são medidas lado a lado em T6.4 (mesmo tamanho de janela, prontera; capturas de tela em `docs/specs/0009-unit-display/evidence/`); até lá usam-se 40 u e 50° (o `altitude_IN` mais comum entre as linhas da tabela é −40…−50). **T6.4 (2026-11-22): o dono comparou a câmera com o cliente original e ela confere**; os valores e limites acima permanecem (nenhum par de capturas de tela foi salvo).

### 4.8 Entity Sandbox: `EntitySandbox`, `EntitySandboxStress`, `EntitySandboxPanel`

Satisfaz FR-13, FR-14 (medição), verificações de FR-6/10/11/12.

- Cena `Scenes/Dev/EntitySandbox.unity`: câmera com `RoCamera` + `RoCameraInput`, um objeto `EntitySandbox`; ao dar play ela carrega `Scenes/Maps/prontera.unity` de forma aditiva, carrega o catálogo (`SpriteCatalog.LoadAsync(all unit categories)`) e `CompositionTables`, depois mostra o painel.
- **Painel** (IMGUI, somente dev): gerar uma unidade a partir de uma aparência (mesmos campos do compositor, §4.9) na célula clicada (raio contra a malha do chão, depois `MapData.CellCenter`); selecionar uma unidade; definir direção, direção da cabeça, animação, modo de reprodução, trocar partes ao vivo; o alvo da câmera segue a unidade selecionada; botões para as verificações de FR-6 (girar a câmera em 22°, 23°, 90°, 180°); "doridori" (cabeça esquerda/direita a cada 150 ms por 2 s) e "bangbang" (corpo pelas 8 direções) na unidade selecionada, para ver giros rápidos de cabeça e corpo exatamente como esses comandos os conduzirão.
- **Modo stress** (FR-13, FR-14): um botão preenche células caminháveis em torno do alvo da câmera com 100 jogadores (aparências aleatórias do conjunto de referência + headgears/garments/armas aleatórios) e 200 monstros (monstros de referência), cada um repetindo em loop uma de idle, walk, attack, hurt, dead no lugar e girando para uma direção aleatória a cada 2–6 s (aleatório com seed, para que as execuções sejam comparáveis). Um mostrador exibe contagem de unidades, tempo de `UnitSystem.Tick` (Stopwatch, média móvel de 120 frames e máximo) e alocação de GC por frame (`ProfilerRecorder` "GC Allocated In Frame").
- Marcadores do Profiler `UnitSystem.Tick`, `UnitComposer.Compose`, `UnitLoader.Apply` (builds de desenvolvimento).

### 4.9 Compositor de unidades: `RoUnitComposerWindow`

Satisfaz FR-15.

- Menu `Tools/Ragnarok/Unit Composer`. Ferramenta em modo de edição; assets por `AssetDatabaseUnitAssetSource` (catálogo via `RoCatalogLookupWindow.LoadInEditor`, tabelas via `AssetDatabase`).
- **Entradas:** modo Unit (job id) ou Player (classe `PlayerJob`, sexo, raça mostrada a partir da classe, estilo de corpo, estilo e cor do cabelo, cor da roupa, headgear superior/médio/inferior, garment, arma, escudo; cada equipamento por view id ou item id).
- **Reprodução:** animação (lista nomeada da família), modo de reprodução, direção no mundo (bússola como `RoSpritePreviewWindow`), direção da cabeça; Play/Pause, Step (um frame do corpo), Restart, um slider de scrub sobre os frames do corpo, velocidade.
- **Preview:** `UnitPreviewStage` (uma cena `PreviewRenderUtility` contendo uma `UnitView` e uma câmera em perspectiva simples a 15° posicionada por sliders de yaw/pitch/distância com a mesma órbita esférica do `CinemachineOrbitalFollow`; o brain do Cinemachine não roda em uma cena de preview, e o FR-6 só precisa do yaw da câmera, que o preview calcula do mesmo modo, `UnitFacing.CameraSector`). Conduzido pelo passo por unidade do `UnitSystem` (mesmo caminho de código do jogo, `UnitSystem.StepOne(view, dt, cameraSector, cameraRotation)`).
- **Vista de 8 direções:** um toggle renderiza a unidade 8 vezes (mesmo frame, cada direção no mundo) em uma grade 4 × 2.
- **Lista de partes:** por parte: toggle mostrada/oculta, linha de resolução de `LoadReport` (ou o motivo da ausência), action, número do frame (do corpo) e sua própria contagem de frames, tempo de frame do corpo em ms, ordem e offset em pixels do posicionamento atual.
- **Evidência:** "Save image" escreve a vista atual (ou a grade de 8 direções) como PNG em uma pasta escolhida (padrão `docs/specs/0009-unit-display/evidence/`).
- **Paridade de lookup:** o compositor usa `UnitLoader` e `UnitComposer` sem alterações; só a fonte de assets difere (D10).
- **Revisão 2026-11-23 (FR-15, FR-18).** As entradas "arma, escudo" tornam-se **mão direita** e **mão esquerda**, cada uma um valor digitado como o servidor o envia, por view id ou item id; não há entrada para o tipo combinado de duas armas (§4.11, "Compositor"). Uma linha **Hands** acima da lista de partes diz qual tipo de arma foi escolhido e a partir de quais mãos. Uma barra de presets acima das entradas salva e recupera aparências (§4.12). Reprodução, preview, grade, lista de partes e evidência permanecem inalterados.

### 4.10 Profundidade por altura: `Uninarok/RoSprite`, `SpriteActor`, `UnitView`, `GroundItemView`

Satisfaz FR-16 (e mantém FR-10, FR-14). Somente profundidade, como D7: nada se move na tela.

- **Por que as unidades são cortadas.** O pivot assume a rotação completa da câmera, então um pixel na altura h da imagem fica h × sin(tilt) atrás do seu ponto do chão. Com inclinação de 65° uma cabeça a 1.6 u de altura fica 1.45 u atrás: dentro da parede atrás da unidade.
- **Regra (shader, por vértice).** Onde `_DepthBias` não é 0 e a câmera é perspectiva, a profundidade é a **mais próxima** de duas:
  1. o bias simples de D7: `positionVS.z + _DepthBias`;
  2. o **plano vertical**: onde o raio de visão do vértice encontra o plano vertical que passa pelo ponto do chão e que fica voltado para a câmera. No espaço de view, com n = o forward da câmera tornado horizontal e G = o ponto do chão: `s = dot(n, G) / dot(n, positionVS)`, `z = positionVS.z * s`.

  A profundidade vertical nunca passa do plano near (`_ProjectionParams.y` com uma pequena margem), senão uma unidade alta perto da câmera seria cortada. Ela é pulada quando o raio não encontra o plano à frente da câmera (`s <= 0`) e quando n é curto demais (olhando direto para baixo); então só a regra 1 se aplica. A regra 1 sozinha também atende câmeras ortográficas.
- **A mais próxima das duas, não a soma:** onde o plano é o mais próximo ele é exato, então o bias não é somado a ele. Perto dos pés (e abaixo do ponto do chão, onde o plano se afastaria da câmera) os 0.5 u de D7 permanecem. Um quad que cruza a mudança entre os dois é interpolado, o que soma no máximo o próprio bias.
- **Ponto do chão.** G é necessário apenas a menos de um deslocamento ao longo do eixo direito da câmera, então um número por camada basta: a altura H da origem da camada acima do pivot ao longo do eixo up da câmera, em unidades de mundo. `G = layerOriginVS - (0, H, 0)`; a origem da camada é a translação de sua própria matriz.
- **Como H chega ao shader (D28).** A **escala z** local da camada, não usada por sprites planos: `zScale = (H + 16) / S`, onde S é a escala de exibição da unidade; o shader lê `H = length(third column of the object matrix) - 16`. O 16 o mantém positivo. Um renderer que nunca foi informado (escala z 1, como a sombra) lê H = -15: o plano fica bem atrás, a regra 1 vence, renderiza como hoje. Assim a sombra e outros usuários do shader não precisam de mudança.

```csharp
public sealed class SpriteActor                               // Uninarok.Sprites
{
    /// A altura do actor acima do seu ponto do chão (unidades de mundo) e sua escala de exibição: as camadas escrevem a escala z a partir dela.
    /// Desligado (escala z 1) até ser chamado.
    public void SetGround(float height, float scale);
    public const float HeightOffset = 16f;                     // o mesmo número em RoSprite.shader
    public static float GroundScaleZ(float height, float scale); // para um renderer sem actor (item no chão parado)
}
```

- `SetGround` marca o actor como sujo apenas quando um valor mudou; `Apply` então escreve `localScale` das camadas cujo z mudou (`Written` ganha `ScaleZ`). Sem alocação, sem property block, sem trabalho por frame para uma unidade que não muda de frame: H não depende nem da câmera nem de onde a unidade está.
- `UnitView.Write` chama `SetGround` com a altura do posicionamento e `parts.Scale` antes de `ShowFrame`. `GroundItemView` chama `SetGround(0, 1)` para uma animação e define a escala z do still diretamente.
- A **ordem de desenho** não muda: ela vem dos sorting groups e das ordens; as unidades não escrevem profundidade. A escala z torna os limites de culling de uma camada mais espessos (os 0.2 u de profundidade de um sprite viram 3.3 u ao longo da vista), então uma unidade sai da vista um pouco mais tarde; o centro dos limites, usado para ordenação, permanece.
- **Vistas não desenhadas a partir da câmera de saída** (Scene view): o plano é calculado para essa câmera e os billboards olham para outra, então a profundidade ali é aproximada. Não é um caso do jogo.

### 4.11 Duas mãos: `WeaponHands`, `JobFamilies`, `UnitLoader` (revisão 2026-11-23)

Satisfaz FR-17, FR-1 (mãos), FR-15 (mãos como entrada, tipo combinado mostrado), FR-9 (uma mão alterada enquanto mostrada). A regra é o "Hands" do FR-15 da SPEC-0011 e é definida **somente aqui**; o combate a chama por `CatalogWeaponTypes.HandsOf` (revisão do PLAN-0011), o loader diretamente (D31). Sua descrição normativa vai para [composition-reference.md](composition-reference.md) (nova seção "Hands") no mesmo commit do código; o doc de referência de combate da SPEC-0011 aponta para ela.

```csharp
namespace Uninarok.Units
{
    public enum HandKind : byte { None, Weapon, Shield, Unknown }   // Unknown: um item id que o catálogo não tem, ou de outro tipo

    public readonly struct Hand
    {
        public readonly int Value;        // como o servidor o envia: um view id (< 500) ou um item id (>= 500); 0 = vazia
        public readonly HandKind Kind;
        public readonly int ViewId;       // o valor, ou o view id da tabela de itens para um item; 0 quando desconhecido
        public readonly int WeaponType;   // tipo base de uma arma (CompositionTables.WeaponTypeOf, 0..30); 0 caso contrário
    }

    public enum WeaponSource : byte { None, Right, Left, Both }      // de onde vem a arma desenhada

    public readonly struct HandsResult
    {
        public readonly Hand Right, Left;
        public readonly int WeaponType;         // o tipo único para movimento (combate) e sprite (exibição): 0..30, 25..30 combinado
        public readonly WeaponSource Weapon;    // Right, Left (arma esquerda como a única), Both (sprite combinado), None
        public readonly bool DrawShield;        // a mão esquerda é um escudo
        public readonly bool LeftNotDrawn;      // arma / arma sem sprite combinado (não é da família assassino, ou sem par)
        public string Describe();               // uma linha para o relatório e o compositor (aloca: não no loop de frames)
    }

    public static class WeaponHands
    {
        public const int FirstItemId = 500;     // o valor que EntityLookMapping.IsItem usa hoje
        public const int Katar = 16;
        public static bool IsItemId(int value);
        public static Hand Right(int value, SpriteCatalog catalog, CompositionTables tables);   // view id → Weapon; item → seu tipo
        public static Hand Left(int value, SpriteCatalog catalog, CompositionTables tables);    // view id → Shield (ambíguo: FR-17)
        public static int CombinedType(int typeA, int typeB);                // 25..30 para os seis pares em qualquer ordem, senão 0
        public static HandsResult Combine(int job, in Hand right, in Hand left);   // puro: a tabela de casos abaixo
        public static HandsResult Of(int job, int right, int left, SpriteCatalog catalog, CompositionTables tables);
    }

    public static class JobFamilies
    {
        // A família assassino do FR-15 da SPEC-0011: JOB_ASSASSIN 12, JOB_ASSASSIN_CROSS 4013, JOB_BABY_ASSASSIN 4035,
        // JOB_GUILLOTINE_CROSS 4059, JOB_GUILLOTINE_CROSS_T 4065, JOB_BABY_CROSS 4101 (todo id que PlayerJob tem; ids que o PLAN-0011 adicionar entram aqui).
        public static bool IsAssassinFamily(int job);
    }
}
```

- **Classificação** (`Right`, `Left`): 0 → `None`. Um valor abaixo de 500 é um view id: na direita uma `Weapon` do tipo `tables.WeaponTypeOf(value)`, na esquerda um `Shield` (um valor esquerdo pequeno é ambíguo e conta como escudo, FR-17). Um valor de 500 ou mais é um item id: `catalog.TryGetItemView(item, out kind, out view)` dá `Weapon` (tipo `WeaponTypeOf(view)`) ou `Shield`; qualquer outro tipo, ou um item que não está na tabela, dá `Unknown`. Um `Shield` na direita é `Unknown` (um escudo só vai na mão esquerda). Sem catálogo ou sem tabelas (ainda não carregados): itens são `Unknown`, tipos 0. Sem alocação; buscas O(log n) (D5).
- **Casos** (`Combine`; `job` é o job id da aparência, não seu job base de sprite):

  | Direita | Esquerda | `WeaponType` | `Weapon` | Escudo desenhado |
  |---|---|---|---|---|
  | arma | nenhuma | tipo direito | Right | não |
  | nenhuma | arma | tipo esquerdo | Left | não |
  | arma | arma, família assassino, `CombinedType ≠ 0` | 25..30 | Both | não |
  | arma | arma, qualquer outro job, ou sem par combinado | tipo direito | Right (`LeftNotDrawn`) | não |
  | arma | escudo | tipo direito | Right | sim |
  | katar (tipo 16) | qualquer coisa | 16 | Right (o sprite do katar sozinho) | não |
  | nenhuma | escudo | 0 | None | sim |
  | nenhuma / desconhecida | nenhuma / desconhecida | 0 | None | não |

  Uma mão `Unknown` conta como vazia para o tipo e é reportada como ausente pelo loader (FR-1). Pares: short sword (1) + short sword 25, sword (2) + sword 26, axe (6) + axe 27, short sword + sword 28, short sword + axe 29, sword + axe 30, em qualquer ordem.
- **Loader** (`UnitLoader.Player()`): `var hands = WeaponHands.Of(look.JobId, look.RightValue, look.LeftValue, catalog, tables)`; `UnitLook.RightValue => WeaponItem > 0 ? WeaponItem : Weapon`, `LeftValue => ShieldItem > 0 ? ShieldItem : Shield` (um item id, quando dado, diz o tipo). Então:
  - `Right`: a parte da arma exatamente como hoje (`Equipment(Weapon, EquipmentKind.Weapon, look.Weapon, look.WeaponItem)`), com seu rastro.
  - `Left`: a parte da arma a partir do valor esquerdo, resolvida como uma arma da mão direita seria (`Equipment(Weapon, EquipmentKind.Weapon, hands.Left.ViewId, look.ShieldItem)`): o sprite de arma única dessa arma (D33), com seu rastro.
  - `Both`: `TryFindEquipment(EquipmentKind.Weapon, hands.WeaponType, 0)`, a entrada combinada (`_단검_단검`, …), resolvida para o job e o sexo como qualquer arma (inclusive o fallback de job base), com seu rastro.
  - `DrawShield`: a parte do escudo exatamente como hoje. Caso contrário o slot do escudo fica vazio.
  - A linha de arma do `LoadReport` nomeia as mãos e o tipo, por exemplo "right item 1201 (short sword) + left item 1201 (short sword) → type 25, short sword + short sword (assassin family): `어세신_남_단검_단검`"; `LeftNotDrawn` acrescenta "left weapon not drawn: Swordman has no two-weapon sprite". Essas são linhas de encontrado, não warnings. Uma mão `Unknown` é uma linha de ausente com seu motivo ("left item 2220 is a Headgear", "right item 9999999 is not in the catalog"), um `LogWarning` em modo play como toda parte ausente (FR-1).
  - `LoadReport.Hands` (`HandsResult`, nova propriedade) carrega o resultado para o compositor.
- **Mudança ao vivo** (FR-9): cada mão é um campo da aparência, então `UnitView.SetLook` recarrega e mantém o frame, como para qualquer parte. Nada novo.
- **Combate**: `CatalogWeaponTypes` ganha `public HandsResult HandsOf(int job, int right, int left) => WeaponHands.Of(job, right, left, _source.Catalog, _source.Tables)`; seu `TypeOf(weapon)` passa a ser `WeaponHands.Right(weapon, …).WeaponType`, mantendo sua linha de trace por tipo de valor desconhecido (mesmos resultados: `CatalogWeaponTypesTests` continuam verdes). Escolher o movimento a partir de `HandsOf(...).WeaponType`, e remover o pareamento de `AttackMotions.NumberOf(..., secondHand)`, é a revisão do PLAN-0011 (R13).
- **EntityLookMapping** (código do PLAN-0010): `IsItem` passa a ser `WeaponHands.IsItemId`; a divisão de cada mão em view id ou item id permanece.
- **Compositor** (FR-15): os campos `_weapon`, `_shield` passam a `_right`, `_left` (`[FormerlySerializedAs]`, D35). Uma mão digitada por item id define apenas `WeaponItem`/`ShieldItem`, por view id apenas `Weapon`/`Shield`: o que o jogo recebe do servidor para esse valor. O view id da tabela de itens não é mais substituído para as mãos (`ViewOf` permanece para headgears e garment): a tabela do cliente pode dar a um item um view id que o Hercules não envia (D35). A linha **Hands** mostra `report.Hands.Describe()`. Os padrões permanecem (direita item 1101, esquerda item 2101).
- **Tratamento de erros**: nenhum novo. Nenhuma exceção escapa; uma mão não classificável é uma parte ausente; sem `LogError`.

### 4.12 Presets do compositor: `UnitComposerPreset`, `UnitComposerPresetStore` (revisão 2026-11-23)

Satisfaz FR-18 (e o ponteiro do FR-15). Somente editor: `Uninarok.Units.Editor` (assembly de plataforma editor) e um arquivo JSON em uma pasta `Editor`; sem código de runtime, sem biblioteca nova (`JsonUtility`, `System.IO`).

```csharp
namespace Uninarok.Units.Editor
{
    [Serializable] public struct PresetHand { public bool ByItem; public int Id; }   // o Equipment do compositor (view id ou item id)

    [Serializable] public sealed class UnitComposerPreset
    {
        public string Name;
        public UnitKind Kind; public int UnitJob;                 // modo Unit
        public int Class; public AccountSex Sex;                  // modo Player; Class é um valor de PlayerJob (a raça decorre dela; a janela não a edita)
        public int BodyStyle, HairStyle, HairColour, ClothColour; // BodyStyle = a variante
        public PresetHand Top, Mid, Low, Garment, Right, Left;   // como digitado (FR-17)
        public string Animation;                                  // nome de PcAnimation / MonsterAnimation: robusto a reordenação do enum
        public PlayMode Mode; public UninarokDirection Facing;
        // Não guardados (FR-18): giro, inclinação e distância da câmera de preview; frame; play/pause; direção da cabeça; velocidade; toggles de vista.
    }

    public sealed class UnitComposerPresetStore
    {
        public UnitComposerPresetStore(string userFile, string starterFile);   // paths injetáveis para testes
        public static UnitComposerPresetStore ForProject();   // UserSettings/Uninarok/UnitComposerPresets.json + o arquivo inicial
        public IReadOnlyList<(UnitComposerPreset Preset, bool Starter)> All { get; }   // iniciais primeiro, depois os do usuário por nome
        public string Problem { get; }                        // arquivo do usuário ilegível: mostrado na janela, senão null
        public bool IsStarter(string name);
        public bool IsTaken(string name);                     // sem espaços nas pontas, sem diferenciar maiúsculas, nos dois tipos
        public SaveResult Save(UnitComposerPreset preset, bool overwrite);   // Saved, NeedsConfirm (nome de usuário já usado),
                                                                             // Refused (nome de inicial, nome vazio)
        public bool Rename(string from, string to);           // somente de usuário; recusado se `to` já existe
        public bool Delete(string name);                      // somente de usuário
        public void Reload();                                 // lê os dois arquivos de novo (OnEnable, após um domain reload)
    }
}
```

- **Armazenamento** (D37, D38): presets do usuário em `Uninarok-client/UserSettings/Uninarok/UnitComposerPresets.json` (a pasta de projeto por usuário do Unity; ignorada pelo `.gitignore`, então salvar não deixa nada para commitar e outro checkout tem o seu próprio). Presets iniciais em `Assets/Scripts/Units/Editor/Presets/UnitComposerStarterPresets.json`, commitado, mesmo formato (`{ "Version": 1, "Presets": [ … ] }`). O store nunca escreve o arquivo inicial.
- **Iniciais** (quatro, FR-18): "Swordsman, dagger" (swordsman masculino, direita item 1201 Knife), "Swordsman, spear" (direita item 1401 Javelin), "Novice, rod" (novice masculino, direita item 1601 Rod), "Assassin, two knives" (assassin masculino, direita item 1201, esquerda item 1201). Estilo de cabelo 2, cor 3, sem headgear nem garment, `Idle`, `Loop`, South. Verificado contra `db/re/item_db.conf` em 2026-11-23: Knife 1201 é usável por Novice, Swordsman, Magician, Thief e Assassin; Javelin 1401 somente por Swordsman (portanto não Novice nem Acolyte); Rod 1601 por Novice, Magician e Acolyte. A classe de cada inicial pode usar seu item. O compositor não verifica isso para aparências digitadas (somente exibição). O do assassino dá `WeaponSource.Both` (FR-17).
- **Escrita**: o arquivo de usuário inteiro a cada vez, por um arquivo temporário e uma substituição, de modo que um salvamento interrompido deixa o arquivo antigo. A pasta é criada quando ausente.
- **Erros de leitura**: um arquivo de usuário que não pode ser lido ou interpretado gera um `LogWarning`, `Problem` é definido, a lista de usuário fica vazia e o arquivo é deixado intocado; o próximo salvamento primeiro o move para `UnitComposerPresets.unreadable.json`, para que nada se perca em silêncio. Um arquivo inicial ausente gera um warning e nenhum inicial.
- **Janela** (`RoUnitComposerWindow`): uma barra de presets acima das entradas de aparência: um popup listando todo preset, iniciais marcados "(starter)"; um campo de nome; **Save as new**, **Save** (sobre o preset de usuário selecionado), **Rename**, **Delete**. Save, Rename e Delete não são oferecidos (desabilitados) para um inicial. Salvar sob um nome de usuário existente pergunta antes (`EditorUtility.DisplayDialog`); o nome de um inicial é recusado com uma mensagem. Delete pergunta antes. `[SerializeField] string _preset` mantém a seleção através de um domain reload; `OnEnable` chama `Reload()`.
- **Escolher um preset**: copia seus campos de aparência, animação, modo de reprodução e direção para a janela, depois `ApplyLook()` e `PlayAnimation()`. Os sliders de câmera, direção da cabeça, velocidade, toggles e play/pause não são tocados; o frame reinicia em 0 (dono, 2026-11-23: o preset não mantém o frame anterior).
- **Ids ausentes** (FR-18): a aparência é carregada como qualquer aparência digitada (a fonte de assets do editor é síncrona), então toda parte que resolve é mostrada e a lista de partes marca o resto como ausente (FR-15). Problemas do próprio preset também contam: uma classe que não é um valor de `PlayerJob`, um nome de animação que não existe (→ `Idle`), uma direção ou modo de reprodução fora da faixa (→ South, `Loop`). Se houver qualquer problema, **um** `LogWarning` para o preset os lista ("[Unit Composer] preset 'X': 2 problems: HeadTop view id 65000 is not in the catalog; …"). Nunca `LogError`, nunca uma recusa. (Cargas em modo de edição não registram warnings por parte: `UnitView.OnLoaded` registra só em modo play.)
## 5. Threading e ciclo de vida

- Tudo roda na thread principal (regra da API do Unity). As conclusões do Addressables chegam na thread principal.
- **Ordem de execução:** `RoCamera.Update` (escreve eixos e alvo) → `CinemachineBrain` (LateUpdate, posiciona a câmera Unity) → `UnitSystemDriver.LateUpdate` → `SpriteSystemDriver.LateUpdate` (1000, agora somente actors não conduzidos). A ordem do driver é definida depois da do brain (T0.1: `CinemachineBrain` tem ordem de execução 100 no meta do seu script e atualiza em `LateUpdate`; seu `UpdateMethod` padrão é `SmartUpdate`, então o rig define `LateUpdate` para ambos os métodos de atualização); um teste afirma que o setor que `UnitSystem` lê em um frame é o que a câmera renderiza naquele frame.
- **Carregamento:** `UnitView.SetLook` inicia uma carga; até ela completar a unidade mantém suas partes anteriores (ou não mostra nada se for nova). Uma unidade destruída no meio da carga libera o que chegou (`UnitLoader` verifica um número de versão).
- **Estáticos:** `UnitSystem` usa `[AutoStaticsCleanup]` (regra UAL0010) e se reconstrói a partir das views habilitadas; `AddressablesUnitAssetSource` é uma instância pertencente ao bootstrap da cena (sandbox agora, a spec de mundo depois), não estática.
- **Editor:** os objetos de preview do compositor vivem na cena de preview e são destruídos ao fechar a janela; a fonte de assets libera tudo o que contou.
- **Revisão 2026-11-23:** `WeaponHands` roda dentro de `UnitLoader.Load` na thread principal, uma vez por carga, nunca por frame (FR-14 inalterado). O store de presets faz pequenas E/S de arquivo síncronas na thread principal do editor, somente em uma ação do usuário ou em `OnEnable` (que também roda após um domain reload).

## 6. Plano de testes

EditMode (`Tests/EditMode/Units`, `CameraRig`, `RoImport/Catalog/Composition`):

| Teste | FR |
|---|---|
| `UnitFacing_CameraSector_Borders` (0, 22, 22.5, 23, 90, 180, −45, 720) | FR-6 |
| `UnitFacing_Shown_SouthFrontAtDefault_BackAt180_SideAt90` | FR-6 |
| `UnitClock_BodyDrivesFrame_TrailOf150msFollows100msBody`, `_NoDriftAfter10MinutesSimulated`, `_OnceHoldStops`, `_OnceEndReportsOnce` | FR-5, FR-7 |
| `UnitClock_IdleAndSit_FrameIsHeadFacing`, `_HeadFacingIgnoredWhileWalking_ShowsAgainOnIdle`, `UnitView_HeadAndBodyTurnEveryFrame_Doridori` | FR-6, FR-8 |
| `UnitComposer_DefaultOrder_PerDirection`, `_RobeTopLayerAboveBody`, `_LayerSwapOnlyListedFrames`, `_HeadgearPriority_PerDirection_IgnoreRiding`, `_HeadAttachesToBodyAnchor`, `_ItemOffset_DoramVariant`, `_EmptyTables_StillSane` (tabelas sintéticas) | FR-3, FR-4 |
| `CompositionTables_ShadowScaleOf_Default1_Zero_Baby075` | FR-11 |
| `RoCompositionTablesBuilder_*` em pequenas fixtures de texto copiadas das tabelas decompiladas (cada forma de tabela, um arquivo ausente → warning) | FR-3, FR-4, FR-11 |
| `RoLuaReader_Calls_CapturedWithArguments` (D4) | FR-4 |
| `UnitLoader_ResolvesReferenceSet` (catálogo real no editor: conjunto completo de swordsman, knight peco, summoner, poring, um monstro de 64 actions, NPC), `_MissingHeadgear_ReportsReason`, `_PlayerJobOnNpc_ShowsAsPlayer`, `_HiddenJob_ShowsNothing` | FR-1, FR-2 |
| `UnitView_SetLook_KeepsFrameAndPosition` | FR-9 |
| `RoCamera_Clamps_Eases_Resets`, `RoCamera_DoubleClickVariants` (entrada simulada pela API do `RoCamera` e uma fixture de teste do Input System) | FR-12 |
| `RoCamera_DampingMatchesRoBrowser_At30_60_144Fps` (`Damper` do Cinemachine vs `min(1, 0.012 × dtMs)`, dentro de 2 % ao longo de 1 s) | FR-12 |
| `RoCamera_TiltOrbitsVertically_CameraHeightGrowsWithTilt_WithinLimits` | FR-12 |
| `SpriteActor_Driven_NotAdvancedBySystem_WritesOnlyOnChange` | FR-5, FR-14 |
| `SpriteActor_SetGround_WritesTheHeightInZScale`, `_SameValue_WritesNothing`, `_Off_KeepsZScale1`, `UnitView_LayerHeights_AreFromThePivot_AtTheDisplayScale` | FR-16, FR-14 |

PlayMode (`Tests/PlayMode/Units`):

| Teste | FR |
|---|---|
| `EntitySandbox_Loads_SpawnsReferenceSet_OnProntera` | FR-13 |
| `UnitSystem_ZeroGcAllocPerFrame_300Units` (ProfilerRecorder ao longo de 300 frames após o aquecimento) | FR-14 |
| `UnitSystem_AllPartsSwitchSectorSameFrame` (giro lento da câmera, direções das partes comparadas a cada frame) | FR-6 |
| `UnitView_FeetOnGround_SlopeOfPrtFild08_MinMaxTilt` (pé no espaço de tela vs ponto do chão, o teste de profundidade passa) | FR-10 |
| `UnitDepth_BackToAWall_IsWhole_4Turns_MinMaxTilt` (prontera, e iz_int quando importado: um swordsman em células onde uma parede o cortava antes), `_BehindABox_IsHiddenAsAnUprightPlane`, `_TwoUnits_SameOrderAsBefore`, `_TallUnitNearTheCamera_IsNotClipped`, `_Shadow_IsUnchanged`, `_GroundItemAtAWall_IsWhole` (World PlayMode) | FR-16 |

Manual (evidência em `evidence/`, referenciada em tasks): conjunto de referência vs visualizador de referência no compositor (8 direções, 4 giros de câmera); câmera lado a lado com o cliente original (T6.4); tempo do modo stress no PC do dono (números do FR-14).

**Revisão 2026-11-23** (EditMode; "catalog" = precisa do catálogo importado e das tabelas de composição, como `UnitLoader_ResolvesReferenceSet`; os demais usam dados sintéticos). Test-first: `WeaponHands_*` e `UnitComposerPresetStore_*` são escritos antes do seu código; os testes do loader e do compositor seguem sua implementação.

| Teste | FR | Dados |
|---|---|---|
| `WeaponHands_Combine_EveryCase` (tabela: arma/nenhuma, nenhuma/arma, arma/arma de assassino para os seis pares em ambas as ordens, arma/arma de swordsman, arma/escudo, katar sozinho e com um valor esquerdo, nenhuma/escudo, nenhuma/nenhuma, mãos desconhecidas) | FR-17 | synthetic |
| `WeaponHands_CombinedType_SixPairsEitherOrder_ElseZero`, `JobFamilies_IsAssassinFamily_EveryIdAndNotRogue` | FR-17 | synthetic |
| `WeaponHands_Classify_LeftByItemKind` (esquerda 1201 → arma, 2101 → escudo, 1 → escudo, 2220 → desconhecido, 9999999 → desconhecido; direita 2101 → desconhecido) | FR-17 | catalog |
| `UnitLoaderHands_AssassinTwoKnives_CombinedSprite`, `_KnifeLeftOnly_DrawnAsTheWeapon`, `_KnifeAndShield_Both`, `_Katar_Alone`, `_ShieldOnly`, `_SmallLeftValue_IsAShield`, `_SwordsmanTwoWeapons_RightOnly_NotMissing`, `_ReportNamesTypeAndHands`, `_UnknownLeftItem_MissingWithReason`, `_ChangeLeftHandWhileShown_KeepsFrame` | FR-17, FR-1, FR-9 | catalog |
| `CatalogWeaponTypes_HandsOf_IsWeaponHandsOf_EveryCase` (testes de World: o adaptador de combate retorna o tipo da regra de exibição para cada caso acima) | FR-17 | catalog |
| `UnitComposerPresetStore_SaveReload_AllFields_NoCameraFrameOrPlayState`, `_StartersListed_AndReadOnly`, `_NamesUniqueAcrossKinds_CaseInsensitive`, `_SaveOverUserName_NeedsConfirm_StarterNameRefused`, `_Rename_KeepsLook`, `_Delete_GoneAfterReload`, `_UnreadableFile_OneWarning_KeptAside`, `_UserFileUnderUserSettings` (pastas temporárias) | FR-18 | synthetic |
| `UnitComposerPresets_Starters_ResolveWithNoMissingPart` (o do assassino dá `WeaponSource.Both`), `_UnknownHeadgear_LoadsTheRest_OneWarning` (`LogAssert`) | FR-18, FR-17 | catalog |

Manual (dono, imagens de evidência em `evidence/`): a aceitação do FR-17 no compositor (assassino com duas facas em 8 direções e em `Attack3`, os outros casos); a aceitação do FR-18 em um checkout novo (iniciais listados e somente leitura; um preset de usuário após um domain reload e após reiniciar o editor; `git status` limpo após salvar; um segundo checkout não lista nenhum).

## 7. Migração e compatibilidade

- `SpriteActor` ganha `Driven` (padrão false): actors existentes (mapa, janela de preview, lookup do catálogo) se comportam como antes. `SpriteSystem` pula actors conduzidos.
- `Uninarok/RoSprite` ganha `_DepthBias` (padrão 0): todo material existente renderiza como antes; o material da unidade define 0.5. Com o FR-16 um renderer parece o mesmo de antes, a menos que seu material tenha um bias e suas camadas carreguem uma altura (§4.10).
- A importação do catálogo ganha uma categoria Composition; as categorias existentes e suas saídas permanecem inalteradas.
- `InputSystem_Actions.inputactions` ganha um mapa `Camera`; mapas existentes inalterados.
- `Packages/manifest.json` ganha `com.unity.cinemachine` (T0.1).
- Docs atualizados nos mesmos commits: `SpriteAction.md` (namespace dos enums), `UninarokPosition.md` (offset de frente, T0.3), sprite-catalog.md §1 ("later spec" → SPEC-0009 para as tabelas de composição).
- Itens do BACKLOG fechados por esta spec: "Sprites over the ground" (variante E), "Draw order between the parts of one character".
- **Revisão 2026-11-23, código implementado que ela altera** (mantido, não reescrito; cada mudança é uma task):
  - `Units/Loading/UnitLoader.cs` `Player()`: as chamadas de arma e escudo tornam-se a resolução de mãos da §4.11. O comportamento muda apenas para um valor esquerdo que é uma arma (desenhada, antes "missing: is a Weapon") e para duas armas (sprite combinado ou somente a direita). Os `UnitLoaderTests` existentes (`_ByItemId_WrongKindIsMissing`, o conjunto de referência com `Shield = 1, ShieldItem = 2101`) mantêm seus resultados.
  - `Units/Loading/UnitLook.cs`: doc dos campos de mão, `RightValue`/`LeftValue`; layout e igualdade inalterados, então aparências serializadas (sandbox, testes) ainda carregam.
  - `Units/Loading/UnitParts.cs`: `LoadReport.Hands`.
  - `World/View/Combat/CatalogWeaponTypes.cs`: `TypeOf` delega, `HandsOf` adicionado; mesmos resultados para todo teste existente. `World/View/EntityLookMapping.cs`: `IsItem` delega (mesmo 500).
  - `Units/Editor/RoUnitComposerWindow.cs`: `_weapon`/`_shield` renomeados com `[FormerlySerializedAs]` (uma janela aberta mantém seus valores), mãos não mais convertidas pela tabela de itens, linha Hands e barra de presets adicionadas.
  - Não alterados por este plano: `World/Combat/CombatTimeline.cs` (`AttackNumber` usa somente a mão direita) e `World/Combat/AttackMotions.cs` (`NumberOf(…, secondHand)` pareia short sword, sword e axe por conta própria): revisão do PLAN-0011 (R13). `Units/Dev/EntitySandboxPanel.cs` mantém seus rótulos "Shield view/item"; os valores significam a mão esquerda e funcionam sem mudança.
  - Docs nos mesmos commits: composition-reference.md ganha uma seção "Hands" (a tabela da §4.11) junto com a mudança em `WeaponHands`; sprite-catalog.md §3.8 já está correto.

## 8. Decisões

| # | Decisão | Rejeitado | Por quê |
|---|---|---|---|
| D1 | Tabelas de composição importadas uma vez em um único asset, como uma categoria do catálogo | Ler lub em tempo de execução; um asset por tabela | Sem código de GRF/lub no player; uma carga; as tabelas são pequenas (≈ 1 MB de origem). Precisa da correção de redação da spec §6 (§1). |
| D2 | Novo assembly `Uninarok.Units` acima de Sprites e SpriteCatalog | Pôr a composição em `Uninarok.Sprites` | Sprites permanece agnóstico a dados (princípio do PLAN-0007); unidades precisam de catálogo e mapa, sprites não devem. |
| D3 | `UnitComposer`/`UnitFacing`/`UnitClock` puros, componentes finos | Lógica dentro de `UnitView` | Testes EditMode em tabelas sintéticas; o mesmo código no jogo, no sandbox e no compositor. |
| D4 | Estender `RoLuaReader` para capturar chamadas de nível superior (`name(args)` → uma lista de chamadas com argumentos literais e referências) | Uma VM Lua real (MoonSharp/NLua); transcrever as tabelas à mão | Nenhuma biblioteca nova; offsets de montaria e de itens são listas simples de chamadas; transcrever apodreceria. |
| D5 | Arrays planos ordenados + busca binária em `CompositionTables` | Dicionários serializados | O Unity serializa arrays; as buscas são raras (só ao recompor) e sem alocação. |
| D6 | Partes como `SpriteActor`s filhos em modo conduzido | Um novo renderer de malha em batch para unidades | Reaproveita as regras de camada e paletas testadas do PLAN-0007; batching pode vir depois se o FR-14 falhar (R4). |
| D7 | Correção de chão como depth bias no espaço de clip em `Uninarok/RoSprite` (somente profundidade) | Mover o sprite 0.5 u ao longo do raio de visão e encolhê-lo para compensar | Mesma imagem da variante E (aprovada): o sprite mantém o tamanho que a perspectiva lhe dá no seu lugar real, e ainda encolhe quando a câmera se afasta; sem matemática de transform por unidade; uma propriedade de material. |
| D8 | Rig Cinemachine 3 (`CinemachineCamera` + `OrbitalFollow` + `RotationComposer`) conduzido por nossos próprios `RoCamera`/`RoCameraInput`; amortecimento do Cinemachine ajustado para igualar o easing do roBrowser (0.384 s / 0.768 s); limites dos padrões de `viewpointtable.txt`; perspectiva 15° | Câmera orbital escrita à mão; nosso próprio easing com o amortecimento do Cinemachine desligado; o controlador de entrada do Cinemachine; ortográfica | Decisões do dono (2026-11-21): o Cinemachine dá o rig, a lente, a suavização, blends e trabalho de câmera posterior (cut-scenes, trocas de mapa); ambas as suavizações são exponenciais, então um tempo de amortecimento reproduz o roBrowser e permanece independente da taxa de frames. Os controles com modificadores do RO ficam em uma camada fina de entrada. Ortográfica: spec OQ-6. |
| D9 | Idle/sit: o frame mostrado é a direção da cabeça (3 frames: reta, direita, esquerda), não um loop temporizado, para jogadores | Idle em loop como os monstros; uma rotação de cabeça separada | Combina com o modo como o cliente guarda giros de cabeça (shift + clique, `/doridori`); a confirmar em T0.2 (R3); faz o FR-8 não custar nada. |
| D10 | `IUnitAssetSource` com Addressables (jogo) e AssetDatabase (editor) | Addressables em modo de edição | O compositor e os testes EditMode funcionam sem construir conteúdo Addressables; o mesmo código de loader. |
| D11 | Código dev sob `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD` e a cena sandbox fora da lista de build | Flag de runtime | Mesma regra do código dev da SPEC-0001; nada é distribuído. (O warning de depreciação de `DEVELOPMENT_BUILD` está no BACKLOG, não corrigido aqui.) |
| D12 | Sombra = o sprite `shadow` do cliente (D20: não é um efeito do catálogo), plana no chão, escalada por tabela × escala de exibição | Um projetor ou malha blob | Usa o sprite e a tabela do próprio cliente; barato. |
| D13 | `RoCamera.SnapToTarget()`: define `CameraTarget` para o alvo atual e teleporta o estado do Cinemachine de uma vez (`CinemachineCamera.OnTargetObjectWarped` ou `ForceCameraPosition`, escolhido em T6.5 a partir da versão instalada), mantendo giro, inclinação e zoom | Deixar o amortecimento de seguimento deslizar a câmera pelo mapa; desligar o amortecimento por um frame | Adicionado em 2026-11-21 a pedido do dono para a SPEC-0010 (troca de mapa e teleporte devem mostrar o personagem no primeiro frame, SPEC-0010 FR-12); pertence à câmera, então é construído aqui. |
| D14 | Cinemachine 6.7.0 (T0.1) | 3.1.x | O Unity 6.7 traz o Cinemachine 3 sob o número de versão do próprio editor; o registro não oferece 3.x para este editor. Mesma API. |
| D15 | A direção é `(4 − network − sector) mod 8` (T0.2, T0.3): a ordem de rede é anti-horária a partir do norte, a do sprite horária a partir da frente, então um offset constante não basta | Apenas a constante `FrontOffset` (§4.3) | Tabela do cliente `OffsetItemPos.Direction`, Hercules `dirx`/`diry` (composition-reference.md §1) |
| D16 | Regras de garment a partir das funções do cliente (T0.2): `_New_DrawOnTop` decide atrás ou na frente por frame (listado = atrás); apenas as novas tabelas "big" são importadas (o tamanho é sempre big); garments de `RobeTopLayer`, quando na frente, vão acima de todo headgear, os demais recebem prioridade 400; linhas de `HeadToBody` põem o **garment** sob a cabeça | Regras 3 e 5 da §4.5 como escritas inicialmente (camada superior acima do corpo em toda direção; cabeça sob o corpo) | Uma mochila acima do corpo de frente cobre o peito (verificação por imagem); as colunas da linha são (sexo, job, garment, action, frame) |
| D17 | Edições de montaria e de corpo são importadas e o compositor pode aplicá-las, mas ficam **desligadas** por padrão (`ComposeInput.RidingEdits`) | Aplicá-las | Seus valores contradizem nossos corpos de montaria (35 px em uma cabeça que está bem posicionada): composition-reference.md §2.5. Verificação do dono contra o cliente original |
| D18 | Linhas de `Transparency` são garments (T0.2), alfa médio constante | Headgears | Os ids com valores são nomes de robe |
| D19 | Em idle e sit uma parte com 3 × k frames (headgears e garments animados, 24 ou 48) reproduz seu grupo de k para a direção da cabeça, no tempo de frame do idle do corpo; uma parte com 3 frames mostra a direção da cabeça. Unidades (monstros, NPCs) fazem loop de idle normalmente | `frame % count` em idle (um chapéu animado ficaria parado ou giraria a cabeça) | Contagens de frames dos dados, roBrowser |
| D20 | Um sprite extra, `sprite/shadow`, é convertido pela importação Composition (não está nos efeitos do catálogo) e referenciado por `CompositionTables.Shadow` (um `SpriteRef`; o sprite é estático, sua sheet está na entrada da pasta de sheets) | Efeito `shadow` do catálogo (D12) | O arquivo está na raiz de sprite, fora da pasta de efeitos (composition-reference.md §2.9) |
| D21 | `Uninarok.Units.Dev` é somente dev por sua restrição de define no asmdef (`UNITY_EDITOR || DEVELOPMENT_BUILD`), e `UnitSystem.Camera` é a câmera de saída do Unity (o rig referencia Units, para `UnitFacing`) | `#if` em todo arquivo dev (D11); `UnitSystem.Camera` do tipo `RoCamera` (§4.6) | Uma restrição exclui o assembly inteiro e evita o warning `UAC0009` de `DEVELOPMENT_BUILD` no código; Units e CameraRig se referenciariam mutuamente |
| D22 | `RoCamera` suaviza o próprio alvo da câmera (`Damper`, 0.768 s) em `LateUpdate` na ordem 50 (antes do brain, 100); o amortecimento de posição do `OrbitalFollow` é 0 e a distância é o raio da órbita; `SnapToTarget` move o alvo e chama `CinemachineCamera.OnTargetObjectWarped` (escolha de T6.5) | Amortecimento de posição no `OrbitalFollow` (§4.7); `RoCamera.Update`; `ForceCameraPosition` | Com o amortecimento na órbita, o rotation composer continua olhando para o alvo não amortecido e a vista oscila (e muda de setor) ao seguir; a curva é a mesma. LateUpdate segue uma unidade movida no Update deste frame |
| D23 | O easing do roBrowser e o do Cinemachine concordam após 1 s (menos de 2 %), não a cada instante: o passo por frame do roBrowser está adiantado pelo seu próprio erro de taxa de frames, no máximo 9.0 % da distância a 30 fps, 4.1 % a 60 e 1.7 % a 144 (medido pelo teste, cerca de 80 ms após o início do movimento) | O "menos de 1 % do passo" da §4.7 a 60 fps | Aritmética: 0.8 contra e^(-0.2) = 0.819 por frame. A curva do Cinemachine é a independente da taxa de frames, como pretendido |
| D24 | Um job sem corpo no catálogo usa os sprites do seu job base em `LAYER_ALL_TABLE_LIST` do cliente (já importada); classes baby têm escala de exibição 0.8, que multiplica a sombra também | Linhas baby e high em `class-bodies.csv` (uma importação completa do catálogo para dados que as tabelas já têm); o 0.75/0.82 da tabela de sombra como escala do corpo | Relato do dono (2026-11-22): classes baby não desenhavam nada. A causa também escondia as primeiras classes high (4001 a 4007) e as classes `_T`. 0.8 é o `EntityView` do roBrowser (`isBaby(job) ? 4 : 5`), que dimensiona a sombra com ele. A imagem de comparação de tamanho do dono (2026-11-22) concorda |
| D25 | O driver de `UnitSystem` é apenas `HideInHierarchy`, e somente o driver atual faz tick (outro se autodestrói) | `HideAndDontSave`, como o driver do `SpriteSystem` | Relato do dono (2026-11-22): animações rápidas demais no sandbox. Um objeto `DontSave` sobrevive à saída do modo play, então cada sessão acrescentava um tick por frame (4 medidos); o compositor conduz sua própria unidade e estava certo |
| D26 | Um garment na frente do corpo vai **sob a cabeça** enquanto a vista mostra o rosto: direções 0, 1, 7, e 6 em toda animação exceto idle, walk e sit (`UnitComposer.ShowsFace`) | Prioridade 400 ou a camada superior em toda direção (§4.5 regra 4) | Relato do dono (2026-11-22): acolyte masculino, Attack2, a partir do frame 5 as asas cobriam a cabeça. As tabelas só dizem atrás ou na frente do corpo; as vistas de ataque vêm em dois grupos (0, 1, 6, 7 e 2 a 5), como suas linhas. Visto de trás (2 a 5) a regra permanece |
| D27 | (substituída pela D41) O alfa da sombra é 0.69 | 0.45 (primeiro candidato); 0.5, o valor do ACT | `shadow.act` dá à sua camada alfa 0x80 e o cliente mistura em espaço gama: chão 178,157,83 sob o 35 cinza do sprite vira 106,96,59 (a imagem do dono do original: 108,98,58). Nós misturamos em espaço linear, onde 0.69 dá o mesmo sobre chão de brilho médio (0.64 a 0.72 de escuro a claro). |
| D28 | A altura da camada acima do ponto do chão viaja em sua escala z local (§4.10) | `MeshRenderer.SetShaderUserValue` (não existe em `SpriteRenderer` no 6000.7.0b7); um property block por camada (sai do SRP batcher); `renderingLayerMask` (também chega ao shader, mas é um filtro de renderização); a posição do pivot (muda a cada frame ao andar); um billboard esticado só em yaw (a perspectiva aumenta a cabeça) | Verificado em 2026-11-22 com um shader em memória: a escala z chega inalterada com e sem property block e instancing. Um número que não depende nem da câmera nem do lugar da unidade, escrito com o frame. |
| D29 | Interseção exata do raio de visão com o plano vertical; o mais próximo entre ela e o bias de D7 | `h * tan(tilt)` (uma aproximação fora do centro da tela sob perspectiva); somar o bias ao plano | Protótipo 2026-11-22, swordsman, cerca de 300 amostras aleatórias por mapa (células podem se repetir) ao lado de algo não caminhável, inclinações 50° e 65°, pixels visíveis: prontera 168,724 → 201,428 de 290,504, iz_int 178,845 → 232,295 de 288,210, nenhuma amostra pior. A soma deixaria uma unidade aparecer 0.5 u através das paredes ao longo de toda a sua altura. |
| D30 | (dono, 2026-11-22) Enquanto a câmera alcança, `RoCamera` move o alvo da câmera por menos de um pixel através da vista, de modo que o que ela segue fique a um número inteiro de pixels do centro da tela (`RoCameraSettings.AlignToPixels`). O lugar suavizado é mantido à parte, então nada se acumula | MSAA (273 de 2009 pixels de um sprite mudam entre lugares sub-pixel, como sem ele); sheets bilineares (mudam menos, e borram); encaixar a própria câmera em uma grade do mundo | Um texel tem 1.46 pixel de largura na vista padrão e as sheets são amostradas sem filtro, então as colunas de dois pixels de largura se movem quando o sprite se move por parte de um pixel. Pixels que mudam de frame a frame ao seguir: 112 de lado e 281 na diagonal antes, 0 e 9 com a unidade seguida em pixels inteiros. No jogo (int_land, 1920 x 1080, até 54 pixels atrás) nunca ficou a mais de 0.001 pixel. Uma unidade que passa andando não é ajudada. |
| D31 | (revisão 2026-11-23, FR-17) A regra de duas mãos é uma classe pura, `WeaponHands` (com `JobFamilies`), em `Uninarok.Units`; o loader a chama, o combate a chama por `CatalogWeaponTypes.HandsOf` | No código de combate de `Uninarok.World` (`AttackMotions`); em `Uninarok.SpriteCatalog`; uma cópia por lado | Revisão de spec: SPEC-0009 FR-17 e SPEC-0011 FR-15 compartilham uma regra. Units não pode referenciar World (World referencia Units); o catálogo não conhece nem jobs nem tipos de arma (esses estão em `CompositionTables`); duas cópias divergiriam, o que a revisão proíbe |
| D32 | (FR-17) O tipo do valor esquerdo vem da tabela de itens do catálogo (`SpriteCatalog.TryGetItemView`); um valor abaixo de 500 é um escudo | Ler o valor esquerdo como um tipo de arma, como `CatalogWeaponTypes.TypeOf` faria (o view 1 de escudo lê-se como short sword); adivinhar por faixas numéricas de item ids | Revisão de spec (FR-17: "pelo tipo do item, não pelo número"); a tabela de itens já está carregada para `TryFindEquipmentByItem` |
| D33 | (FR-17) Duas armas na família assassino desenham a entrada combinada do catálogo de view id 25..30 no slot da arma; uma arma esquerda sozinha é resolvida como uma arma da mão direita seria (seu próprio sprite onde o catálogo tem um, senão o do seu tipo) | Desenhar dois sprites de arma única, o esquerdo espelhado; para uma arma esquerda sozinha, sempre o sprite do tipo base | O cliente tem um arquivo por par (`_단검_단검`), já importado; "como se fosse a única arma" (SPEC-0011 FR-15) é o que uma arma da mão direita mostra |
| D34 | (FR-17) `UnitLook.Weapon`/`WeaponItem` e `Shield`/`ShieldItem` mantêm seus nomes e significam a mão direita e a esquerda | Renomear para `Right`/`Left` | Sem ganho de comportamento; a renomeação tocaria World, o sandbox e cerca de dez testes, todos implementados e passando |
| D35 | (FR-15) O compositor passa cada mão como digitada: o modo item define apenas o item id, o modo view apenas o view id; o view id da tabela de itens não é substituído para as mãos | Manter `ViewOf` para as mãos (implementado em T7.3) | Revisão de spec: "como o servidor as envia". O Hercules envia o item id quando seu próprio item_db não tem `View` (Knife 1201), enquanto a tabela do cliente pode dar ao item um view id: substituí-lo transformaria uma faca esquerda em um valor pequeno, isto é, um escudo. `[FormerlySerializedAs]` mantém os valores das janelas abertas |
| D36 | (FR-15) `LoadReport.Hands` carrega o `HandsResult`; o compositor mostra `Describe()` | Ler de volta o texto do relatório | Uma fonte para a linha Hands e para os testes |
| D37 | (revisão 2026-11-23, FR-18) Presets do usuário em um arquivo JSON sob `UserSettings/Uninarok/` | `EditorPrefs` (por máquina, compartilhado por todo checkout nela, então "outro checkout não o lista" falha a menos que indexado por path; registro no Windows); `Library/` (perdido quando a library é reconstruída); um arquivo sob `Assets/` (commitado) | Revisão de spec (por usuário, nunca commitado, sobrevive à reinicialização); `UserSettings/` é a pasta de projeto por usuário do Unity e já é ignorada |
| D38 | (FR-18) Presets iniciais em um arquivo JSON commitado no mesmo formato, sob uma pasta `Editor`; somente leitura para o store e a janela | Literais C# (um segundo formato para manter em sincronia); um asset ScriptableObject (editável no Inspector, portanto não somente leitura na prática) | Revisão de spec (quatro iniciais, sempre listados, somente leitura); um formato significa que "salvar como novo preset de usuário" e os iniciais fazem round-trip do mesmo jeito; uma pasta `Editor` o mantém fora dos builds |
| D39 | (FR-18) Animação guardada por nome, outros enums por valor; valores fora da faixa recorrem a um padrão (Idle, Loop, South) e contam para o único warning do preset | Valores de enum para a animação; recusar um preset com um valor ruim | `PcAnimation`/`MonsterAnimation` podem crescer ou ser reordenados; a spec diz carregar o que puder ser carregado, um warning, nunca recusar |
| D40 | (processo) Esta revisão é escrita como novas seções (§4.11, §4.12) e notas "Revisão 2026-11-23"; as seções implementadas permanecem como estavam | Reescrever §4.2, §4.9 | Regra do dono para revisões: o trabalho implementado é mantido e a mudança permanece revisável |
| D41 | (revisão 2026-12-10, espaço de cor) O alfa da sombra é 0x80 (128/255), o valor do ACT: o projeto passou a Gamma (`docs/color-space.md`) e mistura como o cliente | Manter 0.69 (era a compensação da mistura linear, D27) | Em gama, 0x80 sobre o chão dá o que a imagem do dono do original mostra (D27) |

## 9. Riscos

| # | Risco | Mitigação |
|---|---|---|
| R1 | A direção de rede 0 e a frente do sprite podem diferir por um offset fixo (o doc do enum diz idênticas; o comentário do preview diz que a direção 0 fica de frente para o observador). | T0.3 verifica uma captura real contra o cliente original antes de qualquer código de direção; o offset é uma constante em `UnitFacing`, coberta por testes. |
| R2 | Partes com menos frames que o corpo: repetir, manter ou ocultar? | T0.2 compara o visualizador de referência no conjunto de referência; a regra é uma linha em `UnitClock`. |
| R3 | O significado de algumas colunas de tabela (`*layerdir_*`, `_2dlayer_headtobody`, `SetBodySprEditInfo`) é desconhecido apenas pelos dados. | T0.2 documenta cada uma com Confirmed/Candidate como o sprite-catalog.md fez; as regras Candidate são verificadas no compositor contra o visualizador de referência; uma coluna errada é uma correção de tabela, não um redesenho. |
| R4 | 300 unidades × até 10 partes × camadas = milhares de `SpriteRenderer`s podem estourar 2 ms. | Recompor somente na mudança; as partes escrevem só na mudança de frame; medir em T7.2 cedo com o modo stress; o fallback (mudança de plano primeiro) é um renderer de malha em batch por unidade. |
| R5 | O depth bias de 0.5 u pode deixar uma unidade aparecer através de uma parede fina ou borda de modelo. | O bias é uma propriedade de material; ajustado no sandbox em prontera; valor documentado. |
| R6 | Medir os padrões da câmera exige o cliente original rodando ao lado do editor. | Task do dono T6.4; até lá os valores da pesquisa são usados e a aceitação do FR-12 não é marcada. |
| R7 | Handles do Addressables vazando em mudanças rápidas de aparência. | Cargas versionadas, fonte com contagem de referências, um teste que carrega/muda/destrói 1.000 vezes e verifica que as contagens voltam a zero. |
| R8 | Cinemachine no beta do Unity 6000.7: a versão pode gerar warnings ou se comportar diferente; sua fórmula de amortecimento pode diferir da suposta (4.605 / dampTime). | T0.1 o adiciona e compila sem warnings e lê `Damper` no código-fonte instalado; se a fórmula diferir, os tempos de amortecimento são recalculados (uma configuração cada); um teste compara a curva do Cinemachine com a do roBrowser a 30, 60 e 144 fps. |
| R9 | As cópias de `viewpointtable.txt` encontradas são cópias da comunidade do arquivo do cliente (comentário do cabeçalho parcialmente ilegível, bytes coreanos corrompidos); o cliente em nossos dados pode diferir. | Os limites são configurações, não constantes; T6.4 os verifica na tela contra o cliente original. |
| R10 | Escalas z diferentes podem custar batches de draw, ou uma versão posterior do Unity pode tratar a matriz de uma camada de forma diferente. | A fase 9 compara batches e tempo de frame com e sem as alturas no modo stress; os testes `UnitDepth_*` falham se o canal quebrar; o fallback (mudança de plano primeiro) é `renderingLayerMask`. |
| R11 | Uma inclinação acentuada torna a imagem vertical alta (1.6 u a 65° fica com 3.8 u de altura), então uma unidade logo atrás de um objeto baixo fica menos ou mais escondida do que o olho espera. | É o que uma imagem vertical ali faz, que é o FR-16; o dono verifica as imagens de evidência. |
| R12 | (revisão 2026-11-23) A SPEC-0011 ainda é Draft para o FR-15; se sua regra de mãos mudar na aprovação, o FR-17 muda junto. | Uma regra em uma classe (D31): uma mudança é uma edição e seu teste de tabela; o dono aprova as duas revisões juntas. |
| R13 | Até a revisão do PLAN-0011 chegar, o combate escolhe o movimento só pela mão direita e pareia armas no próprio `AttackMotions`: um assassino com uma faca só na esquerda mostra apenas a faca mas toca `Attack1`. | Rodar a task de `WeaponHands` desta revisão antes da do PLAN-0011; `CatalogWeaponTypes_HandsOf_*` existe para que o combate só precise chamá-la; o PLAN-0011 remove seu pareamento. |
| R14 | Um valor esquerdo pequeno (abaixo de 500) é lido como view id de escudo (FR-17). Uma arma da mão esquerda poderia chegar como um valor pequeno? | **Medido em 2026-11-23: não.** Nenhuma das 1.064 armas de `db/re/item_db.conf`, das 708 de `db/pre-re/item_db.conf` ou das de `db/item_db2.conf` tem um `ViewSprite`, então o Hercules (`clif_get_weapon_view`) sempre envia o item id da arma (500 ou mais), e um valor esquerdo pequeno só pode ser o view id de um escudo (2101 Guard tem view 1). A regra é mantida, com a evidência escrita em composition-reference.md; se um item de servidor futuro der a uma arma um `ViewSprite` pequeno, ela aparece como escudo e a lista de partes diz "left value 3 counts as a shield view". |
| R15 | Um sprite combinado pode estar ausente para algum job ou sexo da família (Guillotine Cross, classes baby pelo job base). | Então é uma parte ausente com seu motivo, o resto aparece (FR-1); `UnitLoaderHands_*` roda sobre todo id da família e sexo e lista o que falta. |
| R16 | Ids da família assassino que `PlayerJob` não tem (segundos trajes acima de 4300) não estão em `JobFamilies`. | A revisão do PLAN-0011 adiciona sua tabela de famílias à mesma classe; o FR-17 então a segue. |
| R17 | Um arquivo de presets de usuário editado à mão pode estar malformado. | Um warning, o arquivo é mantido à parte antes do próximo salvamento (§4.12), nunca perdido em silêncio. |

## 10. Rastreabilidade

| FR | Seções do plano | Testes / evidência |
|---|---|---|
| FR-1 | 4.2, 4.5; alterado em 2026-11-23: 4.11 (D32, D34) | `UnitLoader_ResolvesReferenceSet`, `_MissingHeadgear_ReportsReason`; `UnitLoaderHands_*` |
| FR-2 | 4.2 | `_PlayerJobOnNpc_ShowsAsPlayer`, `_HiddenJob_ShowsNothing` |
| FR-3 | 4.1, 4.5 | `UnitComposer_*Order*`, `_RobeTopLayer*`, `_LayerSwap*`, `_HeadgearPriority*`; evidência do compositor |
| FR-4 | 4.1, 4.5 | `_HeadAttachesToBodyAnchor`, `_ItemOffset_DoramVariant`, edições de montaria; evidência do compositor |
| FR-5 | 4.4 | `UnitClock_*`, `SpriteActor_Driven_*` |
| FR-6 | 4.3, 4.6, 4.7 | `UnitFacing_*`, `UnitSystem_AllPartsSwitchSectorSameFrame` |
| FR-7 | 4.4 | `UnitClock_OnceHold*`, `_OnceEnd*`; fallback de NPC |
| FR-8 | 4.3, 4.4 | `UnitClock_IdleAndSit_FrameIsHeadFacing` |
| FR-9 | 4.2, 4.6 | `UnitView_SetLook_KeepsFrameAndPosition` |
| FR-10 | 4.6 (D7) | `UnitView_FeetOnGround_*`; evidência do sandbox |
| FR-11 | 4.1, 4.6 (D12) | `CompositionTables_ShadowScaleOf_*`; evidência do sandbox |
| FR-12 | 4.7 (D8) | `RoCamera_*`; evidência lado a lado (T6.4) |
| FR-13 | 3, 4.8 (D11) | `EntitySandbox_Loads_*`; verificação de build de release |
| FR-14 | 4.6, 4.8 | `UnitSystem_ZeroGcAllocPerFrame_300Units`; tempo do modo stress no PC do dono |
| FR-15 | 4.9 (D10); alterado em 2026-11-23: nota da 4.9, 4.11 "Compositor" (D35, D36), 4.12 | execução de aceitação do compositor com imagens de evidência; `UnitLoaderHands_ReportNamesTypeAndHands` |
| FR-16 | 4.10 (D28, D29) | `UnitDepth_*`, `SpriteActor_SetGround_*`; evidência de prontera, iz_int e stress |
| FR-17 | 4.11 (D31, D32, D33, D34), 7 | `WeaponHands_*`, `JobFamilies_*`, `UnitLoaderHands_*`, `CatalogWeaponTypes_HandsOf_IsWeaponHandsOf_EveryCase`; evidência do compositor (assassino, 8 direções, `Attack3`) |
| FR-18 | 3, 4.12 (D37, D38, D39) | `UnitComposerPresetStore_*`, `UnitComposerPresets_*`; verificação manual de checkout novo, domain reload e reinício |

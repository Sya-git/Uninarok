# PLAN-0019: Janela de skills

| Implements | [spec.md](spec.md) | Status | Implemented | Audience | Arquitetos, devs seniores, IA |
|---|---|---|---|---|---|

Base: janelas, skin, input e `Esc` do [PLAN-0018](../0018-ui-windows/plan.md) (usados sem redefinir); `OwnSkills`, `OwnSkillUse` do [PLAN-0015](../0015-skills/plan.md) §4.2, §4.3; catálogo do [PLAN-0014](../0014-skill-data/plan.md) §4.1-§4.3 (anotado no §4.3); ícones do [PLAN-0008](../0008-sprite-catalog/plan.md). Normativos: [PARAMETER_CHANGE.md](../0001-networking-core/Packets/In/MapServer/PARAMETER_CHANGE.md), [original-client-skill-data.md](../0014-skill-data/original-client-skill-data.md). Referência visual: as capturas do cliente original enviadas pelo responsável em 2026-12-09 (acólito com 0 pontos; noviço com 1 ponto; clique pendente em Diminuir Agilidade; hover com pré-requisitos; a janela inteira numa tela 2K, medida no §4.5). Personagem da janela (FR-8): `UnitView`, `UnitSystem` e `UnitPreviewStage` do [PLAN-0009](../0009-unit-display/plan.md); `WorldPresenter` e `EntityLookMapping` do [PLAN-0010](../0010-world-session/plan.md). Caminhos relativos a `Uninarok-client/Assets/`.

**Emenda 2026-12-11 aprovada pelo responsável** (revisão visual do responsável, FR-1, FR-8, FR-9): moldura moderna na skin base, medidas e fontes re-baseadas nas capturas 1:1 do responsável (escala 1 do painel; 2.png lista, 3.png grade), personagem 1:1 com câmera ortográfica e ícone de skill só com animação. Seções: §4.5, §4.7, §4.8, §4.9, §3, §6, §8 (D35-D40, P8), §9, §10. As capturas são a referência das medidas; os números finais são confirmados pela conferência visual do responsável.

## 1. Restrições e premissas

Base para FR-1 a FR-10.

- UI Toolkit em runtime sobre a base da SPEC-0018 (`UiWindow`, `UiWindowManager`, `UiSkin`, `UiWorldBinder.HotkeysAllowed`). Nenhuma biblioteca nova.
- A interface não envia pacotes: pede ao jogo (`OwnSkillUse.Learn`, `OwnSkillUse.Choose`) e lê o modelo (`OwnSkills`, `OwnStatus`, catálogo). Os níveis pendentes (FR-3) são estado do modelo da janela, sem pacote até o Aplicar.
- Unity API só na thread principal.
- **O que já existe no código** (conferido em 2026-12-09):

| Necessidade | Existe? | Onde |
|---|---|---|
| Lista de skills do servidor (nível, `Upgradable`, `inf`) | sim | `OwnSkills`, `OwnSkill` (`World/Skills/`) |
| Pedir um nível (`0x0112`) | sim | `OwnSkillUse.Learn(int)`; só envia com `Upgradable` na lista local |
| Usar num nível | sim | `OwnSkillUse.Choose(int skillId, int level = 0)`; 0 = aprendido |
| Pontos de skill | não | `OwnStatus` ignora a variável 12; `CharInfo.SkillPoint` é lido e não usado |
| `bSeperateLv`, `MaxLv`, `_NeedSkillList`, `SpAmount` no catálogo | não | `RoSkillClientTables.ReadInfoList` lê `MaxLv` mas só `SkillName` chega ao `SkillRecord` |
| SP por nível em runtime | só o do aprendido | `OwnSkill.Sp` (do servidor, nível aprendido; 0 nas de nível 0) |
| Janelas, skin, minimizar, fechar ao sair | PLAN-0018 (a implementar antes) | `UiRoot.Windows`, `UiRoot.Skin` (depois do `Awake`); `UiWindowManager.CloseAll()` e o evento `Closed` (X, `Esc`, `Close`, `CloseAll`); `UiWindow.ShowMinimize` e `MinimizeClicked`; `Clamp` também quando a janela muda de tamanho; o `UiWorldBinder` chama `CloseAll` ao sair do jogo |
| Slot da árvore | não | `RoSkillClientTables.ReadTree` ordena por slot e descarta o número |
| Descrição de skill (FR-10) | não | `skilldescript.lub` está em `luafiles514/lua files/skillinfoz/` e nenhum leitor o lê; formato conferido (§4.10) |
| Tempos de conjuração (FR-10) | não, no cliente | só no `skill_db.conf` do Hercules (`CastTime`, `FixedCastTime`, `AfterCastActDelay`, `CoolDown`); `RoSkillDb` não os lê (§4.10) |
| Saber que a lista do servidor chegou | não | `OwnSkills` não distingue "vazia" de "ainda não recebida" |
| Personagem atual na sessão | não | `SessionContext.CharacterId` existe; `WorldSession` não o expõe |
| Catálogo em `World.UI` | não | `WorldBootstrap.SkillDb` é `internal` |
| Desenhar um personagem com câmera própria | só editor | `UnitPreviewStage` (`Units/Editor`): `UnitView` fora do `UnitSystem`, passo por `UnitSystem.StepOne` com a rotação da sua câmera. `StepOne` e `Unregister` são `internal` |
| Aparência do personagem próprio | sim | `Entity.Look` no modelo; `EntityLookMapping.ToUnitLook` (público, `World.View`) |
| Carregador de unidades do mundo | interno | `WorldPresenter._loader` (privado); material em `WorldBootstrap.UnitMaterial` |
| Sentado | sim | `PcAnimation.Sit`; o presenter toca `Sit` para `EntityState.Sitting` |
| Cabeça para os lados | sim | `UnitView.HeadFacing`, válido em `Idle` e `Sit` (`UnitAnimations.IsHeadFrame`) |
| `/doridori` | dois | `OwnCharacter.Doridori()` envia `CHANGE_DIRECTION` e muda o modelo: **não serve**. `EntitySandbox.Doridori` (dev) só muda a vista: cabeça esquerda e direita a cada 150 ms por 2 s, depois reta; mas toca `Idle` antes |

- **Fatos do Hercules** (`Hercules-2026.09`; servidor em Renewal, `src/config/renewal.h` 50; dbs em `db/re/`):

| # | Fato | Onde |
|---|---|---|
| H1 | Pontos de skill vão em `0x00B0` com `VarId` 12 (`SP_SKILLPOINT`) | `map.h` 522, `clif.cpp` 3630 |
| H2 | Pontos e lista `0x010F` vêm no `connect_new` (não na troca de mapa no mesmo servidor); os pontos também na subida de nível de job, no `pc_skillup` e em `@skpoint` | `clif.cpp` 11405-11414, `pc.cpp` 6813, 7354, `atcommand.cpp` 3428 |
| H3 | `0x0112` vai direto a `pc_skillup`, sem intervalo mínimo. Cada pedido sobe **um** nível, se há ponto, a skill está na árvore liberada (`id` ≠ 0), é permanente e está abaixo do máximo do job. Na ordem: `0x010E` (nível e `upFlag` da skill), `0x00B0` var 12, depois `0x010F` com a lista inteira | `clif.cpp` 13397-13400, `pc.cpp` 7338-7358 |
| H4 | Após cada subida, `pc_check_skilltree` libera na hora as skills cujos pré-requisitos passaram a valer: um pedido seguinte já as encontra. Pedidos em sequência funcionam no servidor se vierem na ordem certa | `pc.cpp` 7351, 1851-1918 |
| H5 | Recusa de `0x0112` não tem pacote de resposta: no máximo uma mensagem de chat (`skillup_limit`: pontos de novice ou de 1ª classe por gastar). O cliente só percebe pela falta de `0x010E` | `pc.cpp` 7359-7370 |
| H6 | O servidor também exige nível de job por skill e bloqueia skills de quest e de casamento por pontos | `pc.cpp` 1895-1911 |
| H7 | `0x010F` traz skills de nível 0 já liberadas e as de carta ou item (`upFlag` 0) | `clif.cpp` 5594-5651 |
| H8 | Pré-requisitos do servidor ficam em `db/re/skill_tree.conf`, **por job**: AL_DECAGI ← AL_INCAGI 1, AL_CURE ← AL_HEAL 2, AL_INCAGI ← AL_HEAL 3, WZ_METEOR ← WZ_SIGHTRASHER 2 e MG_THUNDERSTORM 1 (iguais ao cliente); mas no Crusader AL_CURE ← CR_TRUST 5 | `skill_tree.conf` 167-191, 385-389, 652-659 |
| H9 | `SPCost` por nível em `db/re/skill_db.conf`: MG_FIREBOLT 12..30, AL_HEAL 13..40, SM_BASH 8×5 e 15×5, MG_SOULSTRIKE 18, 14, 24, 20, 30, 26, 36, 32, 42, 38, AL_WARP 35, 32, 29, 26 nos níveis 1-4 (o db lista 10 níveis com `MaxLevel` 4): iguais ao `SpAmount` do cliente | `skill_db.conf` 321-348, 655-698, 962-1027, 1299-1341, 1359-1394 |

- **Dados do cliente** (conferidos no Unity com os leitores do importador): `bSeperateLv` booleano nas 1558 entradas de `SKILL_INFO_LIST` (723 true); `_NeedSkillList` em 909 entradas, lista de pares `{skill, nível}`; `SpAmount` em 1547 entradas, nenhuma com menos valores que `MaxLv`; slots de `SKILL_TREEVIEW_FOR_JOB` até 66. Slots lidos: novice 0, 7, 14; swordman 1-6, 8, 10-13; wizard 0-6, 8-11, 15, 17, 22; wizard_h 7, 12, 13, 19, 20, 24.

## 2. Arquitetura

Satisfaz FR-1 a FR-10.

```mermaid
flowchart LR
    Lub["skillinfolist.lub, skilltreeview.lub"] --> Imp["importador SPEC-0014"] --> Cat["SkillCatalog.asset<br/>SeparateLevels, MaxLevel, Prerequisites,<br/>SpAmounts, SkillSlotsByJob"]
    Tree["skill_tree.conf, skill_db.conf"] -. "só listagem" .-> Imp
    Pkt["0x00B0 var 12, 0x010F, 0x010E"] --> Sess["WorldSession<br/>OwnStatus.SkillPoints, OwnSkills, CharacterId"]
    Cat --> Model["SkillWindowModel<br/>abas, células, pendentes, hover<br/>(Uninarok.World, puro)"]
    Sess --> Model
    Store["ISkillLevelStore (PlayerPrefs)"] <--> Model
    Model --> View["SkillWindowView<br/>abas verticais + grade 7 colunas ou lista"]
    Binder["SkillWindowBinder<br/>Alt+S, sync, ícones, fechar"] --> Model
    Binder --> View
    Binder --> Base["UiWindowManager, UiSkin,<br/>UiWorldBinder.HotkeysAllowed"]
    Binder --> Portrait["SkillWindowPortrait<br/>UnitView + câmera → RenderTexture"]
    Portrait --> View
    View -- "clique, Lv UP, setas, duplo clique, hover, Aplicar, Resetar, minimizar" --> Model
    Model -- "Learn, Choose" --> Use["OwnSkillUse"] --> Out["0x0112, 0x0438, 0x0366"]
```

- O modelo da janela é C# puro em `Uninarok.World`: abas, células, pendentes, hover e nível escolhido, testável sem cena nem UI.
- A vista só desenha o modelo e repassa eventos. Grade e lista (FR-9) são duas vistas do **mesmo** modelo: pendentes, hover, pré-requisitos, nível escolhido e duplo clique não mudam com o modo. `Uninarok.UI` continua sem conhecer o mundo (PLAN-0018 D4).
- Por frame, com a janela aberta: `SkillWindowModel.Sync` compara inteiros e avança o Aplicar; só quando algo muda a vista redesenha.

## 3. Assemblies e arquivos

Satisfaz FR-1 a FR-10. Nenhum assembly novo.

| Assembly | Arquivo | Mudança |
|---|---|---|
| `Uninarok.SkillData` | `Scripts/SkillData/SkillRecords.cs`, `SkillCatalogAsset.cs`, `SkillDatabase.cs` | campos e consultas do §4.1 |
| `Uninarok.RoImport.Core` | `Editor/RoImport/Core/Skills/RoSkillInfo.cs`, `RoSkillClientTables.cs`, `RoSkillDataBuilder.cs`, `RoSkillDataResult.cs`, `RoSkillDataReport.cs`, `RoSkillDb.cs` (`SPCost` e tempos de conjuração, §4.10); novo `RoSkillTreeDb.cs` | leitura, cópia e listagem (§4.1) |
| `Uninarok.RoImport.Editor` | `Editor/RoImport/Editor/Skills/RoSkillDataImporter.cs`, `RoImportSettings` / `RoImportOptions` (`SkillTreePath`) | grava os arrays novos |
| `Uninarok.World` | `Scripts/World/Combat/OwnStatus.cs` | `SkillPoints` (§4.2) |
| | `Scripts/World/Skills/OwnSkills.cs` | `ListReceived` |
| | `Scripts/World/WorldSession.cs` | `CharacterId` |
| | `Scripts/World/Skills/SkillWindowModel.cs`, `SkillTabs.cs`, `SkillPending.cs`, `ISkillLevelStore.cs` (novos) | modelo da janela (§4.3, §4.4) |
| `Uninarok.World.View` | `Scripts/World/View/WorldBootstrap.cs` | `SkillDb` passa a `public` (só leitura) |
| | `Scripts/World/View/WorldInputActions.inputactions` | ação `World/SkillWindow`, editada pelo Unity |
| | `Scripts/World/View/WorldPresenter.cs` (código da SPEC-0010) | `public UnitLoader Loader` (só leitura; pré-requisito de tarefa, §4.8) |
| `Uninarok.Units` (código da SPEC-0009) | `Scripts/Units/View/UnitSystem.cs` | `StepOne` e `Unregister` públicos (pré-requisito de tarefa, §4.8) |
| Projeto | `ProjectSettings/TagManager.asset` | camada `UiPortrait` (§4.8), criada pelo Unity |
| `Uninarok.World.UI` (+ `Uninarok.SpriteCatalog`, `Uninarok.Units`, `Unity.Addressables`, `Unity.ResourceManager`; `Uninarok.UI` já vem da SPEC-0018) | `Scripts/World/UI/SkillWindowView.cs`, `SkillCellView.cs`, `SkillRowView.cs`, `SkillWindowBinder.cs`, `SkillIconCache.cs`, `PlayerPrefsSkillLevelStore.cs`, `PlayerPrefsSkillWindowModeStore.cs`, `SkillWindowPortrait.cs` (novos) | vista em grade e em lista, ligação, ícones, persistência, personagem (§4.5, §4.6, §4.8, §4.9) |
| `Uninarok.World.UI` | `Scripts/World/UI/SkillWindowSkin.cs` (novo) | peças da janela de skills (§4.7, D4) |
| `Uninarok.RoImport.Editor` (+ `Uninarok.World.UI`) | `Editor/RoImport/Editor/Ui/RoSkillWindowSkinImporter.cs` (novo) | gera `SkillWindowSkin.asset` (§4.7) |
| `Uninarok.SkillData` | `Scripts/SkillData/SkillDescriptionAsset.cs`, `SkillDescriptions.cs` (novos) | descrições (§4.10) |
| `Uninarok.RoImport.Core` / `.Editor` | `RoSkillClientTables.cs` (`ReadDescriptions`), `RoSkillDataImporter.cs` | lê `skilldescript.lub` e grava `Data/Skills/SkillDescriptions.asset` (§4.10) |
| `Uninarok.World.UI` | `Scripts/World/UI/SkillDescriptionWindow.cs` (novo) | janela de descrição, usada também pela SPEC-0020 (§4.10) |
| Assets | `UI/Skills/` (`SkillWindow.uss`, `SkillWindow.uxml`, `SkillCell.uxml`, `SkillRow.uxml`); `Data/UI/SkillWindowSkin.asset` (gerado); `Data/Skills/SkillCatalog.asset` (reimportado, §7) | |
| Documentos | `docs/editor-tools.md` | menu `Uninarok/RO Import/Skill window skin`; peças novas do menu `Import UI Skin` (emenda) |
| Emenda 2026-12-11 | `Editor/RoImport/Editor/Ui/RoUiSkinImporter.cs`, `Scripts/UI/UiSkin.cs`, `UiWindow` (título), `UI/Window.uss`, `Data/UI/UiSkin.asset` (regerado) | peças modernas e `TitleIcon` na skin base (§4.7, D35) |
| | `Scripts/World/UI/SkillIconCache.cs` | primeiro quadro da animação quando não há `Still` (§4.5, D37) |
| | `Scripts/World/UI/SkillWindowPortrait.cs`, `UI/Skills/SkillWindow.uss`, `SkillWindowView.cs`, `SkillCellView.cs`, `SkillRowView.cs` | câmera ortográfica, área 56 × 96, medidas e fontes (§4.5, §4.8, §4.9, D36, D39, D40) |
| Cena | `Bootstrap`: `SkillWindowBinder` no objeto do `UiWorldBinder` | |
| Testes | `Tests/EditMode/SkillData/`, `Tests/EditMode/RoImport/Skills/`, `Tests/EditMode/World/`, `Tests/EditMode/World/Skills/`, `Tests/PlayMode/World/UI/` | §6 |
| Documentos | `PARAMETER_CHANGE.md`, `original-client-skill-data.md` | no mesmo commit do código (§7) |

O código dev da SPEC-0015 (`SkillDevRows`, `SkillDevWindow`, `/skill`, `/skills`) não muda (spec §6).

## 4. Contratos

### 4.1 Catálogo: escolha de nível, máximo, pré-requisitos, SP, slot (FR-1, FR-3, FR-4, FR-6, FR-9)

```csharp
// Uninarok.SkillData (campos novos no fim; os atuais não mudam)
[Serializable] public struct SkillPrerequisite { public int SkillId; public byte Level; }
[Serializable] public struct SkillRecord
{
    public bool SeparateLevels;            // bSeperateLv; false se ausente ou skill só do servidor
    public byte MaxLevel;                  // MaxLv da lista base; 0 = sem dado
    public int FirstNeed, NeedCount;       // _NeedSkillList em SkillCatalogAsset.Prerequisites
    public int FirstSp, SpCount;           // SpAmount em SkillCatalogAsset.SpAmounts; SpCount 0 = sem dado
}
public sealed class SkillCatalogAsset : ScriptableObject
{
    public SkillPrerequisite[] Prerequisites;   // plano, por registro, na ordem do arquivo
    public int[] SpAmounts;                     // SP por nível, nível 1 em FirstSp
    public int[] SkillSlotsByJob;               // paralelo a SkillIdsByJob: linha * 7 + coluna
}
public sealed class SkillDatabase
{
    public ArraySegment<SkillPrerequisite> PrerequisitesOf(int skillId);   // vazio sem dado
    public int SpCost(int skillId, int level);                             // -1: sem dado ou nível fora de 1..SpCount
    public ArraySegment<int> SlotsOf(in JobRecord record);                 // paralelo a SkillsOf; -1 = sem slot
}

// Uninarok.RoImport.Core.Skills
public sealed class RoSkillInfo { public bool SeparateLevels; public (int Skill, int Level)[] Needs; public int[] SpAmount; /* + MaxLv, Names */ }
public sealed class RoSkillClientTables { public IReadOnlyDictionary<int, int[]> TreeSlotsByJob; }   // paralelo a TreeByJob
public sealed class RoServerSkill { public int[] SpCost { get; } public int[] CastTime, FixedCastTime, AfterCastActDelay, CoolDown; }   // skill_db.conf; vazio sem o campo (§4.10)
public sealed class RoSkillTreeDb                                          // skill_tree.conf, só para a listagem
{
    public static bool TryRead(string text, out RoSkillTreeDb db, out string reason);
    public IReadOnlyList<RoServerTreeSkill> Skills;                        // job, skill, MaxLevel, (skill, nível)[]
}
```

- **Formato:** arrays planos indexados pelo registro, como `SkillIdsByJob`; consultas sem alocar. `SpCost(id, nível)` serve também a quem precisar do SP por nível depois (a SPEC-0020 decide por conta própria). Asset antigo: campos vazios → sem setas, sem pré-requisitos, sem SP do catálogo, máximo desconhecido (§4.4), slots -1; nada lança. `SkillSlotsByJob` nulo ou de outro tamanho conta como todo -1 (os testes que montam catálogo à mão continuam valendo).
- **Leitura** (`ReadInfoList`, só a lista base; o parâmetro `readMaxLv` passa a `readBase`): `bSeperateLv` `RoLuaBoolean` → copiado; `_NeedSkillList` tabela de pares `{SKID, nível}` → copiada na ordem; `SpAmount` tabela de inteiros ≥ 0 → copiada inteira; `MaxLv` já lido passa ao registro. Tipo errado (valor ou par que não é tabela, skill que não é inteiro) → aquele valor vazio e `log.Undecodable(file, chave, motivo)`. Par sem nível (`{ SKID.X }`, como em HT_SPRINGTRAP e WS_CARTBOOST) vale nível 1, mantém os outros pares e não é listado (D34). Skill do par fora de `SKID`: o importador já não decodifica referências desconhecidas; o par sai e é listado. Ausente → vazio, sem aviso. A tarefa do leitor confere também se o arquivo tem pré-requisitos por job (um campo diferente de `_NeedSkillList`); se tiver, para e leva ao responsável.
- **Fonte do SP: o cliente** (`SpAmount`, spec §6). O servidor é só conferência: `RoSkillDb` lê `SPCost` (`LvN` ou valor único) e a listagem ganha a seção "SP cliente × servidor", com cada skill e nível que diverge (até o menor dos dois tamanhos). As amostras de H9 batem.
- **Slot** (`ReadTree`): a lista já ordenada guarda o número em `TreeSlotsByJob`; o builder copia para `SkillSlotsByJob`; job sem slots na entrada → -1.
- **Fonte dos pré-requisitos e do máximo: o cliente** (spec FR-6 e §6). O servidor é só conferência: `RoSkillTreeDb` lê `skill_tree.conf` (caminho em `RoImportSettings.SkillTreePath`, padrão `../Hercules-2026.09/db/re/skill_tree.conf`; regex por linha como `RoSkillDb`; ausente → `SourceMissing` e seção vazia) e a listagem ganha a seção "Pré-requisitos cliente × servidor" para os jobs cobertos: pré-requisito ou nível diferente, e `MaxLv` diferente do `MaxLevel` do job. Divergência já conhecida: Crusader AL_CURE (H8).
- Nenhum dos campos é autorável por CSV (fonte Data).

### 4.2 Pontos de skill (FR-2, FR-3)

```csharp
// Uninarok.World, OwnStatus
internal const ushort VarSkillPoint = 12;   // H1
public int SkillPoints;                     // o que o servidor disse; nunca calculado
```

- `From(in CharInfo c)` põe `SkillPoints = c.SkillPoint`; `SetParameter` trata a variável 12 (muda `Version` só se mudou); `Reset` zera. Sobrevive à troca de mapa (H2).

### 4.3 Abas e células (FR-1, FR-4, FR-5)

```csharp
// Uninarok.World
public enum SkillTab : byte { First, Second, Etc }

public struct SkillCell
{
    public int SkillId;          // 0 = célula vazia
    public int Learned;          // 0: não aprendida ou fora da lista do servidor
    public int Chosen;           // 1..Learned; 0 se não aprendida
    public int Pending;          // níveis pendentes (FR-3)
    public int NeedLevel;        // nível exigido mostrado no hover (FR-6); 0 = nenhum
    public int Sp;               // SP do nível escolhido, só para a lista (FR-9); -1 = vazio
    public SkillCellLook Look;   // Plain, Blue, Red
    public SkillTarget Target;   // Passive se fora da lista
    public bool Raisable;        // condição do azul (§4.4), sem o hover: botão Lv UP da lista
    public bool SeparateLevels;
}
public enum SkillCellLook : byte { Plain, Blue, Red }

public sealed class SkillWindowModel
{
    public const int Columns = 7;
    public SkillWindowModel(ISkillLevelStore store, int capacity = 128);
    public bool HasTab(SkillTab tab);                   // §abaixo
    public SkillTab CurrentClassTab { get; }            // aba aberta ao abrir
    public bool TabMissing(SkillTab tab);               // FR-7: título em vermelho
    public int CellCount(SkillTab tab);                 // linhas * 7
    public ref readonly SkillCell Cell(SkillTab tab, int index);
    public int RowCount(SkillTab tab);                  // modo lista (FR-9): só células com skill
    public int RowCell(SkillTab tab, int row);          // índice da célula daquela linha
    public int SkillPoints { get; }                     // do servidor
    public int Remaining { get; }                       // SkillPoints - pendentes (FR-3)
    public int PendingTotal { get; }
    public bool Applying { get; }
    public int Version { get; }                         // muda com qualquer coisa que a vista mostra

    public bool Sync(WorldSession session, SkillDatabase db, uint now);   // por frame; true se mudou
    public bool CanStep(SkillTab tab, int i, int delta);
    public void Step(SkillTab tab, int i, int delta);   // nível escolhido (FR-4)
    public void Click(SkillTab tab, int i);             // pendente (FR-3, §4.4)
    public bool CanApply { get; }                       // PendingTotal > 0 e não Applying
    public void Apply();
    public void ResetPending();                         // Resetar, e ao fechar a janela (FR-3)
    public void Hover(SkillTab tab, int i);             // i = -1: o mouse saiu (FR-6, FR-7)
    public int HoverChanges { get; }                    // sobe a cada entrada de nenhuma skill para uma skill (FR-8); EndHoverFrame() fecha o quadro
    public SkillUseResult Use(SkillTab tab, int i);     // FR-5
    public void Clear();
}

// Uninarok.World, acréscimos
public sealed class OwnSkills { public bool ListReceived { get; } }   // true no primeiro SKILL_LIST; false no Reset
public sealed class WorldSession
{
    public int CharacterId { get; }   // SessionContext.CharacterId; 0 fora do jogo
}
```

- **Cadeia e abas.** A cadeia vai do job próprio (`Entity.Look.Job`) até a raiz por `Parent` (guarda de 16). Profundidade 0 e 1 → aba `First`; 2 ou mais → aba `Second`. Cada skill da árvore vai na célula `SlotsOf` da sua aba.
- **Abas visíveis:** `First` e `Etc` sempre; `Second` só quando a cadeia tem um job de profundidade 2 ou mais (o noviço da captura só tem "1a" e "Etc"). **Aba que abre:** a da classe atual (`CurrentClassTab`: profundidade do job próprio 0-1 → `First`, senão `Second`), a cada abertura.
- **Validação nos 39 jobs cobertos** (pais lidos no `SkillCatalog.asset` gerado, 2026-12-09):

| Jobs | Cadeia | Aba `First` | Aba `Second` |
|---|---|---|---|
| Novice | 0 | novice | não aparece |
| 6 primeiras classes, Super Novice, Gunslinger, Ninja, Taekwon | job ← novice | novice + job | não aparece |
| 13 segundas classes (Bard e Dancer ← Archer) | job ← 1ª ← novice | novice + 1ª | 2ª |
| 13 transcendidas `_H` (ex.: Knight_H ← Knight) | `_H` ← 2ª ← 1ª ← novice | novice + 1ª | 2ª + `_H` |
| Star Gladiator, Soul Linker | job ← Taekwon ← novice | novice + Taekwon | job |

  A estrutura vale para os 39. Não verificado aqui, e coberto pelo teste `NeedsData` de colisão (§6): Super Novice (49 skills), Gunslinger, Ninja e Taekwon contra os slots 0, 7 e 14 do novice; os pares 2ª + `_H` além de Wizard. Jobs fora da lista coberta (3ª classe em diante) também caem na aba `Second` e podem colidir com a 2ª.
- **Colisão** (dois ids no mesmo slot da mesma aba): o job mais raso fica com a célula; o outro vai para a primeira célula livre depois do maior slot da aba, com um `LogWarning` por par (job, slot). Slot -1 (catálogo antigo) segue a mesma regra, com um aviso por job. Id repetido em dois jobs da cadeia: vale o do job mais raso.
- **Aba `Etc`.** Skills de `OwnSkills` cujo id não está na árvore de nenhum job da cadeia (cartas, itens, `WE_CALLPARTNER`, skills só do servidor). Ordem: id crescente, em células seguidas. Não recebem pendentes (H7: não permanentes).
- **Linhas** de cada aba: `max(slot) / 7 + 1`, no mínimo 6 (as visíveis na captura).
- **Ordem da lista** (FR-9; captura da lista): por aba, job do mais raso ao mais fundo e, dentro do job, slot crescente (noviço 0, 7, 14, depois acólito 1, 2, 3, 5, 6, 8, 9…); na `Etc`, a mesma ordem das células. Só células com skill; os índices são os das células, então todas as ações valem igual nos dois modos.
- **SP da linha** (FR-9): `Learned == 0` → vazio. Senão `db.SpCost(id, Chosen)`; sem dado no catálogo, `OwnSkill.Sp` quando `Chosen == Learned`, senão vazio. Muda com a seta (Curar escolhida no 5 → 25).
- **Quando refaz:** `Sync` compara catálogo, job, `OwnSkills.Version`, `CharacterId` e pontos. Sem personagem próprio (carregando mapa), mantém o último job. Catálogo nulo ou job fora dele: abas da árvore vazias, a `Etc` com toda a lista, um `LogWarning` por job.
- **Nível escolhido (FR-4).** Só em skills com `SeparateLevels`; as outras usam sempre o aprendido.
  - Guardado por personagem (`Dictionary<int, int>`, skill → nível). Sem entrada, `Chosen = Learned` e acompanha o aprendido. Uma seta cria ou muda a entrada; voltar até o aprendido apaga a entrada.
  - Carga quando `CharacterId` muda para ≠ 0 (`store.Load`).
  - **Limite ao entrar:** roda quando `OwnSkills.ListReceived` fica true (o `0x010F` do `connect_new`, H2) e a cada mudança da lista: entrada maior que o aprendido → vira o aprendido; skill fora da lista ou com nível 0 → entrada apagada. Antes de `ListReceived`, nada é limitado. Se mudou, `store.Save`.
  - Aprendido sobe depois: a entrada fica.
  - `Step` salva na hora.
- **Usar (FR-5):** `Learned == 0` → `NotLearned`; `Passive` → `Passive`; nada chamado. Senão `OwnSkillUse.Choose(id, SeparateLevels ? Chosen : 0)`. O resultado não é mostrado.
- **Duplo clique** (FR-5, como no cliente original): cada clique do par chama `Click` (FR-3: soma um pendente se há pontos) e o segundo também chama `Use`. O `+1` do primeiro clique **não** é desfeito: um duplo clique numa skill azul com 2 pontos deixa `+2` e usa a skill.

### 4.4 Pendentes, pré-requisitos e hover (FR-3, FR-5, FR-6, FR-7, FR-8, FR-9)

Os pré-requisitos mostrados e usados no clique são os do cliente (`_NeedSkillList`), mesmo quando o servidor exige outros para o job (H8): o servidor recusa e o Aplicar para (decisão do responsável, 2026-12-09).

Estado no modelo, sem pacote: `pending[skill]` (níveis), uma fila `order` com um id por nível na ordem em que foi somado, `Remaining = SkillPoints - PendingTotal`.

- **Nível efetivo** de uma skill: aprendido + pendentes. **Máximo**: `SkillRecord.MaxLevel`; sem dado, só o primeiro nível acima do aprendido e só com `Upgradable` do servidor.
- **Azul** (FR-3): `Raisable` = `Upgradable` do servidor, `Remaining > 0` e efetivo abaixo do máximo; a célula é azul com `Raisable` e sem vermelho do hover. Com 0 pontos ou tudo gasto em pendentes, nada fica azul. Na lista, `Raisable` mostra o botão `Lv UP` (FR-9).
- **Clique** numa célula das abas `First` ou `Second` (não na `Etc`):
  1. Monta, sem alocar, a lista do que falta: para cada pré-requisito `(p, n)` com efetivo de `p` abaixo de `n`, primeiro o que falta para `p` (recursivo, guarda de 16), depois os níveis de `p` até `n`; por fim um nível da própria skill.
  2. Cada nível somado precisa estar abaixo do máximo e a skill na árvore da cadeia; senão nada muda.
  3. Se o total cabe em `Remaining`, soma tudo em `pending` e na fila, nessa ordem (pré-requisito antes da skill); senão nada muda.
  - A regra é a mesma para azul e cinza: uma skill cinza com pré-requisitos satisfeitos recebe só o seu `+1` (captura 3).
- **Aplicar** (habilitado com `CanApply`): `Applying = true`; a fila é enviada **um pedido por vez**, cada um por `OwnSkillUse.Learn(id)`:
  - Envia a cabeça quando ela está `Upgradable` na lista local (a dependente só fica assim depois do `0x010F` que segue a subida do pré-requisito, H3, H4) e anota o nível esperado (aprendido + 1).
  - Quando o aprendido chega ao esperado: tira um da fila e de `pending`, e segue.
  - Fila vazia → `Applying = false`.
  - Sem progresso em `ApplyReplyMs` (2000 ms; valor de engenharia, constante do modelo) desde o último envio ou progresso: o servidor recusou (H5). O Aplicar para, os pendentes que sobraram ficam (com a fila na mesma ordem) e Aplicar e Resetar voltam a ficar habilitados.
  - Um pedido em voo por vez porque `Learn` exige `Upgradable` local e o segundo nível da mesma skill depende do `0x010E` do primeiro. O servidor aceitaria rajadas na ordem certa (H3, H4), mas não é preciso.
- **Resetar** (habilitado com pendentes e sem `Applying`): limpa `pending` e a fila; nada é enviado.
- **Fechar a janela** (`Esc`, X, `Alt+S` ou saída do jogo) descarta os pendentes como o Resetar, sem enviar nada. Com `Applying`, o Aplicar para: o pedido já em voo segue no servidor e sua resposta só atualiza a lista; o resto da fila some.
- **Mudanças de fora**, sem `Applying`:
  - Pontos do servidor menores que `PendingTotal` (por exemplo, gastos por outro meio): limpa todos os pendentes.
  - Lista mudou: se algum pendente deixou de caber (efetivo acima do máximo, pré-requisito na fila deixou de existir), limpa todos.
  - Job ou personagem (`CharacterId`) mudou: limpa todos. Sair do jogo fecha a janela (`CloseAll` da base), e o fechamento já limpa.
  - Com `Applying`, as mudanças da lista e dos pontos são as respostas esperadas e não limpam nada.
- **Hover** (FR-6, FR-7, FR-8): `Hover(tab, i)` guarda a skill sob o mouse; `Hover(_, -1)` limpa.
  - Se a skill tem pré-requisitos: ela e **todos** os seus pré-requisitos, cumpridos ou não, recursivamente (Diminuir Agilidade → Aumentar Agilidade 1 → Curar 3), ficam `Red`, no lugar do azul, com `NeedLevel` = nível exigido (na própria skill, 0). Um pré-requisito exigido em dois níveis pela cadeia mostra o maior.
  - `TabMissing` de uma aba visível fica true só se ela tem um pré-requisito **ainda não adquirido** (aprendido abaixo do exigido; pendentes não contam).
  - O nome completo vai no tooltip (§4.5).
  - `HoverChanges` sobe quando o mouse entra numa skill vindo de **nenhuma** (de uma skill para a vizinha não conta: o sair e o entrar chegam no mesmo quadro; `EndHoverFrame()`, chamado ao fim do `LateUpdate` do binder, arma a próxima entrada só se o quadro terminou sem skill sob o mouse; repetições não contam): dispara o `/doridori` do personagem da janela (§4.8).

### 4.5 Vista: `SkillWindowView`, `SkillCellView`, ícones, persistência (FR-1 a FR-8)

```csharp
// Uninarok.World.UI
public sealed class SkillWindowView
{
    public const string WindowId = "skills";
    public SkillWindowView(UiSkin skin, SkillWindowSkin skillSkin, StyleSheet style, VisualTreeAsset windowTree,
        VisualTreeAsset cellTree, VisualTreeAsset rowTree, SkillIconCache icons, Func<int, string> names, UiIconDrag drag = null);
    public UiWindow Window { get; }
    public void Bind(SkillWindowModel model);
    public void Refresh();                 // Version do modelo ou dos ícones mudou
    public void ShowTab(SkillTab tab);
    public SkillWindowMode Mode { get; set; }   // Grid ou List (FR-9, §4.9)
    public Image PortraitImage { get; }    // onde o personagem é mostrado (FR-8); só na grade
}
public enum SkillWindowMode : byte { Grid, List }

public sealed class SkillIconCache : IDisposable
{
    public int Version { get; }
    public bool TryGet(int skillId, out Sprite icon);   // pede a carga na primeira vez
    public void Dispose();
}

public sealed class PlayerPrefsSkillLevelStore : ISkillLevelStore { }   // chave Uninarok.Skills.ChosenLevel.<characterId>, valor "19:3;28:5"
```

**Layout (emendado em 2026-12-11).** A referência das medidas são as capturas 1:1 do responsável (escala 1 do painel, sem compressão): 3.png a grade, 2.png a lista. Elas substituem a estimativa antiga (captura 2K, pixels de referência 1080p, fator 1,33), que ficou cerca de 30% pequena. Valores em pixels de escala 1; a escala da SPEC-0018 (FR-5) multiplica a partir deles. Os números abaixo foram medidos por pixel nas capturas (T6.3) e são confirmados pela conferência visual do responsável (P6). **A captura inclui a faixa das abas (17 de largura, à esquerda) e uma margem (2 à direita, 2 em cima, 3 embaixo): o quadro da janela é 542 × 400 na grade (captura 561 × 405) e 312 × 400 na lista (captura 332 × 405).** Posições são em relação ao canto superior esquerdo do quadro.

| Peça | Medida |
|---|---|
| Janela | quadro de 542 × 400 (antes 420 × 320); a captura de 561 × 405 soma 17 de abas e a margem; 20 de título + 348 de conteúdo + 32 de rodapé |
| Título | 20 de altura (`skill_upbar_mid`); ícone redondo azul à esquerda, "Habilidades", minimizar e fechar à direita |
| Abas verticais | fora da borda esquerda, 17 de largura e 54 de altura cada (as bordas se dividem: passo de 53, sem vão), a primeira a 6 abaixo do topo da janela; rótulo de 10 px; a aba ativa é branca e sem a borda direita |
| Grade | 7 colunas com passo de **68** (antes 53; o "cerca de 80" da estimativa era a largura da janela dividida por 7) e 6 linhas visíveis com passo de **56** (antes 43,5); a 1ª célula a 36 da borda esquerda e a 10 do topo do conteúdo (ícone da 1ª linha a 44 do topo do quadro) |
| Célula (68 × 56) | ícone 24 × 24 centrado, a 14 do topo da célula; nome com o cume da maiúscula 11 acima do ícone, centrado, cortado em cerca de 48 de largura (`Kyrie El...`); nível com o cume dos dígitos 6 abaixo do ícone; fundo da célula vazia (`no_skill`) 24 × 24 no lugar do ícone. Maiúscula e dígitos de 7 px de altura: `font-size` 10. Nome cinza `rgb(123, 123, 123)` (medido, em todas as células); nível `rgb(99, 99, 99)` medido, mantido `rgb(85, 85, 85)` (D39) |
| Rodapé | 32 de altura (`skill_botbar_mid`), colado na borda inferior; texto `Pontos de Habilidade: N` (preto, `font-size` 11) centrado na altura, começando a 63 da borda esquerda (depois do personagem); a captura da grade traz "habilidade" em minúsculo e a da lista em maiúsculo: vale a da lista (D39) |
| Aplicar, Resetar | **55 × 20** e **60 × 20** (antes 42 × 15 e 46 × 15), vão de 4 entre eles, 13 da borda direita do quadro; centrados na altura do rodapé; texto cinza `rgb(107, 107, 107)` quando desabilitados, `font-size` 11 |
| Personagem (FR-8) | área de 56 × 96 (antes 32 × 55), encostada à esquerda (o noviço olhando a sudeste mede ~56 de largura), pés a 13 acima da borda inferior (dentro do rodapé); o corpo ocupa cerca de 56 × 76: 1 pixel do sprite = 1 pixel da interface (§4.8) |
| Posição inicial (proposta) | canto superior esquerdo a 25% da largura e 32% da altura da tela, como no cliente original |

```mermaid
flowchart TB
    subgraph W["UiWindow 'Habilidades' 542 x 400"]
        direction TB
        G["grade 7 colunas, passo 68 x 56, rolagem vertical"]
        F["rodapé 32: personagem · 'Pontos de Habilidade: N' · Aplicar · Resetar"]
    end
    T["abas verticais 17 x 54: 1a, 2a, Etc"] --- W
```

- **Abas:** `TabView` do UI Toolkit com cabeçalho vertical por USS (`flex-direction: column`), à esquerda da janela; rótulos "1a", "2a", "Etc" escritos na vertical como na captura. Aba sem conteúdo segue `HasTab`. Título vermelho com `TabMissing`.
- **Grade:** um `ScrollView` vertical por aba com `CellCount` células de tamanho fixo (`flex-wrap`). Elementos em pool por aba, refeitos só quando o número de células muda.
- **Célula** (`SkillCellView`), de cima para baixo:
  - nome (`Label`, uma linha, `text-overflow: ellipsis`, `overflow: hidden`, `white-space: nowrap`);
  - fundo do ícone conforme `Look` (azul, vermelho ou nenhum) e o ícone (`Image`), em cinza quando `Learned == 0` (D16);
  - `+N` em vermelho à direita do ícone quando `Pending > 0`;
  - o número `NeedLevel` junto do ícone quando > 0 (hover, captura 4);
  - abaixo: sem `SeparateLevels`, o aprendido em negrito (vazio se 0); com `SeparateLevels` e aprendido > 0, `◄ escolhido / aprendido ►`, com o escolhido em rosa quando menor que o aprendido. As setas ficam visíveis também com pendentes (decisão do responsável).
  - Sem SP na grade.
  - **Fontes (emenda, D39):** nome e nível da grade com `font-size` 10 px (maiúscula de 7 px na captura); nível sem negrito, cinza escuro `rgb(85, 85, 85)`; só o escolhido menor que o aprendido em rosa `rgb(255, 60, 128)` (o negrito vale só em `.skill-cell__chosen--lower`). Nome e nível da lista com 11 px (maiúscula de 8 px). Rodapé e botões com 11 px. A família é a do projeto (P8).
  - Célula vazia: só o fundo (quadrado arredondado).
- **Rodapé:** sem pendentes, `Pontos de Habilidade: N` (espaço depois dos dois-pontos, H maiúsculo); com pendentes, `Pontos de Habilidade: restantes(pendentes) / total`, os pendentes em vermelho (captura 3). Aplicar e Resetar à direita, `SetEnabled` por `CanApply` e por pendentes sem `Applying`. No canto inferior esquerdo, um `Image` com a `RenderTexture` do personagem (§4.8), sem interação (`PickingMode.Ignore`).
- **Textos fixos** como nas capturas: título "Habilidades", "Pontos de Habilidade", "Aplicar", "Resetar". Nomes de skill por `SkillDatabase.DisplayName(id, SkillLanguage.PtBr)` (as capturas usam os nomes pt-BR).
- **Eventos** (iguais na grade e na lista): todo `ClickEvent` na célula ou linha → `model.Click`; com `clickCount == 2`, também `model.Use` (§4.3, duplo clique); setas → `model.Step` (ignoram a célula); `PointerEnterEvent`/`PointerLeaveEvent` → `model.Hover`; botões → `Apply`, `ResetPending`; botão direito → janela de descrição (§4.10), sem `model.Click`.
- **Tooltip** (D17): um só `Label` por janela, numa camada acima da grade, com `PickingMode.Ignore`; no hover recebe o nome completo e fica junto do cursor; some no `PointerLeave`.
- Textos só no `Refresh`; números de 0 a 999 de uma tabela de strings feita uma vez.
- `SkillIconCache`: `SpriteCatalog.LoadAsync(SpriteCatalogCategory.SkillIcons)` na primeira abertura; por skill, `TryGetSkillIcon` + `LoadStill`, guardado por id. Falha: um `LogWarning` e células sem ícone.
  - **Emenda (FR-1, D37):** `RequestIcon` (`SkillIconCache.cs`, hoje pula o registro sem `Still`) passa a aceitar o registro só com animação: se `HasStill` é falso e `HasAnimation` é verdadeiro, carrega a animação e usa o primeiro quadro (`Animation.Sprites[0]`) como ícone. O handle da animação fica guardado e é liberado no `Dispose`. A carga acontece uma vez por skill, na primeira vez que o ícone é pedido; depois `TryGet` não aloca. Motivo: o importador (`RoCatalogEntryConverter`, `RoCatalogIndexWriter.SpriteOf`) grava `Animation` e não `Still` para ACT de várias camadas; são 5 dos 1293 registros de ícone de skill (skills 1, 2, 2048, 2050, 2054; `sprite/아이템/nv_basic` tem 2 camadas com o mesmo sprite), e a skill 1 é Habilidades Básicas. Rejeitado: mudar o importador para gravar `Still` (D37).
- **Persistência:** a base da SPEC-0018 só guarda `Vector2` (`IWindowPositionStore`); o nível escolhido tem store próprio no mesmo padrão (`PlayerPrefs`, prefixo `Uninarok.`). Valor ilegível: ignorado com um `LogWarning`. O modo grade/lista é lembrado neste computador, como a posição (decisão do responsável): `PlayerPrefsSkillWindowModeStore`, chave `Uninarok.UI.SkillWindow.Mode`, gravada a cada troca; sem valor, grade.

- **Emenda 2026-12-11 (2ª revisão visual):** (a) em modo com skin o fundo branco da raiz `.ui-window` fica transparente, senão aparece atrás dos cantos arredondados das peças `skill_upbar_*` e `skill_botbar_*`; (b) o corpo ganha, à esquerda e à direita, uma borda de 3 px cinza `rgb(194, 194, 194)` / branco / cinza desenhada em USS (o cliente não tem peça para ela), para a moldura ser arredondada e contínua nos quatro lados, na grade e na lista; (c) o contêiner dos cabeçalhos das abas passa do `TabView` para a janela (`left: -17px`, `top: 6px`), porque o `TabView` o corta fora da sua área; (d) a barra de rolagem da lista tem `overflow: hidden` e largura de 9 px também na trilha e no arrastador, para nada vazar além da borda; (e) o rodapé usa espaço não separável (`\u00A0`) depois dos dois pontos (`Pontos de Habilidade: N`). Dados: diagnóstico estático, confirmado pelo teste de cada tarefa.

### 4.6 Ligação: `SkillWindowBinder`, `Alt+S`, minimizar e fechamento (FR-1, FR-2, FR-3, FR-9)

```csharp
// Uninarok.World.UI
[DefaultExecutionOrder(970)]
public sealed class SkillWindowBinder : MonoBehaviour
{
    public WorldBootstrap World;
    public UiWorldBinder Ui;          // HotkeysAllowed (PLAN-0018 §4.4)
    public UiRoot Root;               // Windows e Skin (PLAN-0018 §4.1), lidos na primeira abertura
    public OwnInput Input;            // Actions: WorldInputActions
    public StyleSheet Style;          // SkillWindow.uss
    public VisualTreeAsset WindowTree, CellTree, RowTree;   // SkillWindow.uxml, SkillCell.uxml, SkillRow.uxml (§4.5)
    public SkillWindowSkin SkillSkin; // Data/UI/SkillWindowSkin.asset (§4.7)
    public Vector2 DefaultPositionRatio = new Vector2(0.25f, 0.32f);   // proposta do §4.5, em fração da tela
    public SkillDescriptionAsset Descriptions;                          // Data/Skills/SkillDescriptions.asset (§4.10)
    public void Toggle();
    public void ShowDescription(int skillId, UiWindow owner);          // FR-10; também chamado pela SPEC-0020
}
```

- Ação `World/SkillWindow`, `Button`, composto `OneModifier` (`<Keyboard>/alt` + `<Keyboard>/s`), lida só aqui e só com `Ui.HotkeysAllowed`.
- `Toggle`: `IsOpen ? Root.Windows.Close : Root.Windows.Open`; ao abrir, `view.ShowTab(model.CurrentClassTab)` e o modo lembrado. Na primeira abertura (nunca no `Awake` do binder: `Windows` e `Skin` só valem depois do `Awake` do `UiRoot`) a janela é criada com `Root.Skin`, recebe `ShowMinimize = true`, é registrada (`Add(window, DefaultPositionRatio × tamanho do painel)`) e o binder assina `Root.Windows.Closed`; depois vale a posição lembrada pela base.
- **Fechar** por qualquer caminho (X, `Esc`, `Alt+S`, e o `CloseAll` que o `UiWorldBinder` chama ao sair do jogo) chega pelo evento `Closed` da base: com a janela de skills, o binder chama `model.ResetPending()` (FR-3: fechar descarta os pendentes) e `portrait.Close()`.
- `LateUpdate`: com a janela aberta, ou com `Applying`, ou quando `CharacterId`/`ListReceived` mudam (para carregar e limitar o nível escolhido), `model.Sync(World.Session, World.SkillDb, Clock.Now)`; se mudou, ou se `icons.Version` mudou, `view.Refresh()`. Com a janela aberta, também `portrait.Tick(Time.unscaledDeltaTime)`, `portrait.SetLook(...)` quando a aparência do personagem próprio muda e `portrait.Doridori()` quando `model.HoverChanges` sobe.
- Abrir a janela chama `portrait.Open(view.PortraitImage)` (só no modo grade). `OnDestroy`: desassina `Closed`, `icons.Dispose()`, `portrait.Dispose()`.
- **Minimizar** (FR-9): `MinimizeClicked` da `UiWindow` alterna `view.Mode` e grava o modo; a base não minimiza nada, o modo lista é da janela de skills. Grade → lista fecha o personagem (`portrait.Close()`); lista → grade o reabre. O canto superior esquerdo fica no lugar; o tamanho muda com o conteúdo e a base reaplica o `Clamp` (PLAN-0018 §4.1).

**UXML** (emenda T9.1): `SkillWindow.uxml` tem o corpo (as bordas, o `TabView` com as 3 abas, cada uma com a grade e a lista, o personagem e o tooltip) e o `skill-footer` (pontos e os botões Aplicar e Resetar); o `SkillWindowView` leva o corpo ao conteúdo e o rodapé ao rodapé da `UiWindow`, e os cabeçalhos das abas à própria janela. `SkillCell.uxml` e `SkillRow.uxml` são os templates da célula e da linha (`SkillCellView` e `SkillRowView` são `[UxmlElement]`, clonados no pool). `SkillButton` e `SkillLevelUpButton` são elementos próprios, como o `HotbarButton`. Os assets ficam em `WindowTree`, `CellTree` e `RowTree` do `SkillWindowBinder`. Em código ficam: a moldura `UiWindow` (componente comum), as imagens do `SkillWindowSkin` (e o texto que elas substituem), as classes dos cabeçalhos de aba e da barra de rolagem da lista (peças internas do `TabView` e do `ScrollView`, que o UXML não alcança), o `scaleMode` do personagem (o `Image` do UXML ignora o atributo) e o texto dos números. A janela de descrição (§4.10) foi migrada na T9.2.

### 4.7 Peças de skin novas (FR-1, FR-3, FR-4, FR-6, FR-9)

Regra do responsável (2026-12-09): **só imagens do cliente onde existirem**; o que o cliente não tem é desenhado com cor, quadro e texto do UI Toolkit (`SkillWindow.uss`), imitando as capturas. A divisão foi decidida olhando duas folhas de contato dos `.bmp` (ampliadas 3x, magenta = transparente), montadas pelo coordenador em 2026-12-09.

```csharp
// Uninarok.World.UI (gerado; nunca editado à mão)
public sealed class SkillWindowSkin : ScriptableObject
{
    public Sprite EmptyCell;                                   // no_skill
    public Sprite ArrowLeft, ArrowRight, ArrowRightOn;         // arw_*; o "esquerda em cima" é ArrowRightOn espelhada
    public Sprite LevelUp, LevelUpOver, LevelUpPressed;        // skill_up_a/b/c
    public Sprite ScrollUp, ScrollTrack, ScrollDown;           // scroll0up/mid/down
    public Sprite ThumbTop, ThumbMid, ThumbBottom;             // scroll0bar_up/mid/down
    public Sprite CastInfo, CastInfoOver, CastInfoPressed;     // skilldelayinfo/btn_sd_normal/over/pressed (20 × 20, o relógio)
    public Sprite[] ButtonNormal, ButtonOver, ButtonPressed, ButtonDisabled;   // 3 partes cada: left, mid, right
}
```

| Peça | Origem | O que se viu nas folhas | Uso |
|---|---|---|---|
| Moldura: título, rodapé, ícone do título, fechar, minimizar | base (PLAN-0018 §4.5, emendado): `skill_upbar_left/mid/right` (12 × 20, meio 5 × 20), `skill_botbar_left/mid/right` (12 × 32, meio 5 × 32), `sys_base_off`/`_on` (11 × 11, `TitleIcon`), `sys_close_*`, `sys_mini_*` | as `titlebar_*` (12 × 17) e `btnbar_*` (21 × 21) saem da base; magenta é a chave transparente; `sys_mini_*` e `sys_close_*` já estavam certos | da `UiWindow`, sem peça aqui (D29, D35). Valem para todas as janelas da base (**decisão base-wide: o responsável pode restringir à janela de skills**) |
| Célula vazia | `basic_interface/no_skill` | 24 × 24, quadrado tracejado cinza sobre fundo transparente, como nas capturas da grade | fundo da célula, sempre (a célula com skill desenha o ícone por cima) |
| Setas de nível | `basic_interface/arw_left`, `arw_right`, `arw_right_on` | 11 × 11, triângulos azuis; `arw_right_on` mais escuro | `◄` = `arw_left`; `►` = `arw_right`, com ponteiro em cima `arw_right_on` |
| Seta esquerda com ponteiro em cima | `arw_right_on` espelhada | `arw_left_on` **não existe** | USS `scale: -1 1` sobre `ArrowRightOn` |
| `Lv UP` da lista | `basic_interface/skill_up_a`, `_b`, `_c` | 24 × 24, botão com seta de gráfico e o texto "Lv UP" na imagem; `_b` e `_c` com fundo mais azul. O roBrowser classic (`SkillList.html`) usa as mesmas três para subir | normal, ponteiro em cima, pressionado |
| Barra de rolagem da lista | `scroll0up`, `scroll0mid`, `scroll0down` (13 × 13) e `scroll0bar_up`, `_mid`, `_down` (13 × 4), na **raiz** de `유저인터페이스/` | setas e polegar azuis, trilho cinza claro: é a barra da captura da lista. As `dialscr_*` (`basic_interface/`) são pretas e menores, e a variante `_pink` tem outra cor: não usadas | estilo do `Scroller` do `ScrollView` da lista |
| Aplicar, Resetar | `basic_interface/btn_out_*` (normal), `btn_over_*`, `btn_press_*`, `btn_disable_*`; `left`, `mid`, `right` | `btn_over_mid`, `btn_press_mid`, `btn_disable_mid` 6 × 20 nas folhas (degradê azul claro, azul, cinza). `btn_out_left/mid/right` **existe** na pasta, mas não estava nas folhas: o nome indica o estado normal, não verificado a olho | três partes, o meio estica; o texto "Aplicar"/"Resetar" é o nosso `Label` |
| Fundo azul e vermelho da célula | **desenhado** | `lv_up_on`/`_off` (43 × 43) são um ícone grande "up"; `itemwin_mid_pink` é uma mancha rosa difusa; `skill1`-`3` são botões "habilidade": nenhum é o fundo das capturas | quadro arredondado de cor sólida semitransparente atrás do ícone |
| Abas verticais "1a", "2a", "Etc" | **desenhado** | `tab_*` (21 de altura) são abas horizontais; `skill1`-`3` (54 × 18) são botões com "habilidade" escrito | quadro simples com as letras empilhadas, título em vermelho no FR-7 |
| Nível exigido no hover, `+N` | **desenhado** (texto) | sem imagem | `Label`s |

- **Não usados**, vistos nas folhas: `btn_apply*` e `btn_reset*` da raiz (42 × 20) trazem "ok" e "Cancelar" desenhados; `reset-a/b/c` (119 × 60) trazem "Reset"; `btn_skill_*` trazem "habil"; `basewin_mini*`, `itemwin_mid*`, `gzered_mid`, `lv_up_*`, `tab_*`, `wnd_mini_*`, `dialscr_*`, `arw_up`/`arw_down`.
- **Cores desenhadas** (medidas a olho nas capturas do noviço e do hover; ajuste fino em P6). Referência, não valor final: o roBrowser classic usa `#739cee` (ativa), `#73d5ee` (passiva) e `#b5b5b5` (desabilitada) na seleção de linha.

```css
/* SkillWindow.uss: o que é desenhado */
.skill-cell__back        { width: 28px; height: 28px; border-radius: 4px; }
.skill-cell--blue  .skill-cell__back { background-color: rgba(115, 156, 238, 0.55); }
.skill-cell--red   .skill-cell__back { background-color: rgba(232, 96, 96, 0.60); }
.skill-cell__icon--unlearned { /* cinza: D16 */ }
.skill-cell__name        { font-size: 10px; color: rgb(123, 123, 123); white-space: nowrap; overflow: hidden; text-overflow: ellipsis; -unity-text-align: middle-center; }
.skill-cell__level       { font-size: 10px; color: rgb(85, 85, 85); }   /* sem negrito (emenda, D39) */
.skill-cell__chosen--lower { color: rgb(255, 60, 128); -unity-font-style: bold; }          /* rosa: escolhido < aprendido */
.skill-cell__pending, .skill-row__pending { color: rgb(255, 0, 0); font-size: 9px; }   /* "+1" */
.skill-cell__need        { color: rgb(0, 0, 0); font-size: 8px; }  /* nível exigido no hover */
.skill-arrow--left-on    { scale: -1 1; }                           /* arw_right_on espelhada */
.skill-tab               { width: 15px; border-width: 1px; border-color: rgb(140, 140, 140); background-color: rgb(255, 255, 255);
                           border-top-left-radius: 3px; border-bottom-left-radius: 3px; -unity-text-align: middle-center; font-size: 9px; }
.skill-tab--selected     { background-color: rgb(255, 255, 255); border-right-width: 0; }
.skill-tab--missing      { color: rgb(255, 0, 0); }                 /* FR-7 */
.skill-row__name--unlearned { color: rgb(150, 150, 150); }
.skill-footer__pending   { color: rgb(255, 0, 0); }
.skill-button            { height: 15px; flex-direction: row; }     /* três partes + Label */
.skill-tooltip           { background-color: rgba(60, 60, 60, 0.9); color: rgb(255, 255, 255); font-size: 9px; padding: 1px 3px; }
```

- As letras das abas são `Label`s com `\n` entre os caracteres ("1\na", "2\na", "E\nt\nc").
- **Moldura da base (emenda, D35):** a `UiSkin` ganha o slot `TitleIcon` (`sys_base_off`/`sys_base_on`); a tabela de peças do `RoUiSkinImporter` troca `titlebar_*`/`btnbar_*` por `skill_upbar_*`/`skill_botbar_*`; a `UiWindow` põe o ícone no início da barra de título; `Window.uss` perde a borda azul de 1 px `rgb(90, 110, 150)` (linhas 7-8) e passa a `.ui-window__title` com 20 px e `.ui-window__footer` com 32 px. O `UiSkin.asset` é regerado pelo menu `Tools/Ragnarok/UI/Import UI Skin` (Unity-MCP). Nada mais da skin base muda.
- **Peça ausente** na conversão: a peça fica nula, um `LogWarning` por peça, uma vez (a mesma regra da base), e o elemento usa só o estilo desenhado: setas como texto `◄`/`►`, `Lv UP` como texto num quadro, botões como quadro com o `Label`, rolagem com o `Scroller` padrão.
- **Onde ficam as peças (D4):** num `SkillWindowSkin` próprio, não na `UiSkin` da base: a base não conhece peças de uma janela. Gerado por `RoSkillWindowSkinImporter` (`Editor/RoImport/Editor/Ui/`), menu `Uninarok/RO Import/Skill window skin`, com a mesma conversão (`RoImportContext.Texture`) e a mesma regra de peça nula da base; listado em `docs/editor-tools.md` no mesmo commit. Nada muda no PLAN-0018. O botão de texto em três partes é genérico e outras janelas vão querer: quando outra precisar, o PLAN-0018 passa a tê-lo na `UiSkin` (D30).

### 4.8 Personagem da janela: `SkillWindowPortrait` (FR-8)

```csharp
// Uninarok.World.UI
public sealed class SkillWindowPortrait : IDisposable
{
    public SkillWindowPortrait(UnitLoader loader, Material unitMaterial, int layer);
    public void Open(Image target);         // cria câmera e RenderTexture; o UnitView é criado uma vez e reaproveitado
    public void Close();                    // libera câmera e RenderTexture; desativa o UnitView
    public void SetLook(in UnitLook look);  // aparência do personagem próprio
    public void Doridori();                 // recomeça o giro de cabeça
    public void Tick(float seconds);
    public void Dispose();
}
```

- **Como desenha.** Uma segunda instância de `UnitView` (SPEC-0009), longe do mapa (raiz em `y = -10000`), na camada `UiPortrait`, filmada por uma `Camera` própria que grava numa `RenderTexture`; o `Image` do rodapé mostra a textura. É o mesmo arranjo do `UnitPreviewStage` do editor (câmera de 15°, unidade fora do `UnitSystem`, passo por `StepOne` com a rotação dessa câmera), em runtime.
  - `UnitView.Create(loader, material, raiz)` com a camada posta na raiz antes do primeiro `SetLook`: as peças herdam a camada (`EnsureRoot`, `EnsureActor` copiam `gameObject.layer`).
  - Logo após criar: `UnitSystem.Unregister(view)`, `ShadowEnabled = false`, `Facing = South`, `Play(PcAnimation.Sit)`.
  - A câmera (emendada, D36): `cullingMask` só `UiPortrait`, fundo transparente, rotação fixa (pitch 50 mantido), **ortográfica** com `orthographicSize = (AreaHeight / 2) / 70` unidades (os sprites têm 70 px por unidade do Unity), de modo que 1 pixel do sprite vira 1 pixel da interface. A versão anterior (perspectiva, FOV 15, distância 12, `LookHeight` 0,55 sobre 32 × 55) via 3,16 unidades = 221 px de sprite em 55 px de textura (0,25 px de textura por px de sprite) e o personagem saía com 15-17 px de altura. `LookHeight` é refeito para os pés ficarem perto da base da área. A câmera do mapa exclui `UiPortrait` (camada e posição garantem que a cópia nunca aparece no mundo).
  - Constantes `AreaWidth = 56` e `AreaHeight = 80` (antes 32 × 55) em `SkillWindowPortrait`, iguais ao `width`/`height` de `.skill-portrait` no USS. A `RenderTexture` tem o tamanho da área vezes a escala do painel, refeita quando a escala muda; o `orthographicSize` não depende da escala. Alvo: o corpo sentado ocupa cerca de 49 × 70 px, a 6 px da borda esquerda, pés a 12-14 px acima da borda inferior da janela (dentro do rodapé de 32). Medido na captura 3 (Pillow): corpo de 49 × 71 px, borda esquerda a 7 px da moldura, pés 16 px acima da última linha da imagem. Renderizado (Novice sentado, textura 56 × 80): 46 × 67 px, a 6 px da borda esquerda da área, pés 13 px acima da base (`LookHeight` 0,223, `ShiftX` 0); a diferença de tamanho é do sprite (o da captura é de outra classe).
- **Aparência e sentado.** `EntityLookMapping.ToUnitLook(Player, entity.Look)` do personagem próprio; o binder compara a aparência a cada frame com a janela aberta (comparação de struct, sem alocar) e chama `SetLook` quando muda. Sempre `Sit`, qualquer que seja o estado no mapa (FR-8 pede sentado). Aparência invisível (`EntityLookMapping.IsInvisible`) ou sem personagem: a área fica vazia.
- **`/doridori` só na vista.** `OwnCharacter.Doridori()` não é usado: envia `CHANGE_DIRECTION` e muda o modelo. O portrait faz o que `EntitySandbox.Doridori` faz na vista, sem corrotina e sem trocar para `Idle` (o `Sit` aceita `HeadFacing`, `UnitAnimations.IsHeadFrame`): por 2 s, `HeadFacing` alterna esquerda e direita a cada 150 ms, a começar pela esquerda; depois `Straight`. Um novo `Doridori()` recomeça a contagem. Tudo por `Tick`, com dois `float`.
- **Passo.** `Tick` chama `UnitSystem.StepOne(view, seconds, rotaçãoDaCâmera)`; o personagem do mapa não é tocado.
- **Custo.** Câmera e `RenderTexture` existem só com a janela aberta. Com a janela parada, a câmera desenha um quadro pequeno por frame e nada aloca: `StepOne` e `Compose` não alocam (PLAN-0009), e o `Sit` sem giro não recompõe.
- **Fora do jogo ou antes dos assets** (`WorldPresenter` ainda sem carregador): a área fica vazia e o portrait é criado no próximo `Open`.
- **Pré-requisitos de tarefa** (aceitos pelo responsável em 2026-12-09; os planos 0009 e 0010 não mudam agora): `UnitSystem.StepOne` e `UnitSystem.Unregister` públicos (SPEC-0009) e `WorldPresenter.Loader` público (SPEC-0010), só visibilidade, feitos antes das tarefas desta spec (§7).

- **Emenda 2026-12-11 (3ª revisão visual, FR-8):** (a) o `/doridori` do portrait é um único ciclo (esquerda 150 ms, direita 150 ms, reta) e não os 2 s do sandbox; `DoridoriSeconds` passa a 0,3 s; (b) o `HoverChanges` conta só a entrada de nenhuma skill para uma skill (nunca de skill para skill nem repetições); a causa do giro sem parar que o responsável viu é medida na T8.1; (c) o corpo olha para `SouthEast` (sudeste na tela: baixo e à direita), conferido contra a captura 3.png; (d) a área do portrait sobe de 56 × 80 para 56 × 96 para a cabeça caber (cabelo e cobertura), com os pés na mesma altura, 13 px acima da base; `.skill-portrait` com o mesmo tamanho.

### 4.9 Modo lista (FR-9)

```csharp
// Uninarok.World.UI
public sealed class SkillRowView : VisualElement   // uma linha; pool por aba, como as células
{
    public void Bind(SkillWindowModel model, SkillTab tab, int cell);
}
```

- A mesma `UiWindow` e as mesmas abas; o conteúdo da aba troca a grade por um `ScrollView` vertical com barra de rolagem visível e uma `SkillRowView` por `RowCount(tab)`. Rodapé, Aplicar, Resetar e o texto dos pontos pendentes são os mesmos elementos da grade. O personagem (FR-8) aparece só na grade (decisão do responsável; a captura da lista não o mostra).
- **Linha** (captura da lista):
  - ícone à esquerda (em cinza quando `Learned == 0`), com o mesmo fundo `Look` da grade: o hover marca a linha e as dos pré-requisitos em vermelho, com o nível exigido, como na grade (decisão do responsável);
  - botão `Lv UP` à direita do ícone quando `Raisable`; o clique faz o mesmo que o clique da grade, `model.Click` (soma um pendente; decisão do responsável); `+N` em vermelho quando `Pending > 0`;
  - 1ª linha de texto: nome inteiro, preto se aprendida, cinza se não;
  - 2ª linha, só com `Learned > 0`: à esquerda `Nv :N` ou, com `SeparateLevels`, `◄ Nv : escolhido / aprendido ►`; à direita `Passiva` (`Target == Passive`) ou `Sp : N` (`Cell.Sp`, do nível escolhido).
- **Medidas (emendadas em 2026-12-11)** na captura 1:1 da lista (2.png, escala 1 do painel), que substitui a conversão antiga pelo fator 1,33 (a janela saía cerca de 30% menor). Medidas por pixel na T6.3, em relação ao quadro da janela (a captura de 332 × 405 inclui a faixa das abas e a margem); o responsável confirma na conferência visual (P6).

| Peça | Medida (1080p) |
|---|---|
| Janela | quadro de 312 × 400 (antes 238 × 300); a captura de 332 × 405 inclui as abas (17) e a margem; a grade tem 542 de largura |
| Título, abas | iguais aos da grade (título de 20 de altura com ícone; abas de 17 × 54) |
| Linha | passo de **32** (antes 23,5; o "cerca de 30" era estimativa); 10 linhas visíveis; o ícone da 1ª linha a 34 do topo do quadro (9 abaixo do topo da rolagem) |
| Ícone | 24 × 24 (antes ocupava 21 de passo), a 26 da borda esquerda do quadro |
| `Lv UP` | 24 × 24 (`skill_up_*`), a 10 à direita do ícone (a 60 da borda), na altura do ícone |
| Texto | maiúscula de 8 px: `font-size` 11 (D39). Nome a 95 da borda, com o cume da maiúscula 4 abaixo do topo do ícone; 2ª linha 12 abaixo da primeira; `Nv : 3 / 3` a 95 e `Sp : 65` / `Passiva` a 195 (coluna própria, vão claro). Nome preto, cinza `rgb(123, 123, 123)` se não aprendida |
| Barra de rolagem | 9 de largura (antes 13, com as peças `scroll0*`), a 4 da borda direita, de 5 abaixo do título até 5 acima do rodapé. Desenhada em USS no `Scroller` (D40): trilho `rgb(214, 222, 222)`, polegar e setas azul claro `rgb(123, 156, 222)` com borda `rgb(66, 107, 189)` (a captura tem polegar azul sobre trilho claro). As peças `Scroll*`/`Thumb*` do `SkillWindowSkin` deixam de ser usadas pela lista |
| Rodapé | 32 de altura (como a grade); `Pontos de Habilidade: N` a 13 da borda; Aplicar (55 × 20) e Resetar (60 × 20) à direita |

- **Tamanho e posição ao alternar:** o tamanho muda (561 × altura da grade ↔ 332 × 405); o canto superior esquerdo fica no mesmo lugar (a captura da lista abre onde a grade estava). A posição lembrada pela base continua uma só por janela.
- Alocação: as linhas são refeitas só quando `RowCount` muda; textos só no `Refresh`, com a tabela de números da grade.

### 4.10 Janela de descrição e informação de conjuração (FR-10)

```csharp
// Uninarok.SkillData (gerado pelo Import Skill Data; nunca editado à mão)
public sealed class SkillDescriptionAsset : ScriptableObject
{
    public int[] SkillIds;              // crescente
    public int[] FirstLine, LineCount;  // paralelos a SkillIds, em Lines
    public string[] Lines;              // linhas do arquivo sem o título, já em rich text do UI Toolkit
}
public sealed class SkillDescriptions
{
    public SkillDescriptions(SkillDescriptionAsset asset);   // nulo: tudo vazio
    public ArraySegment<string> LinesOf(int skillId);        // vazio sem dado
}

// Uninarok.SkillData, acréscimo ao §4.1 (valores do servidor, ms, por nível)
[Serializable] public struct SkillCastTime { public int Fixed, Variable, AfterCast, Cooldown; }
// SkillRecord: public int FirstCast, CastCount;   SkillCatalogAsset: public SkillCastTime[] CastTimes;
// SkillDatabase: public ArraySegment<SkillCastTime> CastTimesOf(int skillId);   // vazio sem dado

// Uninarok.World.UI
public sealed class SkillDescriptionWindow
{
    public const string WindowId = "skill.description", CastWindowId = "skill.cast";
    public SkillDescriptionWindow(UiRoot root, StyleSheet style, SkillDescriptions texts, SkillDatabase db, Func<int, string> names);
    public void Show(int skillId, UiWindow owner);   // abre ou troca o conteúdo; owner nulo: não fecha com ninguém
    public void Close();                             // fecha também a de conjuração
}
```

- **Descrição: dados** (formato conferido pelo responsável em 2026-12-09 com o GRF). `RoSkillClientTables.ReadDescriptions` lê `luafiles514/lua files/skillinfoz/skilldescript.lub` (1426 entradas; o de `datainfo` é outro, mais antigo, e não é lido) por `RoLubReader` + `RoLuaReader`, com `SKID` importado, no encoding dos textos pt-BR do cliente (o de `skillinfolist*`). Global `SKILL_DESCRIPT = { [SKID.X] = { "Título", "linha", … } }`:
  - A 1ª linha é o título e não é guardada (a janela usa `DisplayName`). As outras são linhas prontas: "Nível máximo", "Pré-requisitos", "Tipo", "Descrição:", o texto e a tabela por nível ("Nível l Teleporte l Custo de SP", "[Nv 1]: … l …").
  - `^RRGGBB` vira `<color=#RRGGBB>`; `^000000` fecha a cor (preto é a cor do texto); cor aberta no fim da linha é fechada ali. `<` literal é escapado (`&lt;`); o UI Toolkit não decodifica entidades, então a janela de descrição troca `&lt;` por `<noparse><</noparse>` ao abrir (T4.9).
  - Nas linhas de tabela (começam com `Nível l ` ou `[Nv `), o separador ` l ` vira ` | `, como o cliente mostra.
  - Entrada que não é tabela de strings: `log.Undecodable`, sem descrição.
- **Asset próprio** (`Data/Skills/SkillDescriptions.asset`, gravado pelo mesmo menu do catálogo), fora do `SkillCatalog.asset`: o texto é grande e só a interface o usa. O `SkillWindowBinder` tem o campo `Descriptions` (referência direta).
- **Conjuração: dados.** O cliente não tem esses tempos. Vêm do `db/re/skill_db.conf` do Hercules, lido na importação pelo `RoSkillDb` (que já lê o `SPCost`, §4.1) e gravados no catálogo; o runtime continua sem ler dbs do servidor (D9, D33). Campos, cada um `LvN` ou valor único, ausente = 0: `CastTime`, `FixedCastTime`, `AfterCastActDelay`, `CoolDown`. Regra Renewal do Hercules (`RENEWAL_CAST` ligado; `skill.cpp` 17620-17635), aplicada na importação: `FixedCastTime` 0 ou ausente → fixa = 20% de `CastTime` e variável = 80%; negativo → fixa 0 e variável = `CastTime`; senão fixa = `FixedCastTime` e variável = `CastTime`. Uma linha por nível até `MaxLevel` do db. Skill fora do db: sem dado. Valores base, sem DEX nem bônus. Conferido: Aumentar Agilidade (`CastTime` 800, `FixedCastTime` 200, `AfterCastActDelay` 1000, sem `CoolDown`) dá fixa 0.2s, variável 0.8s, pós 1s, recarga 0s. A captura 18 mostra pós 0.4s: vale o valor do servidor (responsável, 2026-12-09).
- **Janela de descrição.** Uma `UiWindow` da base (arrasto pelo título ligado, `Esc` e X), uma instância só, criada na primeira abertura e registrada no `Root.Windows`. Título: `DisplayName(id, PtBr)`. Conteúdo: `ScrollView` vertical com um `Label` por linha (`enableRichText`, quebra de linha), em pool. Largura fixa e altura até um máximo, com rolagem (medidas: P7). Sem linhas: só o título. Botão de relógio na barra de título, à direita: abre a janela de conjuração; desabilitado (`SetEnabled(false)`) quando `CastTimesOf` está vazio.
- **Janela "Informação de Conjuração"** (captura 18). Outra `UiWindow` da base, uma instância só, arrastável, `Esc` e X. Conteúdo: o nome da skill e uma tabela com uma linha por nível: `Nv. N | fixa / variável | pós / recarga`, cabeçalho "Nv. | Conjuração (Fixa, Variável) | Espera (Pós, Recarga)". Segundos com até duas casas, ponto decimal e `s` (`0.2s`, `0s`). Trocar a skill na janela de descrição atualiza esta, se aberta. Fecha quando a janela de descrição fecha.
- **Fecha junto com o dono.** `Show` guarda o dono; no evento `Closed` da base, se a janela fechada é o dono, `Close()`. A janela de skills é o dono só quando o clique direito vem dela; aberta pela barra (SPEC-0020), o dono é nulo.
- **Clique direito** (grade e lista): `PointerDownEvent` com `button == 1` na célula ou linha com skill → `ShowDescription(id, window)` do binder. Célula vazia: nada. Não conta como clique (FR-3) nem inicia arrasto.
- O `SkillWindowBinder` cria e guarda a janela e expõe `ShowDescription(int skillId, UiWindow owner)`; a SPEC-0020 chama o mesmo método (as mesmas janelas nas duas telas).
- Alocação ao abrir e ao trocar de skill: aceita (ação do jogador).
- **Rodapé da conjuração** (emenda T9.4): a janela "Informação de Conjuração" também mostra o rodapé da skin (`.skill-cast .ui-window__footer--skinned`); sem skin continua escondido.
- **Rodapé e relógio** (emenda T9.3): o rodapé da `UiWindow` aparece com a skin (`.skill-desc .ui-window__footer--skinned`), como no inventário; sem skin continua escondido. O relógio fica logo antes do X (não mais no índice 1 da barra, que caía na borda esquerda) e usa as três imagens `skilldelayinfo/btn_sd_*` do `SkillWindowSkin` (`UiSkin.ApplyStates`); sem elas fica o botão simples com "@". Desabilitado (sem dado de conjuração), a mesma imagem com `opacity: 0.4`, pois o cliente não tem imagem de desabilitado.
- **UXML da descrição** (emenda T9.2): `SkillDescriptionWindow.uxml` tem o relógio e a rolagem; `SkillDescriptionLine.uxml` é o template de cada linha; `SkillCastWindow.uxml` tem o nome e o contêiner da tabela; `SkillCastRow.uxml` é o template da linha da tabela (o cabeçalho é uma linha com a classe a mais). Os assets ficam em `DescriptionTree`, `DescriptionLineTree`, `CastTree` e `CastRowTree` do `SkillWindowBinder`, e o construtor os recebe depois de `style`. Em código ficam a moldura `UiWindow` (as duas), o relógio posto na barra de título, os textos e a exibição das linhas.

## 5. Threading e ciclo de vida

Satisfaz FR-1 a FR-10 e o critério de alocação da spec §5.

- Tudo na thread principal; callbacks do Addressables já chegam nela.
- Personagem da janela: o `UnitView` da cópia nasce na primeira abertura e vive com o binder (desativado com a janela fechada); câmera e `RenderTexture` nascem a cada abertura e são destruídas no fechamento. O passo da cópia roda no `LateUpdate` do binder (970), depois do `UnitSystem` e do mundo.
- O modelo e a janela vivem com o `SkillWindowBinder` (cena `Bootstrap`). Novo personagem: `CharacterId` muda, nível escolhido recarregado, pendentes limpos, `OwnSkills.Reset` zera `ListReceived`.
- Janela aberta e parada: `Sync` compara inteiros e retorna; a vista não faz nada. Zero alocação por frame. O cálculo de pendentes e do hover usa buffers do construtor.
- Alocações aceitas: criação da janela, reconstrução das células, primeiro ícone de cada skill, carga e gravação do nível escolhido (entrada e cliques), câmera e `RenderTexture` ao abrir, troca de aparência do personagem.

## 6. Plano de testes

Satisfaz FR-1 a FR-10. Rodam sem servidor (`SkillTestKit`, cliente falso da SPEC-0015, store em memória, relógio manual). `NeedsData` = dados do cliente, dbs do Hercules ou assets gerados, ignorados com mensagem quando ausentes.

**Test-first:** `SkillWindowModelTests`, `SkillPendingTests`, `OwnStatusSkillPointTests`, `SkillDatabaseTests` (pré-requisitos, SP e slots) e os casos novos de `RoSkillClientTablesTests`.

| Teste | Tipo | Cobre | Dados |
|---|---|---|---|
| `RoSkillClientTablesTests` (ampliado): `bSeperateLv`, `_NeedSkillList`, `SpAmount` e `MaxLv` certos, ausentes, de tipo errado, par sem nível = nível 1; só a lista base; `TreeSlotsByJob` paralelo | EditMode | FR-1, FR-4, FR-6, FR-9 | não |
| `RoSkillDataBuilderTests` (ampliado): campos e arrays novos copiados; job sem slots → -1; skill só do servidor sem SP | EditMode | FR-1, FR-4, FR-6, FR-9 | não |
| `RoSkillDbTests` (ampliado): `SPCost`, `CastTime`, `FixedCastTime`, `AfterCastActDelay` e `CoolDown` por nível e valor único; seção de divergências de SP | EditMode | FR-9, FR-10 | não |
| `RoSkillDataBuilderTests` (conjuração): regra 20/80 com fixa 0, fixa negativa, fixa explícita; skill fora do db sem dado | EditMode | FR-10 | não |
| `RoSkillTreeDbTests`: pré-requisitos e `MaxLevel` por job; listagem de divergências | EditMode | FR-6 | não |
| `SkillDatabaseTests` (ampliado): `PrerequisitesOf`, `SpCost` dentro e fora dos limites, `SlotsOf`, asset sem os arrays novos | EditMode | FR-1, FR-6, FR-9 | não |
| `RoSkillLubMappingTests` (ampliado): 723/1558 `bSeperateLv`; 909 com `_NeedSkillList`; 1547 com `SpAmount`, nenhum menor que `MaxLv`; AL_DECAGI ← AL_INCAGI 1, AL_CURE ← AL_HEAL 2, WZ_METEOR ← MG_THUNDERSTORM 1 e WZ_SIGHTRASHER 2; slot máximo 66; slots do §1 | EditMode | FR-1, FR-4, FR-6, FR-9 | sim |
| `SkillDataReferenceTests` (ampliado): setas de Fire Bolt sim, Endure e Warp não; `SpCost` das amostras de H9 (Curar 5 = 25); **sem colisão de slot** nas abas de cada um dos 39 jobs cobertos (regra do §4.3) | EditMode | FR-1, FR-4, FR-9 | sim |
| `OwnStatusSkillPointTests`: `CharInfo`; `0x00B0` var 12; troca de mapa; `Reset` | EditMode | FR-2 | não |
| `WorldSessionTests` (ampliado): `CharacterId`; `ListReceived` | EditMode | FR-1, FR-4 | não |
| `SkillWindowModelTests` (abas): swordsman na aba 1 nos slots; knight com aba 2; noviço sem aba 2; aba da classe atual; Teleport de carta na `Etc` em ordem de id; colisão; catálogo nulo | EditMode | FR-1 | não |
| `SkillWindowModelTests` (escolha e uso): setas, limites, persistência por personagem, limite ao entrar só após `ListReceived`, aprendido sobe e o escolhido fica; Endure usada na hora; Fire Bolt no 3 arma com `ArmedLevel` 3; passiva e não aprendida não enviam; duplo clique numa skill azul com 2 pontos deixa `+2` e usa a skill | EditMode | FR-4, FR-5 | não |
| `SkillWindowModelTests` (lista): ordem das linhas (noviço 0, 7, 14, depois acólito por slot); `RowCell` aponta a mesma célula; SP do nível escolhido (Curar 5 → 25, seta para 4 → SP do 4); `Raisable` igual ao azul; passiva sem SP | EditMode | FR-9 | não |
| `SkillPendingTests`: com 0 pontos nada azul; com 1 ponto, clique em Diminuir Agilidade dá `+1`, `Remaining` 0, nada enviado; Resetar remove sem enviar; fechar a janela também; clique em skill cinza soma pré-requisitos antes dela, só se os pontos bastam; máximo respeitado; `Etc` sem pendentes | EditMode | FR-3 | não |
| `SkillPendingTests` (Aplicar): um `UPGRADE_SKILL` por nível, um em voo por vez, pré-requisito antes da dependente, avança com `SKILL_LEVEL_UP` + `SKILL_LIST`; sem resposta em `ApplyReplyMs` para e mantém o resto, botões habilitados; pontos abaixo do pendente limpam; fechar durante o Aplicar não envia mais nada | EditMode | FR-3 | não |
| `SkillPendingTests` (hover): sobre Diminuir Agilidade, ela, Aumentar Agilidade (1) e Curar (3) vermelhas, também com os pré-requisitos já cumpridos; aba marcada só por pré-requisito não adquirido em outra aba; o mouse sai e volta o azul; `HoverChanges` sobe só ao entrar numa skill vindo de nenhuma; de skill para skill, não | EditMode | FR-6, FR-7, FR-8 | não |
| `PlayerPrefsSkillLevelStoreTests`: ida e volta; personagens separados; valor ilegível | EditMode | FR-4 | não |
| `RoSkillWindowSkinImporterTests` (imagens sintéticas): cada peça da tabela preenchida; peça ausente fica nula com um aviso; nenhuma textura magenta | EditMode | FR-1, FR-4, FR-9 | não |
| `SkillWindowPlayTests`: `Alt+S` abre e fecha, `S` sozinho não, ignorado com `HotkeysAllowed` falso; `CloseAll` da base fecha e descarta os pendentes (evento `Closed`); abas visíveis e aba inicial; nome com reticências; clique soma, Aplicar envia um pedido, Resetar desabilitado sem pendentes; rodapé `0(1) / 1`; tooltip no hover; fechar com pendentes não envia nada e reabre sem eles | PlayMode | FR-1 a FR-7 | não |
| `SkillWindowListPlayTests`: `MinimizeClicked` troca para a lista e de novo para a grade; canto superior esquerdo no lugar; modo lembrado ao reabrir; linha de Curar com `◄ Nv : 5 / 5 ►` e `Sp : 25`; `Lv UP` só nas `Raisable` e soma um pendente; hover marca as linhas dos pré-requisitos; sem personagem na lista; passiva com `Passiva`; barra de rolagem; pendentes e rodapé iguais entre os modos | PlayMode | FR-6, FR-8, FR-9 | não |
| `SkillWindowPortraitPlayTests` (com `UnitLoader` sobre assets de teste): câmera ortográfica com `orthographicSize = (AreaHeight / 2) / 70` e textura de 56 × 80 vezes a escala; a caixa do personagem renderizado tem cerca de 49 × 70 px (emenda); abrir cria câmera e `RenderTexture` na camada `UiPortrait`, fechar destrói; a cópia toca `Sit` e não está no `UnitSystem`; `Doridori` alterna a cabeça a cada 150 ms por 2 s e volta reta; o `UnitView` do mapa e o modelo não mudam e nenhum pacote sai | PlayMode | FR-8 | não |
| `RoSkillClientTablesTests` (descrições): título descartado, linhas copiadas na ordem; `^RRGGBB`…`^000000` vira `<color>`…`</color>`; ` l ` vira ` | ` só nas linhas de tabela; `<` escapado; entrada de tipo errado listada | EditMode | FR-10 | não |
| `SkillDescriptionsTests`: `LinesOf` com e sem dado; asset nulo; `SkillDatabase.CastTimesOf` com e sem dado | EditMode | FR-10 | não |
| `RoSkillLubMappingTests` (descrições): 1426 entradas; `AL_TELEPORT` com as linhas da captura 17, acentos certos | EditMode | FR-10 | sim |
| `SkillDataReferenceTests` (conjuração): Aumentar Agilidade nível 1 = 200, 800, 1000, 0 | EditMode | FR-10 | sim |
| `SkillDescriptionPlayTests`: clique direito abre com o título; outro clique troca o conteúdo; `Esc` e X fecham; fechar a janela de skills fecha a de descrição; aberta com dono nulo não fecha com ela; clique direito não soma pendente; relógio abre a de conjuração com uma linha por nível (`0.2s`); relógio desabilitado sem dado; fechar a de descrição fecha a de conjuração | PlayMode | FR-10 | não |
| `SkillIconCachePlayTests` (novo, emenda): registro só com animação (como Habilidades Básicas) devolve o primeiro quadro; registro com `Still` continua usando o `Still`; `Dispose` libera o handle; segundo `TryGet` não aloca | PlayMode (ou EditMode, conforme o `SpriteCatalog` de teste permitir; o executor registra) | FR-1 | não |
| `RoUiSkinImporterTests` ('Pieces', emenda) e testes da `UiSkin`: tabela com `skill_upbar_*`, `skill_botbar_*` e `TitleIcon` (`sys_base_*`); nenhum `titlebar_*`/`btnbar_*` | EditMode | FR-1 | não |
| `SkillWindowPlayTests` / `SkillWindowListPlayTests` (emenda): alturas do título (20) e do rodapé (32), larguras das janelas (561 e 332), texto `Pontos de Habilidade: N`, botões de cerca de 58 × 18, nível sem negrito | PlayMode | FR-1, FR-9 | não |
| `SkillWindowAllocationPlayTests`: janela aberta e parada, na grade com o personagem e na lista, 0 B por frame | PlayMode | spec §5 | não |

O visual (janela ao lado das capturas de referência) e o roteiro no Hercules local (spec §5) são confirmados pelo responsável. Rodar só os testes da tarefa.

**Draw calls:** com a janela aberta (grade e lista), o responsável conta os draw calls na Frame Debugger. Esperado: as peças do `SkillWindowSkin` (todas com menos de 64 px de lado) e os ícones de 24 × 24 no atlas dinâmico do `PanelSettings` (PLAN-0018 §4.5, D9), sem chamada por peça. Os draw calls que ficam de propósito são o texto, a `RenderTexture` do personagem e as quebras de lote da máscara da lista rolável. Se as peças não entrarem no atlas, o fallback é um `SpriteAtlas` v2 com as peças da skin e os ícones (PLAN-0018 D9).

## 7. Migração e compatibilidade

Satisfaz FR-1 a FR-4, FR-6, FR-8, FR-9.

- **Catálogo:** depois das tarefas do importador, a tarefa de reimportação roda `Tools/Ragnarok/Skills/Import Skill Data` pelo Unity-MCP (dados do cliente e dbs do Hercules, presentes no disco) e o `SkillCatalog.asset` e o `SkillDescriptions.asset` regerados vão num commit próprio, com as seções "Pré-requisitos cliente × servidor" e "SP cliente × servidor" da listagem anexadas à tarefa. Antes disso, as skills ficam em células seguidas (slot -1), sem setas, sem pré-requisitos e, na lista, com o SP do servidor só no nível aprendido.
- **Skin:** a tarefa roda `Uninarok/RO Import/Skill window skin` (precisa dos dados do cliente) e o `SkillWindowSkin.asset` gerado vai no commit dela. A `UiSkin` da base não muda.
- **Documentos no mesmo commit do código:**
  - `PARAMETER_CHANGE.md`: variável 12 (pontos de skill), lida pela SPEC-0019, enviada como em H2.
  - `original-client-skill-data.md` §5b: `bSeperateLv` (723/1558), `MaxLv`, `_NeedSkillList` (909/1558; o nome real do campo, com `_`), `SpAmount` (1547/1558), o slot da árvore e as descrições de `skilldescript.lub` (formato do §4.10) e os tempos de conjuração do `skill_db.conf` passam a ser guardados; o servidor tem pré-requisitos por job e SP por nível, e é só conferido na listagem.
  - O PLAN-0014 §4.3 tem a anotação desta mudança (2026-12-09).
- `WorldBootstrap.SkillDb` público, `WorldSession.CharacterId`, `OwnSkills.ListReceived`: só acréscimos.
- **Ordem das tarefas:** as tarefas desta spec começam depois das da SPEC-0018 implementadas e dos dois ajustes de visibilidade abaixo (SPEC-0009 e SPEC-0010).
- **Pré-requisitos de tarefa em código de outras specs** (aceitos pelo responsável, só visibilidade; os planos delas não mudam agora): `UnitSystem.StepOne` e `UnitSystem.Unregister` de `internal` a `public` (SPEC-0009); `WorldPresenter.Loader` público (SPEC-0010).
- **Camada `UiPortrait`** nova no `TagManager`; a câmera do mapa (`RoCamera`) passa a excluí-la do `cullingMask`.
- A janela dev (`/skills`) continua em build dev.

## 8. Decisões

| # | Escolha | Rejeitado e por quê |
|---|---|---|
| D1 | `SkillRecord.SeparateLevels` (bool) | Um bit em `SkillFlags`: é o último livre do `byte` e as flags são autoráveis por CSV |
| D2 | Modelo novo em `Uninarok.World`, código dev intocado | Mover `SkillDevRows`: mexe nas ferramentas dev, que a spec manda manter |
| D3 | `TabView` (cabeçalho vertical por USS) e `ScrollView` do UI Toolkit, células em pool | `ListView`: é lista, não grade com espaços fixos; abas próprias: o ecossistema atende |
| D4 | `SkillWindowSkin` próprio, com importador e menu próprios, a mesma conversão e a mesma regra de peça nula da base; só imagens do cliente, o resto desenhado em USS (responsável, 2026-12-09) | Peças na `UiSkin` da base: a base passaria a conhecer peças de uma janela e o PLAN-0018 mudaria; tudo desenhado: o responsável pediu as imagens do cliente onde existem |
| D5 | Pontos em `OwnStatus` (variável 12 + `CharInfo`) | Contar no cliente: a spec proíbe |
| D6 | `Alt+S` como ação `OneModifier` | Ler o teclado direto: fugiria da regra única de `HotkeysAllowed` |
| D7 | Pendentes como estado do modelo da janela | Em `OwnSkills`: é estado de interface, não do jogo, e morre com a janela de outro personagem |
| D8 | Aplicar um pedido por vez, avançando com a resposta | Rajada: `Learn` exige `Upgradable` local e um segundo nível da mesma skill depende do `0x010E`; um método sem essa checagem mudaria a SPEC-0015 |
| D9 | Pré-requisitos, máximo e SP do cliente; `skill_tree.conf` e `SPCost` só na listagem. Pré-requisito do servidor diferente para o job (Crusader AL_CURE): mostra-se o do cliente e o servidor recusa (responsável, 2026-12-09) | Servidor como fonte: o runtime não lê dbs do servidor e a spec (FR-6, §6) nomeia os dados do cliente |
| D10 | Slots, pré-requisitos e SP por nível em arrays planos paralelos, com `SpCost(id, nível)` | Trocar `SkillIdsByJob` por pares ou arrays por registro: quebra `SkillsOf` e serializa um array por skill |
| D11 | Aba pela profundidade na cadeia `Parent` (0-1 → aba 1, 2+ → aba 2) | Tabela autorada de jobs por aba: duplica o que a cadeia diz para os 39 cobertos |
| D12 | `Etc` = lista do servidor menos a árvore da cadeia, por id | Marcar por `upFlag` ou origem: o pacote não diz a origem (H7) |
| D13 | Nível escolhido: entrada só depois da seta; limitado quando a lista chega e quando muda; mantido quando o aprendido sobe | "Volta ao aprendido": removido por decisão do responsável |
| D14 | Store próprio do nível escolhido em `PlayerPrefs`, por `CharacterId` | `IWindowPositionStore`: só guarda `Vector2` |
| D15 | Sem evento novo de saída do jogo: a janela fecha pelo `CloseAll` da base, o evento `Closed` descarta os pendentes e fecha o personagem, e a troca de personagem chega ao modelo por `CharacterId` (recarrega o nível escolhido) e `OwnSkills.Reset` (lista) | `WorldSession.Left` para limpar o modelo: repetiria o que o fechamento e o `CharacterId` já fazem; ler `NetworkFlow` no binder: dependência de rede na UI |
| D16 | Ícone cinza por material de UI do UI Toolkit (Shader Graph UI, a conferir no Unity 6.7 na tarefa); sem ele, cópia em tons de cinza do sprite feita uma vez por ícone | Só `tintColor`: escurece mas não tira a cor, diferente das capturas |
| D17 | Tooltip próprio (um `Label` reaproveitado) | `VisualElement.tooltip`: o UI Toolkit só o mostra em painéis de editor, não em runtime |
| D18 | Nomes em pt-BR (`SkillLanguage.PtBr`) | `EnUs` (padrão de `DisplayName`, usado nos rótulos da SPEC-0015): as capturas mostram pt-BR |
| D19 | A janela de skills (vista, binder, personagem) mora em `Uninarok.World.UI`, ao lado do `UiWorldBinder`. A base `Uninarok.UI` não pode conhecer o mundo (PLAN-0018 D4), e esta janela lê `OwnSkills`, `OwnStatus`, `OwnSkillUse`, o catálogo e o personagem. Da base ela só usa `UiWindow`, `UiWindowManager`, `UiSkin` e `HotkeysAllowed`; o único pedido aberto ao PLAN-0018 é **como expor `UiWindowManager` e `UiSkin`** | Em `Uninarok.UI`: a base passaria a depender do mundo, e toda janela futura o herdaria |
| D20 | Personagem por uma cópia de `UnitView` com câmera própria numa `RenderTexture`, mostrada num `Image` do UI Toolkit | Compor as peças do sprite como `VisualElement`s: reimplementaria a composição da SPEC-0009; filmar o personagem do mapa: herda pose, cabeça e estado dele, e a spec pede que ele não mude |
| D21 | `/doridori` da janela só na cópia, pelo `Tick` (2 s, 150 ms), mantendo `Sit` | `OwnCharacter.Doridori()`: envia `CHANGE_DIRECTION` e mexe no personagem do mapa; corrotina do `EntitySandbox`: aloca e toca `Idle`, tirando o personagem do sentado |
| D22 | Camada `UiPortrait` e posição longe do mapa | Só a posição: um ajuste de câmera poderia mostrar a cópia; só a camada: depende de toda câmera excluí-la |
| D23 | Grade e lista são duas vistas do mesmo modelo; a lista indexa as mesmas células (`RowCell`) | Um modelo por modo: pendentes, hover e nível escolhido teriam de ser sincronizados entre os dois |
| D24 | Duplo clique soma pelos dois cliques e usa a skill, como o cliente original (responsável, 2026-12-09) | Desfazer o `+1` do primeiro clique: diferente do original |
| D25 | Fechar a janela descarta os pendentes; com Aplicar em curso, nada mais é enviado (responsável, 2026-12-09) | Manter pendentes até sair do jogo |
| D26 | Recusa no Aplicar para e mantém o que resta; pontos do servidor abaixo do pendente limpam tudo; setas sempre visíveis (responsável, 2026-12-09, P11-P13 aceitas) | Limpar tudo na recusa: perde a ordem montada pelo jogador |
| D27 | Minimizar pelo `ShowMinimize`/`MinimizeClicked` da base; o modo lista é da janela de skills (PLAN-0018 D7) | Botão próprio sobre o título da base: depende do layout interno da `UiWindow` |
| D28 | Grade e lista: personagem só na grade; hover e `Lv UP` iguais aos da grade; modo lembrado em `PlayerPrefs` (responsável, 2026-12-09) | Modo sempre na grade ao abrir: o jogador repetiria a troca a cada abertura |
| D29 | Título e rodapé vêm da base, sem peças de barra próprias no `SkillWindowSkin` (quais peças: D35) | Peças de barra no `SkillWindowSkin`: a `UiWindow` não troca as peças por janela |
| D30 | O botão de texto em três partes (`btn_out/over/press/disable_*`) fica no `SkillWindowSkin`; quando outra janela precisar, o PLAN-0018 o recebe na `UiSkin` | Já na `UiSkin`: a base ganharia peças que só esta janela usa |
| D31 | Janela de descrição em `World.UI`, dona do `SkillWindowBinder` e reaproveitada pela SPEC-0020; a casca é a `UiWindow` da base | Componente na base `Uninarok.UI`: o conteúdo é de skill (catálogo, nomes); a base não muda |
| D32 | Descrições num asset próprio, convertidas para rich text na importação | No `SkillCatalog.asset`: o runtime de skills carregaria texto que só a interface usa; converter `^RRGGBB` em runtime: aloca a cada abertura e repete o trabalho |
| D33 | Tempos de conjuração do `skill_db.conf` do Hercules, gravados no catálogo na importação com a regra Renewal de fixa/variável (responsável, 2026-12-09: o cliente não os tem) | Ler o db em runtime: o cliente não tem o servidor; calcular com DEX e bônus: fora do pedido |
| D34 | Par de `_NeedSkillList` sem nível = nível 1, mantendo os outros pares e sem listar como indecodificável. Evidência: HT_SPRINGTRAP `{ {HT_FALCON}, {HT_REMOVETRAP, 1} }` e WS_CARTBOOST `{ {MC_PUSHCART, 5}, {BS_HILTBINDING, 1}, {MC_CHANGECART}, ... }` no `skillinfolist.lub`; a wiki do iRO confirma nível 1 (Falconry Mastery 1, Remove Trap 1, Cart Revolution 1, Change Cart 1) (responsável, 2026-12-11) | Descartar o par: perde pré-requisito real; manter a lista vazia: perde os pré-requisitos dos outros pares e quebra a contagem de 909 |
| D35 | **Emenda 2026-12-11.** A moldura moderna (`skill_upbar_*`, `skill_botbar_*`, `TitleIcon` = `sys_base_*`) substitui `titlebar_*`/`btnbar_*` na **skin base** (SPEC-0018): todas as janelas a recebem, nos dois modos. Decisão base-wide; o responsável pode restringi-la à janela de skills | Peças só no `SkillWindowSkin`: duas molduras no mesmo jogo e a `UiWindow` teria de trocar peças por janela; manter as antigas: o responsável as rejeitou na revisão visual |
| D36 | **Emenda.** Personagem com câmera ortográfica (`orthographicSize = (AreaHeight / 2) / 70`), área 56 × 96, 1 pixel do sprite = 1 pixel da interface | Manter a perspectiva (FOV 15) e só aumentar a área: o fator de 0,25 px de textura por px de sprite continua e o tamanho depende da distância |
| D37 | **Emenda.** `SkillIconCache` usa o primeiro quadro da animação quando o registro não tem `Still` (5 de 1293: skills 1, 2, 2048, 2050, 2054) | Mudar o importador para gravar `Still` em ACT de várias camadas (`RoCatalogEntryConverter`, `RoCatalogIndexWriter.SpriteOf`): mais pesado, reimporta o catálogo de sprites (SPEC-0008) e muda o contrato do catálogo por 5 registros |
| D38 | **Emenda.** `Alt+S` abre o menu Services no editor do Unity (aceleradora da barra de menu do Windows, tratada antes do Input System, sem como consumir); só no editor, em build funciona. Ignorado por decisão do responsável (2026-12-11); FR-1 e D6 não mudam; fica no `BACKLOG.md` | Trocar a tecla ou exigir a Game View focada: muda FR-1 e D6, fora do pedido |
| D39 | **Emenda.** Fontes: nome e nível da grade com 10-11 px, da lista com 11-12 px; nível sem negrito, cinza `rgb(85, 85, 85)`, só o escolhido menor que o aprendido em rosa. Família: a do projeto; a de referência é de pixel (Gulim/Tahoma) e a escolha fica com o responsável (P8) | Importar uma fonte nova agora: dependência e licença fora do pedido |
| D40 | **Emenda.** As capturas 1:1 do responsável (escala 1 do painel) são a referência de todas as medidas do §4.5 e do §4.9; as medidas da captura 2K e o fator 1,33 saem | Manter as medidas antigas: a janela ficou cerca de 30% menor que a de referência |

**Pendentes do responsável:**

| # | Pergunta | Proposta |
|---|---|---|
| P7 | Janelas de descrição e de conjuração (capturas 17 e 18): medidas, fonte, cores, posição do relógio | conferir no jogo e ajustar só `SkillWindow.uss` |
| P8 | Família da fonte: a de referência é de pixel (Gulim/Tahoma); a janela usa a do projeto | manter a do projeto e comparar no jogo; trocar só por pedido do responsável |
| P6 | O que as capturas não fixam (aceito: conferir no jogo; emenda: as medidas agora vêm das capturas 1:1 e o responsável confirma): tamanho e cor das fontes, cores e transparência dos fundos azul e vermelho, aparência das abas desenhadas, ângulo e enquadramento do personagem, medidas da lista (fator 1,33 estimado; rodapé de cerca de 19 na lista contra 25 na grade) e o `btn_out_*` como estado normal dos botões (não estava nas folhas) | conferir no jogo contra as capturas e ajustar só `SkillWindow.uss` e as medidas |

## 9. Riscos

| Risco | Mitigação |
|---|---|
| A SPEC-0018 ainda não está implementada; nomes reais podem diferir do plano | As tarefas desta spec começam depois das dela; diferença de assinatura é anotada aqui antes |
| Regras do servidor que o cliente não conhece (nível de job, `skillup_limit`, skills de quest, pré-requisitos por job) | O Aplicar para sem resposta e mantém o resto (D26); a listagem mostra as divergências de pré-requisito |
| Colisão de slots em Super Novice, Gunslinger, Ninja, Taekwon ou pares 2ª + `_H` | Teste `NeedsData` dos 39 jobs; regra de colisão do §4.3 |
| Ícone cinza sem material de UI no Unity 6.7 | Conferir no início da tarefa; a cópia em cinza exige textura legível dos ícones (SPEC-0008) |
| Mesmo `CharacterId` em dois servidores divide o nível escolhido | A sessão não guarda o servidor; aceito |
| `Alt+S` e o `S` da barra 2 da SPEC-0020 | A 0020 já exclui `Alt`; o teste de `S` sozinho fica aqui |
| Catálogo não reimportado | Sem slots, setas nem pré-requisitos, sem erro; os testes `NeedsData` acusam |
| A cópia do personagem precisa de `UnitSystem.StepOne`/`Unregister` públicos (SPEC-0009) e do carregador do presenter (SPEC-0010) | Aceito pelo responsável como pré-requisito de tarefa (§4.8, §7); só visibilidade |
| Luz do mapa sobre a cópia (material `sprite_unit` iluminado em tempo real) ou cópia sem luz fora do mapa | Conferir no início da tarefa; se a cor diferir do personagem do mapa, a câmera da cópia ganha luz própria na camada `UiPortrait` |
| Peças e ícones fora do atlas dinâmico (um draw call por textura) | Medir na Frame Debugger (§6); fallback: `SpriteAtlas` v2 (PLAN-0018 D9) |
| Câmera extra no URP custa um passe por frame com a janela aberta | Textura pequena (cerca de 56 × 96 × escala); se pesar no profiler, desenhar só quando a cópia recompõe |
| Fonte de referência é de pixel (Gulim/Tahoma) e a do projeto não: o texto fica com outra largura e traço mesmo com o tamanho certo (emenda) | P8, D39; o responsável decide a família depois da conferência |
| Os tamanhos de fonte são estimativas e as medidas vêm de pixels das capturas (emenda, T6.3) | Conferência visual do responsável contra as capturas; ajuste só em `SkillWindow.uss` (P6, D40) |
| Moldura moderna na base muda todas as janelas (emenda) | D35 registra a decisão base-wide; testes de `UiWindow` e da skin; o responsável pode restringir |
| Animação do ícone mantém um handle por skill só-animação até o `Dispose` (emenda) | São 5 registros; liberado no `Dispose` e coberto por teste |

## 10. Rastreabilidade

| FR | Seções |
|---|---|
| FR-1 | 1, 2, 3, 4.1, 4.3, 4.5, 4.6, 4.7, 6, 7, 8 (D3, D10-D12, D15-D19, D35, D37-D40), 9 |
| FR-2 | 1 (H1, H2), 4.2, 4.5, 5, 6, 7 |
| FR-3 | 1 (H3-H6), 4.1, 4.2, 4.4, 4.5, 4.6, 4.7, 6, 8 (D7, D8, D25, D26) |
| FR-4 | 1, 4.1, 4.3, 4.5, 4.7, 5, 6, 7, 8 (D1, D13, D14, D26) |
| FR-5 | 4.3, 4.5, 5, 6, 8 (D24) |
| FR-6 | 1 (H8), 4.1, 4.4, 4.5, 4.7, 6, 7, 8 (D9, D17) |
| FR-7 | 4.4, 4.5, 6 |
| FR-8 | 1, 2, 3, 4.4, 4.5, 4.6, 4.8, 5, 6, 7, 8 (D20-D22, D36, D40), 9 |
| FR-9 | 1 (H9), 2, 3, 4.1, 4.3, 4.4, 4.5, 4.6, 4.7, 4.9, 6, 7, 8 (D10, D23, D27-D29, D35, D39, D40), 9 |
| FR-10 | 1, 3, 4.1, 4.10, 6, 7, 8 (D31-D33) |

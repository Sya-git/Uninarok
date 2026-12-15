# PLAN-0043: Cenas de entrada

| Implements | [spec.md](spec.md) | Status | Implementing | Audience | Architects, senior devs, AI |
|---|---|---|---|---|---|

## 1. Constraints and assumptions

- Unity 6000.7.0b7. Guarda de dev única: `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. Nada de rede novo, nenhuma tela nova, nenhum asset de tela novo (SPEC-0043 §3).
- Estado atual da `Bootstrap.unity` (lido do arquivo): 7 GameObjects raiz (`Global Volume`, `Front`, `UI Root`, `RoCameraRig` (instância do prefab `33ff29ed…`), `Bootstrap`, `Restart Prompt`, `Skill Labels`) e todas as referências entre eles são internas à cena. Os assets de tela (UXML, USS, `FrontSkin`, `UiSkin` e demais) são referenciados por campos serializados dos componentes, não copiados.
- **Só um componente da cena é de dev: `DevAutoLogin`**, no GameObject `Bootstrap` (campos: `serverIndex 0`, `characterSlot 3`, `maxLoginAttempts 1`, `characterName DevHero`, `hairColor/hairStyle 1`, `sex 1`; sem credenciais). Todo o resto é de release: `NetworkClient`, `WorldBootstrap`, `OwnInput`, `CellCursor`, `MouseCursor`, `FrontController`, `UiRoot`, `UIDocument`s, `UiWorldBinder`, `SkillWindowBinder`, `HotbarBinder`, `TargetBinder`, `NpcDialogBinder`, `InventoryBinder`, `ChatBinder`, `RestartPromptView`, `SkillLabelsView`, `RoCamera`, `RoCameraInput`.
- Som, efeitos, sprites, unidades e `MapSceneLoader` **não são objetos de cena**: nascem em código (`SoundSystem` em `BeforeSceneLoad`, `WorldSoundBinding` em `AfterSceneLoad`, drivers `DontDestroyOnLoad`; `MapSceneLoader` é objeto do `WorldBootstrap`). Logo FR-5 se cumpre ao ter os mesmos 18 componentes acima nas duas cenas.
- **Achado que obriga a mudança de código:** as ferramentas de dev (`DevCommandLine`, HUDs, janelas, comandos `@`/`#`) **não estão na cena**: `WorldDevTools.Boot` (`Scripts/World/Dev/WorldDebugView.cs`, `AfterSceneLoad`) as anexa a qualquer `WorldBootstrap` achado. No editor, a `Login.unity` também as receberia, contra FR-2/FR-6. Precisa de um portão (§4.2).
- Os comandos `/` de jogo (`/sit`, `/doridori`, `/bangbang`…) já são de release (`Scripts/World/Chat/GameCommands.cs`, sem guarda; registrados por `OwnChat`). A linha do BACKLOG que diz o contrário está desatualizada. Nada a fazer neles.
- `WorldSoundBinding.cs` atual não usa mais `SpatialInForce` (o CS1061 do BACKLOG parece resolvido); isso é conferido por teste de compilação sem dev (§6), não presumido.
- Dependências: [PLAN-0001](../0001-networking-core/plan.md) (DevAutoLogin), [PLAN-0010](../0010-world-session/plan.md) (mapa aditivo), [PLAN-0023](../0023-game-entry/plan.md) (`FrontController`).

## 2. Architecture

Uma só definição do que as duas cenas têm em comum: o prefab `Entry`. Cada cena é uma instância dele; a `Bootstrap` ganha só o objeto de dev.

```mermaid
flowchart TD
    subgraph Prefab["Assets/Prefabs/Entry/Entry.prefab (release)"]
        E[Entry: NetworkClient, WorldBootstrap, OwnInput, CellCursor, MouseCursor]
        E --> F[Front: FrontController]
        E --> U[UI Root: UiRoot, UIDocument, 7 binders]
        E --> R[Restart Prompt]
        E --> S[Skill Labels]
        E --> C[RoCameraRig: prefab aninhado]
        E --> V[Global Volume]
    end
    L["Login.unity (release)<br/>só Entry"] --> Prefab
    B["Bootstrap.unity (dev)<br/>Entry + Dev Auto Login"] --> Prefab
    B --> D["Dev Auto Login (DevAutoLogin)<br/>#if dev"]
    D -. marca a cena como de dev .-> W[WorldDevTools.Boot]
    W -->|anexa só se há DevAutoLogin| T[DevCommandLine, HUDs, janelas, comandos @ e #]
    BS[Build Profiles] -->|release: Login| L
    BS -->|dev: Bootstrap, Login| B
```

Fluxo (FR-8..FR-11): igual nas duas cenas, porque o `Entry` é o mesmo. Login → `FrontController` mostra as telas pelo estado do `NetworkFlow` → `WorldBootstrap` carrega a cena do mapa por Addressables em modo aditivo, por cima da cena de entrada, que continua viva (`MapSceneLoader`, SPEC-0010). Queda de conexão: o `WorldBootstrap` desmonta a sessão e o `FrontController` volta ao login na mesma cena (SPEC-0023 FR-18). Na `Bootstrap`, o `DevAutoLogin` conduz o fluxo; sem credenciais o `DevAutoLoginDriver` não conduz e o `FrontController` mostra as telas (FR-9). Satisfaz FR-1, FR-2, FR-4, FR-5, FR-8, FR-9, FR-10, FR-11.

## 3. Assemblies and file layout

Caminhos relativos a `Uninarok-client/Assets/`.

| Caminho | Mudança |
|---|---|
| `Prefabs/Entry/Entry.prefab` | novo: o conteúdo comum das duas cenas |
| `Scenes/Login.unity` | nova: instância de `Entry`, nada mais |
| `Scenes/Bootstrap.unity` | passa a ter `Entry` + GameObject `Dev Auto Login` (raiz, com `DevAutoLogin`) |
| `Settings/Build Profiles/Windows Release.asset`, `Windows Dev.asset` | novos (Build Profiles do Unity 6): ver §4.4 |
| `ProjectSettings/EditorBuildSettings.asset` | lista global: só `Assets/Scenes/Login.unity` (primeira) |
| `Scripts/World/Dev/WorldDebugView.cs` (`WorldDevTools.Boot`) | portão: só anexa com `DevAutoLogin` na cena |
| `Tests/EditMode/Front/EntryScenesTests.cs`, `Tests/EditMode/Front/ReleaseScriptsTests.cs` | novos (asmdef `Uninarok.Front.Tests`) |
| `Tests/PlayMode/Front/EntrySceneFlowPlayTests.cs` | novo (asmdef `Uninarok.Front.PlayTests`) |
| `Tests/EditMode/Networking/DevAutoLoginTests.cs` | `BootstrapScene_ContainsTheDevTools_ButNoCredentials` atualizado (o `NetworkClient` passa a estar no prefab) |
| `docs/editor-tools.md`, `docs/devtools-commands.md`, `docs/specs/BACKLOG.md` | ver §4.6 |

Nenhum asmdef novo.

## 4. Component contracts

### 4.1 Prefab `Entry` (FR-4, FR-5, FR-6, FR-7)

Raiz do prefab: o GameObject hoje chamado `Bootstrap`, renomeado `Entry`, com `NetworkClient`, `WorldBootstrap`, `OwnInput`, `CellCursor`, `MouseCursor` (sem `DevAutoLogin`) e posição zerada. Isso mantém o `NetworkClient` na raiz, onde o `DontDestroyOnLoad(gameObject)` dele funciona (em filho ele só avisa e não faz nada). Filhos (reparentados com `worldPositionStays = false`): `Front`, `UI Root`, `Restart Prompt`, `Skill Labels`, `Global Volume` e a instância do prefab `RoCameraRig` (prefab aninhado, com os mesmos overrides). Todas as referências entre componentes ficam internas ao prefab, então sobrevivem à conversão. Nenhuma credencial, nenhum tipo de dev.

Efeito colateral aceito: o `DontDestroyOnLoad` passa a levar a árvore inteira (antes, só o GameObject `Bootstrap`). A cena de entrada nunca é descarregada (FR-10), então nada muda de comportamento; o teste PlayMode do fluxo (§6) cobre isso.

### 4.2 Portão das ferramentas de dev (FR-1, FR-2, FR-6)

```csharp
// Scripts/World/Dev/WorldDebugView.cs, WorldDevTools (já dentro de #if via asmdef Uninarok.World.Dev)
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
static void Boot()
{
    if (Object.FindAnyObjectByType<DevAutoLogin>() == null) return;   // cena de release: nenhuma ferramenta de dev
    var world = Object.FindAnyObjectByType<WorldBootstrap>();
    if (world != null) Attach(world);
}
```

A presença de `DevAutoLogin` é o marcador de "cena de dev" (o `Uninarok.World.Dev` já referencia `Uninarok.Networking`). `Attach(WorldBootstrap)` continua `internal` e igual: os testes existentes que o chamam não mudam. `NetworkProbe.Boot` já só age com `-uninarok-probe` na linha de comando (dev, por guarda); fica como está. Resultado: na `Login.unity`, mesmo no editor, não há `DevCommandLine`, HUDs, janelas nem comandos `@`/`#`; os `/` de jogo funcionam porque vêm do `OwnChat`.

### 4.3 Cenas e criação segura (FR-1, FR-2, FR-4, FR-7)

Regra: nunca editar `.unity` como texto com o Unity aberto. A migração é feita **uma vez**, por `script-execute` (Unity-MCP) com a API de editor, **cada passo em chamada separada** e com o salvamento em chamada própria. O script não é commitado nem vira menu (uso único; as cenas e o prefab commitados são o resultado).

1. Abrir `Bootstrap.unity` (`EditorSceneManager.OpenScene`, Single). Ler os campos do `DevAutoLogin` em um `SerializedObject` e guardar os valores.
2. Reparentar `Front`, `UI Root`, `Restart Prompt`, `Skill Labels`, `Global Volume` e `RoCameraRig` sob o GameObject `Bootstrap`; zerar o `Transform` dele; renomeá-lo `Entry`.
3. Criar o GameObject raiz `Dev Auto Login`, adicionar `DevAutoLogin`, copiar os valores com `EditorUtility.CopySerialized`; remover o `DevAutoLogin` do `Entry`.
4. `PrefabUtility.SaveAsPrefabAssetAndConnect(entry, "Assets/Prefabs/Entry/Entry.prefab", InteractionMode.AutomatedAction)`.
5. (chamada separada) `EditorSceneManager.SaveScene`.
6. (chamada separada) `AssetDatabase.CopyAsset("Assets/Scenes/Bootstrap.unity", "Assets/Scenes/Login.unity")`: copia também as configurações de cena (render, iluminação). Abrir `Login`, destruir `Dev Auto Login`, salvar em chamada separada.
7. Verificar relendo por `SerializedObject`: nenhuma referência nula nos campos de `FrontController`, `UiRoot`, binders e `OwnInput`; `Login` sem `DevAutoLogin`.

Cada cena fica com GUID próprio; o prefab, um só. Satisfaz FR-1, FR-2, FR-4, FR-7.

### 4.4 Build Settings e perfis de build (FR-3)

- `EditorBuildSettings.scenes` global = `[Login]` (primeira, habilitada). É o padrão seguro: qualquer build sem perfil de dev é de release.
- Perfil `Windows Release`: usa a lista global; `Windows Dev`: `Development Build` ligado e lista de cenas própria (sobrepõe a global) `[Bootstrap, Login]`. Usa o recurso nativo do Unity 6 (regra "ecossistema primeiro").
- A tarefa de perfis tenta criar `Windows Release` e `Windows Dev` por script, pela API de `BuildProfile` do 6000.7 (`UnityEditor.Build.Profile`). Se a API de criação não for pública, **não se cria perfil nem handler de build para dev** (sem `RegisterBuildPlayerHandler`, sem passo manual na janela Build Profiles): a lista global fica só com a `Login`, e a `Bootstrap` roda apenas no editor, onde o dono testa o dev. Nesse caso `DevProfile_ListsBootstrapFirst` não existe e a parte de dev de FR-3 é conferida à mão no editor (abrir a `Bootstrap`).
- Jogar no editor não depende da lista de build (as cenas de mapa vêm de Addressables).

### 4.5 Garantia de que o release não carrega dev (FR-6)

- `DevAutoLogin` só existe em `Bootstrap`, que não está na lista de release; a `Login` não referencia nenhum tipo sob a guarda. Os asmdefs `Uninarok.World.Dev` e demais de dev já têm `defineConstraints: UNITY_EDITOR || DEVELOPMENT_BUILD`.
- Verificação automática, sem gerar build: compilar os scripts de player sem `DEVELOPMENT_BUILD` e conferir que (a) compila sem erro (cobre o CS1061 do BACKLOG) e (b) todo script de `Login.unity` e do `Entry.prefab` existe no resultado (§6). Isso pega "script ausente" no release, que o editor não mostra porque lá o define de dev existe.

### 4.6 Documentação (FR-12)

- `docs/editor-tools.md`: nova seção "Cenas de entrada e builds": qual cena abrir (`Login` = como o jogador vê; `Bootstrap` = desenvolvimento, com auto-login e ferramentas), quais cenas cada perfil de build lista, e o passo manual do perfil de dev se o §4.4 pedir. Nenhum menu novo.
- `docs/devtools-commands.md`: nota no topo: as ferramentas de dev (`@`, `#`, teclas de debug, HUDs) só existem ao abrir a `Bootstrap`; a `Login` não as tem. Nenhum comando novo.
- `docs/specs/BACKLOG.md`: tirar o item `DevAutoLogin` em cena de release e o CS1061 de `WorldSoundBinding` (resolvidos, no que toca às cenas de entrada); corrigir a linha dos comandos `/sit`, `/doridori`, `/bangbang` (já são de release). Os itens dos comandos `/` de dev (`/drop`, `/fx`…) ficam: outra decisão.

## 5. Threading and lifecycle

Tudo na thread principal (Unity API). Ordem de inicialização inalterada: `UiRoot` (-90) → `WorldBootstrap` (10) → `FrontController` (20). O `WorldDevTools.Boot` roda em `AfterSceneLoad`, depois dos `Awake` e antes dos `Start`, então o `DevAutoLogin` da cena já existe quando ele consulta. A cena de entrada nunca é descarregada; o mapa entra e sai de forma aditiva. Sem mudança de ciclo de vida de rede (SPEC-0023 FR-18 continua dono da volta ao login).

## 6. Test plan

Nenhum teste precisa de servidor, de fixture ou dos dados do GRF, exceto onde marcado.

**EditMode** (`Uninarok.Front.Tests`, `EntryScenesTests`) — leem as cenas e o prefab sem executá-los:
- `LoginScene_HasNoDevReference`: o texto de `Login.unity` e de `Entry.prefab` não contém `DevAutoLogin`, `Uninarok.Networking.Dev` nem `Uninarok.World.Dev`; os GUIDs de script não pertencem a assembly com `defineConstraints` de dev (FR-2, FR-6).
- `Scenes_HaveNoCredentials`: nenhum `password`, `credential`, `dev-login` nem campo `user*:` em `Login`, `Bootstrap` e `Entry.prefab` (FR-7; absorve a parte de credenciais do teste atual).
- `Scenes_UseTheSameEntryPrefab`: as duas cenas têm uma instância do mesmo prefab `Entry`; a `Login` não tem outro GameObject raiz; a `Bootstrap` tem só `Dev Auto Login` além do `Entry` (FR-4, FR-5).
- `Scenes_ReferenceTheSameAssets`: `AssetDatabase.GetDependencies(path, false)` de `Login` = o de `Bootstrap` menos o script `DevAutoLogin`; nenhuma cópia de UXML/USS/skin sob `Assets/Scenes` ou `Assets/Prefabs/Entry` (FR-4).
- `EntryPrefab_HasNoMissingScripts_AndNoNullWiring`: `GameObjectUtility.GetMonoBehavioursWithMissingScriptCount` = 0 em toda a árvore, e os campos de objeto de `FrontController`, `UiRoot`, binders, `WorldBootstrap` e `OwnInput` estão preenchidos (FR-5).
- `BuildSettings_ListOnlyLogin_FirstAndEnabled` (FR-3) e `DevProfile_ListsBootstrapFirst` (lê o asset do perfil; só existe se os perfis puderem ser criados por script, §4.4; senão é removido e vira verificação manual no editor).
- `BootstrapScene_ContainsTheDevTools_ButNoCredentials` (existente, atualizado): `Bootstrap.unity` contém `DevAutoLogin` e nenhuma credencial.
- `ReleaseScriptsTests` (`[Category("Slow")]`, `PlayerBuildInterface.CompilePlayerScripts` com `ScriptCompilationOptions.None`, alvo Standalone Windows64, pasta temporária do projeto): `PlayerScripts_CompileWithoutDevDefine` e `LoginAndEntry_ScriptsExistInReleaseCompile` (cada `MonoScript` das dependências de `Login.unity` e `Entry.prefab` tem seu tipo no `typeDB` do resultado). Lento (dezenas de segundos): roda na tarefa de verificação e não em toda execução.
- `WorldDevToolsGateTests` (`Uninarok.World.Tests`): sem `DevAutoLogin` o `Boot` não anexa `DevCommandLine`; com ele, anexa. Exige expor o corpo do `Boot` a um método `internal static bool ShouldAttach()` (a ser definido na tarefa; sem mudar o contrato do `Attach`).

**PlayMode** (`Uninarok.Front.PlayTests`, `EntrySceneFlowPlayTests`, com `FakeNetworkClient` de `Tests/PlayMode/Front`):
- `Flow_FromEntryPrefab_LoginToMap`: instancia o `Entry` inativo, liga fluxo e `FakeNetworkClient` pelas costuras que já existem (`FrontController.Connect`, `WorldBootstrap.Connect`), ativa, conduz login → servidor → personagem → mapa pronto; confere a sequência de telas e o fim em `FrontScreen.None` (FR-8, FR-10 no que a rede simulada alcança).
- `Flow_FromEntryPrefabPlusDevAutoLogin_ReachesTheSameState` (FR-9): mesmo fluxo, com `DevAutoLogin`-driver e credenciais injetadas pelo `DevCredentialsSource`; o estado final é o mesmo do teste acima.
- `Disconnect_FromEntryPrefab_ReturnsToLogin_WithoutSessionLeftovers` (FR-11): derruba a conexão simulada no meio do jogo; confere aviso, depois a tela de login, sem janelas, sem unidades da sessão anterior e sem novo auto-login.
- `LoginScene_OpensWithoutErrors_ShowsLogin` e `BootstrapScene_OpensWithoutErrors` (`EditorSceneManager.LoadSceneAsyncInPlayMode`, Single): sem `LogError`/exceção (`LogAssert`); na `Login`, `FrontController.Current == Login` e nenhum `DevCommandLine`/`DevAutoLogin` na cena; na `Bootstrap`, `DevCommandLine` presente e, sem credenciais (`Assume` que `DevCredentialsSource.Load` devolve nada), `Current == Login` (FR-1, FR-2, FR-6, FR-9).

**Manual, com Hercules local (dono)**: FR-8 em build de release, FR-9 pelas duas formas, FR-10 (warp), FR-11 fechando o servidor, FR-3: build de release abre no login; o lado de dev é testado no editor (a `Bootstrap` abre no editor), sem build de dev, se os perfis não puderem ser criados por script (§4.4). Não há tarefa de fixture/replay.

**Test-first:** o portão `WorldDevTools` (teste do gate antes do código) e os testes de `EntryScenesTests` (nascem vermelhos, ficam verdes quando o prefab e as cenas existirem).

## 7. Migration and compatibility

- A `Bootstrap` muda de estrutura, não de comportamento: mesmas telas, mesmo auto-login, mesmos valores de campos. Quem abre a `Bootstrap` no editor não nota diferença, a menos que olhe a hierarquia (um `Entry` com filhos).
- O build do editor deixa de listar a `Bootstrap` por padrão; builds de desenvolvimento passam a vir do perfil `Windows Dev`, se a API permitir criá-lo (§4.4); senão não há build de dev e o dev é testado no editor.
- Quem tinha scripts ou testes que procuram objetos por nome (`Bootstrap`, `Front`, `UI Root`) na cena: só `DevAutoLoginTests` e `RoMapSceneAddressablesTests` (abre a `Bootstrap` como cena-base, continua válido) leem a cena; o primeiro é atualizado.
- Futuras mudanças de fiação (campo novo em binder, objeto novo de cena) são feitas no prefab `Entry` e valem para as duas cenas.

## 8. Decisions

| # | Decisão | Rejeitadas e por quê |
|---|---|---|
| D1 | **Prefab `Entry` compartilhado**, uma instância em cada cena. Uma só fonte do conteúdo comum; os testes de paridade viram quase triviais. | **Duplicar a cena** (copiar `Bootstrap` e tirar o dev): é rápido, mas toda nova fiação precisa ser feita duas vezes e as cenas divergem sem aviso; o teste de paridade só detectaria depois. **Cena aditiva `Common`**: `Login` aberta sozinha não mostraria o login (contraria FR-2) e traria ordem de carga entre cenas. **Pré-processador de build que remove `DevAutoLogin` da `Bootstrap` de release** (ideia do BACKLOG): continua uma cena com cara de dev como entrada do release e depende de um passo de build para ser segura. |
| D2 | O GameObject `Bootstrap` vira a raiz do prefab (`Entry`) e os outros viram filhos. | **Vários prefabs, um por objeto**: as referências entre eles (`Front.Client`, binders → `World`, `Input`) deixam de caber em assets e voltam a ser fiação por cena, duplicada. **Raiz nova vazia**: o `NetworkClient` ficaria em filho e o `DontDestroyOnLoad(gameObject)` dele deixaria de funcionar (só avisa). |
| D3 | Marcador de "cena de dev" = presença de `DevAutoLogin`; portão em `WorldDevTools.Boot`. Sem componente novo. | **Componente marcador novo** (`DevScene`): mais um tipo e um objeto só para dizer o que o `DevAutoLogin` já diz. **Testar o nome ou o caminho da cena**: frágil. **Outro `#define`**: a spec fixa a guarda única. **Mover as ferramentas de dev para a cena** (objetos serializados): o BACKLOG mostra que objetos de dev em cena quebram o release e o plano de `WorldDevTools` os criou justamente para não estarem em cena. |
| D4 | **Build Profiles do Unity 6** (release: lista global só com `Login`; dev: lista própria `Bootstrap` + `Login`, development build). | **Handler `RegisterBuildPlayerHandler`** (custom): código próprio onde o Unity já oferece o recurso (regra "ecossistema primeiro"); descartado, também como plano B. **`Bootstrap` e `Login` na lista global**: o release levaria a `Bootstrap` junto, contra FR-3. **Script de build próprio**: mesmo motivo do handler. |
| D5 | `Login.unity` nasce por `AssetDatabase.CopyAsset` da `Bootstrap` já convertida, depois de removido o objeto de dev. Preserva as configurações de cena. | **`NewScene` vazia e instanciar o prefab**: perde render/iluminação da cena, que teria de ser reaplicada. **Gerar o YAML à mão**: proibido com o Unity aberto. |
| D6 | Migração por `script-execute` de uso único, não commitada, sem menu. | **Menu `Tools/...` permanente**: ferramenta que só roda uma vez; exigiria linha em `editor-tools.md` e manutenção. |
| D8 | **Decisão do dono: sem API pública de criação de `BuildProfile` no 6000.7, não há perfil nem handler de dev.** Tenta-se criar `Windows Release`/`Windows Dev` por script; se não der, a lista global fica só com a `Login`, a `Bootstrap` roda só no editor e o teste de FR-3 sobre dev é manual no editor. | **Perfil de dev manual na janela Build Profiles**: passo humano a manter. **`RegisterBuildPlayerHandler` como plano B**: código próprio só para um build que o dono não usa. |
| D9 | **T3.2: caminho (a), API pública.** `BuildProfile.CreateBuildProfile(GUID, nome, null)` (estático e público no 6000.7; o GUID da plataforma vem de `GetInstalledPlatformModules()`, "Windows") criou os dois assets em `Assets/Settings/Build Profiles/`; `overrideGlobalScenes` e `scenes` são públicos. Não há propriedade pública para `Development Build`: ligado com `SerializedObject` no asset (`m_PlatformBuildProfile.m_Development`), sem chamar API interna. Sem handler de build. | **Ativar o perfil e usar `EditorUserBuildSettings.development`**: mexe no perfil ativo do projeto. |
| D7 | Verificação do release por `CompilePlayerScripts` sem `DEVELOPMENT_BUILD` + conferência dos tipos usados pelas cenas. | **Gerar um build de release completo no teste**: o Addressables ainda falha em `se_frog02.wav` (BACKLOG), fora do escopo, e seria minutos por execução. **Só ler o YAML**: não pega tipo que existe no editor e não no release. |

## 9. Risks

- **API de `BuildProfile` no 6000.7.0b7** pode não permitir criar o perfil por script. Decisão do dono (D8, §4.4): nesse caso não há perfil nem handler de dev; só a `Login` fica na lista global e o dev é testado no editor.
- **`DontDestroyOnLoad` na árvore inteira** (D2): UI, câmera e demais passam à cena de DDOL. Esperado sem efeito, pois a cena de entrada não é descarregada; coberto pelo teste de fluxo. Se algo depender de `scene.GetRootGameObjects()` da cena de entrada, aparece nos testes.
- **Conversão do prefab com referências aninhadas** (`UiWorldBinder.CameraInput` aponta para componente do prefab aninhado `RoCameraRig`): conferida no passo 7 do §4.3 e por `EntryPrefab_HasNoMissingScripts_AndNoNullWiring`.
- **Falha de build de release por outro motivo** (Addressables em `se_frog02.wav`, BACKLOG/SPEC-0015): impede o critério de sucesso "build de release vai ao mapa" até ser resolvida; não é desta spec. O dono precisa decidir quando corrigir.
- **Comandos `/` de dev** (`/drop`, `/fx`, `/playsound`, `/music`, `/skills`, `/uisample`, em `DevCommandLine`) deixam de existir na `Login` por serem de dev. Está de acordo com o BACKLOG ("`/` é release; dev usa `@`/`#`"), mas só os de jogo estão garantidos; os demais seguem decisão pendente.
- `ReleaseScriptsTests` é lento e depende de o editor poder compilar o player; rodar só na tarefa de verificação.

## 10. Traceability

| FR | Plan sections |
|---|---|
| FR-1 | 1, 2, 4.2, 4.3, 6 (`BootstrapScene_*`), 8 (D3, D5) |
| FR-2 | 1, 2, 4.2, 4.3, 6 (`LoginScene_HasNoDevReference`, `WorldDevToolsGateTests`, `LoginScene_OpensWithoutErrors_ShowsLogin`), 8 (D3) |
| FR-3 | 4.4, 6 (`BuildSettings_*`, `DevProfile_*`), 8 (D4), 9 |
| FR-4 | 2, 3, 4.1, 4.3, 6 (`Scenes_UseTheSameEntryPrefab`, `Scenes_ReferenceTheSameAssets`), 8 (D1) |
| FR-5 | 1, 4.1, 6 (`Scenes_UseTheSameEntryPrefab`, `EntryPrefab_HasNoMissingScripts_AndNoNullWiring`) |
| FR-6 | 1, 4.2, 4.5, 6 (`LoginScene_HasNoDevReference`, `ReleaseScriptsTests`), 8 (D3, D7) |
| FR-7 | 4.1, 4.3, 6 (`Scenes_HaveNoCredentials`) |
| FR-8 | 2, 6 (`Flow_FromEntryPrefab_LoginToMap`, manual) |
| FR-9 | 2, 6 (`Flow_FromEntryPrefabPlusDevAutoLogin_*`, `BootstrapScene_OpensWithoutErrors`, manual) |
| FR-10 | 2, 5, 6 (`Flow_FromEntryPrefab_LoginToMap`, manual) |
| FR-11 | 2, 5, 6 (`Disconnect_FromEntryPrefab_*`, manual) |
| FR-12 | 4.6 |

# TASKS-0043: Cenas de entrada

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing |

**How to use this file**
- Ordem: testes primeiro (test-first, com `[Ignore("pending Tn.m")]` até a tarefa que os liga), depois portão de dev, migração das cenas, perfis de build, documentação e verificação.
- Migração das cenas (T2.1, T2.2): só por `script-execute` do Unity-MCP, cada passo do plano §4.3 em chamada separada, salvamento em chamada própria. Nunca editar `.unity` como texto com o Unity aberto. O script não é commitado.
- Fora de TODO commit (mudanças locais do dono): `Assets/AddressableAssetsData/AddressableAssetSettings.asset`, `Assets/Editor/RoImport/Ledger/placeholder.json`, e `characterSlot: 3` do `DevAutoLogin`. Na T2.1 o `Dev Auto Login` é commitado com `characterSlot: 0` (valor do HEAD); depois do commit, restaurar `characterSlot = 3` na `Bootstrap` por script e salvar a cena, sem commitar. Os `BACKLOG.md` e a pasta desta spec entram no commit da T1.1 (spec, plan e tasks com Status `Implementing`).
- Tarefas do dono não são tarefas: ver `## Acceptance by the owner (not tasks)` no fim.

---

## Phase 1: Testes e portão de dev (test-first)

- [x] **T1.1** [core] Expor `internal static bool ShouldAttach()` em `WorldDevTools` (corpo ainda sem o portão, sem mudar `Attach`) e criar `WorldDevToolsGateTests` no assembly de teste `Uninarok.World.Tests`, com os dois casos (sem `DevAutoLogin` não anexa `DevCommandLine`; com ele anexa), marcados `[Ignore("pending T1.2")]`. (FR-2, FR-6)
  *Done when:* o projeto compila; `WorldDevToolsGateTests` aparece como ignorado no Test Runner; `Attach` tem a mesma assinatura de antes.

- [x] **T1.2** [core] Fazer `ShouldAttach()` (e portanto `WorldDevTools.Boot`) só anexar as ferramentas quando há `DevAutoLogin` na cena, conforme plano §4.2; remover o `Ignore` de `WorldDevToolsGateTests`. (FR-1, FR-2, FR-6)
  *Done when:* `WorldDevToolsGateTests` passa; `DevAutoLoginTests` existentes continuam passando (a `Bootstrap` ainda tem `DevAutoLogin`).

- [x] **T1.3** [core] Criar `Tests/EditMode/Front/EntryScenesTests.cs` (asmdef `Uninarok.Front.Tests`) com os testes do plano §6: `LoginScene_HasNoDevReference`, `Scenes_HaveNoCredentials`, `Scenes_UseTheSameEntryPrefab`, `Scenes_ReferenceTheSameAssets`, `EntryPrefab_HasNoMissingScripts_AndNoNullWiring`, `BuildSettings_ListOnlyLogin_FirstAndEnabled`, `DevProfile_ListsBootstrapFirst` (este com `Assert.Ignore` se o perfil ainda não existe). Todos marcados `[Ignore("pending T2.1")]`, `[Ignore("pending T2.2")]` ou `[Ignore("pending T3.1")]`/`[Ignore("pending T3.2")]` conforme a tarefa que os liga. (FR-2, FR-3, FR-4, FR-5, FR-6, FR-7)
  *Done when:* o projeto compila; os testes aparecem como ignorados, com o motivo indicado; nenhum teste é removido do plano §6.

## Phase 2: Prefab `Entry` e cenas

- [x] **T2.1** [core] Migrar `Bootstrap.unity` para o prefab `Entry` por `script-execute` (plano §4.1 e §4.3, passos 1 a 4): renomear o GameObject `Bootstrap` para `Entry`, zerar a posição, reparentar `Front`, `UI Root`, `Restart Prompt`, `Skill Labels`, `Global Volume` e `RoCameraRig`, criar o GameObject raiz `Dev Auto Login` com `DevAutoLogin` (valores copiados por `EditorUtility.CopySerialized`), remover `DevAutoLogin` do `Entry`, salvar `Assets/Prefabs/Entry/Entry.prefab` com `SaveAsPrefabAssetAndConnect`. Cada passo em chamada separada. Depois, salvar a cena em chamada própria (passo 5). (FR-1, FR-4, FR-5, FR-7)
  *Done when:* `Assets/Prefabs/Entry/Entry.prefab` existe; `Bootstrap.unity` tem `Entry` e `Dev Auto Login` como raízes; por `SerializedObject`, os campos de `FrontController`, `UiRoot`, binders e `OwnInput` não são nulos; a cena não tem referência a credenciais.

- [x] **T2.2** [core] Criar `Assets/Scenes/Login.unity` por `script-execute` (plano §4.3, passo 6): `AssetDatabase.CopyAsset` de `Bootstrap.unity`, abrir a cópia, destruir `Dev Auto Login`, salvar em chamada própria. Resultado: a cena só tem a instância de `Entry`. (FR-2, FR-4, FR-7)
  *Done when:* `Login.unity` existe com GUID próprio; tem só a raiz `Entry` (instância do prefab) e nenhum `DevAutoLogin`; as configurações de cena (render, iluminação) são as da `Bootstrap`.

- [x] **T2.3** [quick] Remover o `Ignore` de `EntryScenesTests` ligados a T2.1 e T2.2 e rodar só esse grupo. (FR-4, FR-5, FR-7)
  *Done when:* `LoginScene_HasNoDevReference`, `Scenes_HaveNoCredentials`, `Scenes_UseTheSameEntryPrefab`, `Scenes_ReferenceTheSameAssets` e `EntryPrefab_HasNoMissingScripts_AndNoNullWiring` passam. Se algum falhar, a causa vai para o plano, não para um ajuste no teste.

- [x] **T2.4** [quick] Atualizar `Tests/EditMode/Networking/DevAutoLoginTests.cs`: `BootstrapScene_ContainsTheDevTools_ButNoCredentials` passa a procurar o `DevAutoLogin` na raiz `Dev Auto Login` e o `NetworkClient` dentro de `Entry`, sem credenciais. (FR-1, FR-7)
  *Done when:* o teste atualizado passa.

## Phase 3: Build Settings e perfis de build

- [x] **T3.1** [quick] Definir `ProjectSettings/EditorBuildSettings.asset` com a lista global só `Assets/Scenes/Login.unity`, habilitada e primeira; remover o `Ignore` de `BuildSettings_ListOnlyLogin_FirstAndEnabled`. (FR-3)
  *Done when:* o teste `BuildSettings_ListOnlyLogin_FirstAndEnabled` passa; a lista global tem uma cena.

- [x] **T3.2** [core] Criar os Build Profiles `Assets/Settings/Build Profiles/Windows Release.asset` (usa a lista global) e `Windows Dev.asset` (`Development Build` ligado, lista própria `[Bootstrap, Login]`, Bootstrap primeiro), pela API pública de `BuildProfile` do Unity 6; remover o `Ignore` de `DevProfile_ListsBootstrapFirst`. Se a API de criação não for pública, **não criar perfil nem handler de build**: remover `DevProfile_ListsBootstrapFirst`, manter a lista global só com a `Login` e registrar a decisão (plano §4.4 e D8). (FR-3)
  *Done when:* (a) API pública: os dois assets existem e `DevProfile_ListsBootstrapFirst` passa; ou (b) API não pública: nenhum perfil nem handler criado, o teste `DevProfile_ListsBootstrapFirst` removido, e a lista global continua só com a `Login`.

## Phase 4: Documentação

- [x] **T4.1** [quick] Criar em `docs/editor-tools.md` a seção "Cenas de entrada e builds": qual cena abrir (`Login` = como o jogador vê; `Bootstrap` = desenvolvimento, com auto-login e ferramentas), quais cenas cada perfil lista, e a regra de qual cena entra em cada build. Sem menu novo. (FR-12, FR-3)
  *Done when:* a seção existe e nomeia `Login` e `Bootstrap` com suas listas de cenas e, se a T3.2 criou os perfis, `Windows Release` e `Windows Dev`; sem perfis, diz que `Bootstrap` só roda no editor.

- [x] **T4.2** [quick] Adicionar nota no topo de `docs/devtools-commands.md`: `@`, `#`, teclas de debug e HUDs só existem ao abrir `Bootstrap`; `Login` não os tem; os `/` de jogo existem nas duas. Nenhum comando novo. (FR-2, FR-6)
  *Done when:* a nota está no topo do arquivo e cita as duas cenas.

- [x] **T4.3** [quick] Em `docs/specs/BACKLOG.md`, tirar o item do `DevAutoLogin` em cena de release e o CS1061 de `WorldSoundBinding` (resolvidos para as cenas de entrada); corrigir a linha de `/sit`, `/doridori`, `/bangbang` (são de release). Manter os `/` de dev (`/drop`, `/fx`…). (FR-6)
  *Done when:* o BACKLOG não tem mais esses dois itens e a linha dos `/` de jogo foi corrigida; os `/` de dev continuam listados.
  Nota: o item do CS1061 de `WorldSoundBinding` ficou no BACKLOG porque o teste `PlayerScripts_CompileWithoutDevDefine` ainda não existe; a T5.5 confirma se sai.

## Phase 5: Testes de fluxo e de release

- [x] **T5.1** [core] Criar `Tests/PlayMode/Front/EntrySceneFlowPlayTests.cs` (asmdef `Uninarok.Front.PlayTests`) com `Flow_FromEntryPrefab_LoginToMap`: instancia `Entry` inativo, liga o fluxo e o `FakeNetworkClient` pelas costuras existentes (`FrontController.Connect`, `WorldBootstrap.Connect`), ativa, conduz login → servidor → personagem → mapa, confere a sequência de telas e o fim em `FrontScreen.None`. (FR-8, FR-10)
  *Done when:* o teste passa sem servidor.

- [x] **T5.2** [core] Acrescentar a `EntrySceneFlowPlayTests`: `Flow_FromEntryPrefabPlusDevAutoLogin_ReachesTheSameState` (driver de auto-login com credenciais injetadas por `DevCredentialsSource`, mesmo estado final) e `Disconnect_FromEntryPrefab_ReturnsToLogin_WithoutSessionLeftovers` (queda simulada: aviso, depois login, sem janelas, unidades nem auto-login). (FR-9, FR-11)
  *Done when:* os dois testes passam sem servidor.

- [x] **T5.3** [core] Acrescentar a `EntrySceneFlowPlayTests`: `LoginScene_OpensWithoutErrors_ShowsLogin` e `BootstrapScene_OpensWithoutErrors` (`EditorSceneManager.LoadSceneAsyncInPlayMode`, Single), sem `LogError` nem exceção (`LogAssert`); na `Login`, `FrontController.Current == Login` e nenhum `DevCommandLine` nem `DevAutoLogin`; na `Bootstrap`, `DevCommandLine` presente e, sem credenciais, `Current == Login`. (FR-1, FR-2, FR-6, FR-9)
  *Done when:* os dois testes passam; cada cena abre sem erro.

- [x] **T5.4** [core] Criar `Tests/EditMode/Front/ReleaseScriptsTests.cs` com `[Category("Slow")]`: `PlayerScripts_CompileWithoutDevDefine` (`PlayerBuildInterface.CompilePlayerScripts`, `ScriptCompilationOptions.None`, Standalone Windows64, pasta temporária do projeto) e `LoginAndEntry_ScriptsExistInReleaseCompile` (cada `MonoScript` de `Login.unity` e `Entry.prefab` tem seu tipo no `typeDB` do resultado). (FR-6)
  *Done when:* o arquivo compila e os dois testes estão listados na categoria `Slow`.
  *Nota (ajuste na T5.5):* `AssetDatabase.GetDependencies` trazia o importador de `.inputactions` (script de editor do Input System); o teste agora só confere `MonoBehaviour`/`ScriptableObject` de assemblies de player, excluindo `Editor`/`EditorWindow`. A T5.5 reroda.

- [ ] **T5.5** [quick] Rodar o grupo `Slow` de `ReleaseScriptsTests` e os grupos `Uninarok.Front.Tests` e `Uninarok.Front.PlayTests` (só esses, não a suíte inteira). (FR-6, FR-8, FR-9, FR-10, FR-11)
  *Done when:* todos os testes desta spec passam, sem servidor; o build sem `DEVELOPMENT_BUILD` compila (cobre o CS1061 do BACKLOG).

---

## Acceptance by the owner (not tasks)

- Com Hercules local, build de release: digitar usuário e senha na `Login`, chegar ao mapa do personagem, andar e ver o mundo (FR-8).
- Com Hercules local, pelas duas cenas: auto-login de dev na `Bootstrap` e digitação à mão sem credenciais chegam ao mesmo mapa (FR-9).
- Warp para outro mapa funciona e a conexão continua, nas duas cenas (FR-10).
- Fechar o servidor no meio do jogo: aviso, depois login, nas duas cenas (FR-11).
- Abrir o build de release (abre no login) (FR-3). O lado de dev é testado só no editor: a `Bootstrap` abre no editor com auto-login e ferramentas. Se os perfis puderem ser criados por script (plano §4.4), conferir também a lista de cenas do `Windows Dev`.

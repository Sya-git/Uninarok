# TASKS-0014: Dados de skills

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing |

**Como usar este arquivo**
- Escrito a pedido explícito do dono (2026-12-02) enquanto spec.md e plan.md ainda estão `Draft`. Nada aqui pode começar (`/sdd-exec`) até o dono aprovar spec, plan e este arquivo.
- As tasks test-first commitam seus testes com `[Ignore("pending Tn.m")]` mais os menores stubs que compilam (só assinaturas, corpos lançam `NotImplementedException`); a task de implementação substitui os stubs e remove os `[Ignore]` que nomeia. Toda task deixa o projeto compilando e todo teste não ignorado verde.
- Nenhuma task depende do dono e nenhuma verifica uma premissa do plano: o plano registra os formatos decodificados, encodings e contagens (§1), então não existe task de sondagem. As verificações do dono ficam no fim do arquivo, não são tasks, e não são lidas como trabalho.
- Os lotes de autoria (Fase 7) seguem o plano §4.7, uma task por linha, exceto `base` (dividido em dois, pois a lista de cobertura e os globais são revisões separadas) e `npc` (duas tasks). Cada lote escreve seu próprio arquivo em toda pasta de tabela que toca (`<folder>/<batch>.csv`).
- Fora de todo commit: saída de sondagens, os arquivos de `Library/`, qualquer mudança em `Hercules-2026.09` e qualquer arquivo do client RO (os dados de trabalho em `Assets/Editor/GRF Resources~/data/` são lidos, nunca commitados).

---

## Fase 0: Estrutura inicial

- [x] **T0.1** [quick] Criar `Assets/Scripts/SkillData/Uninarok.SkillData.asmdef` (runtime, todas as plataformas, `autoReferenced: true`, refs `Uninarok.Audio`, `Unity.Addressables`, `Unity.ResourceManager` apenas) com `AssemblyInfo.cs` `InternalsVisibleTo` para `Uninarok.SkillData.Tests`; e `Assets/Tests/EditMode/SkillData/Uninarok.SkillData.Tests.asmdef` (Editor, `UNITY_INCLUDE_TESTS`, refs `Uninarok.SkillData`, `Uninarok.Audio`, `Uninarok.Audio.Testing`, NUnit). (FR-9)
  *Done when:* o Unity importa o projeto sem novo erro ou aviso de compilação em `Logs/Editor.log`.

- [x] **T0.2** [quick] Adicionar `Uninarok.SkillData` e `Uninarok.Audio` às referências de `Uninarok.RoImport.Core`, `Uninarok.RoImport.Editor` e seu assembly de testes (plano §3); adicionar `SkillDbPath` (padrão `../Hercules-2026.09/db/re/skill_db.conf`) a `RoImportSettings` e uma sobrescrita a `RoImportOptions` (plano §7). (FR-2, FR-9)
  *Done when:* o projeto compila; um teste EditMode lê o `SkillDbPath` padrão de `RoImportSettings`.

- [x] **T0.3** [quick] Adicionar `Cp1252` a `RoLubEncoding` (`Encoding.GetEncoding(1252)`; chamadores existentes inalterados) e o caso de `RoLubEncodingTests`: o byte 0xE1 lê como "á" sob `Cp1252`. (FR-1)
  *Done when:* o caso passa e os testes existentes de `RoLubEncoding` continuam passando.

## Fase 1: Dados de runtime e a fachada de consulta

- [x] **T1.1** [quick] Adicionar os tipos de dados do plano §4.1 a `Uninarok.SkillData` (enums `DataSource`, `SkillLanguage`, `SkillFlags`, `SkillAction`, `CasterKind`, `MotionOrigin`, `EffectPartKind`, `EffectDirection`, `SkillEffectRole`, `SkillConstantKey`, `SkillEffectAnswer`; structs `SkillRecord`, `JobRecord`, `SkillMotion`, `EffectPart`, `EffectEntry`, `SkillEffectRef`, `SkillEffectRow`, `PerBlowRule`, `SkillMessage`, `SkillConstant`), as seis classes de asset `ScriptableObject` que guardam os arrays ordenados do plano §4.1, e `SkillDataKeys` (endereços = caminhos do projeto `Assets/Data/Skills/*.asset`). (FR-2, FR-3, FR-4, FR-5, FR-6, FR-7)
  *Done when:* o projeto compila e um teste EditMode cria cada classe de asset em memória (`SkillDataTypesTests`, passa).

- [x] **T1.2** [core] Testes primeiro para a fachada: `SkillDatabaseTests` sobre assets montados à mão (ordem de fallback de nomes EnUs, PtBr, EsEs, Ko, IdName; padrão de motion quando não há linha; `Found`, `NoEffect`, `Missing`; efeito por id e por nome; ordem de `Parts`; texto de recusa por idioma; fonte da constante; `SkillsOf` devolve só a lista própria do job); `[Ignore("pending T1.3")]`; stub `SkillDatabase`. (FR-2, FR-3, FR-4, FR-5, FR-6, FR-7)
  *Done when:* o projeto compila; os testes aparecem como ignorados.

- [ ] **T1.3** [core] Implementar `SkillDatabase` (`Create` constrói os dicionários de id uma vez; `LoadAsync` e `Release` por `SkillDataKeys`; todas as consultas como no plano §4.2); remover os `[Ignore]` da T1.2. (FR-2, FR-3, FR-4, FR-5, FR-6, FR-7)
  *Done when:* todos os `SkillDatabaseTests` passam.

## Fase 2: Decodificação dos arquivos do client, do CSV de mensagens e do db do servidor

- [ ] **T2.1** [core] Testes primeiro para a tabela de mensagens: `RoMsgStringTableTests` sobre texto CSV sintético (células base64; colunas 2 → EnUs, 7 → PtBr, 9 → EsEs, 1 → Ko; só chaves que começam com `MSI_USESKILL_FAIL` ou `MSI_SKILL_FAIL` mantidas; células vazias; uma célula base64 ruim listada com chave e coluna); `[Ignore("pending T2.2")]`; stubs `RoMsgStringTable`, `RoMessageRow`, `RoSkillDecodeLog`. (FR-6, FR-1)
  *Done when:* o projeto compila; os testes aparecem como ignorados.

- [ ] **T2.2** [core] Implementar `RoSkillDecodeLog` (`Decoded`, `Missing`, `Undecodable`; um `LogWarning` cada quando impresso) e `RoMsgStringTable.TryRead` (ler `Assets/Editor/GRF Resources~/data/msgstringtable_ml.csv` com `System.IO` como UTF-8, dividir em `,`, `Convert.FromBase64String` e depois UTF-8; D8); remover os `[Ignore]` da T2.1. (FR-1, FR-6)
  *Done when:* todos os `RoMsgStringTableTests` passam.

- [ ] **T2.3** [core] Testes primeiro para o leitor do db do servidor: `RoSkillDbTests` sobre um fragmento de `skill_db.conf` montado no teste (`Guild`, `FreeCastNormal`, `FreeCastReduced` dentro de `SkillInfo` ligam as flags; `GuildOnly` é ignorada; `Id` e `Name` lidos); `[Ignore("pending T2.4")]`; stubs `RoSkillDb`, `RoServerSkill`. (FR-2, FR-9)
  *Done when:* o projeto compila; os testes aparecem como ignorados.

- [ ] **T2.4** [core] Implementar `RoSkillDb.TryRead` com as regex por linha de `RoItemDb` sobre o texto sem comentários e scripts (D9); remover os `[Ignore]` da T2.3. (FR-2)
  *Done when:* todos os `RoSkillDbTests` passam.

- [ ] **T2.5** [core] Testes primeiro para as tabelas do client: `RoSkillClientTablesTests` sobre Lua sintético, um caso por formato do plano §1 (`skillid`, `jobinheritlist` com `JOB_INHERIT_LIST`, `setmetatable` e `JOB_INHERIT_LIST2` pulados, `skilltreeview` com slots `[0] =` e as chamadas `ChangeSkillTabName` puladas, `skillinfolist` com listas aninhadas `{{SKID.X, n}}`, `skilleffectinfolist` com nomes `EF_*` e `\\` em nomes de wav, `actorstate`, `effectid`); as verificações: listas de info por idioma, tabela de jobs (pai, lista própria, sem mesclar), estados de ator, linhas da lista de efeitos (nomes, wavs, `LaunchZC_USE_SKILL`), um nome `_ptbr` vence o nome base; encodings por arquivo (listas de info de skills como `Cp1252`, `skilleffectinfolist` como `Cp949`, os demais `Cp949`) em bytes sintéticos; um arquivo ausente dá um `Missing` e o resto continua; uma linha não decodificável é listada com arquivo e chave; `[Ignore("pending T2.6")]`; stubs `RoSkillClientTables`, `RoSkillInfo`, `RoSkillEffectInfo`. (FR-1, FR-2, FR-3, FR-5)
  *Done when:* o projeto compila; os testes aparecem como ignorados.

- [ ] **T2.6** [core] Implementar `RoSkillClientTables.Load` (plano §4.3): um leitor por tabela do client (`skillid`, `jobinheritlist`, `skilltreeview`, as quatro `skillinfolist*`, `actorstate`, `effectid`, `skilleffectinfolist`) sobre `RoLubReader`, `RoLuaReader`, `RoLuaTables` e `RoSkillTable` (PLAN-0008), na ordem de dependência do §2, encodings por arquivo como no plano §1, nomes de wav decodificados normalizados para NFC, construções puladas como no plano §4.3, sem nunca lançar exceção; remover os `[Ignore]` da T2.5. Se um fato decodificado diferir de [original-client-skill-data.md](original-client-skill-data.md), corrigir esse documento no mesmo commit. (FR-1, FR-2, FR-3, FR-5)
  *Done when:* todos os `RoSkillClientTablesTests` passam.

- [ ] **T2.7** [core] Adicionar `RoSkillLubMappingTests` (NeedsData, os arquivos do client em `Assets/Editor/GRF Resources~/data/` como o plano §1 os nomeia): todo arquivo decodifica com seu encoding do §1; as contagens da tabela do §1 (1.806 ids, 326 jobs, 143 pais, 79 árvores de skills, 1.558 nomes base e 1.559 por idioma, 66 linhas de efeito, 121 nomes de efeito, 46 estados); 452 skills na união das listas cobertas; `NV_BASIC` `SkillName` de `skillinfolist.lub` = "Habilidades Básicas"; `NV_BASIC` de `skillinfolist_enus.lub` = "Basic Skill"; `targetWaveFileName` de `KO_SETSUDAN` em `skilleffectinfolist.lub` = `effect\T_전기.wav`; CSV de mensagens com 4.386 linhas e 115 chaves mantidas. (FR-1, FR-9)
  *Done when:* o teste passa contra os dados de trabalho.

## Fase 3: Tabelas CSV autoradas

- [ ] **T3.1** [core] Testes primeiro para os leitores de CSV: `RoSkillCsvTests` (cabeçalho fixo por tabela, linhas de comentário `#`, células aparadas, `Source` e `ToCheck` obrigatórios, `Note` opcional, skill como nome de id ou número, efeito como número ou `EF_*`, intervalo de skills `5401-5507`, célula malformada listada com arquivo e linha e a linha pulada, chave duplicada entre arquivos: o primeiro arquivo em ordem ordinal vence e o outro é listado); `[Ignore("pending T3.2")]`; stubs `RoSkillCsv`, `RoSkillAuthored`. (FR-2, FR-3, FR-4, FR-5, FR-7, FR-8)
  *Done when:* o projeto compila; os testes aparecem como ignorados.

- [ ] **T3.2** [core] Implementar `RoSkillCsv` e `RoSkillAuthored`: ler todo `*.csv` de cada pasta do plano §4.4 em ordem ordinal de arquivo, verificar o cabeçalho de cada tabela, aplicar a regra de duplicata; remover os `[Ignore]` da T3.1. (FR-2, FR-3, FR-4, FR-5, FR-7, FR-8)
  *Done when:* todos os `RoSkillCsvTests` passam.

## Fase 4: Builder e listagem

- [ ] **T4.1** [core] Testes primeiro para o builder: `RoSkillDataBuilderTests` com os casos de builder do plano §6 (autorado sobre decodificado com o conflito listado; ordem de motion autorado, estado do client, padrão por tipo de conjurador; nomes para ids; não resolvido mantido com `Given`; cobertura por job coberto e por `NPC_*` do db do servidor, contagens de `none`, uma skill que só um job não coberto lista responde `Missing`, um nome coberto que não é job decodificado é listado; linha de flag de servidor autorada sobre o db; com nomes do `FakeSoundCentre` um wav conhecido a 300 ms guarda seu cue e atraso, sem wav sem cue, wav desconhecido sem cue e listado uma vez; caminho de parte sem asset listado; seções e contagens do texto da listagem). Os casos de catálogo, job, flag, motion, mensagem e mesclagem são `[Ignore("pending T4.2")]`; os casos de efeito, cue e cobertura são `[Ignore("pending T4.3")]`; o caso da listagem é `[Ignore("pending T4.4")]`; stubs `RoSkillDataBuilder`, `RoSkillDataResult`, `RoSkillDataReport`, `RoSoundKeyLookup`. (FR-2, FR-3, FR-4, FR-5, FR-6, FR-7, FR-8, FR-9)
  *Done when:* o projeto compila; os casos aparecem como ignorados, cada um com a task que o habilita.

- [ ] **T4.2** [core] Implementar o catálogo do builder (todo id de `SKID` mais skills só-do-servidor nomeadas por `Name`), a tabela de jobs (`Covered` só pela lista), flags (autoradas sobre o db), resolução de motion (autorado, estado do client para Player e Doram pela tabela de estados de ator, padrões), mensagens (as 70 causas de mesmo nome geradas com fonte Server e as linhas autoradas de `refusals/` por cima), constantes e a regra de mesclagem com conflitos listados (D3, D6); remover os `[Ignore("pending T4.2")]` da T4.1. (FR-2, FR-3, FR-6, FR-7, FR-8)
  *Done when:* os casos da T4.1 marcados "pending T4.2" passam.

- [ ] **T4.3** [core] Implementar `RoSoundKeyLookup` sobre as chaves do `SoundCatalog` com `SoundKey.Comparer` (sem aviso, D5), e a tabela de efeitos do builder (nomes `EF_*` para ids por `EffectIds`, `EffectPath.TryNormalize`, `effectKeyExists`, cada wav resolvido uma vez e o cue guardado ao lado de `DelayMs`, wav desconhecido listado uma vez), as linhas skill-para-efeito (decodificadas e depois autoradas, não resolvido mantido com `Given`) e a cobertura (`NPC_*` do db do servidor e jobs cobertos precisam de uma linha ou `none`; as outras respondem `Missing`); remover os `[Ignore("pending T4.3")]` da T4.1. (FR-4, FR-5, FR-7, FR-8)
  *Done when:* os casos da T4.1 marcados "pending T4.3" passam.

- [ ] **T4.4** [core] Implementar `RoSkillDataReport.ToText` (determinístico, cultura invariante, as seções do plano §4.5 com contagens, cada item uma vez); remover os `[Ignore("pending T4.4")]` da T4.1. (FR-8)
  *Done when:* o caso da listagem passa e dois builds da mesma entrada imprimem o mesmo texto.

## Fase 5: Importação no editor, menus, viewer

- [ ] **T5.1** [core] Testes primeiro para a importação: `SkillDataImportTests` (raízes de saída temporárias: a segunda execução não escreve nada; um arquivo esperado removido termina e é listado uma vez; uma edição de CSV muda a consulta; uma edição de wav ou atraso muda o cue ou o atraso; uma linha autorada sobrevive a uma nova decodificação e seu conflito é impresso); `[Ignore("pending T5.2")]`; stub `RoSkillDataImporter`. (FR-1, FR-8, FR-9)
  *Done when:* o projeto compila; os testes aparecem como ignorados.

- [ ] **T5.2** [core] Implementar `RoSkillDataImporter.Run` e `RoImport.SkillData` (ordem do plano §2; sounds de `SoundCatalogEditor.Load()`, ou um lookup vazio com um aviso quando não há catálogo; `effectKeyExists` de `EffectCatalogIndex` mais `t:EffectAsset` em `Data/Effects/Authored`; assets escritos por `RoAssetWriter.UpsertObject` em `RoOutputPaths.Data(roots, "Skills", …)`; grupo Addressables `skills-data` garantido de forma idempotente; um `LogWarning` por problema esperado e um `Debug.Log` para a listagem); remover os `[Ignore]` da T5.1. (FR-1, FR-8)
  *Done when:* todos os `SkillDataImportTests` passam.

- [ ] **T5.3** [core] Implementar os menus `Tools/Ragnarok/Skills/Import Skill Data` e `Tools/Ragnarok/Skills/Print Skill Data Listing` (`RoSkillDataMenu`, assembly só de editor, `includePlatforms: [Editor]`); adicionar a linha do menu de listagem a `docs/devtools-commands.md` §3 com a sintaxe como codificada. (FR-1, FR-9)
  *Done when:* os dois itens de menu aparecem; a listagem imprime e não escreve nenhum arquivo em `Assets/Data/Skills/`; a linha do §3 confere com o menu.

- [ ] **T5.4** [core] Implementar `RoSkillDataWindow` (abas por tabela; filtro por id, nome, job, fonte, a-verificar; um job mostra seu pai e sua lista; uma skill mostra os jobs que a listam, sua linha de catálogo, seu motion por tipo de conjurador com a origem, suas refs de efeito com o estado de asset e cue de cada parte, e o arquivo e linha autorados de cada valor, guardados pelo builder no lado do editor; só leitura), o menu `Tools/Ragnarok/Skills/Skill Data Viewer`, e a linha do viewer em `docs/devtools-commands.md` §3. (FR-9)
  *Done when:* a janela abre; filtrar por `5` mostra Bash com seu arquivo e linha; a linha do viewer no §3 confere com o menu.

## Fase 6: Arquitetura

- [ ] **T6.1** [core] Adicionar `SkillDataArchitectureTests` (`Uninarok.SkillData` referencia só `Uninarok.Audio` e Addressables; o viewer, os menus e o importador ficam em assemblies só de editor) e registrar os novos assemblies em `RoArchitectureTests`. (FR-9)
  *Done when:* `SkillDataArchitectureTests` e `RoArchitectureTests` passam.

## Fase 7: Lotes de autoria (dados, sem código)

Toda linha: `Source` Lead e `ToCheck` 1, a menos que o fato venha do db ou dos arquivos do client (então Server ou Data). Escritas a partir de [a nota de referência](original-client-skill-data.md) e do roBrowserLegacy como fatos; nada copiado. Cada lote fecha quando `Print Skill Data Listing` mostra 0 linhas faltando para os jobs do lote (para as tasks `npc`, 0 skills `NPC_*` sem linha ou `none` na sua parte).

- [ ] **T7.1** [core] Autorar o conjunto `base`, parte um: `covered-jobs/base.csv` (os 39 jobs do plano §4.7), `actor-states/base.csv` (os 46 estados mapeados para `SkillAction`, sem mapeamento listados), `refusals/base.csv` (só duas linhas: `MONEY` → `MSI_SKILL_FAIL_MONEY` e `THIS_WEAPON` → `MSI_USESKILL_FAIL_NOT_SUITABLE_WEAPON`, Lead, ToCheck 1; as outras 16 das 18 causas ficam sem mapeamento e listadas, sem adivinhar), `constants/base.csv` (as 12 linhas do plano §4.4: `BeforeHitLeadMs` 200 ms, `UseHoldMinMs` 400 ms, `AutoCounterStanceMs` 1000 ms e `TargetCursorAction` 10 são Lead; as outras oito são placeholders `Unknown` com os valores da tabela, `ToCheck` 1), e a linha de `LG_EXEEDBREAK` em `flags/base.csv` (`FreeCastReduced`, fonte Server). (FR-2, FR-3, FR-6, FR-7)
  *Done when:* todo nome de job coberto está na tabela de jobs decodificada, `constants/base.csv` tem exatamente as 12 linhas de `SkillConstantKey` com os valores e fontes do plano, e toda causa de recusa tem um texto en-US ou é listada sem mapeamento.

- [ ] **T7.2** [core] Autorar o conjunto `base`, parte dois: `globals/base.csv` (padrão por golpe `EF_BASH` 16, suas exceções e tipos de dano, casos de `EF_BEGINSPELL`, aura de cast por elemento, lock-on, marcador de célula, tipos de unidade de chão) e `motions/base.csv` (a linha `default` por tipo de conjurador: jogador cast `SKILL` congelado no frame 0 e uso `SKILL`; doram uso `ATTACK2`; monstro sem cast e seu ataque no uso). (FR-3, FR-5)
  *Done when:* a listagem mostra `Defaults` para os três tipos de conjurador e toda linha global tem um efeito ou `none`.

- [ ] **T7.3** [core] Autorar o lote `success`: flags de catálogo, motions, linhas skill-efeito, todo id de efeito usado com todas as suas partes, e as entradas autoradas da SPEC-0012 (quad, cylinder) de que essas partes precisam, construídas com o construtor de efeitos autorados da SPEC-0012 nesta task em `Assets/Data/Effects/Authored/texture/effect/_authored/`, para Bash, Magnum Break, Fire Bolt, Fire Wall, Double Strafe, Heal, Increase AGI, Endure e a unidade warp portal (id 321). (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para o conjunto success, todo caminho de parte do id 321 tem um asset, e as novas entradas autoradas existem.

- [ ] **T7.4** [core] Autorar o lote `novice` (`JT_NOVICE`, 3 skills): linhas skill-efeito ou `none`, linhas de motion onde diferem do padrão, flags de esconder, ids de efeito introduzidos (um id que um lote anterior autorou é reutilizado). (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para `JT_NOVICE`.

- [ ] **T7.5** [core] Autorar o lote `swordman` (50 skills: Swordman, Knight, Crusader, Lord Knight `JT_KNIGHT_H`, Paladin `JT_CRUSADER_H`), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [ ] **T7.6** [core] Autorar o lote `mage` (64 skills: Magician, Wizard, Sage, High Wizard `JT_WIZARD_H`, Professor), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [ ] **T7.7** [core] Autorar o lote `archer` (64 skills: Archer, Hunter `JT_HUNTER_H`, Bard `JT_BARD_H`, Dancer `JT_DANCER_H`, Sniper, Clown, Gypsy), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [ ] **T7.8** [core] Autorar o lote `acolyte` (53 skills: Acolyte, Priest `JT_PRIEST_H`, Monk `JT_MONK_H`, High Priest, Champion), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [ ] **T7.9** [core] Autorar o lote `merchant` (63 skills: Merchant, Blacksmith `JT_BLACKSMITH_H`, Alchemist `JT_ALCHEMIST_H`, Whitesmith, Creator), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [ ] **T7.10** [core] Autorar o lote `thief` (48 skills: Thief, Assassin `JT_ASSASSIN_H`, Rogue `JT_ROGUE_H`, Assassin Cross, Stalker), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [ ] **T7.11** [core] Autorar o lote `taekwon` (62 skills: Taekwon, Star Gladiator, Soul Linker), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [ ] **T7.12** [core] Autorar o lote `gunslinger-ninja-supernovice` (45 skills novas: Gunslinger 22, Ninja 23; e a lista do Super Novice, 49 skills, em maioria skills de primeira classe já cobertas; uma task para as três linhas separadas), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para `JT_GUNSLINGER`, `JT_NINJA` e `JT_SUPERNOVICE`.

- [ ] **T7.13** [core] Autorar o lote `npc`, primeira metade: as primeiras 57 das 113 skills `NPC_*` do db do servidor, na ordem do db; linhas skill-efeito ou `none` para cada uma, flags de esconder, ids de efeito introduzidos. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 dessas 57 skills `NPC_*` sem linha ou `none`.

- [ ] **T7.14** [core] Autorar o lote `npc`, segunda metade: as 56 restantes das 113 skills `NPC_*`, mesmas regras da T7.13. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 skills `NPC_*` das 113 sem linha ou `none`.

## Fase 8: Testes de referência e a execução final

- [ ] **T8.1** [core] Adicionar `SkillDataReferenceTests` e `RoSkillDbReferenceTests` (NeedsData, os valores de aceitação da spec §4 e do plano §6): nomes de Bash em cada idioma e guild limpa; Emergency Call guild ligada; Exceed Break `FreeCastReduced` (Server); Hiding esconder nome; a tabela de jobs tem os jobs do plano §1 com seus pais (Knight → Swordman, Star Gladiator → Taekwon) e a lista do Knight contém Bowling Bash; motions de Bash, Fire Bolt (jogador, doram, monstro), Body Relocation, Raging Trifecta Blow e de uma skill mais nova; `EF_BASH` = 16; as partes do id 321 todas têm assets; dois ids que compartilham um STR; Magnum Break (caster 17, golpes 49 e 17) e Storm Gust (chão 89, golpe 51); a recusa de SP "Not Enough SP" em cada idioma; constantes todas com fonte; 0 faltando entre as 113 `NPC_*` e os jobs cobertos; uma skill de terceira classe responde `Missing`; `GD_EMERGENCYCALL` é guild e `SM_BASH` não; as causas do CSV de recusas iguais aos nomes e números de `clif.h`. (FR-1 a FR-7)
  *Done when:* todos passam contra os dados commitados.

- [ ] **T8.2** [quick] Rodar toda a suíte EditMode incluindo os testes NeedsData e `Print Skill Data Listing`; verificar em `Logs/Editor.log` novos avisos e erros dos assemblies de skills. (FR-8, FR-9)
  *Done when:* todo teste passa, a listagem mostra 0 linhas faltando para as 113 `NPC_*` e os jobs cobertos, e o log não mostra novo aviso dos assemblies de skills (contagens coladas no corpo do commit).

---

## Verificação de cobertura dos FRs

| FR | Tasks |
|---|---|
| FR-1 | T0.3, T2.2, T2.5 a T2.7, T5.1 a T5.3, T8.1 |
| FR-2 | T0.2, T1.1 a T1.3, T2.3, T2.4, T2.5, T2.6, T3.1, T3.2, T4.1, T4.2, T7.1, T7.3 a T7.14, T8.1 |
| FR-3 | T1.1 a T1.3, T2.5, T2.6, T3.1, T3.2, T4.1, T4.2, T7.1 a T7.14, T8.1 |
| FR-4 | T1.1 a T1.3, T3.1, T3.2, T4.1, T4.3, T7.3 a T7.14, T8.1 |
| FR-5 | T1.1 a T1.3, T2.5, T2.6, T3.1, T3.2, T4.1, T4.3, T7.2 a T7.14, T8.1 |
| FR-6 | T1.1 a T1.3, T2.1, T2.2, T4.1, T4.2, T7.1, T8.1 |
| FR-7 | T1.1 a T1.3, T3.1, T3.2, T4.1, T4.2, T4.3, T7.1, T8.1 |
| FR-8 | T3.1, T3.2, T4.1 a T4.4, T5.1, T5.2, T7.3 a T7.14, T8.1, T8.2 |
| FR-9 | T0.1, T0.2, T2.3, T2.7, T4.1, T5.1, T5.3, T5.4, T6.1, T8.2 |

FRs sem cobertura: nenhum.

---

## Aceitação pelo dono (não são tasks)

Informativo. Isto não são tasks: sem ids, sem tags, sem checkboxes, e o `/sdd-exec` nunca os lê como trabalho. O dono os verifica à mão após a implementação, quando pedido.

- Revisar as linhas dos critérios de sucesso (spec §5) e as linhas Lead dos jobs cobertos no Skill Data Viewer, e limpar suas flags `ToCheck` nos CSVs.
- Revisar as linhas Lead no jogo quando a SPEC-0015 as executar.
- Confirmar o mapeamento causa-para-chave das recusas marcado "a verificar" (FR-6).
- Confirmar a ação do cursor de alvo (10, FR-7) no ACT de cursores.

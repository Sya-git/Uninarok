# TASKS-0014: Dados de skills

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implementing |

**Como usar este arquivo**
- Escrito a pedido explícito do dono (2026-12-02) enquanto spec.md e plan.md ainda estão `Draft`. Nada aqui pode começar (`/sdd-exec`) até o dono aprovar spec, plan e este arquivo.
- Decisão do dono (2026-12-03): a partir da T2.3 cada par test-first é **fundido** (a T4.1 em três: T4.2, T4.3, T4.4) numa task só (implementação + seus testes, um commit). As tasks de teste fundidas ficam na lista como `(fundida na Tn.m)` já marcadas, para os ids não mudarem. As tasks T1.2/T1.3 e T2.1/T2.2 já foram feitas test-first e ficam como estão. Toda task deixa o projeto compilando e todo teste verde, sem `[Ignore]` pendente.
- Nenhuma task depende do dono e nenhuma verifica uma premissa do plano: o plano registra os formatos decodificados, encodings e contagens (§1), então não existe task de sondagem. As verificações do dono ficam no fim do arquivo, não são tasks, e não são lidas como trabalho.
- Os lotes de autoria (Fase 7) seguem o plano §4.7, uma task por linha, exceto `base` (dividido em dois, pois a lista de cobertura e os globais são revisões separadas) e `npc` (duas tasks). Cada lote escreve seu próprio arquivo em toda pasta de tabela que toca (`<folder>/<batch>.csv`).
- Fora de todo commit: saída de sondagens, os arquivos de `Library/`, qualquer mudança em `Hercules-2026.09` e qualquer arquivo do client RO (os dados de trabalho em `Assets/Editor/GRF Resources~/data/` são lidos, nunca commitados).
- **Revisão 2026-12-07 (FR-10, FR-11; mode revise):** fases 9 a 11 novas, no fim. Cada fase diz sua ordem entre specs no cabeçalho. As tarefas já marcadas (`[x]`) não foram tocadas. Nenhuma tarefa aqui depende do dono; a verificação em jogo fica em "Aceitação pelo dono".
- **Revisão 2026-12-07, segunda (FR-10, FR-11, FR-12, spec §5; mode revise):** novas T9.14, T9.15, T10.9, T10.10 e a fase 12. Retrabalhos de T2.4 (T12.1), T4.3 (T9.14, T9.15) e T5.3 (T12.7); as tarefas `[x]` não foram tocadas. T9.13 foi movida para o fim da fase 10, depois dos dados novos. Editadas (ainda não marcadas): T9.7, T9.9, T9.10, T9.11, T9.13, T10.2 a T10.8. Os ids existentes não mudaram. T12.8 é o fechamento da spec: se restar skill não aprovada, para e pergunta ao owner; não é dependência de tarefa.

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

- [x] **T1.3** [core] Implementar `SkillDatabase` (`Create` constrói os dicionários de id uma vez; `LoadAsync` e `Release` por `SkillDataKeys`; todas as consultas como no plano §4.2); remover os `[Ignore]` da T1.2. (FR-2, FR-3, FR-4, FR-5, FR-6, FR-7)
  *Done when:* todos os `SkillDatabaseTests` passam.

## Fase 2: Decodificação dos arquivos do client, do CSV de mensagens e do db do servidor

- [x] **T2.1** [core] Testes primeiro para a tabela de mensagens: `RoMsgStringTableTests` sobre texto CSV sintético (células base64; colunas 2 → EnUs, 7 → PtBr, 9 → EsEs, 1 → Ko; só chaves que começam com `MSI_USESKILL_FAIL` ou `MSI_SKILL_FAIL` mantidas; células vazias; uma célula base64 ruim listada com chave e coluna); `[Ignore("pending T2.2")]`; stubs `RoMsgStringTable`, `RoMessageRow`, `RoSkillDecodeLog`. (FR-6, FR-1)
  *Done when:* o projeto compila; os testes aparecem como ignorados.

- [x] **T2.2** [core] Implementar `RoSkillDecodeLog` (`Decoded`, `Missing`, `Undecodable`; um `LogWarning` cada quando impresso) e `RoMsgStringTable.TryRead` (ler `Assets/Editor/GRF Resources~/data/msgstringtable_ml.csv` com `System.IO` como UTF-8, dividir em `,`, `Convert.FromBase64String` e depois UTF-8; D8); remover os `[Ignore]` da T2.1. (FR-1, FR-6)
  *Done when:* todos os `RoMsgStringTableTests` passam.

- [x] **T2.3** (fundida na T2.4)

- [x] **T2.4** [core] Implementar `RoSkillDb.TryRead` com as regex por linha de `RoItemDb` sobre o texto sem comentários e scripts (D9), e seus testes `RoSkillDbTests` sobre um fragmento de `skill_db.conf` montado no teste (`Guild`, `FreeCastNormal`, `FreeCastReduced` dentro de `SkillInfo` ligam as flags; `GuildOnly` é ignorada; `Id` e `Name` lidos); tipos `RoSkillDb`, `RoServerSkill`. (FR-2, FR-9)
  *Done when:* todos os `RoSkillDbTests` passam.

- [x] **T2.5** (fundida na T2.6)

- [x] **T2.6** [core] Implementar `RoSkillClientTables.Load` (plano §4.3): um leitor por tabela do client (`skillid`, `jobinheritlist`, `skilltreeview`, as quatro `skillinfolist*`, `actorstate`, `effectid`, `skilleffectinfolist`) sobre `RoLubReader`, `RoLuaReader`, `RoLuaTables` e `RoSkillTable` (PLAN-0008), na ordem de dependência do §2, encodings por arquivo como no plano §1, nomes de wav decodificados normalizados para NFC, construções puladas como no plano §4.3, sem nunca lançar exceção. Se um fato decodificado diferir de [original-client-skill-data.md](original-client-skill-data.md), corrigir esse documento no mesmo commit. Com seus testes: `RoSkillClientTablesTests` sobre Lua sintético, um caso por formato do plano §1 (`skillid`, `jobinheritlist` com `JOB_INHERIT_LIST`, `setmetatable` e `JOB_INHERIT_LIST2` pulados, `skilltreeview` com slots `[0] =` e as chamadas `ChangeSkillTabName` puladas, `skillinfolist` com listas aninhadas `{{SKID.X, n}}`, `skilleffectinfolist` com nomes `EF_*` e `\\` em nomes de wav, `actorstate`, `effectid`); as verificações: listas de info por idioma, tabela de jobs (pai, lista própria, sem mesclar), estados de ator, linhas da lista de efeitos (nomes, wavs, `LaunchZC_USE_SKILL`), um nome `_ptbr` vence o nome base; encodings por arquivo (listas de info de skills como `Cp1252`, `skilleffectinfolist` como `Cp949`, os demais `Cp949`) em bytes sintéticos; um arquivo ausente dá um `Missing` e o resto continua; uma linha não decodificável é listada com arquivo e chave (FR-1, FR-2, FR-3, FR-5)
  *Done when:* todos os `RoSkillClientTablesTests` passam.

- [x] **T2.7** [core] Adicionar `RoSkillLubMappingTests` (NeedsData, os arquivos do client em `Assets/Editor/GRF Resources~/data/` como o plano §1 os nomeia): todo arquivo decodifica com seu encoding do §1; as contagens da tabela do §1 (1.806 ids, 326 jobs, 143 pais, 79 árvores de skills, 1.558 nomes base e 1.559 por idioma, 66 linhas de efeito, 121 nomes de efeito, 46 estados); 452 skills na união das listas cobertas; `NV_BASIC` `SkillName` de `skillinfolist.lub` = "Habilidades Básicas"; `NV_BASIC` de `skillinfolist_enus.lub` = "Basic Skill"; `targetWaveFileName` de `KO_SETSUDAN` em `skilleffectinfolist.lub` = `effect\T_전기.wav`; CSV de mensagens com 4.386 linhas e 115 chaves mantidas. (FR-1, FR-9)
  *Done when:* o teste passa contra os dados de trabalho.

## Fase 3: Tabelas CSV autoradas

- [x] **T3.1** (fundida na T3.2)

- [x] **T3.2** [core] Implementar `RoSkillCsv` e `RoSkillAuthored`: ler todo `*.csv` de cada pasta do plano §4.4 em ordem ordinal de arquivo, verificar o cabeçalho de cada tabela, aplicar a regra de duplicata. Com seus testes: `RoSkillCsvTests` (cabeçalho fixo por tabela, linhas de comentário `#`, células aparadas, `Source` e `ToCheck` obrigatórios, `Note` opcional, skill como nome de id ou número, efeito como número ou `EF_*`, intervalo de skills `5401-5507`, célula malformada listada com arquivo e linha e a linha pulada, chave duplicada entre arquivos: o primeiro arquivo em ordem ordinal vence e o outro é listado) (FR-2, FR-3, FR-4, FR-5, FR-7, FR-8)
  *Done when:* todos os `RoSkillCsvTests` passam.

## Fase 4: Builder e listagem

- [x] **T4.1** (fundida nas T4.2, T4.3 e T4.4: cada uma escreve os casos de `RoSkillDataBuilderTests` da sua parte do plano §6, usando os tipos `RoSkillDataBuilder`, `RoSkillDataResult`, `RoSkillDataReport`, `RoSoundKeyLookup` que ela introduz)

- [x] **T4.2** [core] Implementar o catálogo do builder (todo id de `SKID` mais skills só-do-servidor nomeadas por `Name`), a tabela de jobs (`Covered` só pela lista), flags (autoradas sobre o db), resolução de motion (autorado, estado do client para Player e Doram pela tabela de estados de ator, padrões), mensagens (as 70 causas de mesmo nome geradas com fonte Server e as linhas autoradas de `refusals/` por cima), constantes e a regra de mesclagem com conflitos listados (D3, D6). Com os casos de `RoSkillDataBuilderTests` do plano §6 para catálogo, job, flag, motion, mensagem e mesclagem (autorado sobre decodificado com o conflito listado; ordem de motion autorado, estado do client, padrão por tipo de conjurador; nomes para ids; flag de servidor autorada sobre o db). (FR-2, FR-3, FR-6, FR-7, FR-8)
  *Done when:* todos esses casos de `RoSkillDataBuilderTests` passam.

- [x] **T4.3** [core] Implementar `RoSoundKeyLookup` sobre as chaves do `SoundCatalog` com `SoundKey.Comparer` (sem aviso, D5), e a tabela de efeitos do builder (nomes `EF_*` para ids por `EffectIds`, `EffectPath.TryNormalize`, `effectKeyExists`, cada wav resolvido uma vez e o cue guardado ao lado de `DelayMs`, wav desconhecido listado uma vez), as linhas skill-para-efeito (decodificadas e depois autoradas, não resolvido mantido com `Given`) e a cobertura (`NPC_*` do db do servidor e jobs cobertos precisam de uma linha ou `none`; as outras respondem `Missing`). Com os casos de `RoSkillDataBuilderTests` do plano §6 para efeito, cue e cobertura (não resolvido mantido com `Given`; cobertura por job coberto e por `NPC_*` do db do servidor, contagens de `none`, uma skill que só um job não coberto lista responde `Missing`, um nome coberto que não é job decodificado é listado; com nomes do `FakeSoundCentre` um wav conhecido a 300 ms guarda seu cue e atraso, sem wav sem cue, wav desconhecido sem cue e listado uma vez; caminho de parte sem asset listado). (FR-4, FR-5, FR-7, FR-8)
  *Done when:* todos esses casos de `RoSkillDataBuilderTests` passam.

- [x] **T4.4** [core] Implementar `RoSkillDataReport.ToText` (determinístico, cultura invariante, as seções do plano §4.5 com contagens, cada item uma vez). Com o caso de `RoSkillDataBuilderTests` da listagem (seções e contagens do texto; dois builds da mesma entrada imprimem o mesmo texto). (FR-8)
  *Done when:* o caso da listagem passa e dois builds da mesma entrada imprimem o mesmo texto.

## Fase 5: Importação no editor, menus, viewer

- [x] **T5.1** (fundida na T5.2)

- [x] **T5.2** [core] Implementar `RoSkillDataImporter.Run` e `RoImport.SkillData` (ordem do plano §2; sounds de `SoundCatalogEditor.Load()`, ou um lookup vazio com um aviso quando não há catálogo; `effectKeyExists` de `EffectCatalogIndex` mais `t:EffectAsset` em `Data/Effects/Authored`; assets escritos por `RoAssetWriter.UpsertObject` em `RoOutputPaths.Data(roots, "Skills", …)`; grupo Addressables `skills-data` garantido de forma idempotente; um `LogWarning` por problema esperado e um `Debug.Log` para a listagem). Com seus testes: `SkillDataImportTests` (raízes de saída temporárias: a segunda execução não escreve nada; um arquivo esperado removido termina e é listado uma vez; uma edição de CSV muda a consulta; uma edição de wav ou atraso muda o cue ou o atraso; uma linha autorada sobrevive a uma nova decodificação e seu conflito é impresso) (FR-1, FR-8, FR-9)
  *Done when:* todos os `SkillDataImportTests` passam.

- [x] **T5.3** [core] Implementar os menus `Tools/Ragnarok/Skills/Import Skill Data` e `Tools/Ragnarok/Skills/Print Skill Data Listing` (`RoSkillDataMenu`, assembly só de editor, `includePlatforms: [Editor]`); adicionar a linha do menu de listagem a `docs/devtools-commands.md` §3 com a sintaxe como codificada. (FR-1, FR-9)
  *Done when:* os dois itens de menu aparecem; a listagem imprime e não escreve nenhum arquivo em `Assets/Data/Skills/`; a linha do §3 confere com o menu.

- [x] **T5.4** [core] Implementar `RoSkillDataWindow` (abas por tabela; filtro por id, nome, job, fonte, a-verificar; um job mostra seu pai e sua lista; uma skill mostra os jobs que a listam, sua linha de catálogo, seu motion por tipo de conjurador com a origem, suas refs de efeito com o estado de asset e cue de cada parte, e o arquivo e linha autorados de cada valor, guardados pelo builder no lado do editor; só leitura), o menu `Tools/Ragnarok/Skills/Skill Data Viewer`, e a linha do viewer em `docs/devtools-commands.md` §3. (FR-9)
  *Done when:* a janela abre; filtrar por `5` mostra Bash com seu arquivo e linha; a linha do viewer no §3 confere com o menu.

## Fase 6: Arquitetura

- [x] **T6.1** [core] Adicionar `SkillDataArchitectureTests` (`Uninarok.SkillData` referencia só `Uninarok.Audio` e Addressables; o viewer, os menus e o importador ficam em assemblies só de editor) e registrar os novos assemblies em `RoArchitectureTests`. (FR-9)
  *Done when:* `SkillDataArchitectureTests` e `RoArchitectureTests` passam.

## Fase 7: Lotes de autoria (dados, sem código)

Toda linha: `Source` Lead e `ToCheck` 1, a menos que o fato venha do db ou dos arquivos do client (então Server ou Data). Escritas a partir de [a nota de referência](original-client-skill-data.md) e do roBrowserLegacy como fatos; nada copiado. Cada lote fecha quando `Print Skill Data Listing` mostra 0 linhas faltando para os jobs do lote (para as tasks `npc`, 0 skills `NPC_*` sem linha ou `none` na sua parte).

- [x] **T7.1** [core] Autorar o conjunto `base`, parte um: `covered-jobs/base.csv` (os 39 jobs do plano §4.7), `actor-states/base.csv` (os 46 estados mapeados para `SkillAction`, sem mapeamento listados), `refusals/base.csv` (só duas linhas: `MONEY` → `MSI_SKILL_FAIL_MONEY` e `THIS_WEAPON` → `MSI_USESKILL_FAIL_NOT_SUITABLE_WEAPON`, Lead, ToCheck 1; as outras 16 das 18 causas ficam sem mapeamento e listadas, sem adivinhar), `constants/base.csv` (as 12 linhas do plano §4.4: `BeforeHitLeadMs` 200 ms, `UseHoldMinMs` 400 ms, `AutoCounterStanceMs` 1000 ms e `TargetCursorAction` 10 são Lead; as outras oito são placeholders `Unknown` com os valores da tabela, `ToCheck` 1), e a linha de `LG_EXEEDBREAK` em `flags/base.csv` (`FreeCastReduced`, fonte Server). (FR-2, FR-3, FR-6, FR-7)
  *Done when:* todo nome de job coberto está na tabela de jobs decodificada, `constants/base.csv` tem exatamente as 12 linhas de `SkillConstantKey` com os valores e fontes do plano, e toda causa de recusa tem um texto en-US ou é listada sem mapeamento.

- [x] **T7.2** [core] Autorar o conjunto `base`, parte dois: `globals/base.csv` (padrão por golpe `EF_BASH` 16, suas exceções e tipos de dano, casos de `EF_BEGINSPELL`, aura de cast por elemento, lock-on, marcador de célula, tipos de unidade de chão) e `motions/base.csv` (a linha `default` por tipo de conjurador: jogador cast `SKILL` congelado no frame 0 e uso `SKILL`; doram uso `ATTACK2`; monstro sem cast e seu ataque no uso). (FR-3, FR-5)
  *Done when:* a listagem mostra `Defaults` para os três tipos de conjurador e toda linha global tem um efeito ou `none`.

- [x] **T7.3** [core] Autorar o lote `success`: flags de catálogo, motions, linhas skill-efeito, todo id de efeito usado com todas as suas partes, e as entradas autoradas da SPEC-0012 (quad, cylinder) de que essas partes precisam, construídas com o construtor de efeitos autorados da SPEC-0012 nesta task em `Assets/Data/Effects/Authored/texture/effect/_authored/`, para Bash, Magnum Break, Fire Bolt, Fire Wall, Double Strafe, Heal, Increase AGI, Endure e a unidade warp portal (id 321). (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para o conjunto success, todo caminho de parte do id 321 tem um asset, e as novas entradas autoradas existem.

- [x] **T7.4** [core] Autorar o lote `novice` (`JT_NOVICE`, 3 skills): linhas skill-efeito ou `none`, linhas de motion onde diferem do padrão, flags de esconder, ids de efeito introduzidos (um id que um lote anterior autorou é reutilizado). (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para `JT_NOVICE`.

- [x] **T7.5** [core] Autorar o lote `swordman` (50 skills: Swordman, Knight, Crusader, Lord Knight `JT_KNIGHT_H`, Paladin `JT_CRUSADER_H`), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [x] **T7.6** [core] Autorar o lote `mage` (64 skills: Magician, Wizard, Sage, High Wizard `JT_WIZARD_H`, Professor), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [x] **T7.7** [core] Autorar o lote `archer` (64 skills: Archer, Hunter `JT_HUNTER_H`, Bard `JT_BARD_H`, Dancer `JT_DANCER_H`, Sniper, Clown, Gypsy), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [x] **T7.8** [core] Autorar o lote `acolyte` (53 skills: Acolyte, Priest `JT_PRIEST_H`, Monk `JT_MONK_H`, High Priest, Champion), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [x] **T7.9** [core] Autorar o lote `merchant` (63 skills: Merchant, Blacksmith `JT_BLACKSMITH_H`, Alchemist `JT_ALCHEMIST_H`, Whitesmith, Creator), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [x] **T7.10** [core] Autorar o lote `thief` (48 skills: Thief, Assassin `JT_ASSASSIN_H`, Rogue `JT_ROGUE_H`, Assassin Cross, Stalker), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [x] **T7.11** [core] Autorar o lote `taekwon` (62 skills: Taekwon, Star Gladiator, Soul Linker), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para esses jobs.

- [x] **T7.12** [core] Autorar o lote `gunslinger-ninja-supernovice` (45 skills novas: Gunslinger 22, Ninja 23; e a lista do Super Novice, 49 skills, em maioria skills de primeira classe já cobertas; uma task para as três linhas separadas), mesmas regras da T7.4. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 linhas faltando para `JT_GUNSLINGER`, `JT_NINJA` e `JT_SUPERNOVICE`.

- [x] **T7.13** [core] Autorar o lote `npc`, primeira metade: as primeiras 57 das 113 skills `NPC_*` do db do servidor, na ordem do db; linhas skill-efeito ou `none` para cada uma, flags de esconder, ids de efeito introduzidos. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 dessas 57 skills `NPC_*` sem linha ou `none`.

- [x] **T7.14** [core] Autorar o lote `npc`, segunda metade: as 56 restantes das 113 skills `NPC_*`, mesmas regras da T7.13. (FR-2, FR-3, FR-4, FR-5, FR-8)
  *Done when:* a listagem mostra 0 skills `NPC_*` das 113 sem linha ou `none`.

## Fase 8: Testes de referência e a execução final

- [x] **T8.1** [core] Adicionar `SkillDataReferenceTests` e `RoSkillDbReferenceTests` (NeedsData, os valores de aceitação da spec §4 e do plano §6): nomes de Bash em cada idioma e guild limpa; Emergency Call guild ligada; Exceed Break `FreeCastReduced` (Server); Hiding esconder nome; a tabela de jobs tem os jobs do plano §1 com seus pais (Knight → Swordman, Star Gladiator → Taekwon) e a lista do Knight contém Bowling Bash; motions de Bash, Fire Bolt (jogador, doram, monstro), Body Relocation, Raging Trifecta Blow e de uma skill mais nova; `EF_BASH` = 16; as partes do id 321 todas têm assets; dois ids que compartilham um STR; Magnum Break (caster 17, golpes 49 e 17) e Storm Gust (chão 89, golpe 51); a recusa de SP "Not Enough SP" em cada idioma; constantes todas com fonte; 0 faltando entre as 113 `NPC_*` e os jobs cobertos; uma skill de terceira classe responde `Missing`; `GD_EMERGENCYCALL` é guild e `SM_BASH` não; as causas do CSV de recusas iguais aos nomes e números de `clif.h`. (FR-1 a FR-7)
  *Done when:* todos passam contra os dados commitados.

- [x] **T8.2** [quick] Rodar toda a suíte EditMode incluindo os testes NeedsData e `Print Skill Data Listing`; verificar em `Logs/Editor.log` novos avisos e erros dos assemblies de skills. (FR-8, FR-9) *(Executada pelo dono em partes: o EditMode inteiro e o filtro `Skill`; as 4 falhas restantes são de outras specs, ver o BACKLOG.)*
  *Done when:* todo teste passa, a listagem mostra 0 linhas faltando para as 113 `NPC_*` e os jobs cobertos, e o log não mostra novo aviso dos assemblies de skills (contagens coladas no corpo do commit).

---

## Fase 9: Importação mecânica do `effects.txt` (FR-11)

> **Ordem entre specs (revisão 2026-12-07).** 1) A revisão da SPEC-0012 precisa estar pronta antes desta fase: contexto de reprodução (PLAN-0012 §4.12), `RoEffectRowParser` e `RoEffectRowAssets` (§4.13) e os procedurais `projectile`, `fall_per_hit` e `rising_bands` (§4.14). 2) Estas tarefas. 3) SPEC-0015 FR-16: a verificação em jogo do FR-10 depende dela (aceitação do dono, não task).
> Fonte: `Tools/refs/rustnarok-client/src/fx/effects.txt` (fora do git, PLAN-0014 §1). Testes com `NeedsRefs` usam o arquivo real; os demais são texto sintético.
> Ordem dentro da fase (revisão segunda): T9.14 e T9.15 (retrabalho de T4.3) ficam logo após T9.6 e antes de T9.7, que depende delas. T9.13 não fica aqui: vai para o fim da fase 10, depois dos dados.

- [x] **T9.1** [quick] Acrescentar ao fim dos enums de `SkillEnums.cs` os valores da revisão do plano §4.1 (D14): `DataSource.Imported`; `EffectPartKind.Part`, `Ring`, `Spr`, `Shake`, `Sound`; `RoSkillCsv` passa a aceitar esses nomes na coluna `Kind`. (FR-11)
  *Done when:* `SkillDataTypesTests` passa; `RoSkillCsvTests` aceita `Kind` = `Ring` e continua recusando `Source` = `Imported` (fonte só da importação).

- [x] **T9.2** [quick] Acrescentar `EffectsTxtPath` (padrão `../Tools/refs/rustnarok-client/src/fx/effects.txt`) a `RoImportSettings`, a sobrescrita `EffectsTxtPath` e `HerculesSkillHPath` a `RoImportOptions`, e a busca do `skill.h` como a do `clif.h` (`FindClifH`: ancestral do db com `src/map/skill.h`) (plano §3, §4.6). (FR-11)
  *Done when:* o projeto compila; um teste EditMode, no mesmo caso que lê `SkillDbPath` (T0.2), lê o `EffectsTxtPath` padrão e a sobrescrita de `RoImportOptions`.

- [x] **T9.3** [core] Testes primeiro e implementação de `RoEffectsTxt.Parse` (fundidos, um commit): divide por TAB, `#` é comentário; `part`, `ring`, `spr` e `func … quake` vão para `RoEffectRowParser.TryParseLine` (PLAN-0012 §4.13, sem reinterpretar); `str`, `wav` e `length` com `%d` e sorteio (`RandomFrom`/`RandomTo`, D17) e `once`/`hold`/pasta de textura lidos; `hit`, `caster` e `unit` com a mesma chave: vale a última (`Repeated`); `cast`, `struck`, `used`, `ground` e `skill` acumulam (D19); tipo desconhecido em `UnsupportedCounts`; linha ruim em `Problems` com o número, sem lançar. Tipos do plano §4.8. Com `RoEffectsTxtTests` sobre texto sintético. (FR-11, FR-4, FR-5)
  *Done when:* todos os `RoEffectsTxtTests` passam (cada tipo de linha cai na sua tabela; `-1` sem ref; a repetição; sorteio; tipo desconhecido; linha malformada listada e pulada).

- [x] **T9.4** [core] Implementar `RoEffectsTxtRevision.Read` (sobe até a raiz da cópia: `.git/HEAD` → ref → `refs/heads` ou `packed-refs`; HEAD destacado; senão um `REVISION` de texto; senão `unknown`) e `RoEffectsTxt.Load` (`null` quando o arquivo não existe); testes com pasta temporária em `RoEffectsTxtRevisionTests`. (FR-11)
  *Done when:* todos os `RoEffectsTxtRevisionTests` passam, incluindo "arquivo ausente → `Load` devolve `null`".

- [x] **T9.5** [core] Implementar `RoHerculesUnitTypes.TryRead` (o enum "The client view ids for land skills" de `skill.h`, com o estilo de regex de `RoClifFailCauses`: `NAME = <decimal|0xhex>` fixa o valor, `NAME,` incrementa, `//` e `/* */` ignorados, termina em `};`) e `TryGetNames` (mais de um nome = colisão); testes `RoHerculesUnitTypesTests` (sintético) e `RoHerculesUnitTypesReferenceTests` (`NeedsData`, `skill.h` real). (FR-11)
  *Done when:* `RoHerculesUnitTypesTests` e `RoHerculesUnitTypesReferenceTests` passam (126 `UNT_SAFETYWALL`, 127 `UNT_FIREWALL`, 128 `UNT_WARP_WAITING`, 129 `UNT_WARP_ACTIVE`, 261 `UNT_FIRE_RAIN`, colisão em 193).

- [x] **T9.6** [core] Builder, tabela de efeitos importada: `RoSkillDataBuilder.Build` ganha os parâmetros opcionais do plano §4.5 (revisão) e `RoSkillDataResult.HasImported`; partes `Str` (`Asset` por `EffectPath.TryNormalize`, `DurationMs` = `length` × 16), `Part`/`Ring`/`Spr`/`Shake` (`Asset` = `RoEffectRowParser.KeyFor`, `Duplicates` 1, `DelayMs` 0, `Loop` falso, `Attached` como o §4.8), `Sound` (`wav` com atraso > 0 ou sem parte livre; `wav` com atraso 0 vai à primeira parte livre); cada wav resolvido uma vez por `ISoundLookup`; precedência por id de efeito (decodificado < importado < autorado; uma linha autorada do id substitui as importadas dele, D15), cada divergência listada; `RoSkillProvenance` guarda linha e revisão. Casos de `RoSkillDataBuilderImportTests` sobre partes. (FR-4, FR-11)
  *Done when:* os casos de `RoSkillDataBuilderImportTests` de partes passam (`Str` com variante e `length`; `Part`/`Ring`/`Spr`/`Shake` com `KeyFor` e `Duplicates` 1; `wav` com atraso 0 na primeira parte e atraso > 0 como `Sound`; autorado vence por id e a divergência sai uma vez; `imported` nulo → `HasImported` falso).

- [x] **T9.14** [core] Retrabalho de T4.3: `RoSkillDataBuilder.MakePart` aceita parte `Sound` com `Asset` vazio (`Wav` resolvido para cue, `DelayMs` guardado) em vez de listar "no asset path"; uma linha `Sound` autorada não é tratada como caminho ausente (plano §4.4, §7). Testes em `RoSkillDataBuilderImportTests` (som e precedência). (FR-4, FR-11)
  *Done when:* em `RoSkillDataBuilderImportTests`, "linha Sound autorada com Asset vazio não é listada como sem caminho" e "o cue do wav autorado resolve com o centro falso" passam; os `RoSkillDataBuilderTests` de T4.3 continuam passando.

- [x] **T9.15** [core] Retrabalho de T4.3: `Effect` = `none` passa a valer por papel (D28; plano §4.4, §7). Um `none` com `Role` diferente de `none` ocupa só a chave daquele papel e anula o que a importação (T9.7) poria nele, sem tocar os outros papéis; `Role` = `none` continua valendo para a skill inteira; uma skill que termina sem nenhuma ref responde `NoEffect`. Testes em `RoSkillDataBuilderTests` (T4.3). (FR-5, FR-11)
  *Done when:* em `RoSkillDataBuilderTests`, uma skill com `none` em `Caster` e um efeito em `Target` mantém o `Target` sem problema listado; só `none` por papel → `NoEffect`; os casos existentes de `none` (incluindo `SkillEffects_NoneIsAnExplicitNoEffect_AndNoneBesideRefsIsListed`) continuam passando, conforme plano §7.

- [x] **T9.7** [core] Builder, relações importadas: a tabela do plano §4.8 papel por papel: `hit` (Hit, as duas refs, D32), `struck` (Caster/Target), `used` (Caster/Target), `ground` (Ground/Caster), `skill` com `successEffectId` (Success), `skill` com `beforeHitEffectId` (BeforeHit, **só quando a skill não tem linha `hit`**, inclusive `-1`; D29), e o fallback de `skill` para `hitEffectId` (Hit, só sem linha `hit`), `beginCastEffectId` (Casting), `effectIdOnCaster` (Caster), `effectId` (Target, **só sem nenhuma linha `struck`**; D30) e `groundEffectId` (Ground), na ordem de `effects.rs` (`table.skills`), fixada no teste; `cast` 12 sem ref e `-1` com divergência se `HideCastAura` estiver limpa; `caster` como exceção do padrão por golpe (`-1` = `none`, `16` = o padrão); `unit` para `GroundUnits`; `when` desconhecido listado; precedência por (skill, papel) com `Effect` `none` por papel (T9.15), `Role` `none` pela skill inteira e `unit` autorado por tipo. O papel `ToTarget` não vem da fonte. Casos em `RoSkillDataBuilderImportTests` (papéis). (FR-5, FR-11)
  *Done when:* os casos de relações de `RoSkillDataBuilderImportTests` passam (papel por papel, fallback, `cast 12`, `caster` como exceção, `unit` por tipo, `none` por papel e pela skill, `beforeHitEffectId` e `effectId` com as regras de D29 e D30, divergência listada uma vez com autorado, importado e linha do `effects.txt`).

- [x] **T9.16** [core] Retrabalho de T9.7 (D30 estendido pelo owner): o `effectId` só vai para `Target` quando a skill não tem linha `struck`, `used` nem `ground`, de qualquer lado (plano §4.8). Casos em `RoSkillDataBuilderImportTests` (papéis). (FR-5, FR-11)
  *Done when:* em `RoSkillDataBuilderImportTests`, `effectId` não entra em `Target` com `used` e com `ground` (também só `caster`) e continua entrando sem nenhuma das três; os demais casos continuam passando.

- [x] **T9.17** [quick] Skill Data Viewer mostra a origem importada (plano §4.6, D14): na aba de efeitos, um valor com `Source` `Imported` mostra o arquivo `effects.txt`, a linha e a revisão (a `Note` do `RoAuthoredAt` devolvido por `Provenance.ForEffect`), sem rotular o bloco como autorado. Só editor. (FR-11, FR-9)
  *Done when:* o projeto compila sem avisos novos; no viewer, um efeito importado mostra `effects.txt`, linha e revisão e não é rotulado como autorado; um efeito autorado continua mostrando arquivo e linha como antes.

- [x] **T9.8** [core] `RoSkillAuthored`/`RoSkillCsv`: ler a pasta `families/` (cabeçalho `Effect,Family,Reference,Source,ToCheck,Note`; `Effect` = id ou intervalo; `Source` `Data|Server|Lead|Unknown`), sem leitura em tempo de execução (plano §4.4); casos em `RoSkillCsvTests`. (FR-10)
  *Done when:* os casos de `families/` em `RoSkillCsvTests` passam (cabeçalho, intervalo, linha malformada listada com arquivo e linha e pulada).

- [x] **T9.9** [core] Builder e listagem, seção de famílias: todo id usado (FR-5 e globais) sem entrada no FR-4 é classificado como "pendente de `<família>`" (id em `families/`, família não registrada em `familyExists`), "família registrada sem entrada" (falta `procedural-<família>.csv`) ou "sem fonte", agrupado por família com contagem; id de `families/` com entrada importada e família não registrada sai como "importado em uso, pendente de `<família>`"; `RoSkillDataReport.ToText` ganha a seção. Casos em `RoSkillDataBuilderImportTests`. (FR-8, FR-10)
  *Done when:* os casos de famílias passam (pendente, registrada sem entrada, sem fonte, importado em uso) e o texto da listagem tem a seção com as contagens.

- [x] **T9.10** [core] Implementar `RoEffectRowWriter.Write` (plano §4.8): para cada `RoEffectRow`, `RoEffectRowAssets.Build` (PLAN-0012 §4.13) em memória e `RoAssetWriter.UpsertObject` no caminho `Art/Imported/effect/texture/effect/_imported/<id>/<n>.<kind>.asset`; entrada no ledger `Assets/Editor/RoImport/Ledger/effectrow.json` (origem `effects.txt#<chave>`, hash da linha, revisão e texturas); remove do ledger e do disco as saídas cuja chave sumiu; escreve `NOTICE-rustnarok.txt` com a revisão; `write=false` só conta. Gera também o asset dos ids com linha autorada (D22). Testes em `RoEffectRowWriterTests` (raízes temporárias, fonte sintética). (FR-11, FR-4)
  *Done when:* todos os `RoEffectRowWriterTests` passam (um asset por linha; segunda execução com 0 escritos; linha removida → órfão removido; `NOTICE` escrito; `write=false` não escreve).

- [x] **T9.11** [core] Seção de importação da listagem (`RoSkillDataReport`): caminho e revisão da fonte (ou "ausente"); contagens por tipo de linha (lidas e usadas); tipos não suportados com contagem e primeira linha; parâmetros fora da referência e `EffectRowData.Unhandled` por nome; parâmetros não suportados de `str`, `wav` e `unit` por id; chaves repetidas; divergências autorado × importado; ids de skill da fonte fora do catálogo; tipos de unidade sem `UNT_` e colisões; assets de linha sem uso (id com linha autorada, D22); contagens de entradas e refs por origem (`Data`, `Imported`, `Lead`, `Server`). Casos de texto em `RoSkillDataBuilderImportTests`. (FR-8, FR-11)
  *Done when:* os casos da seção passam (fonte presente com revisão; fonte ausente → "ausente"; tipo não suportado com contagem; contagens por origem).

- [x] **T9.18** [core] Correção no índice de efeitos da SPEC-0012, autorizada pelo owner, pré-requisito da T9.12: `RoEffectCatalogIndexConverter` trata as chaves sob `texture/effect/_imported/` como sem arquivo de origem, como as autoradas (`SourceMissing` falso; os órfãos são removidos pelo ledger `effectrow`). No mesmo commit: um caso em `EffectCatalogIndexTests`, o comentário XML da classe, o PLAN-0012 §4.4 (texto sobre `SourceMissing`) e a remoção da linha correspondente do BACKLOG. (FR-11)
  *Done when:* o caso novo de `EffectCatalogIndexTests` passa (chave `_imported/` sem arquivo no client não é `SourceMissing`; uma chave gerada comum sem arquivo continua sendo); rodar só esse caso, a classe inteira estoura o tempo do `tests-run`.

- [x] **T9.12** [core] Importador: passo 2b de `RoSkillDataImporter` dentro de `RoImport.Session` (`LockReloadAssemblies`; ledger salvo no fim): `RoEffectsTxt.Load`, `RoHerculesUnitTypes`, `RoEffectRowWriter.Write`, reconstrução de `RoImportApi.EffectIndex` antes do passo 3 para `effectKeyExists` ver as chaves novas. Sem a cópia local: um `LogWarning` `SourceMissing`, nenhum asset de linha tocado, `HasImported` falso e `EffectTable.asset`/`SkillEffects.asset` não reescritos (D16); os outros quatro assets seguem normais. `Print Skill Data Listing` lê a fonte e não escreve nada. Estende `SkillDataImportTests`. (FR-11, FR-8)
  *Done when:* os `SkillDataImportTests` novos passam (sem a cópia local: aviso, nenhum asset de linha tocado, `EffectTable.asset` e `SkillEffects.asset` iguais byte a byte; duas execuções com a fonte não mudam nenhum asset) e o menu de listagem não cria arquivo em `Assets/Data/Skills/` nem em `Art/Imported/`.

- [x] **T9.19** [quick] Rodar `Tools/Ragnarok/Skills/Import Skill Data` (`RoImport.SkillData`) com a cópia local presente e commitar o resultado (decisão do owner): `Art/Imported/effect/**` novo ou alterado, o ledger `effectrow` (e os ledgers que a importação mudar), `Assets/Data/Skills/**` e o grupo Addressables `skills-data` com a sua entrada em `AddressableAssetSettings.asset`. `AssetGroups/audio.asset` fica fora. (FR-11)
  *Done when:* a importação termina sem erro; uma segunda execução não muda nenhum arquivo; o commit não contém `audio.asset`; as contagens da listagem (assets escritos, texturas ausentes, divergências) estão no relatório.

## Fase 10: Conjunto de verificação de efeitos (FR-10)

> **Ordem entre specs (revisão 2026-12-07).** 1) Revisão da SPEC-0012 pronta (`IEffectProcedure`, `EffectProcedures`, `EffectProcedureParams` e os procedurais `projectile`, `fall_per_hit` e `rising_bands`). 2) Fase 9 concluída e estas tarefas. 3) SPEC-0015 FR-16: a verificação em jogo do conjunto depende dela (aceitação do dono, não task).
> Famílias `burst`, `rising_bands` (aura), `performer_cones` e `spike_line` são código novo desta spec em `Uninarok.Effects` (`Playback/Procedures/<Family>Procedure.cs`, PLAN-0014 §4.9, D20). Cada família: teste-e-implementação fundidos em um commit (decisão de 2026-12-03); valores da referência em `Doubtful`; sem código por skill ou job.
>
> Ordem dentro da fase (revisão segunda): T10.9 e T10.10 (dados do id 15 e dos papéis de viagem) vêm logo após T10.1, antes das famílias. Toda linha `procedural-<family>.csv` declara o som do id: `Wav` e atraso das linhas `wav` do `effects.txt`, com `DelayMs` 0 na linha da parte; um `wav` com atraso > 0 vai numa linha `Sound` extra (`Asset` vazio, `Wav`, `DelayMs`; plano §4.9). T9.13 fecha a fase, depois dos dados.

- [x] **T10.1** [quick] Remover as linhas autoradas dos ids 25, 89, 92 e 113 das tabelas `effects/*.csv` onde estão (o plano §4.9 cita `effects/mage.csv` e `effects/acolyte.csv`) e os assets `_authored` que só essas linhas referenciavam (decisão do dono de 2026-12-07, sem nova pergunta). (FR-11, FR-10)
  *Done when:* `Print Skill Data Listing` mostra 25, 89, 92 e 113 com origem `Imported` e sem linha autorada; `SkillDataReferenceTests` e `SkillDataImportTests` passam.

- [x] **T10.9** [quick] Linha do id 15 (Soul Strike), decisão do owner (plano §4.9; spec FR-11 e FR-10): acrescentar em `effects/procedural-arc_per_hit.csv` a linha `15,,0,Procedural,texture/effect/_authored/soul_strike/soul_strike.proc,effect/ef_soulstrike.wav,…,Lead,1` (`DelayMs` 0; o `wav` 15 com atraso > 0 vai numa linha `Sound` extra, header da fase), e o `15` em `families/arc_per_hit.csv`. A família `arc_per_hit` e a entrada `soul_strike.proc` são da SPEC-0012 (D58), já prontas. (FR-10, FR-4, FR-11)
  *Done when:* a listagem mostra o 15 com uma parte `Procedural` (`soul_strike.proc`) e família `arc_per_hit` registrada, sem "pendente"; as partes importadas do 15 aparecem só como divergência listada.

- [x] **T10.10** [quick] Papéis de viagem em `skill-effects/mage.csv` (D28, D30, D31; plano §4.9): `MG_SOULSTRIKE` 15, `MG_FIREBALL` 24, `MG_FROSTDIVER` 27 e `WZ_JUPITEL` 93 ganham linha `ToTarget` com o id e `Caster` `none` (a linha `Caster` autorada desses ids vira `none`, ou é criada); apagar as linhas autoradas `WZ_JUPITEL` `Target` 93 e `WZ_JUPITEL` `BeforeHit` 94. Depende de T9.15. (FR-5, FR-11)
  *Done when:* `Print Skill Data Listing` mostra 15, 24, 27 e 93 com ref `ToTarget` e sem ref `Caster`; `skill-effects/mage.csv` não tem mais as linhas `Target` 93 e `BeforeHit` 94.

- [x] **T10.2** [core] Família `burst` (Bash, id 16): `BurstProcedure` com seus parâmetros em `Data/EffectProcedureParams.cs` (disco e 20 raios de `prims/burst.rs`), registrada em `EffectProcedures`; entrada `Data/Effects/Authored/texture/effect/_authored/burst/16.proc.asset`; linha FR-4 em `effects/procedural-burst.csv`, declarando o `Wav` do id 16 (header da fase); `families/burst.csv` com 16 (e 82, 121, 215 só se a listagem mostrar uma skill que os usa); as três partes cylinder autoradas de 16 em `effects/success.csv` são removidas. Caso `burst` em `EffectProcedureTests`, entrada 16 em `ProcedureAssetTests`. (FR-10, FR-4)
  *Done when:* os casos `burst` de `EffectProcedureTests` (contagem de quads, forma fechada igual à simulação de referência, `Write` duas vezes igual, sem alocação) e a entrada 16 de `ProcedureAssetTests` passam; a listagem mostra o id 16 com família `burst` e nenhuma parte cylinder autorada.

- [x] **T10.3** [core] Família `rising_bands`, auras de cast: entradas `.proc` dos ids 12 e 54 a 59 que o `effects.rs` desenha como faixas giratórias (`Banded`); linhas FR-4 em `effects/procedural-rising_bands.csv` (declarando o `Wav` de cada id, header da fase) e `families/rising_bands.csv`. Se `RisingBandsParams` não expressar os arcos abertos de 315° e a coluna, estender só com campos novos e revisar PLAN-0012 §4.14 no mesmo commit (D20). Ids que não são faixa ficam sem entrada e listados, sem tarefa. (FR-10, FR-4)
  *Done when:* os casos de aura em `EffectProcedureTests` e as entradas de aura em `ProcedureAssetTests` passam; a listagem mostra as auras desenhadas com família `rising_bands` e sem "pendente".

- [x] **T10.4** [core] Família `rising_bands`, cura: trocar as linhas autoradas de 312 e 320 em `effects/success.csv` (cilindros e quads de aproximação) pelas entradas `heal_312.proc` e `heal_320.proc`; criar as entradas `.proc` de 253, 313, 325, 1143 e 1144 da mesma família (plano §4.9); se `heal_312` ou `heal_320` ainda não existirem (a SPEC-0012 não as criou), criá-las aqui com o construtor de efeitos autorados da SPEC-0012; linhas FR-4 de 312, 320, 253, 313, 325, 1143 e 1144 em `effects/procedural-rising_bands.csv`, declarando o `Wav` de cada id (312 e 320 trocam partes que já tinham `Wav`; header da fase); linhas em `families/rising_bands.csv`. (FR-10, FR-4)
  *Done when:* as entradas 312, 320, 253, 313, 325, 1143 e 1144 passam em `ProcedureAssetTests` (família registrada, `Params` do tipo, `Doubtful` preenchido); a listagem mostra 312 e 320 sem partes cylinder ou quad autoradas.

- [x] **T10.5** [quick] Família `projectile`, id 24 (Fire Ball): linha FR-4 em `effects/procedural-projectile.csv` (`Kind` `Procedural`, `Asset` = `fire_ball.proc`, `Duplicates` 1, `DelayMs` 0, `Wav` do id 24 declarado, header da fase) e `families/projectile.csv` com 24. A família e a entrada `fire_ball.proc` são da SPEC-0012 (pré-requisito). Papel: o 24 vai em `ToTarget` (T10.10), não em `Caster`; o trajeto é do próprio efeito. (FR-10, FR-4)
  *Done when:* a listagem mostra 24 com família `projectile` registrada e entrada, sem "pendente", e só em `ToTarget`; `SkillDataReferenceTests` passa.

- [x] **T10.6** [core] Família `fall_per_hit`, ids 26 e 31 (Cold Bolt, Fire Bolt): entrada `.proc` `fall_per_hit/26.proc.asset` (família mesma, outros dados; PLAN-0014 §4.9, com `Doubtful`); linhas FR-4 de 26 e 31 em `effects/procedural-fall_per_hit.csv` (31 usa `fire_bolt.proc` da SPEC-0012), declarando o `Wav` de cada id (header da fase); `families/fall_per_hit.csv`. (FR-10, FR-4)
  *Done when:* a entrada 26 passa em `ProcedureAssetTests` e a listagem mostra 26 e 31 com família `fall_per_hit`, sem "pendente".

- [x] **T10.7** [core] Família `performer_cones`, ids 841 a 845 e 843 (Poem of Bragi, cone de bolhas no executante; `prims/songs.rs` `Cone`): `PerformerConesProcedure` e seus parâmetros em `Data/EffectProcedureParams.cs`, registrada em `EffectProcedures`; entradas `.proc` dos ids 841 a 845 em `_authored/performer_cones/`; linhas FR-4 em `effects/procedural-performer_cones.csv`, declarando o `Wav` de cada id (header da fase); `families/performer_cones.csv`. Inclui a aura de cast 441 do conjunto de verificação (plano §4.9): entrada `.proc` da família `rising_bands` (cone que floresce, como o 12, só dados), linha FR-4 em `effects/procedural-rising_bands.csv` com o `Wav` do id e 441 em `families/rising_bands.csv`. Casos em `EffectProcedureTests` e `ProcedureAssetTests`. (FR-10, FR-4)
  *Done when:* os casos `performer_cones` passam e a listagem mostra 843 (usado por `used 321 caster 843`) com família `performer_cones`, sem "pendente".

- [x] **T10.8** [core] Família `spike_line`, ids 27 e 28 (Frost Diver: linha de espinhos do conjurador ao alvo, e espinhos no alvo; `effects.rs` `frost_diver`): `SpikeLineProcedure` e seus parâmetros em `Data/EffectProcedureParams.cs`, registrada em `EffectProcedures`; entradas `.proc` de 27 e 28 em `_authored/spike_line/`; linhas FR-4 em `effects/procedural-spike_line.csv`, declarando o `Wav` de cada id (header da fase); o 27 vai em `ToTarget` (T10.10): a linha parte da outra ponta (conjurador) e chega à âncora no alvo; o 28 segue em `Hit`; `families/spike_line.csv`. Os ids 0 e 51 (quads já autorados) não mudam. Casos em `EffectProcedureTests` e `ProcedureAssetTests`. (FR-10, FR-4)
  *Done when:* os casos `spike_line` passam e a listagem mostra 27 e 28 com família `spike_line`, sem "pendente"; 27 aparece em `ToTarget` e 28 em `Hit`.

- [x] **T10.11** [quick] Reimportar depois dos dados novos da fase 10: rodar `Import Skill Data` e commitar o que mudar em `Assets/Data/Skills/**`, `Art/Imported/effect/**` e ledgers, com a mesma regra da T9.19 (`AddressableAssetSettings.asset` e `audio.asset` fora). (FR-11, FR-10)
  *Done when:* a importação termina sem erro e uma segunda execução não muda nenhum arquivo.

- [x] **T9.13** [core] Testes de referência do arquivo real, `EffectsTxtReferenceTests` (`NeedsRefs`, `NeedsData`), movido para o fim da fase 10 (depende de T10.1, T10.9 e T10.10): contagens por tipo de linha; Fire Wall 25, Storm Gust 89, Meteor Storm 92 (com `Shake`), Magnus 113, Jupitel 93 e 94, hit 1 e warp portal 317 com entradas `Imported` cujas chaves existem no índice depois do passo 2b (25, 89, 92 e 113 sem linha autorada, por T10.1); **id 15**: a entrada é uma só parte `Procedural` com a chave `soul_strike.proc` e o wav `effect/ef_soulstrike`, nenhuma parte `Imported` do 15, a divergência listada uma vez e os assets `_imported/15/` gerados (D22); refs finais do conjunto Mage (Napalm Beat, Soul Strike, Cold Bolt, Frost Diver, Fire Ball, Fire Bolt): 15, 24 e 27 só em `ToTarget`, sem `Caster` e sem `BeforeHit` importado; 26 e 31 só em `Target`; Jupitel com o 93 só em `ToTarget` e o 94 só em `Hit`; nenhum tipo ou parâmetro sem listagem. (FR-11, FR-10, FR-5)
  *Done when:* todos os `EffectsTxtReferenceTests` passam contra `Tools/refs` e os dados commitados.

## Fase 11: Demais famílias: listagem e ordem (FR-10)

> **Ordem entre specs (revisão 2026-12-07).** 1) Revisão da SPEC-0012 pronta. 2) Fases 9 e 10 concluídas. 3) SPEC-0015 FR-16 (verificação em jogo, aceitação do dono). Esta fase não cria código: só lista o que falta.

- [x] **T11.1** [quick] Rodar `Print Skill Data Listing` e registrar a seção de famílias: as famílias "pendente de `<família>`" e "sem fonte" agrupadas, com a contagem de ids usados pela tabela de skills, em ordem decrescente de contagem (a ordem proposta); cada família é uma linha com nome, número de ids, referência do rustnarok (`src/fx/prims/*.rs`) e um id de exemplo. Nenhuma tarefa de família é criada aqui: a lista volta ao caller para uma revisão de `tasks.md` por família (plano §4.9). (FR-10)
  *Done when:* a listagem imprime a seção de famílias sem erro; a lista ordenada está no relatório da execução (ou no corpo do commit, se a task tiver commit); "sem fonte" não entra na ordem.

---

## Fase 12: Inventário de caminhos e lista de conferência visual (FR-12, spec §5)

> **Ordem entre specs (revisão 2026-12-07, segunda).** Esta fase vem depois das fases 9 a 11 e não bloqueia a SPEC-0015. Dependências: T12.4 precisa de T9.4 (`RoEffectsTxtRevision`); T12.6 precisa de T12.1 (skill ativa) e dos resultados de T12.5; T12.7 precisa de T12.4 e T12.6. A conferência em jogo pelo owner depende da SPEC-0015 FR-16 (aceitação do dono, não task). As ferramentas leem `Tools/refs` como a fase 9 (dados de trabalho fora do git).

- [x] **T12.1** [core] Retrabalho de T2.4: `RoServerSkill` ganha `bool Active` como último parâmetro opcional, e `RoSkillDb` lê o bloco `SkillType` de `SkillInfo`: `Enemy`, `Place`, `Self` ou `Friend` verdadeiro → ativa; sem o bloco, ou só `Passive` → passiva (D25; a documentação do db dá `Passive` como padrão). As flags de T2.4 não mudam. Testes em `RoSkillDbTests` (estendido). (FR-2, spec §5)
  *Done when:* os casos `SkillType` de `RoSkillDbTests` passam (`Enemy`, `Place`, `Self`, `Friend` → ativa; sem bloco ou só `Passive` → passiva) e os `RoSkillDbTests` anteriores continuam passando.

- [x] **T12.2** [core] `RoRustSource.Literals`, testes primeiro e implementação no mesmo commit: leitor léxico mínimo de Rust (comentários de linha e de bloco aninhados, strings com escapes, strings cruas `r"…"`/`r#"…"#`, char e lifetime, profundidade de `()[]{}`); depois de `#[cfg(test)]`, descarta o item seguinte inteiro (até o `;` em profundidade zero, ou até o `}` que fecha o primeiro `{`); `IsFormatTemplate` no primeiro argumento de `format!` com `{`. Puro, nunca lança (plano §4.10, D23). Testes em `RoRustSourceTests`, sobre texto Rust sintético. (FR-12)
  *Done when:* todos os `RoRustSourceTests` passam (literal em comentário ignorado; string crua; chave dentro de string não confunde a profundidade; `#[cfg(test)]` em `mod`, `const` e `fn` descarta só o item; modelo de `format!` marcado).

- [x] **T12.3** [core] `RoRustPathInventory`, testes primeiro e implementação no mesmo commit: `Build` a partir de pares (arquivo, texto); caminho fixo (extensão de imagem com nome antes da extensão, ou `data\sprite\` sem extensão; §4.10); forma canônica por `RoPath` com deduplicação; sprite exige `.act` e `.spr` em `IsPresent` (busca da SPEC-0012, sem abrir arquivo do RO); modelos `format!` em `Patterns`, como escritos; `ToMarkdown` determinístico (ordem ordinal, sem data). Testes em `RoRustPathInventoryTests`, sobre fontes sintéticas e `IRoSource` falso. (FR-12)
  *Done when:* todos os `RoRustPathInventoryTests` passam (extensão solta e prefixo ficam de fora; as três formas de caminho viram uma entrada com as duas origens; sprite exige `.act` e `.spr`; modelos na seção à parte como escritos; duas gerações dão o mesmo texto; nenhum número de efeito na saída).

- [x] **T12.4** [core] `RoRustPathInventoryTool.Run` (assembly só de editor, D10): lê todo `*.rs` sob a pasta de `EffectsTxtPath`, recursivo, com a revisão de `RoEffectsTxtRevision.Read` (T9.4); escreve `docs/specs/0014-skill-data/rustnarok-paths.md` só quando o conteúdo muda (cabeçalho com comando, origem MIT / Apache-2.0, commit completo e contagens; tabelas `Caminho | Presente | Origem` e `Padrão | Origem`); sem a cópia local ou sem a raiz de dados de trabalho, um `LogWarning` e nada muda; um `.rs` ilegível aborta sem escrever. Não cria nem altera asset. Testes em `RoRustPathInventoryReferenceTests` (`NeedsRefs`, `NeedsData`) sobre a cópia real. A linha do menu fica em T12.7. (FR-12)
  *Done when:* `RoRustPathInventoryReferenceTests` passam (contém `ring_blue.tga`, as `불화살*.tga` e `thunder_center.bmp`/`thunder_ball_a..f.bmp`, cada uma com origem e presença; `a.bmp` ausente; a seção de padrões não está vazia; mostra a revisão; sem a pasta, aviso e nada escrito) e duas execuções seguidas de `Run` deixam `rustnarok-paths.md` igual.

- [x] **T12.5** [core] `RoSkillVisualCheck.Rows` e `Merge`, testes primeiro e implementação no mesmo commit (`RoSkillVisualCheckTests`, sintéticos). `Rows`: união das listas dos jobs cobertos, cada skill uma vez, só as ativas (T12.1), sem `NPC_*`; ordem pelo primeiro job coberto que a lista (ordem de `covered-jobs/`) e depois pelo id; skill coberta que não está no db entra e é citada no console. `Merge` (chave = id): preserva `Resultado` e `Observação` como escritos, refaz as demais colunas, leva a linha anotada que saiu da lista para "Fora da lista atual", escreve `|` como `\|`; linha malformada, id repetido ou resultado desconhecido → `Ok` falso e as linhas são citadas; `NotApproved` traz tudo que não é `aprovada`; mesma entrada, mesmo texto (plano §4.11, D26). (FR-10, FR-11, spec §5)
  *Done when:* todos os `RoSkillVisualCheckTests` passam (só ativas dos jobs cobertos, uma vez cada; sem `NPC_*`; regerar mantém `Resultado` e `Observação`; skill que sai vai para "Fora da lista atual" e volta; malformada, id repetido ou resultado desconhecido → `Ok` falso; `NotApproved` completo).

- [x] **T12.6** [core] `RoSkillVisualCheckTool.Run` (editor, D10): gera `docs/specs/0014-skill-data/visual-check.md` (cabeçalho com instruções, valores aceitos e contagens por resultado; tabela `Id | IdName | Nome (en-US) | Nome (pt-BR) | Job | Efeitos | Resultado | Observação`), mesclando o arquivo existente por `Merge`; com `Ok` falso, cita as linhas e não escreve; imprime as contagens e cada não aprovada com resultado e observação (`NotApproved`); sem o db do servidor, um `LogWarning` e nada muda. Não copia GIF nem inventa link. A linha do menu fica em T12.7. (FR-10, FR-11, spec §5)
  *Done when:* `docs/specs/0014-skill-data/visual-check.md` existe com as ativas dos jobs cobertos, todas `não conferida` na primeira geração; uma segunda execução não muda o arquivo; a linha de Bash (id 5) mostra o nome en-US "Bash"; o comando imprime as contagens e `NotApproved`.

- [x] **T12.7** [quick] Retrabalho de T5.3: `RoSkillDataMenu` ganha os itens `Tools/Ragnarok/Skills/Update Rustnarok Path Inventory` (chama `RoRustPathInventoryTool.Run`, T12.4) e `Tools/Ragnarok/Skills/Update Visual Check List` (chama `RoSkillVisualCheckTool.Run`, T12.6); `docs/devtools-commands.md` §3 ganha as duas linhas, com a sintaxe como codificada, no mesmo commit. (FR-12, FR-9, spec §5)
  *Done when:* os dois itens aparecem no menu `Tools/Ragnarok/Skills`; as duas linhas do §3 conferem com os menus; os itens de T5.3 (importar, listagem e viewer) continuam aparecendo.

- [ ] **T12.8** [quick] Fechamento da conferência (spec §5): rodar `Update Visual Check List` e colar no corpo da resposta as contagens e a lista de não aprovadas. Se a lista não estiver vazia, parar e perguntar ao owner, com ela, o que falta em cada skill; a spec não fecha, e registrar no BACKLOG não aceita. O passo para no comando, não depende do dono. (FR-10, FR-11, spec §5)
  *Done when:* o comando imprime as contagens e a lista de não aprovadas; havendo alguma, a execução para e a pergunta ao owner é feita com essa lista.

---

## Fase 13: Correções da primeira conferência visual (FR-10, spec §5)

> Antes de T12.8, que continua aberta até todas as skills estarem aprovadas.

- [x] **T13.1** [core] Família `layered_parts` (PLAN-0012 §4.14, plano §4.9, D33), testes primeiro e implementação no mesmo commit: tipo de parâmetro, código em `Uninarok.Effects`, entradas `.proc` de 11, 17, 18, 21, 38 e 309 com os valores de `prims/first.rs`, CSVs `families/layered_parts.csv` e `effects/procedural-layered_parts.csv` com o som de cada id, e remoção das duas linhas de 17 em `effects/success.csv`. Reimportar. (FR-10)
  *Done when:* `EffectProcedureTests` e `ProcedureAssetTests` passam para a família; os seis ids tocam no preview sem placeholder; 11, 17 e 309 conferem com os GIFs de Vigor, Impacto Explosivo e Primeiros Socorros e as três linhas do `visual-check.md` são atualizadas.

- [x] **T13.2** [core] A seção de famílias da listagem inclui o id usado cujas partes são todas `Sound` (plano §4.9), testes primeiro em `RoSkillDataBuilderImportTests`. (FR-8, FR-10)
  *Done when:* o teste de id só com som passa e a importação lista esses ids.

- [x] **T13.3** [quick] A coluna `Efeitos` do `visual-check.md` mostra `PorGolpe <id>` quando a regra por golpe não anula a skill, e o cabeçalho diz que só toca com dano (plano §4.11); teste em `RoSkillVisualCheckTests`; regenerar o arquivo. (spec §5)
  *Done when:* os testes passam; a linha de Bash (id 5) mostra `PorGolpe 16`; a de Cold Bolt (id 14) não mostra; as colunas `Resultado` e `Observação` não mudam.

- [x] **T13.4** [quick] Tirar os efeitos em dobro achados na segunda conferência (plano §4.9, "Efeito repetido"): `none` autorado no papel que repete o importado em `SM_ENDURE`, `AC_CONCENTRATION`, `MG_ENERGYCOAT` e `SA_MAGICROD` (`Success`) e em `AC_DOUBLE` e `AC_CHARGEARROW` (`Caster`); `AC_CHARGEARROW` ganha `Casting` 16. Reimportar e regenerar a lista. `NV_FIRSTAID` fica de fora (o owner confere). (FR-5)
  *Done when:* na lista, nenhuma das seis skills tem o mesmo id duas vezes no mesmo momento, `AC_CHARGEARROW` mostra `Casting 16`, e os testes de `Uninarok.RoImport.Tests.RoSkill*` passam.

- [x] **T13.5** [quick] Dados reprovados na conferência com o mago (plano §4.9, "Efeito repetido"): `MG_FIREWALL` `Ground` = `none`; apagar a linha `SM_MAGNUM,Hit,,17`; `perblow-except` `SM_MAGNUM` = `none` em `globals/`. Reimportar e regenerar a lista. (FR-5)
  *Done when:* na lista, Fire Wall não tem `Ground 25`, Impacto Explosivo mostra `Hit 49` sem 17 e sem `PorGolpe`, e os testes de `Uninarok.RoImport.Tests.RoSkill*` passam.

- [x] **T13.6** [core] Efeitos 60 e 513 (plano §4.9, "Lock-on e marcador de célula"; PLAN-0012 §4.14), testes primeiro: parte `GroundDecal`, entradas `.proc`, linhas em `families/` e `effects/`, textura `magic_target.tga` importada. (FR-10)
  *Done when:* os testes da família passam; os dois ids tocam no preview, o 60 em laço seguindo o alvo; a listagem não aponta mais `effect 60` nem `effect 513`; as linhas do mago e de Disparo Violento no `visual-check.md` são conferidas de novo.

- [x] **T13.7** [quick] Aceitação revisada da FR-5 (owner, 2026-12-09): Magnum Break tem só o golpe 49; ajustar o teste de referência. (FR-5)
  *Done when:* `SkillDataReferenceTests` passa inteiro.

## Fase 14: Correções da conferência do Noviço (FR-5, FR-10, FR-11)

- [x] **T14.1** [core] Testes primeiro em `RoSkillDataBuilderImportTests` (plano §4.8, D34): `used … target` vira `Success`; `effectId` sem `struck`/`used`/`ground` vira `Target` e `Success`; autorado continua vencendo por (skill, papel). Reimportar. (FR-11)
  *Done when:* os testes de `Uninarok.RoImport.Tests.RoSkill*` e `SkillDataReferenceTests` passam; o relatório lista as skills cujos papéis mudaram e confere que nenhuma já aprovada passou a tocar em dobro ou deixou de tocar.

- [x] **T14.2** [quick] Dados (plano §4.9): `AL_PNEUMA` `Ground` = `none`; `AL_HOLYLIGHT` `Target` = `none`; `AL_HEAL` `Success` = 312, sempre verde (decisão do owner). Reimportar e regenerar a lista. (FR-5)
  *Done when:* na lista, Escudo Sagrado não tem `Ground 141`, Luz Divina não tem `Target 152` e Curar mostra `Success 312`; os testes `RoSkill*` e `SkillDataReferenceTests` passam.

- [x] **T14.3** [core] Bênção: entrada do 42 (plano §4.9, "Bênção"), testes primeiro, CSVs e texturas; conferir de novo as skills do Noviço na lista. (FR-10)
  *Done when:* os testes da família passam; o 42 toca no preview com anjos, brilho e faíscas, conferido contra o GIF; as linhas do Noviço no `visual-check.md` estão atualizadas.

- [x] **T14.4** [core] Bênção: escala pelo GIF (plano §4.9, "Bênção"; decisão do owner, 2026-12-09): medir no GIF do browiki, em proporção à altura do personagem, a altura dos anjos, o lado do brilho e o tamanho das faíscas, e ajustar na entrada `42.proc` o `Lift` dos anjos, a meia largura do brilho e a escala das faíscas, com a fonte em `Doubtful`; os ritmos ficam os do rustnarok. (FR-10)
  *Done when:* os testes da família passam; no preview, ao lado de um personagem de referência, os anjos ficam à altura da cabeça, o brilho tem cerca de 1,5 célula de lado e as faíscas são bem menores que um anjo, como no GIF; a linha 34 do `visual-check.md` está atualizada.

- [x] **T14.5** [core] Aqua Benedicta: desenho do 39 (plano §4.9, "Aqua Benedicta"): entrada `39.proc` da família `layered_parts` com a garrafa (`sprite\이팩트\성수뜨기`) portada de `prims/first.rs` (`HOLY_WATER`), escala pelo GIF; linhas em `families/layered_parts.csv` e `effects/procedural-layered_parts.csv` com o som existente do 39; caso em `ProcedureAssetTests`. Reimportar. (FR-10)
  *Done when:* os testes da família passam; o 39 toca no preview com a garrafa, conferido contra o GIF; a listagem não aponta o 39 como só som; a linha 31 do `visual-check.md` está atualizada.

## Fase 15: Correções da conferência do Mercador (FR-10)

Depende da Fase 11 da SPEC-0015.

- [x] **T15.1** [core] Cavalo-de-Pau (plano §4.9): efeito 170 com o str mais a cúpula e o anel amarelo na família `layered_parts`, testes primeiro, na escala do GIF. (FR-10)
  *Done when:* os testes da família passam e o preview confere com o GIF.

- [x] **T15.2** [quick] Reconferir as 7 skills `MC_` contra os GIFs, depois da T15.1 e da Fase 11 da SPEC-0015, e regenerar a lista.
  *Done when:* as linhas `MC_` do `visual-check.md` estão atualizadas; a troca do desenho do carrinho fica anotada como fora do escopo.

## Fase 16: Correções da conferência do Ladrão (FR-5, FR-10)

Depende da Fase 12 da SPEC-0015.

- [x] **T16.1** [quick] Dados (plano §4.9, "Ladrão"): `TF_HIDING` `Success` = 16; `TF_BACKSLIDING` com `FastMove` = 1; `TF_POISON` com o acerto escolhido pelo GIF; reimportar. (FR-5)
  *Done when:* os testes `RoSkill*` e `SkillDataReferenceTests` passam e o `SkillData` mostra os três valores.

- [x] **T16.2** [core] Efeitos 310 (areia) e 308 (pedra) desenhados em código, testes primeiro, na escala do GIF; `TF_THROWSTONE` com um papel só para o 308. (FR-5, FR-10)
  *Done when:* os testes da família passam; o preview mostra a areia e a pedra indo do lançador ao alvo, conferidos com os GIFs.

- [x] **T16.3** [quick] Reconferir as 8 skills `TF_` contra os GIFs, depois das T16.1, T16.2 e da Fase 12 da SPEC-0015, e regenerar a lista.
  *Done when:* as linhas `TF_` do `visual-check.md` estão atualizadas.

## Fase 17: Pendentes das primeiras classes (FR-4, FR-5, FR-10)

As nove reprovadas do commit `173a9da2f`, menos `NV_FIRSTAID` (plano §4.9, "Pendentes das primeiras classes"; D35 a D42). Ordem: T17.1, depois a Fase 13 da SPEC-0015, depois T17.2 a T17.6 (independentes entre si, salvo o indicado), por fim T17.7. Cada task reimporta (`Import Skill Data`) e commita o gerado com a regra da T9.19.

- [x] **T17.1** [core] Testes primeiro (D38, D39, D40): `EffectPart.Once` no fim do struct e `Loop` = `once` aceito em `effects/`; `GroundUnits` guarda o `unit` autorado `none` e `SkillDatabase.GroundUnitHidden(type)`; ids de efeito a partir de 100000 aceitos, com um teste que falha se algum colidir com o `effectid.lub`. Dado: `unit,134,none` em `globals/base.csv` (`UNT_DUMMYSKILL`). (FR-4, FR-5)
  *Done when:* os testes `RoSkillCsvTests`, `RoSkillDataBuilderTests` e os de `SkillDatabase` passam; o Skill Data Viewer mostra o tipo 134 sem desenho; `GroundUnitEffect(134)` continua -1.

- [x] **T17.2** [quick] Dados (D35 a D37): em `skill-effects/swordman.csv`, `SM_MAGNUM,Hit,,49` vira `SM_MAGNUM,Hit,,none`; em `skill-effects/mage.csv`, apagar `MG_FROSTDIVER,Hit,,51` e acrescentar `MG_THUNDERSTORM,Target,,none`; em `SkillDataReferenceTests`, `Fr5_MagnumBreak_HitIs49` vira `Fr5_MagnumBreak_HasNoHitEffect` (o arquivo não é UTF-8: editar sem mudar a codificação). Antes de mexer, conferir no GIF do Impacto Explosivo que a explosão no conjurador é a cúpula 17, não o 49; se o GIF mostrar o 49 no conjurador, parar e perguntar ao owner. (FR-5)
  *Done when:* os testes `RoSkill*` e `SkillDataReferenceTests` passam; na lista, Impacto Explosivo mostra `Caster 17; Casting 16` sem `Hit`, Rajada Congelante `ToTarget 27; Hit 28` e Tempestade de Raios `Ground 30; Hit 0`.

- [x] **T17.3** [core] Família `projectile` (PLAN-0012 §4.14, revisão 2026-12-10; D59, D60), testes primeiro: `IEffectProcedure.UsesHitsOf(EffectAsset)` no lugar de `UsesHits` (as outras famílias respondem o valor de hoje) e a versão de regras do índice sobe; em `ProjectileParams`, `HitOnArrival`, `AroundCells`, `AimAnchor`, `PointRiseCells`, `WaitTicks` e `ActionByDirection`; `fire_ball.proc` liga `HitOnArrival`. PLAN-0012 já descreve o contrato; se faltar algo, parar e perguntar. (FR-10)
  *Done when:* `EffectProcedureTests` cobre o tempo de chegada com e sem `HitOnArrival`, os pontos em volta, a espera e a ação por direção; `EffectCatalogIndexTests` dá o 24 usando golpes e o 308 não; os testes de `SkillTimeline` de resultado retido passam.

- [x] **T17.4** [core] Flechas da Chuva de Flechas (D40, D41), depois da T17.1 e da T17.3, testes primeiro: entradas `_authored/projectile/100001.proc` (célula: oito células em volta) e `100002.proc` (alvo: a âncora e as oito em volta) com o sprite `skel_archer_arrow`, na escala do GIF; linhas em `effects/procedural-projectile.csv` (nome do client na `Note`) e em `families/projectile.csv`; `AC_SHOWER` ganha `Ground` 100001 e `ToTarget` 100002 em `skill-effects/archer.csv`, com a nota atualizada. (FR-4, FR-5, FR-10)
  *Done when:* `ProcedureAssetTests` passa para as duas entradas; no preview, com duas unidades, as flechas saem do conjurador e chegam ao alvo e às células em volta; a lista mostra os dois ids na Chuva de Flechas.

- [x] **T17.5** [core] Escudo Mágico (D39), depois da T17.1, testes primeiro: entrada `rising_bands/315.proc` com as três paredes rosa da referência (`effects.rs`, `Banded` 315), na escala do GIF; o que `RisingBandsParams` não expressar entra só por campos novos, com o PLAN-0012 §4.14 no mesmo commit (D20); linha autorada do 315 em `effects/procedural-rising_bands.csv`: o STR `safetywall` com `Loop` = `once` e o som `ef_glasswall`, e a parte `Procedural`; o 315 em `families/rising_bands.csv`. (FR-4, FR-10)
  *Done when:* os testes da família e `ProcedureAssetTests` passam; no preview a espiral sobe uma vez e as paredes ficam, como no GIF.

- [x] **T17.6** [core] Portal (D42), testes primeiro: cilindro autorado `_authored/warp_portal/column.cylinder` (construtor de efeitos autorados da SPEC-0012; `ring_blue`, raio do anel de dentro, altura e alpha medidos no GIF); linha autorada do 317 com os anéis 0 e 3 pelos assets `_imported/317/0.ring` e `3.ring`, os sons `ef_readyportal` e `ef_portal`, e a coluna com atraso de cerca de 300 ms. Se o CSV não aceitar parte `Ring` autorada apontando para um asset importado, parar e perguntar. (FR-10)
  *Done when:* `ProcedureAssetTests` (ou o teste de entradas autoradas) passa para o cilindro; no preview o 317 mostra os dois anéis e a coluna clara da largura do anel de dentro, como no GIF.

- [x] **T17.7** [quick] Reconferir contra os GIFs, depois das T17.1 a T17.6 e da Fase 13 da SPEC-0015, as nove skills: `SM_MAGNUM`, `MG_SAFETYWALL`, `MG_FROSTDIVER`, `MG_FIREBALL`, `MG_FIREWALL`, `MG_THUNDERSTORM`, `AL_PNEUMA`, `AL_WARP`, `AC_SHOWER`; conferir também que Arremessar Pedra, Lanças de Gelo e Relâmpago continuam como aprovadas. Regenerar a lista. Sem acesso aos GIFs, parar e avisar o owner. (FR-10, spec §5)
  *Done when:* cada uma das nove linhas do `visual-check.md` está `aprovada` ou `reprovada` com o que difere, nenhuma `não conferida`; a linha de `NV_FIRSTAID` não muda.

## Fase 18: Golpe padrão (FR-4, FR-10)

O golpe 0 (`EF_HIT1`) desenhado como no client, e o escuro (180) (plano §4.9, "Golpe padrão"; D43; PLAN-0012 §4.14, D61, D62). Ordem: T18.1, T18.2, T18.3. A T18.2 reimporta (`Import Skill Data`) e commita o gerado com a regra da T9.19.

- [x] **T18.1** [core] Família `hit_spark` (PLAN-0012 §4.14, revisão 2026-12-10, segunda; D61, D62), testes primeiro: `HitSparkParams` em `EffectProcedureParams.cs`, `HitSparkProcedure` e o registro em `EffectProcedures`. PLAN-0012 já descreve o contrato; se faltar algo, parar e perguntar. (FR-10)
  *Done when:* `EffectProcedureTests` cobre o rumo para a outra ponta e o sul sem ela, o anel (passo, alpha, funil, some no tick 10), as faíscas (frente e trás, quique, alpha, rastro de três, cor), a mesma imagem para a mesma moldura, 0 B por escrita, `UsesHitsOf` falso e 50 ticks de duração; o `Editor.log` não tem aviso novo.

- [x] **T18.2** [core] Entradas e dados (D43), depois da T18.1, testes primeiro: `_authored/hit_spark/0.proc` e `180.proc` (`ring_blue.tga`, `particle1`, faíscas brancas e `#141414`, valores em `Doubtful`, escala pelo GIF da Chuva de Flechas); `effects/procedural-hit_spark.csv` com o 0 e o 180; sai a linha do 0 de `success.csv` e o asset `_authored/hit1/flash.quad`; `families/hit_spark.csv` com os dois; a nota do `NPC_DARKNESSATTACK` em `skill-effects/npc-1.csv`. (FR-4, FR-10)
  *Done when:* `ProcedureAssetTests` passa para as duas entradas; os testes `RoSkill*` e `SkillDataReferenceTests` passam; a listagem não mostra o 180 sem linha; no preview o 0 mostra o anel e as faíscas.

- [x] **T18.3** [quick] Reconferir contra os GIFs, depois da T18.2, as skills das primeiras classes e do noviço que tocam o 0 com dano: `SM_BASH`, `MG_NAPALMBEAT`, `MG_SOULSTRIKE`, `MG_THUNDERSTORM`, `MC_MAMMONITE`, `AC_DOUBLE`, `AC_SHOWER`, `AC_CHARGEARROW`, `AL_HOLYLIGHT`, `TF_SPRINKLESAND`, `TF_THROWSTONE`. Uma aprovada que não bater volta a `reprovada` com o motivo. Regenerar a lista. (FR-10, spec §5)
  *Done when:* cada uma das onze linhas do `visual-check.md` está `aprovada` ou `reprovada` com o que difere.

## Fase 19: Cavaleiro (FR-2, FR-5, FR-7, FR-10)

As sete reprovadas do commit `53145bff8` (plano §4.9, "Cavaleiro"; D44 a D49). Ordem: T19.1, depois T19.2 e T19.3 (independentes), e a T19.4 depois delas e da Fase 14 da SPEC-0015. T19.2 e T19.3 reimportam (`Import Skill Data`) e commitam o gerado com a regra da T9.19.

- [x] **T19.1** [core] Contrato de dados (D44, D45, D47), testes primeiro: `SkillEffectRole` ganha `FirstHit` e `Interrupted` no fim do enum, aceitos no `Role` de `skill-effects/` (com `none` por papel) e nunca gerados pela importação; `SkillFlags.NameOnUse` e a coluna `NameOnUse` em todos os `flags/*.csv`; `SkillConstantKey.AutoCounterMsPerLevel` = 400 (Server) em `constants/`; a lista do visual-check escreve os papéis novos (`PrimeiroGolpe`, `Interrompido`). (FR-2, FR-5, FR-7)
  *Done when:* os testes `RoSkill*` cobrem a leitura dos dois papéis, da flag e da constante, e que a importação não produz os papéis novos; os assets existentes não mudam de valor ao reimportar; o `Editor.log` não tem aviso novo.

- [x] **T19.2** [core] Lança Bumerangue (D46), depois da T19.1, testes primeiro: `_authored/projectile/80.proc` (sprite `data\sprite\이팩트\창`, `LaunchTicks` 0/4/8/12, `FlightTicks` 15, sobe 15 RO convertidos como no 24, `Looks` com alpha 254/180/130/80, some a 3 unidades, `HitOnArrival`; escala pelo GIF se a da referência sair fora, valores em `Doubtful`); linha do 80 em `effects/procedural-projectile.csv` (parte 0 procedural; partes 1 a 4 `Sound` `effect/ef_fireball.wav` a 0, 64, 128 e 192 ms); `80` em `families/projectile.csv`; `KN_SPEARBOOMERANG`: `ToTarget 80` e `Hit none` no lugar do `Hit 80`. (FR-4, FR-5, FR-10)
  *Done when:* `ProcedureAssetTests` passa para o 80; `SkillDataReferenceTests` exige `ToTarget 80` e nenhum `Hit` na Lança Bumerangue; no preview saem quatro lanças do conjurador até o alvo, o número com a chegada.

- [x] **T19.3** [quick] Dados das outras seis (plano §4.9, tabela "Cavaleiro"), depois da T19.1: em `skill-effects/swordman.csv`, `KN_PIERCE` `Hit none` e `FirstHit 0`; `KN_BRANDISHSPEAR` `Casting none`, `Target none` e `FirstHit 70` (o `Caster 144` fica); `KN_SPEARSTAB` `Hit 0`; `KN_AUTOCOUNTER` `Interrupted 131` no lugar do `none`; `KN_BOWLINGBASH` `Hit none` e `FirstHit 0`; `KN_CHARGEATK` `Hit 0` e `Hit 1` no lugar do `none`. Em `globals/base.csv`, `perblow-except,KN_BRANDISHSPEAR,none`. `NameOnUse` em `KN_BRANDISHSPEAR` e `KN_BOWLINGBASH`. Em `motions/swordman.csv`, `KN_CHARGEATK` com uso `Attack`. Sai a linha do 149 de `effects/swordman.csv`. Notas com o motivo em cada linha. (FR-2, FR-3, FR-4, FR-5)
  *Done when:* `SkillDataReferenceTests` cobre cada linha acima (e o 149 sem cue); a listagem não mostra conflito novo além dos esperados (autorado vence importado, listado); o `Editor.log` não tem aviso novo.

- [x] **T19.4** [quick] Reconferir contra os GIFs, depois das T19.2 e T19.3 e da Fase 14 da SPEC-0015, as sete: `KN_PIERCE`, `KN_BRANDISHSPEAR`, `KN_SPEARSTAB`, `KN_SPEARBOOMERANG`, `KN_AUTOCOUNTER`, `KN_BOWLINGBASH`, `KN_CHARGEATK`; conferir também que `KN_TWOHANDQUICKEN` e `KN_ONEHAND` continuam aprovadas. Regenerar a lista. O que depende de decisão do owner (a barra do Contra-Ataque) fica anotado, não reprova de novo. (FR-10, spec §5)
  *Done when:* cada uma das sete linhas do `visual-check.md` está `aprovada` ou `reprovada` com o que difere.

## Fase 20: Cavaleiro, segunda conferência (FR-4, FR-5, FR-10)

Pedido do owner sobre as comparações do Cavaleiro (D50 a D53; PLAN-0012 D64, D65; PLAN-0015 D40). Ordem: T20.1, T20.2, depois a T15.1 da SPEC-0015 e a Fase 19 da SPEC-0012, e a T20.3 por último.

- [x] **T20.1** [core] Testes primeiro (D50): `SkillEffectRole.Struck` no fim do enum, aceito no `Role` de `skill-effects/` e nunca gerado pela importação; a lista do visual-check o escreve `GolpeRecebido`. (FR-5)
  *Done when:* os testes `RoSkill*` cobrem a leitura do papel e que a importação não o produz; os assets não mudam de valor ao reimportar.

- [x] **T20.2** [core] Dados (D50 a D53), depois da T20.1: `_authored/hit_spark/100003.proc` (o 0 com `ring_yellow.tga`), linhas em `effects/procedural-hit_spark.csv` e `families/hit_spark.csv`; em `skill-effects/swordman.csv`, `KN_PIERCE` `FirstHit 100003`, `KN_SPEARSTAB` `Hit 100003`, `KN_BRANDISHSPEAR` `Struck 70` no lugar do `FirstHit 70`, `KN_CHARGEATK` só `Hit 1`; no `80.proc`, sem `HitOnArrival` e `RiseCells` 1,4. Reimportar e commitar o gerado. (FR-4, FR-5)
  *Done when:* `ProcedureAssetTests` passa para o 100003 e o 80; `SkillDataReferenceTests` cobre as linhas; o `Editor.log` não tem aviso novo.

- [x] **T20.3** [quick] Refazer as sete comparações do Cavaleiro (Brandir Lança com o cavaleiro montado, como o GIF) e conferir ordem, altura, tempo, alfa, cor e montaria; atualizar o `visual-check.md` e regenerar a lista; rerenderizar uma amostra das aprovadas das primeiras classes afetadas pela ordem e pela altura. (FR-10, spec §5)
  *Done when:* as sete linhas estão `aprovada` ou `reprovada` com o que difere, e a amostra está anotada.

## Fase 21: Cavaleiro, terceira conferência (FR-10)

- [x] **T21.1** [quick] Depois das Fases 20 da SPEC-0012 e 16 da SPEC-0015: refazer as sete comparações em `compare-kn3` com arma (lança nos cavaleiros dos GIFs de lança, espada nas cavaleiras) e a ação de ataque pela regra do jogo (`AttackMotions`), e conferir cada uma contra todos os pontos do owner (ordem, cabeça, altura, tempo, alfa, cor, montaria, ação, direção); atualizar o `visual-check.md` e regenerar a lista. (FR-10, spec §5)
  *Done when:* as sete linhas estão `aprovada` ou `reprovada` com o que difere.

---

## Fase 22: Reconferência em Gamma (FR-10)

- [x] **T22.1** [quick] Depois das Fases 21 da TASKS-0012 e 12 da TASKS-0009: refazer as comparações do Cavaleiro (as nove) e de uma amostra das aprovadas das classes 1 com efeito, em `compare-gamma`, conferindo ordem, cabeça, altura, velocidade, alfa, cor, direção, ação pela arma e montaria; atualizar o `visual-check.md` e regenerar a lista. (FR-10, spec §5)
  *Done when:* cada skill rerenderizada tem a comparação e a observação citando esta tarefa; as não conferidas estão listadas na nota da tarefa.
  *Status:* concluída para 15 skills, renderizadas em Linear e em Gamma no mesmo palco e comparadas com o GIF (`compare-gamma/compare-<IdName>.png`, fora do repositório). Aprovadas: `KN_PIERCE`, `KN_SPEARBOOMERANG`, `KN_TWOHANDQUICKEN`, `KN_ONEHAND`, `KN_CHARGEATK`, `SM_BASH`, `SM_MAGNUM`, `MC_MAMMONITE`, `AC_DOUBLE`, `TF_STEAL`. Reprovadas (diferenças que não são do espaço de cor, no BACKLOG): `KN_BRANDISHSPEAR` e `KN_BOWLINGBASH` (ciclo do lock-on 60), `KN_SPEARSTAB` (fim do 150), `KN_AUTOCOUNTER` (golpe no uso), `AL_HEAL` (duração do 312). Três alinhamentos da T21.1 estavam errados e foram refeitos pelo nome no GIF: Contra-Ataque (uso no quadro 6), Impacto de Tyr (26) e Avanço Ofensivo (15). Não reconferidas em Gamma (aprovadas antes, com efeito): `SM_PROVOKE`, `SM_ENDURE`, `MG_NAPALMBEAT`, `MG_SAFETYWALL`, `MG_SOULSTRIKE`, `MG_COLDBOLT`, `MG_FROSTDIVER`, `MG_STONECURSE`, `MG_FIREBALL`, `MG_FIREWALL`, `MG_FIREBOLT`, `MG_LIGHTNINGBOLT`, `MG_THUNDERSTORM`, `AL_PNEUMA`, `AL_WARP`, `AL_INCAGI`, `AL_DECAGI`, `AL_HOLYWATER`, `AL_CRUCIS`, `AL_ANGELUS`, `AL_BLESSING`, `AL_CURE`, `AL_HOLYLIGHT`, `AC_CONCENTRATION`, `AC_SHOWER`, `AC_CHARGEARROW`, `TF_DETOXIFY`, `TF_HIDING`, `TF_POISON`, `TF_SPRINKLESAND`, `TF_THROWSTONE`, `MG_ENERGYCOAT`, `MC_CARTREVOLUTION`, `MC_LOUD` (Lanças de Gelo, Bênção e Luz Divina foram renderizadas, sem comparação).

## Fase 23: Bruxo (FR-4, FR-5, FR-10)

As doze reprovadas do commit `7b9f0a0e0` (plano §4.9, "Bruxo"; D54 a D58). Começa só depois que a sessão da luz dos mapas (SPEC-0006) terminar de mexer em shaders. T23.1 primeiro; T23.2 a T23.7 independentes; T23.8 por fim. Cada task de dados ou de asset reimporta (`Import Skill Data`) e commita o gerado com a regra da T9.19.

- [ ] **T23.1** [quick] Dados (D54): em `skill-effects/mage.csv`, `Target` = `none` em `WZ_FIREPILLAR`, `WZ_SIGHTRASHER`, `WZ_METEOR`, `WZ_VERMILION`, `WZ_EARTHSPIKE` e `WZ_HEAVENDRIVE`; `FirstHit` 79 em `WZ_EARTHSPIKE`; `WZ_FIREPILLAR` com `Hit none` e `FirstHit` 96 e 97; `WZ_FROSTNOVA` com `Caster none` e `Success none`. Em `globals/base.csv`, `aura,2` = 56, `aura,4` = 57 e o 1006 do `perblow-except` vira `none`. Apagar as linhas repetidas do `mage.csv` que contrariem. (FR-4, FR-5)
  *Done when:* os testes `RoSkill*` e `SkillDataReferenceTests` passam e a lista mostra os papéis acima.
- [ ] **T23.2** [core] Pedra e gelo na família `spike_line` (D55), testes primeiro: entradas 74 (três espinhos por célula, que ficam com a unidade), 79 (um no centro e seis em volta) e 142 (campo de 25 que sobe e afunda), de `prims/stone.rs` (`ice_wall`, `earth_spike`, `heavens_drive`), em `effects/` e `families/`, na escala dos GIFs; o 74 e o 142 mantêm som e tremor. (FR-4, FR-10)
  *Done when:* os testes da família e `ProcedureAssetTests` passam; no preview as três skills mostram os espinhos do GIF.
- [ ] **T23.3** [core] Supernova e Coluna de Fogo (D55), testes primeiro: 62 em `layered_parts` (`prims/sight.rs`: 64 sprites em quatro ondas e o anel amarelo) e 138 em `rising_bands` (funis de `prims/walls.rs`), este também na unidade 0x87; o 62 mantém o som. (FR-4, FR-10)
  *Done when:* `ProcedureAssetTests` passa; no preview as bolas de fogo se abrem do conjurador e a coluna fina fica com a armadilha.
- [ ] **T23.4** [core] Esfera d'Água (D55): 117 em `projectile` (`prims/waterball.rs`, sprite `Waterball`, uma por pacote); `WZ_WATERBALL` com `Caster none`, `ToTarget 117`, `Hit` pelo estouro branco do GIF (o 0, se for o anel) e `BeforeHit 116` mantido só se o GIF o mostrar. (FR-4, FR-10)
  *Done when:* no preview saem gotas brancas que chegam ao alvo, uma por golpe, com o estouro.
- [ ] **T23.5** [core] O 51 (D56) e o golpe de Júpiter: entrada procedural do 51 com os estilhaços e a fumaça da referência no lugar de `_authored/coldhit/ice.quad`; conferir o 94 e o `Hit 0` de `WZ_JUPITEL` contra o GIF e trocar o que desenha o arco branco. (FR-4, FR-10)
  *Done when:* no preview Congelar, Nevasca e Júpiter não mostram quadrado nem arco; Lanças de Gelo continua como aprovada.
- [ ] **T23.6** [core] O 12: comparar o `12.proc` no golpe e no cast com `bloom` (`effects.rs`) e com os GIFs de Júpiter, Supernova, Congelar e Coluna de Pedra; acertar alpha e duração. Se a causa não estiver nos parâmetros, parar e perguntar. Os riscos brancos de Congelar: se a referência os desenha, portar; se não, registrar. (FR-10)
  *Done when:* o conjurador fica visível dentro do clarão e a aura de cast de uma skill aprovada continua igual.
- [ ] **T23.7** [core] Marcador de célula pela área (D57), testes primeiro: linhas `castarea` em `globals/base.csv` para as skills de chão com área de `ground_areas.txt`, `SkillDatabase.CastAreaCells(skill)` e a escala no marcador em `SkillTimeline.StartCastEffects`. (SPEC-0015 FR-5; FR-10)
  *Done when:* os testes de `SkillDatabase` e `SkillTimeline` passam; no preview o quadrado da Nevasca é maior que o da Barreira de Gelo, como nos GIFs.
- [ ] **T23.8** [quick] Reconferir as doze contra os GIFs, regenerar a lista e conferir que Lanças de Gelo e as aprovadas com aura de terra ou vento continuam iguais. (FR-10, spec §5)
  *Done when:* cada uma das doze linhas está `aprovada` ou `reprovada` com o que difere.

## Fase 24: Caçador (FR-4, FR-5, FR-10; SPEC-0015 FR-10, FR-11)

As treze reprovadas do commit `47d4aab42` (plano §4.9, "Caçador"; D59 a D63). Começa só depois que a sessão da luz dos mapas (SPEC-0006) terminar. T24.1 primeiro; T24.2 antes da T24.3; T24.4 independente; T24.5 por fim. Dados e assets: reimportar e commitar o gerado com a regra da T9.19.

- [ ] **T24.1** [quick] Dados: em `flags/archer.csv`, `HideCastAura` em `HT_LANDMINE`, `HT_BLASTMINE`, `HT_CLAYMORETRAP` e `HT_BLITZBEAT`; em `skill-effects/archer.csv`, `Casting none` nas armadilhas e no `HT_BLITZBEAT`, `HT_POWER,Hit,,1`, e no Ataque Aéreo `Target none`, `Hit none`, `FirstHit 115`. (FR-5; D54, D61)
  *Done when:* os testes `RoSkill*` e `SkillDataReferenceTests` passam e a lista mostra os papéis.
- [ ] **T24.2** [core] Modelos das armadilhas (D59), testes primeiro: importar os modelos de `외부소품` que faltam (só `트랩01` está importado), tabela `unit-models/`, `SkillDatabase.GroundUnitModel(type)`, vista que instancia e devolve ao pool, sem marcador para esses tipos. (FR-5; SPEC-0015 FR-11)
  *Done when:* os testes de importação, de `SkillDatabase` e da vista passam; no preview cada armadilha aparece na célula, do tamanho do GIF, e some com a unidade.
- [ ] **T24.3** [core] Disparo (D60), testes primeiro: `UNIT_LOOK_CHANGE` de uma unidade de skill muda o tipo; `globals` `trap` com as cinco linhas; efeito na célula; animação do modelo; `Hit none` em `HT_BLASTMINE`, `HT_CLAYMORETRAP`, `HT_FREEZINGTRAP`, `HT_SANDMAN` e `HT_FLASHER`. Conferir contra o GIF o que a Atordoante mostra (97) e como a Instalar Armadilha se fecha; se não bater, parar e perguntar. (SPEC-0015 FR-10, FR-11)
  *Done when:* os testes de `SkillUnits` e `SkillTimeline` passam; no preview cada disparo sai da armadilha, uma vez.
- [ ] **T24.4** [core] Efeitos 115, 99 e 119 em `layered_parts` (D62), testes primeiro, na escala dos GIFs e com os sons do `effects.txt`. (FR-4, FR-10)
  *Done when:* `ProcedureAssetTests` passa; no preview aparecem os riscos e o anel do Ataque Aéreo, o clarão da Luminosa e o anel de nuvens do Alerta.
- [ ] **T24.5** [quick] Reconferir as treze contra os GIFs (com a placa da Armadilha Escorregadia) e regenerar a lista. (FR-10, spec §5)
  *Done when:* cada uma das treze linhas está `aprovada` ou `reprovada` com o que difere.

## Fase 25: Sacerdote (FR-4, FR-5, FR-10)

As reprovadas do commit `039a8c1e2` (seis, depois de D67 e D68) (plano §4.9, "Sacerdote"; D64 a D68). Começa só depois que a sessão da luz dos mapas (SPEC-0006) terminar. T25.1 a T25.4 independentes; T25.5 por fim. Dados e assets: reimportar e commitar o gerado com a regra da T9.19.

- [ ] **T25.1** [quick] Dados: `PR_SANCTUARY` com `Ground 83` (mantendo `Ground 319`) e `Target none`; `PR_MAGNUS` com `Target none` e `Ground 113` (mantendo `Ground 318`). (FR-5; D64)
  *Done when:* os testes `RoSkill*` passam; no preview o 83 e o 113 tocam uma vez, na célula.
- [ ] **T25.2** [core] Caixas 318 e 319 e estouro 82 (D65), testes primeiro, com os valores do rustnarok. (FR-4, FR-10)
  *Done when:* `ProcedureAssetTests` passa; no preview as caixas ficam em cada célula enquanto a unidade existe e o 82 mostra raios e anel.
- [ ] **T25.3** [core] Achar a origem da sombra no chão da Lex Divina e do Esconjurar. (FR-10)
  *Done when:* a sombra está portada, ou o owner decidiu o que fazer com a diferença.
- [ ] **T25.4** [core] Conferir o `aspersio.str` e o `lexaeterna.str` do GRF contra os importados (camadas, quadros, tempo) e achar a origem dos brilhos do Aspersio. (FR-4, FR-10)
  *Done when:* cada diferença está corrigida ou registrada na lista com a causa.
- [ ] **T25.5** [quick] Reconferir as seis contra os GIFs, com fundo da cor do chão do GIF, e regenerar a lista. (FR-10, spec §5)
  *Done when:* cada linha está `aprovada` ou `reprovada` com o que difere.

## Fase 26: Ferreiro (FR-4, FR-5, FR-10)

As quatro reprovadas do commit `233a39387` (plano §4.9, "Ferreiro"; D69 a D71). Mesma espera da Fase 25. T26.1 a T26.3 independentes; T26.4 por fim.

- [ ] **T26.1** [core] 98 com raios e brilhos (D69), testes primeiro; `BS_ADRENALINE2` com `Target 98`. (FR-4, FR-5, FR-10)
  *Done when:* `ProcedureAssetTests` e `RoSkill*` passam; no preview as duas Adrenalinas mostram o do GIF.
- [ ] **T26.2** [core] 128 com o anel (D70), testes primeiro. (FR-4, FR-10)
  *Done when:* os testes passam; no preview o anel abre do conjurador como no GIF.
- [ ] **T26.3** [core] Linha autorada mantém o `Shake` importado (D71), testes primeiro. (FR-4, FR-5)
  *Done when:* os testes de `RoSkill*` passam e os ids 90 e 102 têm a parte `Shake` na tabela.
- [ ] **T26.4** [quick] Reconferir as quatro e regenerar a lista; o `Resultado` do Martelo de Thor considera o tremor pelo indicador do preview. (FR-10, spec §5)
  *Done when:* cada linha está `aprovada` ou `reprovada` com o que difere.

## Fase 27: Mercenário (FR-4, FR-5, FR-10; SPEC-0015 FR-10)

As seis reprovadas do commit `31adabe70` (plano §4.9, "Mercenário"; D72 a D76). Mesma espera da Fase 25. T27.1 depois da T27.2 e da T26.2; T27.2 a T27.4 independentes; T27.5 por fim. Dados e assets: reimportar e commitar o gerado com a regra da T9.19.

- [ ] **T27.1** [quick] Dados: `AS_SONICBLOW` com `Target none` e `Struck 143`; `AS_VENOMDUST` com `Target none` e `Ground 124` no lugar de `Ground 171`; `AS_VENOMKNIFE` com `Caster 600` e `BeforeHit none`. (FR-5; D72, D73, D75)
  *Done when:* os testes `RoSkill*` passam; no preview o 143 toca uma vez e sai uma faca só.
- [ ] **T27.2** [core] 171, 125, 123 e 600 nas famílias existentes (D73 a D75), testes primeiro, com os valores do rustnarok; o 121 usa o anel da T26.2. (FR-4, FR-10)
  *Done when:* `ProcedureAssetTests` passa; no preview aparecem os sopros, os brilhos, o trem de espinhos na direção do alvo e a faca.
- [ ] **T27.3** [core] Pacote de dano com nível -2 sem o papel `Target` (D76), testes primeiro; conferir como o parser entrega o nível negativo. (SPEC-0015 FR-10)
  *Done when:* os testes de `SkillTimeline` passam: nível -2 mostra o número sem o 129; nível -1 mostra os dois.
- [ ] **T27.4** [core] Achar a origem do 122, do 132 e do tom vermelho do Sonic Blow. (FR-4, FR-10)
  *Done when:* estão portados, ou o owner decidiu o que fazer com a diferença.
- [ ] **T27.5** [quick] Reconferir as seis contra os GIFs e regenerar a lista. (FR-10, spec §5)
  *Done when:* cada linha está `aprovada` ou `reprovada` com o que difere.

## Fase 28: Templário (FR-4, FR-5, FR-10)

As dez reprovadas do commit `78fa040c2` (plano §4.9, "Templário"; D77 a D82). Mesma espera da Fase 25. T28.1 depois da T28.4; T28.2 a T28.6 independentes; T28.7 por fim. Dados e assets: reimportar e commitar o gerado com a regra da T9.19.

- [ ] **T28.1** [quick] Dados: `CR_HOLYCROSS` com `Target none` e `Struck 245`; `CR_GRANDCROSS` e `CR_SHIELDBOOMERANG` com `Target none`, mantendo o `Caster`. (FR-5; D78 a D80)
  *Done when:* os testes `RoSkill*` passam; no preview o 245 toca uma vez, no pacote, o 226 só no conjurador e sai um escudo só.
- [ ] **T28.2** [core] Muros do 222 e do 252 e tubos do 248, testes primeiro, com os valores do rustnarok; o str do 248 continua. (FR-4, FR-10; D77)
  *Done when:* `ProcedureAssetTests` passa; no preview aparecem os cilindros preto e amarelo e a coluna de luz com o anjo.
- [ ] **T28.3** [core] Cruz do 226 e esfera do 336. (FR-4, FR-10; D77)
  *Done when:* os dois aparecem como no GIF, ou o owner decidiu o que fazer sem família que sirva.
- [ ] **T28.4** [core] Escudo do 249 em `projectile`, com ida, volta e cópias. (FR-4, FR-10; D79)
  *Done when:* os testes da família passam e no preview o escudo vai ao alvo e volta.
- [ ] **T28.5** [core] Altura do 246 e do 251 contra os GIFs, num palco com a câmera conferida pela altura do boneco. (FR-10; D81)
  *Done when:* a altura confere, ou a causa está descrita e levada ao owner.
- [ ] **T28.6** [core] Tinta de corpo para o 599, o piscar e o tremor do 602 (D92) e o tom do Sonic Blow (T27.4): proposta ao owner antes de código. (FR-10; D82)
  *Done when:* o owner decidiu; se aprovada, os clarões aparecem no preview.
- [ ] **T28.7** [quick] Reconferir as dez contra os GIFs e regenerar a lista. (FR-10, spec §5)
  *Done when:* cada linha está `aprovada` ou `reprovada` com o que difere.

## Fase 29: Monge (FR-4, FR-5, FR-10)

As nove reprovadas do commit `e4452a017` (plano §4.9, "Monge"; D83 a D88). Mesma espera da Fase 25. T29.1 a T29.5 independentes; T29.6 por fim. Dados e assets: reimportar e commitar o gerado com a regra da T9.19.

- [ ] **T29.1** [quick] Dados: `MO_BALKYOUNG` com `Attack` em `motions` e `Hit 0`; `MO_CHAINCOMBO` com `Target none`, `Caster none` e `Struck 262, 263, 273`; `MO_COMBOFINISH` com `Target none` e `Struck 263, 330`. (FR-4, FR-5; D83, D84)
  *Done when:* os testes `RoSkill*` passam; no preview o monge dá o golpe com a soqueira e os efeitos do combo tocam uma vez.
- [ ] **T29.2** [core] 261, 264, 265, 267 e o tremor do 330, testes primeiro, com os valores do rustnarok. (FR-4, FR-10; D85)
  *Done when:* `ProcedureAssetTests` passa e cada um aparece no preview, ou o owner decidiu o que fazer sem família que sirva.
- [ ] **T29.3** [core] Altura, alfa e duração do 253 pelo GIF. (FR-10; D86)
  *Done when:* as cortinas conferem sobre fundo verde.
- [ ] **T29.4** [core] Origem do 254, do 514, do tamanho dos riscos do efeito 1 e das posições e da luz do 328. (FR-4, FR-10; D87)
  *Done when:* cada um está corrigido, ou o owner decidiu o que fazer.
- [ ] **T29.5** [core] Poses do Impacto Psíquico e do Disparo de Esferas no `UnitView` do client contra os GIFs. (FR-5, FR-10; D88)
  *Done when:* as poses conferem, ou a diferença está descrita e levada ao owner.
- [ ] **T29.6** [quick] Reconferir as nove contra os GIFs e regenerar a lista. (FR-10, spec §5)
  *Done when:* cada linha está `aprovada` ou `reprovada` com o que difere.

## Fase 30: Sábio (FR-4, FR-5, FR-10)

As dez reprovadas do commit `1d51cf1ba` (plano §4.9, "Sábio"; D89 e D90). Mesma espera da Fase 25. T30.1 a T30.3 independentes; T30.4 por fim, depois da T23.1. Dados e assets: reimportar e commitar o gerado com a regra da T9.19.

- [ ] **T30.1** [quick] Dados: `HideCastAura` nos `flags` de `SA_ELEMENTWATER`, `SA_ELEMENTGROUND`, `SA_ELEMENTFIRE`, `SA_ELEMENTWIND` e de toda outra skill cujo papel `Casting` é 12 ou 54 a 59, sem apagar as marcas que a skill já tenha. (FR-5; D90)
  *Done when:* no cast de cada uma toca uma aura só, a do papel `Casting`.
- [ ] **T30.2** [core] Anéis de célula 239, 240 e 241 e quadrado do 242, testes primeiro, com os valores de `prims/sage.rs`. (FR-4, FR-10; D89)
  *Done when:* cada célula da unidade mostra o desenho enquanto a unidade existe e some com ela, conferido no palco contra o GIF.
- [ ] **T30.3** [core] Fitas do 225, 236, 237 e 238 no conjurador, testes primeiro, com os valores de `prims/sage.rs`. (FR-4, FR-10; D89)
  *Done when:* as quatro fitas abrem e somem no cast de cada área, com a textura de cada uma, conferidas contra o GIF.
- [ ] **T30.4** [quick] Reconferir as dez do Sábio contra os GIFs, mais a Fúria Interior e o Punho de Asura (afetados pela T30.1), e regenerar a lista. (FR-10, spec §5)
  *Done when:* as linhas estão preenchidas e o owner recebeu as imagens.

## Fase 31: Arruaceiro (FR-4, FR-5, FR-10)

As seis reprovadas do commit `81d3e0f01` (plano §4.9, "Arruaceiro"; D91 a D95). Mesma espera da Fase 25. T31.1 a T31.4 independentes; T31.5 por fim, depois da T28.6. Dados e assets: reimportar e commitar o gerado com a regra da T9.19.

- [ ] **T31.1** [quick] Dados: `RG_CLOSECONFINE` com `Attack` em `motions`. (FR-5; D93)
  *Done when:* o uso toca o ataque com a arma equipada.
- [ ] **T31.2** [core] Moedas do 274, faíscas do 275 e riscos do 276, testes primeiro, com os valores do rustnarok. (FR-4, FR-10; D91)
  *Done when:* os três aparecem no palco, no instante e na cor do GIF.
- [ ] **T31.3** [core] Texto do Graffiti: levantar o pacote da unidade e a fonte e propor ao owner. (FR-10; D94)
  *Done when:* o owner decidiu como o texto é desenhado.
- [ ] **T31.4** [core] Pose do Graffiti, instante do ataque do Ataque Surpresa e anel do golpe no Rapto, no `UnitView` do client contra os GIFs. (FR-5, FR-10; D95)
  *Done when:* cada diferença tem a causa registrada, e o owner decidiu sobre o anel.
- [ ] **T31.5** [quick] Reconferir as seis contra os GIFs e regenerar a lista. (FR-10, spec §5)
  *Done when:* as linhas estão preenchidas e o owner recebeu as imagens.

## Fase 32: Aura de cast por skill (FR-5, FR-10)

Plano §4.9, "Aura de cast por skill" (D96). Mesma espera da Fase 25. Vem antes das Fases 33 e 34. Dados e assets: reimportar e commitar o gerado com a regra da T9.19.

- [ ] **T32.1** [core] 342 em `rising_bands`, testes primeiro, com os valores do rustnarok. (FR-5, FR-10; D96)
  *Done when:* a aura rosa aparece no palco.
- [ ] **T32.2** [core] Levantar o `cast` do `effects.txt` das skills cobertas, comparar com os GIFs e aplicar `HideCastAura` e `Casting` onde confirma. (FR-5, FR-10; D96)
  *Done when:* cada skill alterada toca no cast só a aura do GIF, e a lista das alteradas foi mostrada ao owner.

## Fase 33: Alquimista (FR-4, FR-5, FR-10)

As vinte reprovadas do commit `8a118e575` (plano §4.9, "Alquimista"; D97 a D99, D104). Mesma espera da Fase 25. T33.1 a T33.4 independentes; T33.5 por fim, depois da Fase 32. A tinta de corpo segue a T28.6.

- [ ] **T33.1** [quick] Dados: `CR_SLIMPITCHER` com `Attack` em `motions`; o 541 no papel *sucesso*. (FR-5; D97)
  *Done when:* o arremesso toca com a arma e o 541 toca num uso sem dano.
- [ ] **T33.2** [core] Frascos arremessados (298, 299, 541, Arremesso de Poção Menor e Demonstração Ácida) em `projectile`, testes primeiro. (FR-4, FR-10; D97)
  *Done when:* cada frasco voa no instante do GIF.
- [ ] **T33.3** [core] 300, o resto do 220, o estouro roxo e as nuvens 573 a 575, testes primeiro. (FR-4, FR-10; D98)
  *Done when:* cada um aparece no palco, ou o owner decidiu o que fazer sem família que sirva.
- [ ] **T33.4** [core] Escala da chama da Demonstração, medida no palco. (FR-10; D104)
  *Done when:* a altura confere com o GIF, ou a causa foi levada ao owner.
- [ ] **T33.5** [quick] Reconferir as vinte contra os GIFs e regenerar a lista. (FR-10, spec §5)
  *Done when:* as linhas estão preenchidas e o owner recebeu as imagens.

## Fase 34: Bardo e Odalisca (FR-4, FR-5, FR-10)

As reprovadas dos commits `c2ce3580d` e `8849562d4` (plano §4.9, "Bardo e Odalisca"; D100 a D104). Mesma espera da Fase 25. T34.1 a T34.4 independentes; T34.5 por fim, depois da Fase 32.

- [ ] **T34.1** [quick] Dados: linha do 840 em `performer_cones`; `Caster 843` em `BA_DISSONANCE` e `DC_UGLYDANCE`; `Hit 0` em `BA_MUSICALSTRIKE` e `DC_THROWARROW`. (FR-4, FR-5; D100, D101)
  *Done when:* os testes `RoSkill*` passam, e os cones e o golpe aparecem no palco.
- [ ] **T34.2** [core] 606, 607 e os riscos do 848, testes primeiro, com os valores do rustnarok. (FR-4, FR-10; D102)
  *Done when:* anéis, corações e riscos conferem com os GIFs.
- [ ] **T34.3** [core] Brilho depois dos cones como no GIF: tinta de corpo do D82, com cor, instante e duração medidos nos GIFs. (FR-10; D103)
  *Done when:* o brilho confere nas onze skills.
- [ ] **T34.4** [quick] Substituída pela Fase 35.
  *Done when:* nada a fazer.
- [ ] **T34.5** [quick] Reconferir as reprovadas do Bardo e da Odalisca contra os GIFs e regenerar a lista. (FR-10, spec §5)
  *Done when:* as linhas estão preenchidas e o owner recebeu as imagens.

## Fase 35: Animação do conjurador (FR-4, FR-5, FR-10)

Plano §4.9, "Animação do conjurador" (D105 a D107). Mesma espera da Fase 25. Vem antes da reconferência das Fases 25 a 34.

- [ ] **T35.1** [core] **Antes do código, pesquisar skill por skill a pose em que o personagem fica depois do uso** (owner, 2026-12-11): varia de skill para skill. Heal, Increase AGI e Blessing voltam à pose parada; Kyrie Eleison, se bem lembrado, fica em pose de combate (a confirmar). Depois, testes primeiro: a ação toca inteira e o jogador termina na pose da skill; emendar o FR-4 da SPEC-0015 no mesmo commit. (FR-5; D105)
  *Done when:* os testes de `CombatTimeline` passam e a ação não é cortada no palco.
- [ ] **T35.2** [core] Coluna do tempo do último quadro em `motions` e no `SkillMotion`, testes primeiro; canções, danças, conjuntos e os dois arremessos. (FR-4, FR-5; D106)
  *Done when:* a pose dura como no GIF e acaba ao andar ou agir.
- [ ] **T35.3** [quick] Dados: `Cast`, `Use` e fatia das skills da tabela do plano. (FR-5; D107)
  *Done when:* os testes `RoSkill*` passam e as poses conferem com os GIFs.

## Verificação de cobertura dos FRs

| FR | Tasks |
|---|---|
| FR-1 | T0.3, T2.2, T2.5 a T2.7, T5.1 a T5.3, T8.1 |
| FR-2 | T0.2, T1.1 a T1.3, T2.3, T2.4, T2.5, T2.6, T3.1, T3.2, T4.1, T4.2, T7.1, T7.3 a T7.14, T8.1, T12.1, T19.1, T19.3 |
| FR-3 | T1.1 a T1.3, T2.5, T2.6, T3.1, T3.2, T4.1, T4.2, T7.1 a T7.14, T8.1, T19.3 |
| FR-4 | T1.1 a T1.3, T3.1, T3.2, T4.1, T4.3, T7.3 a T7.14, T8.1, T9.3, T9.6, T9.10, T9.13, T9.14, T10.1 a T10.9, T17.1, T17.4, T17.5, T18.2, T19.2, T19.3, T20.2, T25.2, T25.4, T26.1 a T26.3, T27.2, T27.4, T28.2 a T28.4, T29.1, T29.2, T29.4, T30.2, T30.3, T31.2, T33.2, T33.3, T34.1, T34.2, T35.2 |
| FR-5 | T1.1 a T1.3, T2.5, T2.6, T3.1, T3.2, T4.1, T4.3, T7.2 a T7.14, T8.1, T9.3, T9.7, T9.13, T9.15, T9.16, T10.10, T13.4, T13.5, T13.7, T14.2, T16.1, T16.2, T17.1, T17.2, T17.4, T19.1 a T19.3, T20.1, T20.2, T25.1, T26.1, T26.3, T27.1, T28.1, T29.1, T29.5, T30.1, T31.1, T31.4, T32.1, T32.2, T33.1, T34.1, T34.4, T35.1 a T35.3 |
| FR-6 | T1.1 a T1.3, T2.1, T2.2, T4.1, T4.2, T7.1, T8.1 |
| FR-7 | T1.1 a T1.3, T3.1, T3.2, T4.1, T4.2, T4.3, T7.1, T8.1, T19.1 |
| FR-8 | T3.1, T3.2, T4.1 a T4.4, T5.1, T5.2, T7.3 a T7.14, T8.1, T8.2, T9.9, T9.11, T9.12, T13.2 |
| FR-9 | T0.1, T0.2, T2.3, T2.7, T4.1, T5.1, T5.3, T5.4, T6.1, T8.2, T12.7 |
| FR-10 | T9.8, T9.9, T10.1 a T10.11, T11.1, T12.5, T12.6, T12.8, T13.1, T13.2, T13.6, T14.3, T14.4, T14.5, T15.1, T16.2, T17.3 a T17.7, T18.1 a T18.3, T19.2, T19.4, T20.3, T21.1, T23.1 a T23.8, T24.1 a T24.5, T25.2 a T25.5, T26.1, T26.2, T26.4, T27.2 a T27.5, T28.2 a T28.7, T29.2 a T29.6, T30.2 a T30.4, T31.2 a T31.5, T32.1, T32.2, T33.2 a T33.5, T34.2 a T34.5, T35.1 a T35.3 |
| FR-11 | T9.1 a T9.19, T10.1, T10.9, T10.10, T12.5, T12.6, T12.8, T14.1 |
| FR-12 | T12.2, T12.3, T12.4, T12.7 |
| spec §5 (conferência visual, não é FR) | T12.1, T12.5 a T12.8, T13.3, T17.7, T18.3, T19.4, T20.3, T21.1 |

FRs sem cobertura: nenhum.

---

## Aceitação pelo dono (não são tasks)

Informativo. Isto não são tasks: sem ids, sem tags, sem checkboxes, e o `/sdd-exec` nunca os lê como trabalho. O dono os verifica à mão após a implementação, quando pedido.

- Revisar as linhas dos critérios de sucesso (spec §5) e as linhas Lead dos jobs cobertos no Skill Data Viewer, e limpar suas flags `ToCheck` nos CSVs.
- Revisar as linhas Lead no jogo quando a SPEC-0015 as executar.
- Confirmar o mapeamento causa-para-chave das recusas marcado "a verificar" (FR-6).
- Confirmar a ação do cursor de alvo (10, FR-7) no ACT de cursores.
- Verificação em jogo do FR-10 com o Mage (Napalm Beat, Soul Strike, Cold Bolt, Frost Diver, Fire Ball, Fire Bolt): aura no cast, efeito no conjurador, alvo ou célula, sem placeholder e sem "is not in the effect table" no log. Depende da SPEC-0015 FR-16.
- Conferir no preview da SPEC-0012 as pastas `_imported/<id>/` e as entradas `.proc` do conjunto de verificação.
- Confirmar o visual do cone de bolhas da música (843) e do Frost Diver (27, 28): são portados da referência e estão marcados "a verificar".
- Conferência visual das skills ativas (spec §5): conferir cada linha de `docs/specs/0014-skill-data/visual-check.md` contra o GIF da cópia local `docs/specs/0014-skill-data/gifs/<IdName>.gif` (origem em `gifs/index.csv`) e preencher só as colunas `Resultado` e `Observação`. A verificação em jogo depende da SPEC-0015; a spec fecha só com todas aprovadas.

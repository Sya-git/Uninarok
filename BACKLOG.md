# BACKLOG

Itens que saíram do escopo de uma spec fechada. Cada linha diz de onde veio.

## SPEC-0014 (dados de skill)

- **Efeitos sem entrada.** A listagem mostra cerca de 430 ids de efeito de skill sem linha em `effects/`. Causas: partes 3D, sprite (o plano não define a chave de asset de uma parte Sprite), função, só som, ou sem entrada na tabela de origem. Os da SPEC-0015 que ainda faltam: 1 (EF_HIT2, Bash e Double Strafe), 11 (Endure), 31 (Fire Bolt), a parte do meio do 17 (esfera de fogo) e o visual do 51 (aproximado, `Doubtful`). Vale uma entrada na SPEC-0012 para um tipo de parte Sprite e outro para funções.
- **Estados de ator.** Só 6 dos 46 `ST_*` têm linha em `actor-states/`. `ST_NINJASKILL2` e `ST_NINJAREADY` não têm valor de `SkillAction`; precisa de decisão do dono ou de um valor novo no enum.
- **Recusas.** 16 das 18 causas de `useskill_fail_cause` sem chave de mensagem; mapear só onde o texto en-US disser claramente o mesmo.
- **Efeitos globais.** 41 unidades de chão e as de 4º job mapeiam para efeitos com chave de texto, sem id numérico; não autoradas. Efeitos por golpe sem nome no `effectid.lub`: 43, 49, 144, 441, 454, 548, 768, 771, 911.
- **Motions.** Músicas e danças usam `Use=Skill` com fatia de 1 frame (aproximação); skills do Monk usam o padrão do jogador, porque a tabela é por tipo de conjurador e não por job; `SN_SIGHT` sem linha (a ação `ACTION` não existe em `SkillAction`); `FastMove` só em `NJ_SHADOWJUMP` e `MO_BODYRELOCATION`.
- **Valores a rever pelo dono** (todos `Lead`, `ToCheck 1`): pose de cast do doram (suposta igual à do jogador); as 8 constantes `Unknown` da barra de cast; contagens do plano que o servidor contradiz (merchant 65 contra 63, Super Novice 50 contra 49, guild 16 contra 18, D13).
- **Nomes coreanos de STR** (`디스펠`, `매직로드`, `소울번`, `트랙킹`, `불스아이`, `폭염룡`, `빙정락`, `버서크`, `연환`) decodificados da tabela de origem: conferir que o GRF os acha.
- **Regra inventada para a SPEC-0015:** skill de suporte em monstro exige Shift; confirmar.
- **Incerteza da T5.2:** se a segunda importação não escreve nada (igualdade de `EditorJsonUtility` entre assets novos e recarregados), e a suposição de número de linha nos testes de proveniência (cabeçalho = linha 1).
- **Menus e viewer:** revisão do dono no `Skill Data Viewer` (critério 3 do §5) ainda por fazer.
- **Fora da spec, vistos na suíte EditMode:** `PacketTableTests.TestFixture_IsTheSameFileAsTheDocsFixture` (diferença CRLF no fixture) e três testes com timeout de 180 s (`RsmReferenceConversionTests.BatchOverTheWholeModelFolder...`, `RsmWriterTests.ThousandNodesWithOneTexture...`, `RoMapReferenceTests.TheReferenceMaps_ConvertInOneBatch...`).
- **Arquivos soltos:** `Assets/__RoImportTests` (deixado por uma rodada de testes) e as mudanças nos arquivos do Addressables ficaram fora dos commits.

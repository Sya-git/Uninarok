# TASKS-0012: Effects

| | |
|---|---|
| **Implements** | [plan.md](plan.md) → [spec.md](spec.md) |
| **Status** | Implemented |

**Como usar este arquivo**
- Branch: `feature/0012-effects`, mesclada na main com `--no-ff` quando a spec estiver pronta.
- Os ids T0.1 a T0.3 são os spikes do plano (plano §6). T0.2b é o gate do owner para a regra de colour key (plano §4.3, R2). T0.4 e T0.5 foram retiradas junto com o VFX Graph (plano §6, §8) e não são tarefas.
- Gates do owner `(owner)` bloqueiam apenas o que nomeiam: T0.2b bloqueia T3.8 e toda tarefa que converte texturas de efeito (T3.9 em diante). T10.1 e T10.2 bloqueiam apenas a aprovação final na fase 10. Nenhuma outra fase espera por um gate do owner. A regra do cabeçalho "não bloqueiam fases posteriores" vale no restante.
- Tarefas test-first: a tarefa de teste adiciona as assinaturas das classes como stubs (`NotImplementedException`) para que os testes compilem, e marca cada caso `[Ignore("pending Tn.m")]`. A tarefa de implementação nomeada substitui os stubs e remove o Ignore.
- Testes marcados NeedsData precisam da pasta de dados de trabalho (`texture/effect/`, `sprite/이팩트/`, `model/`) presente.
- Código de spike (T0.1, T0.3) não é commitado em `Assets/Scripts/`; apenas as notas e evidências em `docs/specs/0012-effects/`.
- Tarefas que rodam o editor são feitas pelo Unity-MCP.
- Revisão 2026-11-24 (decisões do owner, plano D21, D22): T1.7 desbloqueada e reescrita (`EffectPath` normaliza por conta própria em tempo de execução, `EffectPathAgreementTests` a verifica contra `RoPath`); T3.2 declara que `KeyData.Delay` fica e apenas campos em nível de asset de atraso de início, duplicata, wav/som e anexação são proibidos; a verificação de contagem de vértices do cilindro fica na T5.3; T10.1 é apenas uma confirmação visual (R5 resolvido: uv das keys do STR).
- Revisão 2026-11-25 (adicionada durante a execução; os gates visuais do owner T10.3 a T10.7 são confirmados a olho, nenhuma imagem é salva): tarefas T6.10 (verificação de dados, nomes de textura com caminho completo), T8.5 (busca de sprite no preview), T8.6 (alpha de destino), T8.7 (rótulo de frame do preview e taxa de STR) e T9.7 (sincronização de docs); decisões de plano D31 a D36 (D31 ligação dev, D32 alocações ocultas, D33 alpha de destino, D34 busca de sprite no preview, D35 caminhos completos na verificação de dados, D36 fonte de navegação do preview). A regra de colour key (T0.2b, T3.8) foi decidida pelo owner e está registrada em str-reference.md §10.
- Revisão 2026-12-07 (FR-12, FR-13, FR-14; o limite de procedurais do FR-4 sai, substituído pelo FR-13; plano §4.12 a §4.16, D41 a D49): tarefas novas nas fases 11 a 17, sem renumerar nem alterar tarefas marcadas. Retrabalho de tarefa já marcada aparece como `(retrabalho de Tn.m)`. Ordem entre specs: (1) SPEC-0012, estas fases (contratos, player, parser de linha, procedurais, tremor, comandos e preview); (2) SPEC-0014, importador do `effects.txt` e famílias (FR-11 dela), que consome `RoEffectRowParser` e `RoEffectRowAssets`; (3) SPEC-0015, FR-16 dela, que consome o contrato do plano §4.16. Nenhuma tarefa destas fases depende da SPEC-0014 ou da SPEC-0015 e nenhuma é `(owner)`. As verificações visuais dos ids 1, 15, 93 e 92 dependem do importador da SPEC-0014; por regra do SDD são aceitação do owner e ficam em `## Acceptance by the owner (not tasks)`, ao fim deste arquivo, sem bloquear fase alguma. Testes que leem a cópia local `Tools/refs/rustnarok-client` (fora do git) são marcados NeedsRefs.

---

## Fase 0: Preparar (spikes e decisões do owner)

- [x] **T0.1** [critical] Fazer spike do formato STR nos 10 arquivos de referência: mapear os membros `StrFormat` do GRF para os campos do plano §4.1 (ordem de uv e cantos, unidades de ângulo e cor, decodificação de nomes CP949), contar versões e arquivos com uv diferente em todo o data set, e comparar a interpolação de keyframes do GRF com a regra do plano §4.2. Escrever `docs/specs/0012-effects/str-reference.md` (tabela de mapeamento do GRF, seção de amostragem, tabela de referência) e `docs/specs/0012-effects/evidence/str-survey.txt`. (FR-2, FR-3, FR-10)
  *Done when:* str-reference.md tem a tabela de mapeamento e uma linha por arquivo de referência (versão, fps, contagem de frames, contagem de camadas, contagem de keys por camada, contagem de texturas), batendo com uma leitura independente de bytes dos headers; str-survey.txt contém as contagens de versão de todos os arquivos `.str` e a contagem de arquivos cujo uv difere do retângulo completo (R5); toda diferença de interpolação do GRF está listada em "Owner decision" em str-reference.md, não resolvida.

- [x] **T0.2** [core] Levantar a cor de toda textura de efeito: para cada imagem em `texture/effect/`, sua classe de cor de canto (rosa, preto, outra) e os pares de blend das camadas que a usam (a partir das leituras da T0.1). Escrever `docs/specs/0012-effects/evidence/colour-key-survey.csv`. (FR-2)
  *Done when:* a primeira linha do CSV dá a contagem de arquivos do mesmo glob, e ele tem uma linha por imagem com sua classe de canto e os pares de blend distintos dos usuários; a contagem de linhas é igual a essa contagem.

- [x] **T0.2b** [quick] (owner) O owner decide a regra de colour key a partir do levantamento: padrões para BMP, TGA de 24 bits, JPG e para TGA de 32 bits e PNG com alpha, as tolerâncias de rosa e preto, overrides por textura, e se uma regra `ByBlend` é necessária (plano §4.3, R2, D6). Bloqueia a T3.8 e toda tarefa que converte texturas de efeito.
  *Done when:* a seção "Colour key" de str-reference.md registra DefaultOpaque, DefaultWithAlpha, PinkTolerance, BlackTolerance, os overrides, `ByBlend` sim ou não, e a linha de aprovação do owner.

- [x] **T0.3** [critical] Fazer spike de ordem de desenho e custo: em uma cena descartável (fora de `Assets/Scripts/`), duas camadas de submesh com alpha blend sobrepostas desenhadas nas duas ordens; depois a carga do FR-9 (300 efeitos, 100 em transforms móveis, cilindros e quads misturados) com camadas de submesh e com o fallback de renderer por camada (plano §4.5, D4, R3). (FR-3, FR-9)
  *Done when:* `docs/specs/0012-effects/evidence/submesh-order.md` registra, para as duas ordens, se a ordem se manteve, e ms por frame dos dois designs sob a mesma carga. Se a ordem dos submeshes falhar, o trabalho para e volta ao planejador (plano §8 D4); nenhuma tarefa é adicionada aqui.

## Fase 1: Fundações (assemblies, tipos de dados, configurações, helpers puros)

- [x] **T1.1** [quick] Adicionar o assembly de runtime `Uninarok.Effects` e as pastas `Assets/Scripts/Effects/` com `Data`, `Catalog`, `Playback`, `Parts`, referências como no plano §3 e nenhuma referência a editor, VFX, partículas ou compute. (FR-4, FR-5)
  *Done when:* o asmdef referencia exatamente Uninarok.Sprites, Uninarok.SpriteCatalog, Uninarok.Map, Unity.Addressables e Unity.ResourceManager; o Unity compila com 0 erros.

- [x] **T1.2** [quick] Adicionar o assembly `Uninarok.Effects.Editor` (`includePlatforms: [Editor]`), os assemblies `Uninarok.Effects.Tests` (EditMode) e `Uninarok.Effects.PlayTests` (PlayMode) e suas pastas como nos planos §3 e §6. (FR-10, FR-11)
  *Done when:* os três asmdefs existem com as referências do plano §3; o `includePlatforms` do asmdef de editor é apenas `Editor`; o test runner lista os dois assemblies de teste com 0 testes e 0 falhas.

- [x] **T1.3** [quick] Adicionar os tipos de dados dos planos §4.2 e §4.4 sem lógica: `EffectKind`, `EffectFacing`, `EffectAsset` com `LayerData` e `KeyData`, `AuthoredData`, `EffectCatalogIndex`, `EffectAssetRef`. (FR-2, FR-4, FR-5)
  *Done when:* os tipos compilam com exatamente os campos dos planos §4.2 e §4.4 e nenhum corpo de método.

- [x] **T1.4** [quick] Adicionar `EffectSettings` (plano §4.6) e seu asset `Assets/Settings/Effects/EffectSettings.asset` com os valores de pista (PixelsPerCell 35, Pivot (320, 320), VerticalBaseCells 0.5, AngleUnitsPerTurn 1024, DepthBias 0.5, PlaceholderSeconds 1, AuthoredFrameRate 60) e um tooltip em cada valor de pista nomeando sua fonte. Shader e textura placeholder são definidos nas T5.1 e T5.2. (FR-3, FR-4, FR-11)
  *Done when:* o asset carrega com esses valores; cada valor de pista tem um tooltip.

- [x] **T1.5** [core] Implementar `EffectBlend.ToUnity(byte code)` com a tabela de códigos do Direct3D do plano §4.5, e `EffectBlendTests`: a tabela é fixada; um código desconhecido dá SrcAlpha / OneMinusSrcAlpha e relata desconhecido, para que o chamador registre um aviso por asset. (FR-3)
  *Done when:* `EffectBlendTests` passam.

- [x] **T1.6** [core] Test-first: `EffectPathTests` (plano §6: caixa, barras, formas `data\` e relativas chegam a uma só chave; desconhecido → false; tabela de normalização fixada), com um stub de `EffectPath`; todo caso `[Ignore("pending T1.7")]`. (FR-5, FR-10)
  *Done when:* a classe de teste compila e a execução mostra seus casos ignorados, 0 falhas.

- [x] **T1.7** [core] Implementar `EffectPath` (`TryNormalize`, `Prefixes`) em `Uninarok.Effects` com sua própria normalização leve em runtime (plano §4.4, D21): Unicode NFC (`string.Normalize`, como o `RoPath` faz; o conjunto de amostras inclui um nome coreano decomposto), `'\'` → `'/'`, barras repetidas colapsadas, trim, separadores iniciais removidos, minúsculas invariantes, prefixos iniciais conhecidos (`data/`) removidos, chaves relativas à pasta para onde os arquivos de efeito são extraídos; vazio, `.`/`..` ou letra de drive → false. Nenhuma referência a `RoPath` nem a assembly de editor. Remover o Ignore de `EffectPathTests`, e adicionar `EffectPathAgreementTests` (`Assets/Tests/EditMode/RoImport/Effects/`, em `Uninarok.RoImport.Tests`): no conjunto de amostras fixado (caixa, barras invertidas, prefixo `data\`, separadores iniciais, `sprite/이팩트/…`, uma pasta profunda) `EffectPath.TryNormalize` é igual a `RoPath.TryParse(…).Canonical`. (FR-5, FR-10)
  *Done when:* `EffectPathTests` e `EffectPathAgreementTests` passam; o asmdef `Uninarok.Effects` ainda não tem referência a editor.

## Fase 2: Amostragem (pura, test-first)

- [x] **T2.1** [core] Test-first: `EffectSamplerTests` (plano §6: base mantida; base mais delta faz morph; delta não adjacente → mantido; oculto antes da primeira e depois da última key; anitype 0 a 4; unidades de ângulo; cor / 255; seek igual a reprodução contínua), com um stub de `EffectSampler`; todo caso `[Ignore("pending T2.2")]`. (FR-3, FR-10)
  *Done when:* a classe de teste compila e a execução mostra seus casos ignorados, 0 falhas.

- [x] **T2.2** [critical] Implementar `EffectSampler` (semântica de amostragem do plano §4.2, `cursor`, pura, sem alocação) e remover o Ignore. (FR-3, FR-9)
  *Done when:* `EffectSamplerTests` passam; 10.000 amostras alocam 0 B (`GC.GetAllocatedBytesForCurrentThread` em volta do loop).

- [x] **T2.3** [core] Test-first: `AuthoredSamplerTests` e os casos de `EffectRandom` (plano §6: valores do cilindro do warp em t 0, 0,25, 0,5, 0,75, 1; curvas nulas dão seus valores neutros; offset do quad dentro da caixa inicial em t 0 e da caixa final em t 1; tamanho = `SizePixels` / `PixelsPerCell`; mesma seed → mesma amostra; mesmo offset em um ciclo posterior; seeds diferentes diferem; 0 B em 10.000 amostras). A contagem de vértices e o uv da tira de cilindro são verificados na T5.3. Stubs, todo caso `[Ignore("pending T2.4")]`. (FR-4, FR-7, FR-10)
  *Done when:* as classes de teste compilam e a execução mostra seus casos ignorados, 0 falhas.

- [x] **T2.4** [core] Implementar `AuthoredSampler` e `EffectRandom` (regras de amostragem autorada do plano §4.2, hash com seed da D19, valores neutros de `AnimationCurve`) e remover os Ignores. (FR-4, FR-7, FR-9)
  *Done when:* os casos de `AuthoredSamplerTests` e `EffectRandom` passam.

## Fase 3: Importação de STR e texturas de efeito (offline, um asset por STR)

- [x] **T3.1** [critical] Implementar `RoStr`, `RoStrLayer`, `RoStrKey` e `RoStrReader` (adaptador `StrFormat` do GRF em `Core/Formats/`; todo byte do STR é analisado pelo GRF, o leitor nunca lê, indexa nem converte bytes crus ele mesmo, e toma a versão dos próprios membros de header do GRF; issues `CorruptFile` e `UnsupportedStrVersion`), com o mapeamento registrado em str-reference.md; `RoStrReaderTests` (NeedsData): os 10 arquivos de referência contra o registro da T0.1 (constantes no teste, sem análise de bytes no teste também); entrada truncada, de lixo e de versão errada retornam false com a issue certa e nunca lançam. (FR-2, FR-10)
  *Done when:* `RoStrReaderTests` passam.

- [x] **T3.2** [core] Test-first: `RoStrCompilerTests` (achatar mantém todo campo e ordem das keys, incluindo o blend de origem e destino próprio de cada key, mostrado por uma camada sintética com dois blends; faixas de textura; reflexão: `EffectAsset` não tem campo em nível de asset de atraso de início, duplicata, wav/som ou anexação (dados de mapeamento autorados de outra spec); `KeyData.Delay`, o atraso de animação por key do arquivo STR, fica no asset como importado do arquivo e o teste afirma que está presente, plano §4.2), com um stub de `RoStrCompiler`; todo caso `[Ignore("pending T3.3")]`. (FR-2, FR-10)
  *Done when:* a classe de teste compila e a execução mostra seus casos ignorados, 0 falhas.

- [x] **T3.3** [core] Implementar `RoStrCompiler` (achatar, ordenação estável por frame, nenhum valor convertido) e remover os Ignores. (FR-2)
  *Done when:* `RoStrCompilerTests` passam.

- [x] **T3.4** [core] Test-first: `RoEffectTextureLookupTests` (a própria pasta vence; raiz encontrada quando ausente da própria pasta; nenhuma → placeholder com um aviso nomeando o arquivo, em uma pasta temporária; um nome com extensão resolve apenas para aquele arquivo; um nome sem extensão com `.tga` e `.bmp` dá o `.tga`; a ordem de pastas vence a preferência de extensão; `pok1.tga` e `pok1.bmp` dão duas texturas sem colisão; `jong_mini.str` e `new_splash.str` resolvem todas as suas texturas (NeedsData)), com um stub de `RoEffectTextureLookup`; todo caso `[Ignore("pending T3.5")]`. (FR-2, FR-10)
  *Done when:* a classe de teste compila e a execução mostra seus casos ignorados, 0 falhas.

- [x] **T3.5** [core] Implementar `RoEffectTextureLookup` (`EffectRoot`, `BareNamePreference`, `TryResolve`; um nome encontrado em lugar nenhum dá `TextureMissing` uma vez por (textura, STR)) e remover os Ignores. (FR-2)
  *Done when:* `RoEffectTextureLookupTests` passam.

- [x] **T3.6** [core] Test-first: `RoEffectColorKeyTests` (rosa com chave; preto com chave; `None` mantém os pixels; tolerâncias; overrides vencem os padrões; regras lidas de JSON; chave escrita em userData), com stubs de `RoEffectKeyRules` e da sobrecarga de conjunto de chaves de `RoColorKey`; todo caso `[Ignore("pending T3.7")]`, exceto que "regras lidas de JSON" é `[Ignore("pending T3.8")]`. (FR-2, FR-10)
  *Done when:* a classe de teste compila e a execução mostra seus casos ignorados, 0 falhas.

- [x] **T3.7** [core] Implementar `RoEffectKeyRules` (carrega `Rules/effect-textures.json`, `For(texture, sourceHadAlpha)`) e a sobrecarga de conjunto de chaves de `RoColorKey`; `RoColorKey.Apply(RoImage)` mantém seu comportamento. Remover os Ignores exceto o da T3.8. (FR-2)
  *Done when:* todos os `RoEffectColorKeyTests` passam exceto o caso do JSON; os testes existentes de textura de mundo ainda passam.

- [x] **T3.8** [quick] (owner) Escrever `Assets/Editor/RoImport/Rules/effect-textures.json` com exatamente os valores registrados na seção de colour key de str-reference.md (T0.2b), e remover o último Ignore de `RoEffectColorKeyTests`. (FR-2)
  *Done when:* o arquivo contém esses valores, e todo caso de `RoEffectColorKeyTests` passa.

- [x] **T3.9** [quick] Impedir que `RoTextureConverter` trate `texture/effect/**` (seu `Handles` exclui essa pasta, plano §7, D7). (FR-2)
  *Done when:* uma verificação unitária mostra `Handles` false para `texture/effect/x.bmp`, e os testes existentes de textura de mundo passam.

- [x] **T3.10** [core] Implementar `RoEffectTextureConverter` (categoria de ledger `effecttexture`, saída `Art/Imported/effect/<path>.png` com a extensão mantida, chave em userData como `alpha=…;key=…`, reconvertida quando a chave armazenada difere de `RoEffectKeyRules.For`) e `RoImportContext.EffectTexture` (memoizado por execução). (FR-2)
  *Done when:* uma origem temporária com `pok1.tga` e `pok1.bmp` dá `Art/Imported/effect/texture/effect/pok1.tga.png` e `pok1.bmp.png` sem aviso de OutputCollision; o userData contém `key=`; mudar a chave de uma textura reconverte apenas aquela textura.

- [x] **T3.11** [core] Implementar `RoStrConverter` (categoria de ledger `effect`; um asset por STR em `Art/Imported/effect/<path>.asset`; as dependências do ledger são as texturas resolvidas, uma ausente com hash vazio; arquivo corrompido ou não suportado → uma issue e nenhuma saída), `RoImport.Effect` e `RoImport.EffectFolder`, `RoJobKind.Effect`, as adições a `RoIssueCode`, e `RoStrConverterTests` (STR sintético: um asset no seu caminho; uma textura compartilhada por dois STRs convertida uma vez; segunda execução Skipped; execução forçada mantém GUIDs; textura alterada reconverte seu STR; entrada corrompida e não suportada dão uma issue e nenhuma saída). (FR-2, FR-10)
  *Done when:* todos os `RoStrConverterTests` passam.

- [x] **T3.13** [core] `EffectSamplerReferenceTests` (NeedsData): os 10 arquivos de referência no primeiro frame, em um do meio e no último: cantos, cor, ângulo, frame de textura e blend são iguais aos valores das keys do arquivo (oráculo: a interpolação do GRF se a T0.1 a validou, senão as fórmulas de str-reference em `RoStr`), tolerância 1e-3; duração = frames / fps. (FR-3, FR-10)
  *Done when:* o teste passa para todos os 10 arquivos de referência.

## Fase 4: Catálogo (índice em runtime, fontes, entradas de sprite)

- [x] **T4.1** [core] Implementar `EffectCatalog` (`Create`, `TryResolve` com cache ordinal, `Release`, as formas de prefixo, caminho desconhecido → false com um aviso por chave por sessão) e `IEffectAssetSource`; `EffectCatalogTests` (EditMode, fonte falsa). (FR-5, FR-9)
  *Done when:* `EffectCatalogTests` passam: `effect/firewall.str`, `FIREWALL.STR` e `data\texture\effect\firewall.str` resolvem para um só `EffectRef`; um caminho desconhecido dá false e um aviso.

- [x] **T4.2** [quick] Adicionar o grupo Addressables `effects` a `RoCatalogAddressables.Ensure`, com entradas de pasta `Assets/Art/Imported/effect` e `Assets/Data/Effects`. (FR-5)
  *Done when:* após o Ensure o grupo `effects` tem a entrada `Assets/Data/Effects` (nossa, criada pelo Ensure) e nenhuma entrada `Assets/Art/Imported/effect` enquanto essa pasta estiver ausente, que ganha sua entrada no primeiro Ensure após a pasta existir (D27); um segundo Ensure não adiciona nada; `RoCatalogAddressablesTests` passa.

- [x] **T4.3** [core] Implementar `AddressablesEffectSource` e `EffectCatalog.LoadAsync` (o índice por Addressables; assets carregados por chave GUID); adicionar `EffectCatalogLoadTests` (PlayMode). (FR-5, FR-6)
  *Done when:* o código compila; `EffectCatalogLoadTests` passa depois que a T6.9 construiu o índice.

- [x] **T4.4** [core] Implementar `RoEffectSpriteEntryConverter`: um `EffectAsset` (Kind Sprite, `SpriteName` o nome do SPEC-0008, `SpriteAction` 0) por ACT em `sprite/이팩트/`, em `Art/Imported/effect/sprite/이팩트/<name>.act.asset`; item de menu `Convert Effect Sprites`. Ele referencia o sprite e não importa nada. (FR-4, FR-5)
  *Done when:* a contagem de entradas é igual ao número de saídas ACT em `Art/Imported/sprite/이팩트/` (168 em 2026-11-24); as saídas do SPEC-0007 mantêm seus hashes após a execução.

- [x] **T4.5** [core] Implementar `RoEffectCatalogIndexConverter` (varre `Art/Imported/effect/**` e `Data/Effects/Authored/**`; `EffectKeyDuplicate` e `EffectKeyPathMismatch`; `SourceMissing`; escreve `_index.asset` apenas quando ele muda), `RoImport.EffectIndex`, `RoJobKind.EffectIndex`, menu `Rebuild Effect Index`, e `EffectCatalogIndexTests` (uma entrada por asset; chave duplicada → um aviso, o primeiro caminho vence; apenas chaves e referências; `SourceMissing` definido quando a origem some). (FR-5, FR-10)
  *Done when:* `EffectCatalogIndexTests` passam.

## Fase 5: Player (runtime)

- [x] **T5.1** [core] Escrever o shader `Uninarok/RoEffect` em `Assets/Shaders/Effects/RoEffect.shader` (plano §4.5: URP unlit, fila transparente, `Blend [_SrcBlend] [_DstBlend]`, ZWrite Off, Cull Off, ZTest LEqual, cor de vértice × textura, keywords `_FACING_CAMERA` e `_UV_REPEAT`, `_DepthBias`), e atribuí-lo a `EffectSettings.Shader`. (FR-3, FR-4, FR-9)
  *Done when:* `Logs/Editor.log` não tem erro de shader para nenhuma das variantes de keyword; `EffectSettings.Shader` referencia o shader.

- [x] **T5.2** [core] Implementar `EffectMaterials` (um material por (textura, src, dst, facing, wrap), criado no primeiro uso e mantido), atribuir um asset de textura placeholder a `EffectSettings.PlaceholderTexture`, e `EffectMaterialsTests`: a mesma chave dá a mesma instância; um wrap diferente dá outro material. (FR-3, FR-9)
  *Done when:* `EffectMaterialsTests` passam.

- [x] **T5.3** [critical] Implementar `EffectMeshWriter` (plano §4.5: um mesh por instância; formato de vértice de 24 bytes; `NativeArray` pré-alocado; `SetVertexBufferData` com flags de pular validação; layouts de índice para quads e tiras de cilindro escritos uma vez por contagem de lados; um submesh por camada ou parte; uma camada oculta como um quad de área zero; `SetSharedMaterials` apenas quando a key de uma camada muda), e `EffectMeshWriterTests`: tamanho do vértice 24 B; um STR de 3 camadas escreve 12 vértices em 3 submeshes; um cilindro com `Sides` 20 escreve 42 vértices com u = i / 20 e v 1 embaixo, 0 em cima. (FR-3, FR-4, FR-9)
  *Done when:* `EffectMeshWriterTests` passam.

- [x] **T5.4** [critical] Implementar `EffectRuntime` e `EffectHandle` (instâncias em pool com geração; `Play`, `PlayOn` (acompanha a posição, não a rotação), `PlayAtCell` (`MapData.CellCenter`); `Stop`, `StopAll`, `IsActive`, `ActiveCount`; `SetSpeed`, `SpeedOf`; `Seek`, `FrameOf`; `TimeScale`; `Tick` com `Age += Δt × TimeScale × Speed`; tiro único termina na sua duração, loop dá wrap; uma instância espera seu asset). O desenho não está nesta tarefa (T5.5, T5.6). Adicionar `EffectPlayTests` (PlayMode): posicionamento em ponto e célula; `PlayOn` acompanha um transform em movimento; um tiro único termina após sua duração (±1 frame); stop em um em loop o encerra de imediato; `StopAll` → 0 ativos. Assets são construídos em código. (FR-6, FR-9)
  *Done when:* os casos de tempo de vida e posicionamento de `EffectPlayTests` passam; nenhuma alocação em `Tick` após o aquecimento (verificado na T9.3).

- [x] **T5.5** [core] Implementar `StrPart` (por camada: `EffectSampler` para `EffectMeshWriter`; a fórmula de posicionamento de STR do plano §4.5; o material do submesh de cada camada a partir do blend da sua key base atual). Adicionar o caso STR a `EffectPlayTests`: um asset sintético de 3 camadas dá 3 submeshes, e os cantos da camada 0 no frame 0 são iguais às posições de mundo esperadas. (FR-2, FR-3)
  *Done when:* esse caso passa.

- [x] **T5.6** [core] Implementar `AuthoredPart` (Quad voltado para a câmera ou para o chão; tira de Cylinder; Procedural pelo registro vazio `EffectProcedures` e `EffectQuadSpan`), conforme o plano §4.5. (FR-4, FR-7)
  *Done when:* um cilindro sintético e um quad sintético construídos em código produzem 42 e 4 vértices no mesh da instância (verificação em PlayMode, adicionada a `EffectPlayTests`).

- [x] **T5.7** [core] Implementar `SpritePart` (um `SpriteActor` em pool encontrado por `SpriteCatalog.TryGetEffect`, avançado por `SpriteActor.Step` a partir do tick do runtime) e `ModelPart` (uma instância de prefab por slot em pool). (FR-4, FR-6)
  *Done when:* o caso de sprite de `EffectPlayTests` passa (NeedsData): `fireball.act` toca pelo SpriteCatalog com a contagem de assets inalterada.

- [x] **T5.8** [core] Implementar `PlaceholderPart` (quad voltado para a câmera de `EffectSettings.PlaceholderTexture`, de `PlaceholderSeconds` de duração ou em loop), o evento `Warned(string key, string message)` do runtime e a regra de um aviso por chave. Adicionar a `EffectPlayTests`: uma chave desconhecida toca o placeholder com exatamente um aviso; uma entrada procedural não construída toca o placeholder com um aviso. (FR-1, FR-4, FR-5)
  *Done when:* os dois casos passam.

- [x] **T5.9** [core] Implementar `EffectSystem` (estático: `Catalog`, `Play`, `PlayOn`, `PlayAtCell`, `SetSpeed`, `Stop`, `StopAll`, `IsActive`, `ActiveCount`; `[AutoStaticsCleanup]`) e `EffectSystemDriver` (`[DefaultExecutionOrder(950)]`, oculto, criado no primeiro play, dá tick em `LateUpdate`, sob uma raiz `DontDestroyOnLoad`), e `EffectSystemPlayTests` (PlayMode): `Play` por caminho com um catálogo falso devolve um handle válido com `ActiveCount` 1; `StopAll` → 0. (FR-6, FR-9)
  *Done when:* `EffectSystemPlayTests` passam.

## Fase 6: Verificação de dados e conteúdo autorado (warp portal, must-list)

- [x] **T6.1** [core] Test-first: `RoEffectDataCheckTests` (contagens por tipo em uma pasta temporária; cada arquivo ausente uma vez; duas execuções dão texto igual; hashes das pastas inalterados após uma execução; apagar um STR o lista), com stubs de `RoEffectDataReport` e `RoEffectDataCheck`; todo caso `[Ignore("pending T6.2")]`. (FR-1, FR-5, FR-10)
  *Done when:* a classe de teste compila e a execução mostra seus casos ignorados, 0 falhas.

- [x] **T6.2** [core] Implementar `RoEffectDataCheck` (somente leitura; contagens para `.str`, imagens em `texture/effect/`, `.spr` e `.act` em `sprite/이팩트/`, `.lub` em `luafiles514/lua files/effecttool/`; listas de ausentes; `ToText` determinístico) e o menu `Tools/Ragnarok/Effects/Check Effect Data` (registra o texto no log). Remover os Ignores. (FR-1)
  *Done when:* `RoEffectDataCheckTests` passam.

- [x] **T6.3** [quick] Importar o modelo trap `model/외부소품/트랩01.rsm` com a importação de modelos do SPEC-0003, para que exista um prefab para `ModelPart`. (FR-4, FR-5)
  *Done when:* o prefab existe no caminho que RoImport.Model dá, sem aviso no relatório.

- [x] **T6.4** [quick] Autorar as três entradas do warp portal como dados `EffectAsset` em `Assets/Data/Effects/Authored/texture/effect/_authored/warp_portal/`: `sparkle.quad`, `ring_outer.cylinder`, `ring_inner.cylinder`, com os valores, curvas, `Length`, nomes de textura e linhas `Doubtful` do plano §4.7. (FR-4, FR-5, FR-7)
  *Done when:* os três assets existem; cada `Path` é igual à sua chave; os valores são iguais ao plano §4.7; `Doubtful` lista todo valor de pista com sua fonte.

- [x] **T6.5** [quick] Autorar a entrada do modelo trap em `Assets/Data/Effects/Authored/model/외부소품/트랩01.rsm.asset` (Kind Model, `Model` = o prefab da T6.3, `Length` autorado e listado em `Doubtful`). (FR-4, FR-5)
  *Done when:* o `Model` do asset não é nulo, `Length` > 0, e `Doubtful` tem sua linha.

- [x] **T6.6** [core] Estender Convert Effect Folder para converter as texturas nomeadas por entradas autoradas (`texture/effect/ring_blue.tga`, `texture/effect/pok1.tga`) pela categoria `effecttexture` (plano §4.10). (FR-2, FR-7)
  *Done when:* após uma execução `Art/Imported/effect/texture/effect/ring_blue.tga.png` e `pok1.tga.png` existem, com entradas de ledger.

- [x] **T6.7** [quick] Atribuir as texturas convertidas aos slots `Textures` das três entradas do warp (nomes de textura mantidos). (FR-7)
  *Done when:* os slots `Textures` referenciam essas duas saídas e `TextureNames` está inalterado.

- [x] **T6.8** [core] `AuthoredAssetTests` (EditMode): cada entrada autorada tem um kind válido, `Length` > 0, um índice de textura válido cuja entrada em `TextureNames` bate com a textura convertida, códigos de blend na tabela de `EffectBlend`, `Sides` ≥ 3, curvas cobrindo t 0 a 1, e linhas `Doubtful` para todo valor de pista; as três chaves do warp estão presentes, ambos os anéis em `ring_blue.tga`, o brilho em `pok1.tga` (não `pok1.bmp`). (FR-4, FR-5, FR-7)
  *Done when:* `AuthoredAssetTests` passam.

- [x] **T6.9** [quick] Executar Rebuild Effect Index (Unity-MCP). (FR-5, FR-7)
  *Done when:* `Art/Imported/effect/_index.asset` existe; suas chaves incluem `texture/effect/firewall.str`, `sprite/이팩트/fireball.act`, as três chaves do warp e `model/외부소품/트랩01.rsm`; nenhum aviso EffectKeyDuplicate; uma nova execução não muda nada.

- [x] **T6.10** [core] Corrigir a verificação de dados de efeito para que texturas autoradas nomeadas por um caminho completo de origem (`texture/effect/pok1.tga`) não sejam relatadas como ausentes (o importador toma tais nomes como estão; a verificação os passava apenas à busca de pasta). Um caminho realmente ausente continua sendo relatado. Relatório `evidence/check-report-t69.txt` regenerado. (FR-1)
  *Done when:* `RoEffectDataCheckTests` passam (um caso de caminho completo presente e um ausente); o relatório lista as três chaves do warp como presentes.

## Fase 7: Ferramentas dev (World.Dev, guarda dev)

- [x] **T7.1** [core] Test-first: `EffectCommandParseTests` (World EditMode: `/effect a b.str 10 20 loop`, `/effect "x y.str"`, `/effect p loop`, `/effect stop` e `/effect STOP` → `Stop`, `/effect "stop"` → um caminho, `/effect stop loop` → um caminho `stop` em loop, números ruins), com um stub de `EffectCommand`; todo caso `[Ignore("pending T7.2")]`. (FR-8, FR-10)
  *Done when:* a classe de teste compila e a execução mostra seus casos ignorados, 0 falhas.

- [x] **T7.2** [core] Implementar `EffectCommand.TryParse` (análise a partir do fim, aspas, `loop`, célula, `stop`, plano §4.8) e remover os Ignores. (FR-8)
  *Done when:* `EffectCommandParseTests` passam.

- [x] **T7.3** [core] Implementar `EffectDevCommands` (formas de `/effect` por `DevCommandLine.AddWithArguments`; a lista de handles que ele iniciou; `stop` para apenas esses; mensagens "playing <key>", "stopped <n>", caminho desconhecido, sem mapa, sem personagem; `EffectCatalog.LoadAsync` preguiçoso no primeiro uso), o registro em `WorldDevTools.Attach`, e `EffectSystem.StopAll()` na troca de mapa. (FR-6, FR-8)
  *Done when:* em um build de desenvolvimento, `/effect texture/effect/firewall.str 10 10 loop` toca (um efeito ativo) e um caminho desconhecido imprime a mensagem de caminho desconhecido.
  *Status:* concluída. Verificado automaticamente (PlayMode `EffectDevRealCatalogPlayTests`, passando): os comandos `/effect` reais sobre um `EffectSystem` real com o índice de catálogo real (3223 chaves, carregado por Addressables), o `EffectSettings` real e o catálogo real de sprites de efeito: `/effect texture/effect/firewall.str 10 10 loop` devolve `playing texture/effect/firewall.str`, um efeito ativo, `FillDebug` 1 entrada com 11 partes; um caminho desconhecido imprime `unknown effect path: ... (placeholder playing)`; `/effect stop` deixa 0 ativos. `EffectCatalogLoadTests` (5) também passam. A execução em mapa ao vivo em um build de desenvolvimento (personagem próprio, material de sprite de mundo) fica para o gate do owner T10.6/T10.7.

- [x] **T7.4** [core] Implementar `EffectDebugView` (lista F11: caminho, local, número de partes, idade; texto reconstruído 4 vezes por segundo) e `EffectSystem.FillDebug(List<EffectDebugInfo>)`, ambos sob `#if UNITY_EDITOR || DEVELOPMENT_BUILD`. (FR-8) (automatizado: FillDebug e o texto são testados com um efeito tocando; a lista F11 na tela é adiada ao gate do owner T10.7, não vista)
  *Done when:* em um build de desenvolvimento a lista F11 mostra caminho, local, número de partes e idade para um efeito tocando.

- [x] **T7.5** [core] `EffectDevStopPlayTests` (PlayMode, desenvolvimento): dois efeitos em loop iniciados pelos comandos dev, depois `/effect stop`: 0 ativos e `FillDebug` vazio. (FR-8)
  *Done when:* o teste passa.

## Fase 8: Janela de preview de efeitos (apenas editor)

- [x] **T8.1** [core] Implementar `AssetDatabaseEffectSource` e `EffectPreviewStage` (cena `PreviewRenderUtility` com seu próprio `EffectRuntime`; câmera orbital com yaw, pitch e distância; fundos escuro, cinza, xadrez e grade de chão; perspectiva de 15°), em `Uninarok.Effects.Editor`; adicionar um teste EditMode que carrega `firewall.str` por `AssetDatabaseEffectSource` e o toca no stage (`ActiveCount` 1). (FR-11)
  *Done when:* esse teste passa.
  *Status:* concluída: o teste de play carrega `texture/effect/firewall.str` pelo índice real (T6.9) e por `AssetDatabaseEffectSource`.

- [x] **T8.2** [core] Implementar a navegação e o play de `RoEffectPreviewWindow` (menu `Tools/Ragnarok/Effect Preview`; lista plana ou árvore; filtro de texto; lista virtualizada; marcas `SourceMissing`; play, pause, stop, loop, passo ±1 frame (entradas autoradas em `AuthoredFrameRate`), scrubber, campo de velocidade 0,1 a 4 por `SetSpeed`; tick por `EditorApplication.update`; descartada ao fechar). (FR-11)
  *Done when:* sem cena aberta, o filtro `warp_portal` lista exatamente as três chaves do warp; um passo muda o frame mostrado em um.
  *Status:* partes automatizadas prontas (`EffectPreviewWindowLogicTests`, `EffectPreviewControllerTests`: filtro, árvore/plana, faixa virtual, limite de passo, limite de velocidade, filtro do warp sobre os assets de efeito do projeto, passo de um frame); a janela IMGUI em si não foi aberta nem vista: sua aparência e comportamento (lista, scrubber, órbita, fechar) ficam adiados ao gate do owner. A lista vem de `_index.asset` quando ele existe (T6.9, gate do owner), senão da varredura de assets `EffectAsset`.

- [x] **T8.3** [core] Implementar o painel inspetor da janela e `EffectAssetEditor` (botão "Open preview"): caminho, kind, fps, duração em frames e segundos, contagem de keys; por camada a contagem de keys e os pares distintos de blend de origem e destino; valores autorados com um gráfico de cada curva e a velocidade atual; por textura uma miniatura, a chave aplicada do userData, e um marcador de ausente ou placeholder; avisos (linhas de verificação, linhas de relatório do ledger, linhas `Warned` do runtime); linhas `Doubtful`. (FR-2, FR-11)
  *Done when:* para os 10 arquivos de referência as contagens de camadas, keys e texturas são iguais ao registro da T0.1; as curvas do brilho são plotadas.
  *Status:* concluída: `EffectInspectorReferenceTests` (10 casos) verifica o modelo dos 10 assets STR importados reais contra o registro da T0.1 (camadas incl. a camada 0 vazia, keys e texturas por camada, texturas distintas, fps, frames, segundos); as curvas do brilho são plotadas (`EffectInspectorModelTests`). O painel não foi visto em uma janela (gate do owner); a janela ainda não passa linhas de ledger.

- [x] **T8.4** [quick] Adicionar o botão "Save image" (renderiza o stage em uma `RenderTexture` no tamanho da janela e escreve um PNG nomeado a partir da chave e do frame em `docs/specs/0012-effects/evidence/`) e o botão "Save check report" (escreve o texto de `RoEffectDataCheck` em `docs/specs/0012-effects/evidence/`). (FR-1, FR-11)
  *Done when:* cada botão escreve seu arquivo; o relatório de verificação salvo é igual ao texto registrado pelo item de menu.
  *Status:* concluída: imagem `evidence/texture_effect_firewall.str-f20.png` escrita pela sequência de chamadas do botão; o texto do relatório de verificação salvo é igual a `RoEffectMenu.RunEffectDataCheck().ToText()` de uma segunda execução (10046 caracteres).

- [x] **T8.5** [core] Dar ao `EffectPreviewStage` uma busca de sprite funcional em modo de edição (bug do owner: todo efeito de sprite registrava "has no sprite catalog" e mostrava o placeholder): o stage lê o SpriteCatalog dos assets de índice importados (`RoCatalogLookupWindow.LoadInEditor`) uma vez, de forma preguiçosa, carrega a animação pelo AssetDatabase (o `Resolver` do runtime, sem Addressables) e usa `Assets/Art/Materials/sprite_unit.mat` como `SpriteMaterial`; sem mudança de runtime. (FR-11)
  *Done when:* um teste EditMode toca `sprite/이팩트/05vallentine.act` e `fireball.act` no stage sem aviso e com uma parte de sprite desenhável; um frame de 512x512 do fireball mostra o sprite real.
  *Status:* concluída: `EffectPreviewStageTests` (casos de sprite, razão de render 0,0355 de não-fundo), evidência `evidence/preview-sprite-fireball-f10.png`; `Unity.Addressables` adicionado às referências de `Uninarok.Effects.Editor` (apenas editor).

- [x] **T8.6** [critical] Corrigir os quads brancos de camadas STR na janela de preview (bug do owner, `hasty_fire_in_the_hole_7x7.str` frame 32): os códigos de blend 7, 8, 11 leem o alpha de destino como a constante 1 (o backbuffer do cliente não tem alpha) e o shader mantém o alpha do alvo (plano D33). (FR-3, FR-11)
  *Done when:* um teste EditMode renderiza o frame 32 no alvo próprio da janela e não encontra quads quase brancos (falha antes da correção); `EffectBlendTests` fixa a nova tabela; a imagem depois bate com a referência do owner.
  *Status:* concluída: `EffectPreviewStageTests.HastyFireFrame32_WindowTarget_HasNoWhiteQuads_FR3` 2.217 pixels quase brancos antes, 0 depois; `EffectBlendTests`, `EffectMaterialsTests`, `EffectShaderTests`, `EffectMeshWriterTests`, `EffectInspectorModelTests`, `EffectPreviewStageTests` (EditMode) e `EffectPlayTests` (PlayMode) passam; evidência `evidence/hasty-fire-f32-before.png`, `evidence/hasty-fire-f32-after.png`.

- [x] **T8.7** [core] Medir a taxa real de STR da janela de preview (owner: "quase 2x mais rápido que o GRF Editor") e renomear o rótulo do scrubber para "frame n / FrameCount" como o GRF. (FR-11)
  *Done when:* os segundos de modelo medidos por segundo real são relatados; o teste do rótulo e o teste de tick passam.
  *Status:* concluída: medido 1,00 s de modelo por s real (sem tick duplo, sem mudança de código no timing), ver `evidence/str-timing-diagnosis.md`; `EffectPreviewMath.FrameLabel`, `EffectPreviewWindowLogicTests`, `EffectPreviewControllerTests`, `EffectPreviewStageTests` passam.

- [x] **T8.8** [core] Corrigir `angelus.str` na janela de preview (bug do owner, gate T10.1): camadas com o par 2 / 1 (One / Zero: camada 1 a partir do frame 21 e camada 8) desenhavam o RGB sob os texels com colour key, um fundo opaco com padrão de circuito nos frames 21 a 129 e um quadrado extra em 117 a 124 (plano D37). A área com chave não desenha nada para pares cujo fator de origem ignora o alpha da textura. (FR-2, FR-3, FR-11)
  *Done when:* os frames 21 a 129 não mostram camada de fundo e os frames 117 a 124 nenhum quad extra (imagens de evidência dos frames 59 e 120, antes e depois); um teste renderiza o frame 59 de `angelus.str` e encontra apenas o sino (falha antes da correção); `EffectMaterialsTests` fixa o cutoff por par; str-reference.md §11, plano D37, a aceitação do FR-3 e a rastreabilidade são atualizados.
  *Status:* concluída: causa raiz na D37 (as camadas 1 e 8 são One / Zero em `jong*.bmp` / `tul0003.bmp` com chave; a tabela de blend, o sampler e a seleção de key estavam certos); `EffectPreviewStageTests.AngelusFrame59_KeyedBackground_DrawsNothing_FR3` 1.150 pixels fora do fundo de 65.536 depois (cerca de 7.000 antes); evidência `evidence/angelus-f59-before.png`, `-after.png`, `angelus-f120-before.png`, `-after.png`.

- [x] **T8.9** [core] Corrigir o brilho do warp que não desenhava nada no preview (bug do owner): `sparkle.quad` (voltado para a câmera, `pok1.tga`, SizePixels 50) mostrava apenas a grade enquanto os anéis desenhavam. Causa raiz na D38 do plano: um `SizeScale` não definido é uma curva vazia depois de serializado e avalia para 0, então o tamanho era 0. Curvas opcionais tratam vazio como não definido. (FR-4, FR-7, FR-11)
  *Done when:* um teste renderiza o brilho no frame 38 e encontra pixels fora do fundo (0 antes da correção); um teste de sampler fixa que curvas vazias significam não definido; D38 do plano escrita.
  *Status:* concluída: pixels do brilho no frame 38 fora do fundo 2.417 de 65.536 depois (0 antes); `EffectPreviewStageTests.WarpSparkleFrame38_Draws_FR7`, `AuthoredSamplerTests.EmptyCurves_MeanUnset_NotZero_FR7`; `EffectPreviewStageTests`, `AuthoredSamplerTests`, `AuthoredAssetTests` passam. Nenhum valor de dado mudou; o owner pode rever a aparência no preview.

- [x] **T8.10** [core] Corrigir o quadrado visível do brilho do warp (bug do owner, gate T10.4): a cauda de alpha de `pok1.tga` é cortada para 0 em um limite quadrado e o blend linear a mostra (plano D39). Adicionar `AuthoredData.AlphaFloor` (padrão 0), `_AlphaFloor` no shader remapeando o alpha para `saturate((a - f) / (1 - f))`, a ligação em `EffectMaterials` (parte da chave do material), `sparkle.quad` definido como 0,1. (FR-3, FR-7)
  *Done when:* um teste renderiza o brilho no frame 38 e encontra o anel em volta do brilho igual ao fundo e o centro brilhante (falha com o floor em 0); testes unitários fixam o remapeamento e o padrão neutro; D39 do plano escrita.
  *Status:* concluída: pior desvio do anel em relação ao fundo 87 antes, 0 depois; pixels fora do fundo 2.417 antes, 826 depois; `EffectPreviewStageTests.WarpSparkleFrame38_NoSquareOutline_FR7`, `EffectMaterialsTests` (remapeamento, chave), `AuthoredAssetTests.Sparkle_AlphaFloorIsTenthAndOthersNeutral_FR7`.

- [x] **T8.11** [core] Corrigir o efeito anterior permanecendo no stage após trocar para um efeito de sprite (bug do owner, gate T10.4): o único mesh do objeto do slot é reutilizado pelo próximo play e uma parte de sprite ou modelo nunca o escreve, então o último frame STR / autorado continuava desenhado (plano D40; o `EffectSystem` do jogo tinha o mesmo defeito na reutilização de slot). `EffectRuntime.Release` oculta o mesh (`EffectMeshWriter.HideAll`). (FR-6, FR-11)
  *Done when:* testes renderizam STR depois sprite, autorado depois sprite, sprite depois STR e autorado depois STR em um stage e são iguais ao render de um stage novo do último efeito (os dois primeiros falham sem a correção); um teste de controller faz o mesmo pelo estado de play; um teste de mesh writer fixa `HideAll`; D40 do plano escrita.
  *Status:* concluída: antes da correção restavam 1.150 e 944 pixels do efeito anterior (STR para sprite, autorado para sprite), 0 depois; `EffectPreviewStageTests` 15/15, `EffectPreviewControllerTests` 9/9, `EffectMeshWriterTests` 12/12, PlayMode `EffectAllocationTests` 1/1.

- [x] **T8.12** [core] Corrigir `[Assert] Converting invalid MinMaxAABB` que fez o `EffectAllocationTests` de PlayMode falhar após a T8.11: `EffectMeshWriter.Commit` (mudança de layout em um mesh reutilizado) definia `subMeshCount` depois que `mesh.Clear()` deixou os bounds inválidos. O Commit agora define bounds finitos antes de `subMeshCount`; `EndLayout` ainda define os reais. (FR-6, FR-9)
  *Done when:* `EffectAllocationTests` (PlayMode) passa sem log inesperado; um teste de mesh writer executa mudanças de layout após `HideAll` sob `LogAssert.NoUnexpectedReceived` e verifica bounds finitos; classes de teste tocadas verdes; nenhum aviso novo.
  *Status:* concluída 2026-11-25: causa raiz em `Commit` (pilha: `Mesh.set_subMeshCount` a partir de `EndLayout` a partir de `StrPart.Bind`), correção de uma linha; `EffectAllocationTests` 1/1 (PlayMode), `EffectMeshWriterTests` 13/13, `EffectPreviewStageTests` 15/15, `EffectPreviewControllerTests` 9/9, `EffectSystemPlayTests` 16/16, `EffectPlayTests` 25/25, `AuthoredPartPlayTests` 8/8. O novo teste EditMode não falha sem a correção (o assert aparece apenas no carregamento em PlayMode); o teste de PlayMode é o gate de regressão.

- [x] **T8.13** [core] Alinhar `EffectSampler` com as decisões de interpolação do owner (T10.2, O1 a O5): anitype 0 mantém o aniframe da key base, anitypes 2 a 4 usam o delay da key base, anitypes 5 e 6 mantêm o aniframe base e `StrPart` registra um aviso por efeito (sem alocação por frame); duração contagem de frames / fps inalterada. (FR-3, FR-9, FR-10)
  *Done when:* `EffectSamplerTests` (anitype 0 com aniframe base 3 desenha a textura 3; delays da key base; 5 e 6 mantêm), `EffectSamplerReferenceTests` (O3 e O4 não mais pulados), `EffectPlayTests` (um aviso para anitype 6 em muitos frames e dois plays), `EffectPreviewStageTests` e `EffectAllocationTests` (PlayMode) passam; nenhum aviso novo.
  *Status:* concluída 2026-11-25: antes desta tarefa o código dava textura 0 para anitype 0, o delay da delta key, e nenhum aviso para 5 e 6.

## Fase 9: Testes de play, custo e arquitetura

- [x] **T9.1** [core] `EffectSpeedPlayTests` (PlayMode): uma entrada STR e um cilindro autorado em velocidade 2 terminam cada um na metade do tempo real da velocidade 1 (±1 frame); o índice de ciclo de uma entrada em loop após T em velocidade 2 é igual ao seu índice após 2T em velocidade 1; a imagem em velocidade 2 e tempo T é igual à velocidade 1 em 2T; velocidade 0,5 dobra um play; `TimeScale` 0 congela `Age`; uma entrada de sprite em velocidade 2 avança seu `SpriteActor` duas vezes mais rápido (NeedsData). (FR-4, FR-6, FR-11)
  *Done when:* os testes passam.

- [x] **T9.2** [core] `EffectOnUnitPlayTests` (PlayMode, NeedsData): uma entrada de warp tocada em um `UnitView` de poring andando (loader do Entity Sandbox) permanece nele enquanto a unidade se move. (FR-6, FR-7)
  *Done when:* o teste passa.

- [x] **T9.3** [critical] `EffectAllocationTests` (PlayMode): 300 instâncias (STR, sprite, cilindro e quad autorados; 100 em transforms móveis) dão 0 B de GC por frame em 300 frames, medido com `ProfilerRecorder` "GC.Alloc" no frame inteiro contra uma linha de base sem efeitos e em volta de `EffectRuntime.Tick`; 1.000 ciclos de início e parada após o aquecimento dão 0 B; o tempo de frame é escrito em `docs/specs/0012-effects/evidence/alloc-report.txt`. (FR-9)
  *Done when:* o teste passa e o arquivo de relatório existe.

- [x] **T9.4** [core] Estender `RoArchitectureTests`: as referências dos novos asmdefs; tipos do GRF apenas em `Core/Formats/`; nenhum `BinaryReader` em código de importador; `Uninarok.Effects` não referencia assembly de editor; nenhum tipo em `Uninarok.Effects` usa `UnityEngine.VFX`, `ParticleSystem` ou `ComputeShader`. (FR-2, FR-4)
  *Done when:* os testes de arquitetura passam.

- [x] **T9.7** [core] Sincronização de docs (adicionada pelo coordenador): plano §3 e §4.9 e §4.11 batem com o código após T6.10, T8.2, T8.5, T8.6 (decisões D34 a D36, tabelas de asmdef, listas de arquivos); `RoArchitectureTests` espera o conjunto de referências de Effects.Editor como ele está. (FR-1, FR-11)
  *Done when:* `RoArchitectureTests` passa e o plano lista os assemblies e arquivos que existem.

## Fase 10: Gates do owner e verificação final

- [x] **T10.1** [quick] (owner) Confirmação de UV (R5, resolvido pelo owner 2026-11-24, plano D22): quads STR usam o uv das keys do STR. O owner olha os quads STR de referência no preview e confirma que ficam certos com o uv do arquivo. Apenas confirmação visual; nenhuma mudança de plano depende disso. Bloqueia apenas a aprovação final abaixo.
  *Done when:* a confirmação do owner está registrada em str-reference.md.

- [x] **T10.2** [quick] (owner) Interpolação (D17): o owner decide cada diferença que a T0.1 listou em relação ao GRF. Bloqueia apenas a aprovação final abaixo.
  *Done when:* cada diferença listada está marcada como aceita, ou alterada primeiro por uma revisão de plano.
  *Status:* concluída 2026-11-25: o owner aceitou as cinco (O1 a O5, str-reference.md seção 8); o plano 4.2 e a D17 declaram as regras.

- [x] **T10.3** [quick] (owner) Aceitação do preview (FR-11) em uma entrada de warp e nos 10 arquivos de referência: filtro, play em loop, pause mantém, passo, scrubber até o fim, velocidade 0,5 dobra um play, stop volta ao frame 0, loop desligado toca uma vez; cada fundo; órbita de 90° (camada voltada para a câmera fica voltada para a câmera, quad de chão visto de lado); contagens do inspetor; uma textura com chave rosa e uma com chave preta mostram sua chave e transparência; apagar uma textura em uma cópia dos dados e verificar o marcador de ausente e seu único aviso. O owner confirma a olho; nenhuma imagem é salva.
  *Done when:* a confirmação do owner para as entradas de warp e os 10 arquivos de referência está registrada em str-reference.md em "Owner review".

- [x] **T10.4** [quick] (owner) Aparência da must-list (FR-5, FR-7): cada entrada da must-list (`firewall.str`, `fireball.act`, o brilho, os dois anéis, o modelo trap) toca com suas partes reais e nenhuma textura ausente; o owner confirma as partes do warp (anéis encolhendo e subindo, brilho se movendo e desvanecendo, azul aditivo) a olho na janela de preview; nenhuma imagem é salva.
  *Done when:* a confirmação do owner está registrada em str-reference.md em "Owner review".

- [x] **T10.5** [quick] (owner) Velocidade no preview (FR-4): `firewall.str` e uma entrada de warp em velocidade 1 e velocidade 2; um ciclo é reduzido à metade. O owner confirma a olho na janela de preview; nenhuma imagem é salva.
  *Done when:* a confirmação do owner está registrada em str-reference.md em "Owner review".

- [x] **T10.6** [quick] (owner) Verificação em jogo (FR-7): build de desenvolvimento em um Hercules local, Bootstrap; `/effect <path> <x> <y> loop` com cada um dos três caminhos do warp em uma célula de warp de prontera; o owner confirma cada um a olho no jogo, nenhum screenshot é salvo; nenhum aviso no log; unidades de job 45 continuam sem desenhar nada no jogo normal.
  *Done when:* a confirmação do owner dos três caminhos está registrada em str-reference.md em "Owner review".

- [x] **T10.7** [quick] (owner) Ferramentas dev em jogo (FR-8): a lista F11 mostra um efeito tocando com caminho, local, número de partes e idade; com dois efeitos em loop tocando, `/effect stop` deixa a lista vazia. O owner confirma no jogo; nenhum screenshot é salvo.
  *Done when:* a confirmação do owner está registrada em str-reference.md em "Owner review".

- [x] **T10.9** [quick] (owner) Captura do Profiler da carga do FR-9 (300 efeitos; 1.000 ciclos de início e parada) no PC do owner; captura e tempo de frame salvos na evidência.
  *Done when:* a captura está salva e seu tempo de frame está registrado na evidência.
  *Status:* concluída 2026-11-25 a pedido do owner: EffectAllocationTests (ProfilerRecorder GC Allocated In Frame e o marcador GC.Alloc, 300 efeitos, 1000 ciclos de início/parada, tempo de frame) executados no editor Unity no PC do owner, relatório evidence/alloc-report.txt; nenhuma captura da janela do Profiler foi feita. Tick médio 0,525 ms (mediana 0,489, p95 0,708, máx 0,947) para 300 instâncias; alocações na main thread em volta do Tick 0, em 1000 ciclos de início/parada 0, por tipo 0, avisos de runtime 0.

- [x] **T10.10** [quick] Salvar a evidência final: o relatório da verificação do FR-1 (Save check report, T8.4) como `docs/specs/0012-effects/evidence/check-report.txt` (executado duas vezes, mesmo texto; contagens e lista de ausentes), a lista de avisos e os valores `Doubtful` da must-list como `evidence/warnings.txt` e `evidence/doubtful.txt`. (FR-1, FR-5)
  *Done when:* os três arquivos existem e a segunda execução do relatório de verificação bate com a primeira.

## Fase 11: Retrabalho dos contratos da revisão de 2026-12-07

Ordem entre specs: esta fase e as seguintes (11 a 17) são o passo (1) da SPEC-0012; (2) SPEC-0014 e (3) SPEC-0015 vêm depois, como descrito no cabeçalho.

- [x] **T11.1** [quick] (retrabalho de T1.3) Acrescentar os tipos de dados dos planos §4.13 e §4.15 sem lógica: `EffectRowSpace`, `EffectTrajectory`, `EffectSidePattern`, `EffectRange`, `EffectAxis`, `EffectRowData` com seus campos, `EffectShakeData`, e `EffectProcedureParams` (classe abstrata, sem subclasses); acrescentar a `EffectKind` os valores `Part = 6`, `Ring = 7`, `Spr = 8`, `Shake = 9` no fim, e a `EffectAsset` os campos `Row` e `Shake`, a `AuthoredData` o campo `[SerializeReference] Params`. (FR-12, FR-13, FR-14)
  *Done when:* o projeto compila com 0 erros; os valores de `EffectKind` existentes (`Str` até `Procedural`) não mudam; os tipos novos têm os campos do plano §4.13 e §4.15 e nenhum corpo de método.

- [x] **T11.2** [quick] (retrabalho de T1.4) Acrescentar a `EffectSettings` os campos do plano §4.6 da revisão: `ProcedureTickSeconds` (0,016), `RoUnitsPerCell` (5), `ShakeSignal` (`NoiseSettings`), `ShakeGain` (0,1), `ShakeChannel` (1), `BeforeEntitiesQueue` (2990), `MaxRowCopies` (999), cada um com tooltip nomeando a fonte (pista do rustnarok, a verificar). (FR-12, FR-13, FR-14)
  *Done when:* `Assets/Settings/Effects/EffectSettings.asset` carrega com esses valores; cada valor novo tem tooltip.

- [x] **T11.3** [core] (retrabalho de T5.3) Trocar `EffectVertex` para 36 bytes com `float3 pivot` em `TEXCOORD1` (offset 24) e acrescentar a `EffectMeshWriter` a sobrecarga `WriteQuad` com pivô; a sobrecarga antiga escreve pivô 0, e STR, quads e cylinders autorais continuam com pivô 0. Ajustar `EffectMeshWriterTests`. (FR-9, FR-12)
  *Done when:* `EffectMeshWriterTests` passam com tamanho de vértice 36 B e pivô no offset 24; o STR de 3 camadas ainda escreve 12 vértices em 3 submalhas; `EffectPreviewStageTests` do quadro 32 de `hasty_fire_in_the_hole_7x7.str` segue passando.

- [x] **T11.4** [core] (retrabalho de T5.1 e T5.2) O shader `Uninarok/RoEffect` expande os cantos a partir de `pivot` quando `_FACING_CAMERA` (`TransformObjectToWorld(pivot) + right × x + up × y`) e troca `ZTest LEqual` por `ZTest [_ZTest]` (padrão `LEqual`); `EffectMaterials` põe `ZTest` e fila na chave do material (fila = 3000 + clamp(zIndex, −50, 50); `renderBeforeEntities` usa `EffectSettings.BeforeEntitiesQueue`). Ajustar `EffectMaterialsTests`. (FR-9, FR-12, FR-13)
  *Done when:* `Logs/Editor.log` não tem erro de shader para nenhuma variante; `EffectMaterialsTests` passam, incluindo: mesma chave dá a mesma instância, ZTest diferente dá material diferente, fila diferente dá material diferente.

- [x] **T11.5** [core] (retrabalho de T5.6) Trocar o contrato de procedural pelo do plano §4.14: `EffectProcedureFrame`, `IEffectProcedure` (`Layout`, `Write`, `HitTime`, `UsesHits`), `EffectLayoutBuilder`, `EffectDrawSpan`, `EffectWorldQuad` e o registro `EffectProcedures.TryGet`, ainda vazio. `EffectQuadSpan` e a antiga `IEffectProcedure` saem. `AuthoredPart` chama o registro; nome desconhecido ou `Params` nulo → placeholder com um aviso. Os métodos novos são stubs `NotImplementedException` até a T14.1. (FR-4, FR-13)
  *Done when:* os casos de cilindro e quad de T5.6 e o caso procedural não construído de T5.8 passam; uma busca no código por `EffectQuadSpan` não acha nada.

- [x] **T11.6** [quick] (retrabalho de T3.2) Ajustar o teste de reflexão de `RoStrCompilerTests`: continua proibindo atraso inicial, duplicata, wav e anexo no nível do `EffectAsset`, e permite `Row` e `Shake` aninhados (D42). (FR-2, FR-12)
  *Done when:* `RoStrCompilerTests` passa.

## Fase 12: Contexto de reprodução (plano §4.12)

- [x] **T12.1** [core] Test-first: `EffectContextTests` (EditMode, cria GameObjects raiz) com stubs de `EffectEnd`, `EffectContext`, `IEffectEntities`, `EffectView` e da sobrecarga `EffectRuntime.Play(EffectRef, in EffectContext, bool)` (`NotImplementedException`). Casos: sem outra ponta → a âncora; golpes < 1 → 1; semente fixa; entidade presente segue; entidade que some mantém a última posição e fica perdida para sempre; transform destruído idem; célula e ponto fixos; posições ao nascer guardadas no tick do vínculo; ponta sem posição usa a outra; sem nenhuma ponta a instância não desenha e termina com um aviso. Cada caso `[Ignore("pending T12.2")]`. (FR-13, FR-10)
  *Done when:* a classe compila e a execução mostra os casos ignorados, 0 falhas.

- [x] **T12.2** [core] Implementar `EffectEnd`, `EffectContext` (normalização no construtor), `IEffectEntities`, `EffectView`, a resolução de pontas por tick em `EffectInstance` e `EffectRuntime.Tick` (sem alocação, antes das partes), `EffectRuntime.Entities`, `EffectRuntime.Play(ref, ctx, loop)`, `EffectSystem.Entities` e `EffectSystem.Play(path, ctx, loop)`; `Play`, `PlayOn` e `PlayAtCell` viram atalhos com o mesmo comportamento. Remover os Ignores. (FR-13, FR-6)
  *Done when:* `EffectContextTests` passam; `EffectPlayTests` (T5.4 e T5.5) passam sem alteração.

- [x] **T12.3** [core] `EffectSystemDriver` define `Runtime.View` (eixos e giro) antes de cada `Tick`, a partir de `EffectSystem.Camera` (plano §5), que `World.View` preenche junto com `UnitSystem.Camera`; `Uninarok.Effects` não referencia `Uninarok.Units`. Acrescentar a `EffectSystemPlayTests` um caso: câmera de teste girada em 90° dá `View.YawDegrees` 90. (FR-12, FR-13)
  *Done when:* `EffectSystemPlayTests` passa com o caso novo.

## Fase 13: Parser de linha, dados e amostragem das partes por dados (plano §4.13)

- [x] **T13.1** [core] Test-first: `RoEffectRowParserTests` (RoImport, EditMode) com stubs de `RoEffectRow`, `RoEffectRowParser` (`TryParseLine`, `ToData`, `KeyFor`, `KnownParameters`). Casos: linhas `part`, `ring`, `spr` e `func quake` sintéticas; cada parâmetro de `KnownParameters` cai no seu campo; precedência por eixo e por dimensão (tabela fixada); `blendMode` 2, 1 e ausente; `fade` em `part` vira `FadeOut` e duvidoso; `wav` preservado e não tratado; nome desconhecido e valor ilegível viram `Unhandled` uma vez; `KeyFor` dá `texture/effect/_imported/<id>/<n>.<tipo>`; `KnownParameters` igual à lista de effect-parameters.md (lido como texto). Cada caso `[Ignore("pending T13.2")]`. (FR-12, FR-10)
  *Done when:* a classe compila e a execução mostra os casos ignorados, 0 falhas.

- [x] **T13.2** [core] Implementar `RoEffectRow` e `RoEffectRowParser` (`TryParseLine`, `ToData` com a precedência do plano §4.13, `KeyFor`, `KnownParameters`) em `Core/Effects/`. `blendMode` 2 → 5/2, 1 → 5/1, 8 e ausente → 5/6. `head=true` em `spr` vale deslocamento vertical de 100 px para cima quando não há `yOffset`. Acrescentar a effect-parameters.md a seção "Regras de combinação" no mesmo commit. Remover os Ignores. (FR-12)
  *Done when:* `RoEffectRowParserTests` passam; effect-parameters.md tem a seção "Regras de combinação".

- [x] **T13.3** [core] Implementar `RoEffectRowAssets.Build` (Uninarok.RoImport.Editor, em memória: `Kind`, `Path` = `KeyFor`, `Row` ou `Shake`, `TextureNames` com o caminho completo de origem e `Textures` por `RoImportContext.EffectTexture`, `Length` de Shake = atraso + duração em segundos, `Doubtful` com "rustnarok 5f860af, a verificar") e `RoEffectRowAssetsTests` (fonte temporária: Kind, Path, texturas resolvidas, ausente → placeholder e `TextureMissing`, Length de Shake, Doubtful, nada escrito em disco). (FR-12, FR-14)
  *Done when:* `RoEffectRowAssetsTests` passam.

- [x] **T13.4** [core] `RoEffectRowRealDataTests` (RoImport, EditMode, NeedsRefs: `Tools/refs/rustnarok-client/src/fx/effects.txt`): toda linha `part`, `ring`, `spr` e `quake` lê sem erro; as contagens por tipo saem no log do teste; 0 nomes fora da referência; nenhum parâmetro ou valor não tratado além de `wav` (que é do som); as linhas dos ids 1, 15 e 93 existem. (FR-12)
  *Done when:* o teste passa com essas condições.

- [x] **T13.4b** [quick] (retrabalho de T13.2) Acrescentar `public bool HasDuration;` a `EffectRowData`, logo antes de `Repeat` (plano §4.13, D51), e fazer o `RoEffectRowParser` gravá-lo true quando a linha escreve `duration` ou `durationRand` com valor legível; casos em `RoEffectRowParserTests` (com `duration`, com `durationRand`, sem nenhum) e uma linha em "Regras de combinação" do effect-parameters.md. (FR-12)
  *Done when:* `RoEffectRowParserTests` passam com os três casos novos.

- [x] **T13.5** [core] Test-first: `EffectRowSamplerTests` (Effects.Tests, EditMode) com stubs de `EffectRowSampler` (`CopyCount`, `CopyBirth`, `CopyLife`, `Length`, `Sample`, `SampleRing`), `EffectRowSample` e `EffectRingSample`. Um caso por grupo do plano §6: posição, tamanho, rotação e órbita, opacidade, mistura, número de cópias, tempos, trajeto, circlePattern, ring e spr; mesma semente dá mesma amostra em qualquer ordem de chamada. Inclui os stubs e casos de `CyclePeriod` (part, `pending T13.6`) e de `SpriteAction`, `SpriteLife`, `SampleSpriteFrame` e `PartSpriteFrame` (`pending T13.7`), do plano §4.13 (D51). Os casos de part vão com `[Ignore("pending T13.6")]`, os de ring e spr com `[Ignore("pending T13.7")]`. (FR-12, FR-13, FR-10)
  *Done when:* a classe compila e a execução mostra os casos ignorados, 0 falhas.

- [x] **T13.6** [core] Implementar `EffectRowSampler` para part: `CopyCount` (`duplicate`; -1 usa os golpes, até `MaxRowCopies`), `CopyBirth`, `CopyLife`, `Length`, `Sample` (posição por `EffectRandom` com canal, tamanho, ângulo, trajeto com arco, recuo, zOffset e padrões de alma e drenagem, órbita, alfa com quartos e sparkling, textura por `FrameDelay`, circlePattern). Sem alocação. Antes, acrescentar `public bool IsSpr;` a `EffectRowData` (plano §4.13, D51), gravado pelo `RoEffectRowParser` para linhas `spr` (com um caso no teste do parser) e definido nas linhas `spr` montadas pelos testes do sampler. Remover os Ignores de T13.5 de part. (FR-12, FR-9)
  *Done when:* os casos de part de `EffectRowSamplerTests` passam; 10.000 amostras alocam 0 B (`GC.GetAllocatedBytesForCurrentThread`).

- [x] **T13.7** [core] Implementar `SampleRing` (animações 0 a 5, fade em quartos, giro de 0,25° por ms, inclinação angleX, angleY e angleZ, arco parcial, uv esticado) e a amostragem de spr e de sprite em part (`SpriteAction`, `SpriteLife`, `SampleSpriteFrame`, `PartSpriteFrame`, `Sample` de linha `spr`; quadros por ms e por ticks, `drawn`, `stopAtEnd`, `hold`; plano §4.13, D51; `restart` é do player, na T14.3); remover os Ignores de ring e spr. (FR-12)
  *Done when:* `EffectRowSamplerTests` passa por completo.

## Fase 14: Partes por dados e procedurais por família (FR-4, FR-9, FR-12, FR-13)

- [x] **T14.1** [core] Implementar em `EffectMeshWriter` os lotes (`AddQuads`, um lote por textura, blend, facing e opções; `HideQuad`) com o limite de 65.535 vértices pela soma (`EndLayout` retorna false acima dele), e os corpos de `EffectDrawSpan` (`Billboard` com pivô, `WorldQuad` convertido ao espaço do objeto) e de `EffectLayoutBuilder.Batch`. Ajustar `EffectMeshWriterTests`: quad oculto tem área zero; soma acima do limite faz `EndLayout` retornar false. (FR-9, FR-12)
  *Done when:* `EffectMeshWriterTests` passam com esses casos.

- [x] **T14.2** [core] Implementar `EffectRowPart` (Kind Part e Ring, sem sprite): no bind, número de cópias, cópias vivas (`⌈vida máxima / intervalo⌉ + 1`), lotes e pré-alocação; por tick nascem as cópias (captura das pontas ao nascer da cópia), amostram-se as vivas, escrevem-se por `EffectDrawSpan` e oculta-se o resto; `Repeat` com `RepeatDelay`, `DelayLate` só nos reinícios; fim no `Length`. Acrescentar `EffectRowPartPlayTests` (PlayMode) com: cópia com `attachedEntity` segue o `IEffectEntities` de teste e sem ele fica onde nasceu; trajeto captura as duas pontas; `duplicate` 8 desenha 8 quads; `fileList` troca a textura; fim no `Length`; `Stop` limpa. (FR-12, FR-13)
  *Done when:* os casos citados de `EffectRowPartPlayTests` passam.

- [x] **T14.3** [core] Implementar `EffectSpriteQuads` (camadas do quadro do `SpriteAnimation` como quads: página de atlas, uv do Sprite, deslocamento, espelho, escala, rotação, tint; um lote por página), `EffectLayoutBuilder.SpriteBatch`, e o caminho de spr em `EffectRowPart` (sprite por `EffectSpriteAnimations.TryGet` no bind; sem ele, placeholder com aviso). A subida do `head` já vem em `YOffset` pelo parser e não é somada de novo; a vida e o quadro vêm do sampler (D51); `Restart` recomeça a parte a cada novo pedido. Acrescentar o caso de spr a `EffectRowPartPlayTests` (NeedsData). (FR-12)
  *Done when:* o caso de spr de `EffectRowPartPlayTests` passa, com a contagem de quads do quadro.

- [x] **T14.4** [core] Test-first: `EffectProcedureTests` (EditMode, frames montados em código) e as classes `ProjectileParams`, `FallPerHitParams` e `RisingBandsParams` (campos do plano §4.14, sem lógica), com stubs de `ProjectileProcedure`, `FallPerHitProcedure` e `RisingBandsProcedure`. Casos: projectile sai de `OtherBirth` e chega a `AnchorBirth` no tick 20 + voo, gira pelo rumo menos o giro da vista, um objeto por tick de lançamento; fall_per_hit desenha uma flecha por golpe (1 e 5), acompanha `AnchorNow`, dá `HitTick` dos golpes 0 a 4, anel ao pousar e faíscas (D53); rising_bands (312, 320) número de segmentos e brilhos por tick, alfa em forma fechada igual à simulação por tick reescrita no teste, um lote por textura usada (2 no 312, 3 no 320); (tipos e assinaturas do plano §4.14, D52); `Write` duas vezes com a mesma moldura escreve o mesmo. Cada caso `[Ignore]` com "pending T14.5", "pending T14.6" ou "pending T14.7", conforme a família. (FR-13, FR-10)
  *Done when:* a classe compila e a execução mostra os casos ignorados, 0 falhas.

- [x] **T14.5** [core] Implementar a família `projectile` (Fire Ball, plano §4.14), o registro `EffectProcedures` por nome (`projectile`, `fall_per_hit`, `rising_bands`), a montagem da moldura em `AuthoredPart` (Layout no bind, Write por tick); remover os Ignores de projectile. (FR-13, FR-4)
  *Done when:* os casos de projectile de `EffectProcedureTests` passam e `EffectPlayTests` segue passando.

- [x] **T14.6** [core] Implementar a família `fall_per_hit` (Fire Bolt e Cold Bolt, com anel e faíscas), `HitTick`, `UsesHits` e `EffectRuntime.TryGetHitTime`; remover os Ignores de fall_per_hit. (FR-13, FR-9)
  *Done when:* os casos de fall_per_hit de `EffectProcedureTests` passam.

- [x] **T14.7** [core] Implementar a família `rising_bands` (curas 312 e 320: faixas com onda e esmaecimento em forma fechada por tick, brilhos billboard que sobem, um lote por textura usada); remover os Ignores de rising_bands. (FR-13)
  *Done when:* os casos de rising_bands de `EffectProcedureTests` passam.

- [x] **T14.8** [quick] Autorar as quatro entradas procedurais em `Assets/Data/Effects/Authored/texture/effect/_authored/`: `fire_ball/fire_ball.proc.asset` (24), `fire_bolt/fire_bolt.proc.asset` (31), `heal/heal_312.proc.asset` e `heal/heal_320.proc.asset`, com `Params` da família, valores da tabela do plano §4.14 e `Doubtful` com uma linha por valor e sua fonte. (FR-13, FR-5)
  *Done when:* os quatro assets existem nesses caminhos; cada `Path` é igual à sua chave; o tipo de `Params` é o da família; `Doubtful` tem uma linha por valor da referência.

- [x] **T14.9** [quick] Executar Convert Effect Folder (Unity-MCP) para as texturas nomeadas pelas entradas `.proc` (`fire_ball`, `fire_bolt`, `heal`), pela categoria `effecttexture`; uma nova execução não importa nada. (FR-2, FR-13)
  *Done when:* cada textura nomeada tem sua saída `Art/Imported/effect/…png` com entrada de ledger; uma segunda execução não importa nada.

- [x] **T14.9b** [core] (retrabalho de T14.3) A busca de sprite dos efeitos (`EffectSpriteAnimations.TryGet` e o resolvedor do `EffectPreviewStage`) aceita um sprite parado do catálogo (`Still` preenchido, sem `SpriteAnimation`) e o desenha como uma ação de um quadro, com o pivô do próprio sprite (plano D54). `EffectSpriteQuads` e as partes de sprite (linhas `spr`, `part` com sprite, famílias, `SpritePart`) funcionam com ele. (FR-4, FR-12, FR-13)
  *Done when:* um teste (NeedsData) resolve `particle4` e escreve um quad com a textura dele; `EffectRowPartPlayTests`, `EffectProcedureTests` e `EffectPreviewStageTests` seguem passando.

- [x] **T14.10** [core] `ProcedureAssetTests` (EditMode, NeedsData): as quatro entradas `.proc` estão registradas, têm `Params` do tipo da família, suas texturas nomeadas estão presentes e convertidas, e `Doubtful` lista os valores da referência. (FR-13, FR-10)
  *Done when:* `ProcedureAssetTests` passa.

## Fase 15: Tremor de câmera (plano §4.15)

- [x] **T15.1** [core] Test-first: `EffectShakeTests` (PlayMode) com stub de `ShakePart` e o asmdef de `Uninarok.Effects` referenciando `Unity.Cinemachine`. Casos: nenhum evento de impulso antes do atraso e um depois, com a duração do dado, na velocidade 1 e 2; `Stop` antes do atraso não cria evento; durante o tremor, o evento é cancelado. Cada caso `[Ignore("pending T15.2")]`. (FR-14, FR-10)
  *Done when:* a classe compila e a execução mostra os casos ignorados, 0 falhas.

- [x] **T15.2** [core] Implementar `ShakePart` (Kind Shake: comprimento = atraso + duração, não desenha) criando o evento com `CinemachineImpulseManager` (`NewImpulseEvent`/`AddImpulseEvent`, plano §4.15), com `Stop` e `StopAll` cancelando; criar o asset `NoiseSettings` do tremor (só posição, a partir do preset "6D Shake", com pico de cerca de 0,1 unidade) e ligá-lo em `EffectSettings`; remover `ShakeGain` de `EffectSettings` e do asset (D55); remover os Ignores. (FR-14, FR-9)
  *Done when:* `EffectShakeTests` passam, incluindo o caso sem alocação após o aquecimento.

- [x] **T15.3** [core] Acrescentar `CinemachineImpulseListener` (canal do tremor, `SignalCombinationMode.UseLargest`) à `CinemachineCamera` em `RoCameraRig` e no `RoCameraRig.prefab`, e `RoCameraShakeTests` (PlayMode): o impulso desloca a câmera sem girá-la, dois sobrepostos não passam de um, a pose volta ao fim. (FR-14)
  *Done when:* `RoCameraShakeTests` passa (com um impulso ativo por N quadros e depois nenhum, a posição do `CameraTarget` é bit a bit igual à de uma câmera gêmea sem tremor) e os testes existentes de câmera passam.

## Fase 16: Entidades, golpes, comandos dev e preview (FR-8, FR-11, FR-13; plano §4.4, §4.8, §4.11, §4.12)

- [x] **T16.1** [core] Índice: `EffectCatalogIndex.UsesHits`, `EffectCatalog.UsesHits(path)` (O(1), sem carregar), `EffectCatalog.CollectFolder(prefix, into)`; `RoEffectCatalogIndexConverter` preenche `UsesHits` (procedural cuja família diz `UsesHits`, ou parte com `Duplicate` -1) e sobe a versão de regras; `EffectSystem.UsesHits` e `EffectSystem.TryGetHitTime`. Casos em `EffectCatalogIndexTests` e `EffectCatalogTests`: `UsesHits` de `fire_bolt.proc` true e de `firewall.str` false; índice antigo sem o array responde false; `CollectFolder` lista as entradas da pasta em ordem ordinal. (FR-13, FR-5)
  *Done when:* os casos passam; após Rebuild Effect Index (Unity-MCP) `_index.asset` tem `UsesHits` preenchido, e uma nova execução não muda nada.

- [x] **T16.2** [core] `PresenterEffectEntities` (World.View, `IEffectEntities` sobre `WorldPresenter.ViewOf`, por id de servidor) e `WorldBootstrap` define `EffectSystem.Entities` ao carregar o mapa. `PresenterEffectEntitiesTests` (World PlayMode): o id de uma unidade criada devolve sua posição; um id ausente devolve false. (FR-13, FR-6)
  *Done when:* `PresenterEffectEntitiesTests` passa.

- [x] **T16.3** [core] Test-first: estender `EffectCommandParseTests` (World EditMode) com `on=self`, `on=123`, `other=45,60`, `hits=5`, ordem livre, opção repetida ou desconhecida → erro, `hits` fora de 1..999 → erro, caminho com espaços e opções, caminho terminado em `/`; stubs de `EffectCommand.Anchor`, `Other` (`EffectCommandEnd`) e `Hits`. Casos `[Ignore("pending T16.4")]`. (FR-8, FR-13, FR-10)
  *Done when:* a classe compila e a execução mostra os casos ignorados, 0 falhas.

- [x] **T16.4** [core] Implementar no `EffectCommand.TryParse` as opções `on=`, `other=` e `hits=` (tiradas do fim, antes de `loop` e da célula) e o caminho terminado em `/`; remover os Ignores. (FR-8, FR-13)
  *Done when:* `EffectCommandParseTests` passa por completo.

- [x] **T16.5** [core] `EffectDevCommands` executa a forma nova: monta o `EffectContext` (`on=` self ou id; "unit <id> not in sight" quando o id não está à vista; `other=` id ou célula; `hits=`) e chama `EffectSystem.Play(path, ctx, loop)`; caminho terminado em `/` toca todos os assets da pasta com o mesmo contexto e informa a contagem; `EffectDebugView` mostra âncora, outra ponta e golpes; `docs/devtools-commands.md` passa a linha `/effect … on= other= hits=` a implemented no mesmo commit. (FR-8, FR-13)
  *Done when:* em build de desenvolvimento, `EffectDevStopPlayTests` passa e um caso novo nele mostra a mensagem com a contagem para uma pasta; `docs/devtools-commands.md` lista a forma com as opções como implemented.

- [x] **T16.6** [core] Preview: `EffectPreviewStage` ganha dois marcadores de entidade no chão a 5 células (conjurador, id 1; alvo, id 2), implementa `IEffectEntities` (`Runtime.Entities`) e indica que há um tremor ativo (a câmera do preview não tem Cinemachine). Casos novos em `EffectPreviewStageTests`: uma parte com `attachedEntity` segue o marcador do alvo quando ele se move; o indicador de tremor acende durante a janela e apaga depois. (FR-11, FR-13, FR-14)
  *Done when:* os casos novos de `EffectPreviewStageTests` passam; os casos do quadro 32 e do angelus seguem passando.

- [x] **T16.7** [core] Preview: `RoEffectPreviewWindow` escolhe a âncora (alvo, conjurador ou célula sob o alvo), a outra ponta (conjurador, alvo ou nenhuma) e os golpes (1 a 10); um alternador faz o alvo andar em círculo; tocar uma pasta da árvore toca todos os assets dela com o mesmo contexto (`CollectFolder`). Casos novos em `EffectPreviewControllerTests`: tocar uma pasta toca N assets; a âncora escolhida vai ao contexto. (FR-11, FR-13)
  *Done when:* os casos novos de `EffectPreviewControllerTests` passam e a janela compila.

- [x] **T16.8** [core] Inspetor: `EffectInspectorModel` e `EffectInspectorPanel` mostram, para Part, Ring e Spr, os parâmetros como no arquivo (`Row.Parameters`), os não tratados (`Row.Unhandled`) e os valores duvidosos; para um procedural, a família e os parâmetros; para Shake, atraso e duração. Casos novos em `EffectInspectorModelTests` para um asset Part, um procedural e um Shake construídos em código. (FR-11, FR-12)
  *Done when:* os casos novos de `EffectInspectorModelTests` passam.

## Fase 17: Custo, arquitetura e evidência da revisão (FR-4, FR-9, FR-12, FR-13, FR-14)

- [x] **T17.1** [core] Estender `RoArchitectureTests`: `Uninarok.RoImport.Core` referencia `Uninarok.Effects`; `Uninarok.Effects` não referencia `Uninarok.CameraRig`, `Uninarok.Units` nem assemblies `Uninarok.World*`. A checagem de VFX, partículas e compute já existente continua valendo. (FR-4, FR-12)
  *Done when:* `RoArchitectureTests` passa.

- [x] **T17.2** [core] Estender `EffectAllocationTests` (PlayMode, NeedsData): mistura de 50 partes por dados (cópias e spr), 30 procedurais (as quatro entradas) e 10 tremores, com pontas em entidades em movimento: 0 B de GC por quadro em 300 quadros; 1.000 inícios e paradas com contexto após o aquecimento: 0 B. (FR-9, FR-12, FR-13, FR-14)
  *Done when:* `EffectAllocationTests` passa com esses casos.

- [x] **T17.3** [quick] Regenerar `docs/specs/0012-effects/evidence/alloc-report.txt` com a carga da revisão (saída de `EffectAllocationTests`), com as alocações por quadro, os 1.000 ciclos e o tempo de quadro médio, mediana e p95. (FR-9)
  *Done when:* o arquivo contém as alocações por quadro e os 1.000 ciclos da carga nova, e o tempo de quadro.

- [x] **T17.4** [core] `RoEffectRowParser` lista `shadowTexture` em `Unhandled` (exceção do FR-12), com caso em `RoEffectRowParserTests`. (FR-12)
  *Done when:* `RoEffectRowParserTests` passa, com um caso que mostra `shadowTexture` em `Unhandled`.

- [x] **T17.5** [core] `/effect` usa o `EffectSettings` que o bootstrap entrega a `EffectSystem.Settings`, sem carregá-lo por Addressables (D57); `EffectDevRealCatalogPlayTests` fornece o asset como o bootstrap faz. (FR-8)
  *Done when:* `EffectDevRealCatalogPlayTests`, `EffectDevStopPlayTests` e `EffectDevCommandsTests` passam, e nenhum código de runtime cita o endereço Addressables do `EffectSettings`.

- [x] **T17.6** [core] Família `arc_per_hit` (`ArcPerHitParams`, plano §4.14, D58), registrada em `EffectProcedures`, com testes primeiro; entrada autorada `texture/effect/_authored/soul_strike/soul_strike.proc` e índice reconstruído. (FR-13, FR-9)
  *Done when:* `EffectProcedureTests` e `ProcedureAssetTests` passam com casos da família (lançamento por golpe, partida no conjurador e chegada no alvo, leque, rastro, `HitTick`, mais de 7 golpes, sem alocação), e o índice marca `UsesHits` para `soul_strike.proc`.

## Fase 18: Rumo do golpe padrão pela direção do alvo (FR-13; plano §4.12, §4.14, D63)

- [x] **T18.1** [core] Test-first: declarar `IEffectFacings` (plano §4.12), `EffectInstance.AnchorFacing`, o parâmetro `anchorFacing` (padrão zero) no fim do construtor da moldura e `PresenterEffectEntities.TryGetFacing` como stub. Casos novos com `[Ignore("pending T18.2")]`: em `EffectContextTests`, uma âncora entidade grava a direção do tick do vínculo e não muda depois; sem `IEffectFacings`, numa ponta célula ou ponto, ou sem resposta, fica zero. Em `EffectProcedureTests`, o anel e as faíscas do `hit_spark` seguem `AnchorFacing` e ignoram a outra ponta (substituem os casos do rumo para a outra ponta); sem direção, o sul. Em `PresenterEffectEntitiesTests`, as oito direções de rede dão os vetores unitários (norte +z, oeste −x, leste +x) e um id ausente dá false. (FR-13)
  *Done when:* tudo compila, os casos novos estão ignorados e os demais dessas classes passam.

- [x] **T18.2** [core] Implementar: o runtime grava `AnchorFacing` no vínculo (só para âncora entidade com `IEffectFacings`), `AuthoredPart` o passa à moldura, `HitSparkProcedure` o usa como rumo (zero → sul) e `PresenterEffectEntities` implementa `IEffectFacings` pela `UnitView.Facing`; remover os Ignores. (FR-13, FR-9)
  *Done when:* `EffectContextTests`, `EffectProcedureTests`, `PresenterEffectEntitiesTests` e `EffectAllocationTests` passam, este com 0 B.

- [x] **T18.3** [core] Reconferir as onze skills de primeira classe que tocam o golpe 0 (as da T18.3 da TASKS-0014): renders com o alvo virado em direções diferentes, lado a lado com os GIFs; atualizar as observações em `docs/specs/0014-skill-data/visual-check.md` (as que não baterem voltam para reprovada), regenerar a lista pelo menu e tirar ou ajustar o item do BACKLOG. (FR-13)
  *Done when:* as onze observações citam esta tarefa, a lista está regenerada e o item do BACKLOG saiu ou diz o que falta.
## Fase 19: Ordem de desenho e altura do STR (FR-3; plano D64, D65)

- [x] **T19.1** [core] Testes primeiro (D64): `EffectSettings.AfterEntitiesQueue` (3100); `EffectMaterials.Get` usa 3100 + `zIndex` limitado a ±50 (antes 3000) e a `BeforeEntitiesQueue` com `renderBeforeEntities`; a parte `GroundDecal` de `layered_parts` pede material com `renderBeforeEntities`. Um teste de render no palco de preview: uma unidade entre a câmera e um STR é coberta por ele; o lock-on fica sob a unidade. (FR-3)
  *Done when:* `EffectMaterialsTests`, o teste de ordem e `EffectAllocationTests` (0 B) passam; o `Editor.log` não tem aviso novo.

- [x] **T19.2** [core] Testes primeiro (D65): `VerticalBaseCells` −0,7 no asset de settings; `StrPartTests` e os testes de amostragem passam com o valor novo (cantos sobem 0,6 célula); `ConservativeRadius` cobre o valor negativo. (FR-3)
  *Done when:* os testes de STR passam e o render da Estocada mostra a explosão no peito.

## Fase 20: Velocidade do STR e sorting groups no preview (FR-3; plano D66, D67)

- [x] **T20.1** [core] Testes primeiro (D66): `EffectSettings.StrSpeed` (1,25 no código e no asset); o quadro do STR é idade × fps × `StrSpeed` e a duração de um STR que não está em laço é a contagem de quadros / (fps × `StrSpeed`). (FR-3)
  *Done when:* os testes de STR (sampler, play e preview) passam com o fator; o estouro do Perfurar aparece até +150 ms no render.

- [x] **T20.2** [core] Testes primeiro (D67): `EffectPreviewStage.Render` chama `SortingGroup.UpdateAllSortingGroups()` antes de desenhar; um teste de PlayMode desenha uma camada de ordem 65 dentro de um `SortingGroup` sob um efeito na fila 3100 e confere que o efeito fica por cima. (FR-3)
  *Done when:* o teste de PlayMode passa; o render do preview mostra a cabeça atrás da explosão da Estocada.

## Fase 21: Espaço de cor Gamma (FR-3; plano D68, D69)

- [x] **T21.1** [core] Capturar antes, em Linear, mapas (um externo, um interno), um modelo, unidades, overlay de combate, UI e os efeitos do Cavaleiro; trocar `Color Space` para `Gamma` e corrigir o que dependia de Linear (comentários e testes que fixam valores; a sombra é a T12.1 da TASKS-0009). (FR-3)
  *Done when:* `ProjectSettings` em Gamma; `EffectPreviewStageTests`, `EffectMaterialsTests` e os testes de PlayMode de ordem de desenho passam; as capturas de antes e depois existem com a mesma câmera.
  *Status:* concluída: `m_ActiveColorSpace` 0; o Unity também desliga `m_LightsUseLinearIntensity` (Gamma). Nenhuma textura reimportou, nenhum shader nem código convertia cor; o comentário do `RoEffect` e dois itens do BACKLOG saíram. Testes em Gamma iguais aos de Linear: `EffectPreviewStageTests` 20/20, `EffectMaterialsTests` 17/17 (depois de um domain reload: o shader reimportado deixou um wrapper velho no `EffectSettings` carregado), `SpritePaletteTests`, `UnitPreviewStageTests`, `OwnInputTests`, `RoRswLightingTests` e os de PlayMode `EffectOverUnits`, `UnitDepth`, `UnitGround`, `GroundItemDepth`; `EffectPreviewControllerTests` com as duas falhas que já existiam em Linear (a pasta do warp tem 4 assets). Capturas fora do repositório (`compare-gamma/before`, `after`).

- [x] **T21.2** [core] Bordas (D69): nas skills reconferidas, achar os brilhos com borda quadrada e limpá-los (`AlphaFloor` na entrada autoral; na textura de STR, pelo importador); reimportar e commitar o gerado. (FR-3)
  *Done when:* nenhuma borda quadrada nos renders das skills conferidas; os testes da entrada ou do importador tocado passam.
  *Status:* concluída: só a Brandir Lança mostrou borda (em +240 e +330 ms, um degrau reto à direita e no alto; existia também em Linear, mais fraco). O GIF mostra borda redonda e suave. Causa: texturas BMP cujo gradiente chega aceso à borda (`ring_b` até 83 níveis em 275 de 508 texels da borda; `invenom_ring`, `fire_smoke_c`, `fire_smoke_d`, `freeze_ice_part`). Correção pelo importador (plano §4.3, D69): lista `EdgeFade` em `effect-textures.json`, `RoEdgeFade`, banda no `userData`; as cinco texturas reconvertidas (só PNG e `.meta` mudaram). `lens_b` fica fora (traço, reto de propósito). `RoEffectEdgeFadeTests` 3/3, `RoEffectTextureConverterTests` 6/6, `RoEffectColorKeyTests` 18/18, `EffectPreviewStageTests` 20/20.

## Acceptance by the owner (not tasks)

- Não são tarefas e não bloqueiam nenhuma fase. Dependem do importador da SPEC-0014 (FR-11 dela), que gera os assets `_imported/<id>/` dos ids citados; só depois dele o owner os confirma a olho, sem salvar imagem.
- Preview (FR-12, depende da SPEC-0014): os 8 clarões do hit (id 1) e a bola do Jupitel (id 93, com as duas entidades).
- Preview (FR-13, depende da SPEC-0014 para as linhas de id; Fire Ball e Fire Bolt já existem como procedurais autorados): Fire Ball (24) voa de uma entidade à outra; Fire Bolt (31) com 5 golpes acompanha o alvo que anda; uma parte com `attachedEntity` segue a unidade e uma sem ele fica no lugar; curas 312 e 320 desenham suas faixas; Soul Strike (15), já um procedural autorado, sai do conjurador.
- Em jogo (FR-13): `/effect … on= other= hits=` em um build de desenvolvimento, com um Hercules local.
- Tremor (FR-14, depende da SPEC-0014): Meteor Storm (id 92) treme no tempo do dado e a câmera volta ao lugar.
- Build de release sem as opções de dev (FR-13).

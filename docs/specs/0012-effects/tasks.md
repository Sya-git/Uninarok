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

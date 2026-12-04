# Fatos de STR (como lidos pelo GRF)

| | |
|---|---|
| **Belongs to** | [SPEC-0012](spec.md) (material de referência, normativo para o seu tópico: formato STR, mapeamento do GRF, semântica de amostragem; plano [PLAN-0012](plan.md) §4.1, §4.2) |
| **Status** | Levantamento T0.1 de 2026-11-24. Seções ainda a serem escritas por tarefas posteriores: colour key (T0.2b), escala e pivô, regras de entradas autoradas |
| **Data set** | `Uninarok-client/Assets/Editor/GRF Resources~/data`: todo arquivo cujo nome termina em `.str` (2.995: 2.994 sob `texture/effect/`, 1 sob `sprite/이팩트/`) |
| **Method** | Todo arquivo lido duas vezes: pelo `GRF.dll` (`GRF.FileFormats.StrFormat.Str`, em uma ferramenta PowerShell descartável) e por um leitor de bytes independente (Python `struct`, layout do §2), comparados campo a campo. A API de interpolação do GRF chamada em cada frame inteiro dos 10 arquivos de referência e comparada com a regra do plano §4.2. Saída bruta: [evidence/str-survey.txt](evidence/str-survey.txt). As ferramentas descartáveis não são commitadas. |

Status de cada afirmação: **Confirmed** (verificada em todo arquivo do data set), **Candidate** (consistente com os dados ou uma segunda fonte, ainda não confirmada visualmente pelo owner), **Lead** (apenas roBrowserLegacy, plano §1).

## 1. Resumo

- Uma versão nos dados: `0x94`, todos os 2.995 arquivos. Taxa de frames 60 em todo arquivo.
- O GRF lê todo arquivo. Concorda com a leitura de bytes em todo campo de toda key, exceto três coisas que o adaptador precisa tratar (§3): o ângulo vem em graus, um delay `+inf` vem como 0, e os nomes de textura precisam da codificação coreana.
- Nenhum arquivo tem coordenadas de textura diferentes do retângulo completo (R5: 0 de 2.995 arquivos).
- A API de interpolação do GRF **não** aplica as delta keys por frame do arquivo, então não pode ser o oráculo offline. As diferenças foram decididas pelo owner no §8 (O1 a O5).
- Os dados confirmam o significado de delta keys da pista: para cada uma das 49.383 delta keys, base + delta × (próximo frame base − frame base) dá a posição, os cantos, o ângulo, a cor e o uv da próxima key base.

## 2. Layout do arquivo (versão 0x94) — Confirmed

Little-endian. O leitor de bytes consome todo arquivo exatamente até o fim (nenhum arquivo tem bytes sobrando).

| Offset | Size | Field |
|---|---|---|
| 0 | 4 | magic `STRM` |
| 4 | 4 | versão, uint32 (`0x94`) |
| 8 | 4 | taxa de frames, uint32 |
| 12 | 4 | contagem de frames ("max key"), uint32 |
| 16 | 4 | contagem de camadas, uint32 |
| 20 | 16 | reservado |
| 36 | … | camadas, na ordem do arquivo |

Camada: contagem de texturas (int32), depois essa quantidade de slots de nome de 128 bytes (terminados em NUL, CP949), depois a contagem de keys (int32), depois essa quantidade de keys de 124 bytes.

Key (124 bytes): frame int32, tipo uint32, posição 2 × float, uv 8 × float, cantos 8 × float (quatro x, depois quatro y), aniframe float, anitype uint32, delay float, ângulo float, cor 4 × float, blend de origem uint32, blend de destino uint32, mtpreset uint32.

## 3. Mapeamento do GRF (plano §4.1 `RoStr`, `RoStrKey`) — Confirmed

Tipos do GRF: `Str` (construtor `Str(MultiType)`, como o `RoSprReader` o monta a partir dos bytes), `StrHeader`, `StrLayer`, `StrKeyFrame`. "Igual" significa igual à leitura de bytes nos 2.995 arquivos.

| Plan field | GRF member | Notes |
|---|---|---|
| `RoStr.Version` | `StrHeader` do GRF montado sozinho a partir dos bytes (`new StrHeader(new ByteReader(bytes, 0), new Str())`, plano D24): `MajorVersion \| MinorVersion << 8` | O GRF dá 148, minor 0, para `0x94` (`HexVersionFormat` `0x9400`); `StrHeader` sozinho só analisa o header e lança `GrfException` em magic errado. **O `Str` do GRF aceita qualquer versão** e a lê com o layout 0x94 sem erro (versões 0x95, 0x93 e 0x01 todas leem "OK"), então o `RoStrReader` verifica a versão do header contra `0x94` antes de `new Str(bytes)` ler o corpo. O leitor nunca lê os bytes ele mesmo |
| `RoStr.Fps` | `Str.Fps` (int) | igual; 60 em todo arquivo |
| `RoStr.FrameCount` | `Str.MaxKeyFrame` (int) | igual. O `Str.KeyFrameCount` do GRF é `MaxKeyFrame + 1` (ver §8 O2); não usado |
| `RoStr.Layers` | `Str.Layers` (`List<StrLayer>`), ordem do arquivo | contagem e ordem iguais |
| `RoStrLayer.TextureNames` | `StrLayer.TextureNames` (`List<string>`) | decodificado com `Utilities.Services.EncodingService.DisplayEncoding`, que é Windows-1252 por padrão: `번개1.bmp` vem como `¹ø°³1.bmp`. Defina `DisplayEncoding = EncodingService.Korean` (code page 949) em volta da leitura e restaure depois, como `RoActReader` e `RoGndReader` fazem; então igual. Apenas 3 de 58.410 nomes não são ASCII (`texture/effect/ado.str`) |
| `RoStrLayer.Keys` | `StrLayer.KeyFrames` (`List<StrKeyFrame>`) | contagem e ordem iguais; as keys são ordenadas por frame em toda camada dos dados |
| `RoStrKey.Frame` | `StrKeyFrame.FrameIndex` (int) | igual |
| `RoStrKey.Type` | `StrKeyFrame.Type` (int) | igual; só 0 (base) e 1 (delta) ocorrem |
| `RoStrKey.Position` | `StrKeyFrame.Offset` (`TkVector2`: `X`, `Y`) | igual; pixels, y para baixo |
| `RoStrKey.Uv0..Uv3` | `StrKeyFrame.UVs` (`float[8]`) | igual. Armazenado cru como `Uv0 = (UVs[0], UVs[1])`, `Uv1 = (UVs[2], UVs[3])`, `Uv2 = (UVs[4], UVs[5])`, `Uv3 = (UVs[6], UVs[7])`. Estes **não são quatro uvs de canto**: o GRF os lê como dois pontos (`InterpolatedKeyFrame.GetUVVector(UvPointId)` devolve `(UVs[0], UVs[1])` para `TopLeft` e `(UVs[2], UVs[3])` para o valor que o GRF chama `TopRight`, que contém (1, 1)); `UVs[4..7]` são iguais a `UVs[0..3]` em toda key dos dados e o GRF não tem acessor para eles. Toda key base contém (0, 0, 1, 1, 0, 0, 1, 1), toda delta key 0 (§5). Uvs de canto: §6 |
| `RoStrKey.Xy0..Xy3` | `StrKeyFrame.Positions` (`float[8]`) | igual; canto i = `(Positions[i], Positions[4 + i])`, i = 0 superior esquerdo, 1 superior direito, 2 inferior direito, 3 inferior esquerdo (GRF `PointId`, `GetXYVector`), pixels relativos a `Position`, y para baixo. Exemplo `firewall.str`: x (−32, 32, 32, −32), y (−32, −32, 32, 32) |
| `RoStrKey.AniFrame` | `StrKeyFrame.TextureIndex` (float) | igual |
| `RoStrKey.AniType` | `StrKeyFrame.AnimationType` (enum `AnimationType`: 0 `Stop`, 1 `Interpolation`, 2 `Once`, 3 `Loop`, 4 `ReverseLoop`, 5 `BiLoop`), convertido para int | igual; os dados também contêm 6, que não tem nome no GRF (§8 O5) |
| `RoStrKey.Delay` | `StrKeyFrame.Delay` (float) | igual, exceto que o **GRF lê `+inf` como 0**: 8.716 delta keys em 913 arquivos contêm `+inf` no arquivo (suas keys base contêm 0). O `+inf` cru não pode ser recuperado sem analisar bytes (§8 O4) |
| `RoStrKey.Angle` | `StrKeyFrame.Angle` (float) | o **GRF converte para graus**: valor do GRF = cru × 360 / 1024 (cru 36 → 12,65625, cru 1024 → 360). Para manter o valor cru do plano, o adaptador define `Angle = valor do GRF × 1024 / 360`; maior diferença do arquivo em todas as 188.736 keys: 4,9e-4 unidades cruas. Isso também confirma as 1024 unidades por volta da pista como a leitura do próprio GRF (duas fontes concordam; ainda Candidate até a verificação visual do owner) |
| `RoStrKey.Color` | `StrKeyFrame.Color` (`float[4]`) | igual; cru 0..255 em keys base, deltas por frame com sinal em delta keys. Ordem R, G, B, A (Candidate: o alpha é o quarto valor, o que surge de 0 no frame 0 em `firewall.str`) |
| `RoStrKey.SrcBlend`, `DstBlend` | `StrKeyFrame.BlendSrc`, `BlendDst` (int) | igual; códigos crus. Delta keys contêm 0 / 0 |
| `RoStrKey.MtPreset` | `StrKeyFrame.MtPresent` (int, grafia do GRF) | igual; 1 em 60 keys, 0 nas demais |
| — | `StrKeyFrame.IsInterpolated`, `BezierPositions`, `AngleBias`, `OffsetBias`, `ScaleBias` | Modelo de edição do próprio GRF Editor, não dados do arquivo: false / 0 em toda key após `Str(MultiType)`; não usado. `Str.DetectInterpolatedFrames` é uma heurística de editor e não é chamada |

## 4. Arquivos de referência (FR-2, FR-3, FR-11) — Confirmed

Lidos pelo GRF; a leitura de bytes dos headers (offsets 4, 8, 12, 16) e das contagens de keys e texturas de cada camada dá os mesmos valores para cada arquivo (coluna "GRF = bytes"). A camada 0 é vazia (sem textura, sem key) nos dez arquivos.

| File | Version | Fps | Frame count | Layers | Keys per layer | Textures per layer | Distinct textures | GRF = bytes |
|---|---|---|---|---|---|---|---|---|
| `texture/effect/firewall.str` | 0x94 | 60 | 40 | 11 | 0 11 11 11 13 13 13 23 23 27 41 | 0 2 2 2 2 2 2 2 2 2 1 | 4 | sim |
| `texture/effect/cross.str` | 0x94 | 60 | 121 | 11 | 0 45 45 34 34 17 17 15 15 21 5 | 0 1 1 1 1 1 1 1 1 1 1 | 2 | sim |
| `texture/effect/angelus.str` | 0x94 | 60 | 236 | 11 | 0 30 119 119 3 3 119 119 3 27 43 | 0 31 1 1 1 1 1 1 1 1 1 | 14 | sim |
| `texture/effect/cure.str` | 0x94 | 60 | 107 | 12 | 0 36 26 26 73 5 3 33 33 51 51 51 | 0 1 1 1 1 1 1 1 1 1 1 1 | 5 | sim |
| `texture/effect/freeze.str` | 0x94 | 60 | 60 | 8 | 0 26 26 11 8 14 14 14 | 0 1 1 1 1 1 1 1 | 3 | sim |
| `texture/effect/bs_refinesuccess.str` | 0x94 | 60 | 100 | 17 | 0 33 18 15 21 12 12 12 12 11 11 3 3 3 3 7 3 | 0 1 1 1 1 1 1 1 1 1 1 1 1 1 1 1 1 | 6 | sim |
| `texture/effect/dust.str` | 0x94 | 60 | 120 | 46 | 0 11 11 11 11 5 11 5 11 5 11 5 11 5 11 5 11 5 11 5 11 11 11 5 11 11 11 11 11 11 11 11 11 11 11 11 11 5 5 5 5 5 3 7 7 7 | 0, depois 1 em cada uma das outras 45 camadas | 7 | sim |
| `texture/effect/new_splash/new_splash.str` | 0x94 | 60 | 38 | 2 | 0 3 | 0 20 | 20 | sim |
| `texture/effect/mineffect/new_earthgrave/new_earthgrave_bottom/new_earthgrave_bottom.str` | 0x94 | 60 | 48 | 3 | 0 5 5 | 0 1 1 | 1 | sim |
| `sprite/이팩트/jong_mini.str` | 0x94 | 60 | 100 | 6 | 0 21 5 5 38 38 | 0 31 1 1 1 1 | 10 | sim |

"Keys per layer" conta keys base e delta juntas. "Distinct textures" conta nomes em todas as camadas, sem distinguir maiúsculas.

Cobertura do conjunto: pares de blend de keys base (5, 7) em todo lugar, mais (2, 1) em uma camada de `angelus.str`, a única camada de referência cujas keys usam **dois pares de blend** (o caso de blend por key do FR-2). Anitypes usados: 0, 1 (`angelus.str`) e 3 (`firewall.str`, `new_splash.str`, `jong_mini.str`); anitypes 2 e 4 não ocorrem em nenhum arquivo de referência, então só o `EffectSamplerTests` sintético os cobre. Nenhum arquivo de referência contém delay `+inf`.

## 5. Fatos do data set — Confirmed

As contagens são sobre todos os 2.995 arquivos (detalhes no arquivo de evidência).

- **Versões:** `0x94` 2.995. Sem magic ruim, sem outra versão.
- **Coordenadas de textura (R5):** 0 arquivos diferem do retângulo completo. Todas as 139.353 keys base contêm (0, 0, 1, 1, 0, 0, 1, 1); todas as 49.383 delta keys contêm deltas de uv de 0; `UVs[4..7]` são iguais a `UVs[0..3]` em toda key base. A D22 (desenhar com o uv armazenado) portanto dá a mesma imagem que o retângulo completo da pista nestes dados.
- **Estrutura de keys:** 139.353 keys base (tipo 0), 49.383 delta keys (tipo 1), nenhum outro tipo. Toda delta key vem logo após uma key base do mesmo frame; nenhuma delta key segue a última key base da sua camada; duas keys base nunca compartilham um frame em uma camada.
- **Significado do delta:** para todos os 49.383 pares base + delta, base + delta × (próximo frame base − frame base) é igual à próxima key base (tolerância 1 % ou 0,01) para posição, cantos, ângulo (unidades cruas), cor e uv. Então uma delta key contém a mudança por frame da sua key base até a próxima key base.
- **Segmentos mantidos:** 67.320 keys base são seguidas diretamente por outra key base (sem delta: valores mantidos).
- **Limites de camada:** 12.891 camadas começam após o frame 0; 16.584 camadas terminam antes da contagem de frames (10.772 delas em uma key com alpha 0); 6.066 keys em 2.753 arquivos ficam em frame = contagem de frames; nenhuma key fica além da contagem de frames. 2.948 de 25.598 camadas não têm key; 46 têm uma única key.
- **Anitype** (tipo, anitype): keys base 0: 114.925, 1: 190, 2: 12.489, 3: 11.595, 4: 140, 5: 4, 6: 10; delta keys 0: 36.495, 1: 8, 2: 7.259, 3: 5.593, 4: 23, 6: 5. O anitype de uma delta key é sempre igual ao da sua key base. Anitype 5 em `texture/effect/_devil.str` e `texture/effect/devil.str`; 6 em `texture/effect/efst_kung_fu_panda/redyoumei2.str`.
- **Delay:** o delay de uma delta key é igual ao da sua key base em todos os casos, exceto os 8.716 `+inf` (cujo delay base é 0; anitype dessas delta keys: 0 em 7.793, 3 em 564, 2 em 357, 6 em 2).
- **Pares de blend** (keys base, códigos crus): (5, 7) 116.972; (5, 6) 20.425; (1, 6) 576; (2, 1) 443; (6, 6) 300; (3, 9) 244; (12, 12) 95; (5, 5) 94; (2, 2) 51; (7, 6) 30; (5, 9) 27; (1, 3) 24; (5, 2) 18; (3, 6) 16; (3, 7) 14; (2, 6) 8; (1, 7) 8; (7, 5) 4; (5, 8) 2; (2, 7) 2. O código 12 está fora da tabela 1..11 do plano (padrão do §4.5 e aviso). 111 camadas em 67 arquivos usam mais de um par de blend nas suas keys base.
- **Nomes:** 58.410 nomes de textura, todos com extensão, 3 não ASCII.

## 6. Amostragem (plano §4.2, para `EffectSampler`)

A regra é a do plano (pista, aceita pelo owner, D17). O que os dados e o GRF dizem sobre cada parte:

| Part of the rule | Status |
|---|---|
| No frame f a key base é a última key tipo 0 com `Frame ≤ f`; nenhuma → oculta | Confirmed contra o GRF: mesma visibilidade em todos os 14.298 camada-frames do conjunto de referência (o GRF não devolve key antes da primeira key) |
| Uma delta key é a key logo após sua key base, no mesmo frame | Confirmed (§5) |
| Com uma delta key: valor = base + delta × (f − base.Frame) para posição, cantos, uv, ângulo, cor | Confirmed pelos dados (§5 significado do delta); o GRF não faz isso (§7) |
| Sem delta key: os valores da key base são mantidos até a próxima key base | Confirmed contra o GRF nos 1.594 camada-frames mantidos do conjunto de referência |
| Após a última key: oculta; a última key aparece apenas no seu próprio frame | Confirmed contra o GRF (não devolve key após a última key) |
| Blend = os códigos da key base (delta keys contêm 0 / 0) | Confirmed (§5) |
| Ângulo → graus: cru × 360 / `AngleUnitsPerTurn` (1024) | Candidate: GRF e a pista concordam em 1024 |
| Cor / 255 | Candidate (faixa crua 0..255 confirmada) |
| Frame de textura por anitype: 0 → o aniframe da key base, 1 → base + delta.aniframe × d, 2 → min(base + delay × d, n − 1), 3 → wrap módulo n, 4 → reverso, wrap positivo | Lead, com as decisões do owner de 2026-11-25: anitype 0 mantém o aniframe da key base, anitypes 2 a 4 usam o delay da key base, anitypes 5 e 6 mantêm o aniframe da key base e registram um aviso (§8 O3 a O5) |

O `EffectSampler` aplica as regras das decisões do owner de 2026-11-25 (§8): anitype 0 dá o aniframe da key base (O3); anitypes 2 a 4 usam o delay da key **base** (O4), e um delay não finito lê como 0; anitypes 5, 6 e desconhecidos mantêm o aniframe da key base e o `StrPart` registra um aviso por efeito (O5); a duração é contagem de frames / fps e o último frame é contagem de frames − 1 (O2). O frame de textura é arredondado para baixo e limitado às texturas da camada (anitype 4 faz wrap positivo primeiro: n = 4, d = 1 dá 3); uma camada sem textura dá índice de textura −1.

Posicionamento de cantos e uv (Candidate, do §3): o canto i do quad é `Xy_i` (0 superior esquerdo, 1 superior direito, 2 inferior direito, 3 inferior esquerdo, pixels, y para baixo) posicionado relativo a `Position`. O uv armazenado é um retângulo de `Uv0` (superior esquerdo) a `Uv1` (inferior direito), então os uvs de canto são superior esquerdo `(Uv0.x, Uv0.y)`, superior direito `(Uv1.x, Uv0.y)`, inferior direito `(Uv1.x, Uv1.y)`, inferior esquerdo `(Uv0.x, Uv1.y)`, com v contado a partir da linha superior da imagem. `Uv2` e `Uv3` são mantidos crus e não usados. Todo arquivo contém o retângulo completo (§5), então os dados não conseguem distinguir isso de outro layout; a verificação visual do owner vale.

## 7. Interpolação do GRF comparada com a regra do plano

Chamado: `InterpolatedKeyFrame.Interpolate(str, layer, frame, false)` (estático) em toda camada e todo frame inteiro 0..contagem de frames dos 10 arquivos de referência (14.298 camada-frames). `interpolationOnly = true` deu os mesmos resultados nos frames testados à mão (`firewall.str` camada 1).

| Result | Layer-frames |
|---|---|
| Visibilidade (mostrada ou oculta) concorda | 14.298 de 14.298 |
| Valores concordam (frames mantidos por uma key base sem delta key) | 1.594 |
| Valores diferem (frames cobertos por uma delta key) | 4.589 |

Em um frame coberto por uma delta key, o GRF devolve **os valores crus da própria delta key** (a mudança por frame, com blend 0 / 0), não base + delta × d. Exemplo, `firewall.str` camada 1 frame 0: posição do plano (320, 329), GRF (−0,4, −4); blend do plano (5, 7), GRF (0, 0). A interpolação própria do GRF (biases, Bézier, `IsInterpolated`) é o modelo do GRF Editor para keys que ele mesmo marca; nenhuma key dos dados é marcada. O GRF também mapeia frames 0..contagem de frames inclusive (`FrameIndex2KeyIndex` tem `MaxKeyFrame + 1` entradas).

Consequência para o plano §6: a interpolação do GRF não é validada como o oráculo do `EffectSamplerReferenceTests`; vale o outro ramo do plano, como o owner decidiu (§8 O1).

## 8. Decisão do owner

Diferenças encontradas pela T0.1. O owner decidiu as cinco em 2026-11-25 (tarefa T10.2); cada parágrafo de fatos abaixo é mantido como a T0.1 o encontrou, e o plano 4.2 e a D17 declaram as regras.

- **O1 Oráculo do teste de amostragem de referência.** O `Interpolate` do GRF não aplica delta keys (§7: 4.589 dos 6.183 camada-frames mostrados diferem; visibilidade e frames mantidos concordam). O fallback do plano são as fórmulas do §6 aplicadas ao `RoStr`. **Decisão do owner 2026-11-25:** as fórmulas do §6 aplicadas ao `RoStr` são o oráculo do `EffectSamplerReferenceTests` (o `Interpolate` do GRF não é).
- **O2 Último frame e duração.** O GRF trata os frames 0..contagem de frames como frames (contagem de frames + 1 deles); a duração do plano é contagem de frames / fps, e um tiro único termina quando `Age ≥` essa duração. 6.066 keys em 2.753 arquivos ficam exatamente em frame = contagem de frames, então pelo plano só são desenhadas se um tick cair exatamente no fim. **Decisão do owner 2026-11-25:** duração = contagem de frames / fps; o último frame é contagem de frames − 1 (como o contador do GRF mostra `frame n / N`).
- **O3 Anitype 0.** O plano diz "0 → 0". O GRF chama 0 de `Stop`. 625 keys base com uma delta key de anitype 0 contêm um aniframe diferente de 0: com "0 → 0" desenham a textura 0, com "manter o aniframe base" desenham a sua própria. **Decisão do owner 2026-11-25:** anitype 0 mantém o aniframe da key base (nem sempre a textura 0).
- **O4 Delay usado pelos anitypes 2, 3, 4.** O plano não diz de quem é o delay. O delay de uma delta key é igual ao da sua key base em todo lugar, exceto em 8.716 delta keys cujo valor no arquivo é `+inf` (base 0; 921 delas com anitype 2 ou 3); o GRF lê esse `+inf` como 0, então pelo GRF as duas escolhas dão 0. **Decisão do owner 2026-11-25:** anitypes 2, 3 e 4 usam o delay da key base.
- **O5 Anitypes 5 e 6.** Fora do 0..4 da pista: 5 (GRF `BiLoop`) em 4 keys base de `texture/effect/_devil.str` e `texture/effect/devil.str`; 6 (sem nome no GRF) em 10 keys base e 5 delta keys de `texture/effect/efst_kung_fu_panda/redyoumei2.str`. **Decisão do owner 2026-11-25:** anitypes 5 e 6 mantêm o aniframe da key base e registram um aviso por efeito (não por frame).

## 9. Entrada malformada pelo GRF (para `RoStrReader`)

`Str(MultiType)` em cópias cortadas ou alteradas de `firewall.str`:

| Input | GRF |
|---|---|
| vazio, cortado em 8 bytes, cortado ao meio, cortado em 1 byte | lança `IndexOutOfRangeException` |
| 64 bytes de lixo | lança `GrfException` "Unrecognized file format (STR)" |
| versão alterada para 0x95, 0x93, 0x01 | **lê sem erro** (layout 0x94) |
| contagem de camadas, texturas ou keys 0x7FFFFFFF | lança `OutOfMemoryException` "Array dimensions exceeded supported range", de imediato |
| contagem de camadas 33.554.432; contagem de texturas ou keys 16.777.216; contagem de camadas + 1 | lança `IndexOutOfRangeException` em 20 ms, sem alocação grande |
| contagem de texturas ou keys −1 | lança `ArgumentOutOfRangeException` (capacidade) |

Então o leitor toma magic e versão do `StrHeader` do GRF antes de o corpo ser lido (§3, plano D24): magic errado é `CorruptFile`, uma versão diferente de `0x94` é `UnsupportedStrVersion`; ele captura todo tipo de exceção dos construtores do GRF, `OutOfMemoryException` inclusive, e transforma cada uma em `CorruptFile` (plano §4.1). Também rejeita fps ≤ 0 e contagem de frames negativa. Nenhum caso trava. O `RoStrReaderTests` cria entrada de versão errada com o próprio writer do GRF (`Header.SetVersion`, `Save`), nunca alterando bytes; as cópias alteradas acima eram apenas o levantamento da T0.1.

## 10. Colour key

Decidido pelo owner em 2026-11-25 a partir de `evidence/colour-key-survey.csv` (21.757 imagens; 18.586 usadas por um STR). Tarefa T0.2b.

| Field | Value | Why (survey) |
|---|---|---|
| DefaultOpaque (BMP, TGA 24 bits, JPG, PNG sem alpha) | `PinkAndBlack` | 97% dos BMPs de 24 bits usados têm cantos pretos; 135 + 91 BMPs usados têm cantos rosa |
| DefaultWithAlpha (TGA 32 bits, PNG com alpha) | `None` (usar o alpha do arquivo) | 5.975 dos 6.401 TGAs de 32 bits usados já têm alpha 0 no canto |
| PinkTolerance | 0 (exato 255,0,255) | o levantamento não mede isso; escolha do owner |
| BlackTolerance | 8 (de 255) | o levantamento não mede isso; admite ruído de compressão em BMPs de 8 bits; escolha do owner |
| Per-texture overrides | nenhum | a adicionar se a revisão visual (T10.3) encontrar uma textura errada |
| `ByBlend` | não | sem evidência de que o fundo siga o blend; segue o formato do arquivo |

Aprovação do owner: aceito como proposto, 2026-11-25.

Texturas de referência (o exemplo rosa e o preto): `texture/effect/a01.bmp` (24 bits, cantos rosa) e `texture/effect/4ig_judge/judge_cast/jud_shine_1.bmp` (24 bits, cantos pretos), cada uma usada por um STR; o owner verifica na janela de preview (T10.3) que ambas entram transparentes nos cantos.

## 11. Códigos de blend (plano §4.5, `EffectBlend`)

Keys de STR e assets autorados armazenam códigos de blend do Direct3D (uint32 no STR). A tabela é fixada pelo `EffectBlendTests`:

| Code | Unity `BlendMode` |
|---|---|
| 1 | Zero |
| 2 | One |
| 3 | SrcColor |
| 4 | OneMinusSrcColor |
| 5 | SrcAlpha |
| 6 | OneMinusSrcAlpha |
| 7 | One (DESTALPHA, alpha de destino 1) |
| 8 | Zero (INVDESTALPHA, 1 − 1) |
| 9 | DstColor |
| 10 | OneMinusDstColor |
| 11 | Zero (SRCALPHASAT, min(As, 1 − 1)) |

O cliente desenha em um backbuffer sem canal alpha, então o Direct3D lê o alpha de destino como 1: os códigos 7, 8 e 11 usam essa constante, nunca o alpha do alvo do Unity, e o `Uninarok/RoEffect` mantém o alpha do alvo (`Blend …, Zero One`) (plano D33). Qualquer outro código (0, 12, 255, ...) recai em SrcAlpha / OneMinusSrcAlpha para o par inteiro e é relatado como desconhecido, para que o chamador registre um aviso por asset. O código 12 ocorre em 95 keys base do data set (par 12 / 12, §5). O par mais comum é (5, 7) = SrcAlpha / DESTALPHA, que toca como aditivo SrcAlpha / One.

**Texels com chave (plano D37).** As texturas convertidas mantêm seu RGB sob os texels com colour key (alpha 0). Um par cujo fator de origem pondera pelo alpha da textura (SrcAlpha, ou seja 5 / x) não precisa de mais nada; um par cuja origem não pondera (One, SrcColor, ... ou seja o 2 / 1 do `angelus.str`, One / Zero, camadas 1 e 8, 5 keys base da camada 1 a partir do frame 21) desenharia esse RGB, então o `Uninarok/RoEffect` descarta texels com alpha de textura abaixo de 0,5 para esses pares (`EffectMaterials.KeyedCutoff`). A área com chave não desenha nada, como o FR-2 diz.

## Revisão do owner

- **T10.1, UV (2026-11-25):** o owner confirmou na janela de preview que os 10 arquivos de referência ficam certos com o uv do arquivo (D22). O `angelus.str` mostrou primeiro um fundo opaco e um quad extra; corrigido na T8.8 (D37) e reverificado pelo owner.
- **T10.3, aceitação do preview (2026-11-25):** o owner verificou os 12 itens (filtro, tocar em loop, pause, passo, scrubber até o fim, velocidade 0,5, stop, loop desligado, fundos, órbita de 90 graus, contagens do inspetor, texturas com chave rosa e preta, marcador de textura ausente) nas entradas de warp e nos 10 arquivos de referência: tudo certo.
- **T10.4, aparência da must-list (2026-11-25):** o owner verificou cada entrada da must-list (`firewall.str`, `fireball.act`, o brilho, os dois anéis, o modelo trap) na janela de preview: partes reais, nenhuma textura ausente, as partes do warp parecem certas. Um frame obsoleto mostrado após trocar para um act de sprite foi relatado ao mesmo tempo (T8.11).
- **T10.5, velocidade no preview (2026-11-25):** o owner verificou `firewall.str` e uma entrada de warp em velocidade 1 e velocidade 2 na janela de preview: um ciclo é reduzido à metade em ambos.
- **T10.2, decisões de interpolação (2026-11-25):** o owner aceitou as cinco sugestões do §8 (O1 a O5): as fórmulas do §6 em `RoStr` são o oráculo de referência; a duração é contagem de frames / fps com o último frame contagem de frames − 1; anitype 0 mantém o aniframe base; anitypes 2 a 4 usam o delay da key base; anitypes 5 e 6 mantêm o aniframe base com um aviso.
- **T10.6, caminhos de warp em jogo (2026-11-25):** o owner verificou os três caminhos de warp com `/effect <path> <x> <y> loop` no jogo: tudo certo ("tudo certo"). Confirmado no jogo pelo owner; nenhum screenshot salvo.
- **T10.7, ferramentas dev em jogo (2026-11-25):** o owner verificou a lista F11 com efeitos tocando e `/effect stop` no jogo: tudo certo ("tudo certo"). Confirmado no jogo pelo owner; nenhum screenshot salvo.

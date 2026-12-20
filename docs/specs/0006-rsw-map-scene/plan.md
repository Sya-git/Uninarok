# PLAN-0006: RSW Map Scene

| | |
|---|---|
| **Implementa** | [spec.md](spec.md) (SPEC-0006) |
| **Status** | Implementing |
| **Público** | Arquitetos, desenvolvedores seniores, agentes de IA |

> Este arquivo define o **como**. Os IDs de requisito (`FR-n`) remetem a `spec.md`. As regras compartilhadas (caminhos, unidades e eixos, texturas, materiais, writer, ledger, resultados, lote, a camada aditiva) vêm do [PLAN-0002](../0002-ro-import-foundation/plan.md). Os prefabs de modelo vêm do [PLAN-0003](../0003-rsm-models/plan.md), o terreno e `RoMapSpace` do [PLAN-0004](../0004-gnd-ground/plan.md), o asset de dados do mapa, `MapRoot` e o assembly de runtime `Uninarok.Map` do [PLAN-0005](../0005-gat-map-data/plan.md). Mapas e modelos de referência: [`../0003-rsm-models/reference-models.md`](../0003-rsm-models/reference-models.md).

## 1. Restrições e premissas

- O código fica nos assemblies de editor do PLAN-0002 em `Core/Rsw/`, `Core/Formats/` (adaptador) e `Editor/Map/`; os pequenos componentes de dados que a cena guarda (marcadores de luzes, sons e efeitos) são **código de runtime** em `Uninarok.Map` (PLAN-0005 §3), porque um componente de um assembly exclusivo de editor não pode ser salvo em uma cena que é distribuída (PLAN-0002 §4.14).
- **Os arquivos RSW são lidos pela biblioteca GRF** (a classe `Rsw` de `GRF.dll`) por meio de um único adaptador, `RoRswReader` (PLAN-0002 §1). Depois do adaptador, tudo trabalha sobre nosso próprio tipo `RoRsw`.
- Fatos de formato usados aqui, do documento da comunidade sobre RSW: o arquivo começa com `GRSW` e uma versão (1.9 a 2.6, com número de build a partir da 2.2); contém um plano de água (movido para o arquivo GND a partir da 2.6), iluminação global (luz direcional por longitude e latitude em graus, cores difusa e ambiente, opacidade da sombra), uma bounding box do terreno que parece não ser usada, uma lista de objetos de cena e uma quad tree (ausente na 1.9) usada pelo cliente para culling. Um objeto de cena é de um de quatro tipos: **modelo** (nome, tipo e velocidade de animação, flags de colisão, arquivo do modelo, nome do nó, posição, rotação, escala), **luz** (nome, posição, cor, alcance), **som** (nome, arquivo, posição, volume, largura, altura, alcance, intervalo de ciclo) e **efeito** (nome, posição, id de preset, atraso de emissão, quatro parâmetros de lançamento). O documento **não** dá nenhuma convenção de unidade, eixo ou rotação (nem offset do centro do mapa, nem sinal de Y, nem ordem ou unidades de rotação). Elas são a tabela de regras do §4.3, verificada pela T0.3. A quad tree não é lida.
- Os valores do mapa inteiro do FR-7 (tamanho, nível da água, valores de iluminação) vão para o campo `settings` do asset `MapData` do PLAN-0005, que este plano preenche (§4.5); há um único converter dono desse asset.
- OQ-1 (flags de sombra por modelo) e OQ-2 (localização da cena) da spec são **decididas neste plano** (§8, D4 e D5) e listadas para o owner na aprovação.
- A reconversão nunca toca a cena aditiva (PLAN-0002 §4.13).

## 2. Arquitetura

Satisfaz FR-1, FR-2, FR-12.

```
 map/x.rsw ──(IRoSource)──> bytes
                  │
        RoRswReader (adaptador GRF)                                   Core/Formats
                  │
                  ▼
        RoRsw (settings, models, lights, sounds, effects)             Core/Rsw
                  │
     ┌────────────┼──────────────────────────────┐
     ▼            ▼                              ▼
 RoRswRules   RoRswPlacement                RoRswLighting
 (tabela)     (objeto RSW → TRS Unity)      (ambiente, direção do sol)    arrays e structs puros
     └────────────┴──────────────┬───────────────┘
                                 ▼
        RoMapConverter (Editor/Map: ctx, cena, grupos, instâncias, marcadores, luzes, flags estáticas, ledger)
                 │            │              │
          ctx.Ground      ctx.MapData      ctx.Model (por arquivo de modelo distinto)
                 ▼            ▼              ▼
      <name>.unity: Map_<name> (MapRoot) ─ Ground ─ Models ─ Lights ─ Sounds ─ Effects
```

Fluxo de dados para `RoImport.Map("prontera")` (origem `map/prontera.rsw`):

1. Verificação do ledger (hash do RSW, versão das regras e as dependências registradas: terreno, dados do mapa, todo modelo, a tabela de nomes de mapa): atual → `Skipped`.
2. Ler o RSW pelo GRF para `RoRsw`; uma falha é um único issue `CorruptFile` e nenhuma saída.
3. Pedir as dependências sob demanda (PLAN-0002 FR-6): `ctx.Ground`, `ctx.MapData` (que também preenche os settings do mapa, §4.5) e `ctx.Model` para cada arquivo de modelo distinto; um modelo ausente ou com falha gera um único aviso nomeando o modelo e o mapa, e esse objeto vira um placeholder (FR-10).
4. Calcular a transformação de cada instância (§4.3) e os valores de iluminação (§4.4) em memória.
5. Construir a cena em memória, gravá-la em seu caminho (§4.6), registrar saídas e dependências.

## 3. Assemblies e layout de arquivos

Satisfaz FR-1, FR-5, FR-11.

| Caminho | Conteúdo | Assembly |
|---|---|---|
| `Assets/Scripts/Map/MapLightMarker.cs`, `MapSoundMarker.cs`, `MapEffectMarker.cs`, `MapMissingModelMarker.cs`, `MapModelAnimation.cs` (D17) | um marcador por arquivo (o Unity resolve um componente salvo em uma cena pelo nome do arquivo, D15); apenas dados: parâmetros, sem lógica; alcances em unidades Unity | `Uninarok.Map` |
| `Assets/Scripts/Map/MapRoot.cs` | (PLAN-0005) ganha acesso a `MapSettings` por meio de seu `MapData` | `Uninarok.Map` |
| `Assets/Editor/RoImport/Core/Formats/RoRswReader.cs` | adaptador GRF `Rsw` → `RoRsw` | `Uninarok.RoImport.Core` |
| `Assets/Editor/RoImport/Core/Rsw/` | `RoRsw`, tipos `RoRswObject`, `RoRswRules`, `RoRswPlacement`, `RoRswLighting` | Core |
| `Assets/Editor/RoImport/Editor/Map/` | `RoMapConverter`, `RoMapSceneBuilder`, `RoMapOutputPaths`, `RoMapOpener`, `RoMapGizmos` | `Uninarok.RoImport.Editor` |
| `Assets/Tests/EditMode/RoImport/Rsw/` | testes; mapas sintéticos construídos em código | `Uninarok.RoImport.Tests` |
| `Assets/Shaders/Map/RoLit.shader` | `Uninarok/RoLit`, o shader dos materiais do terreno e dos modelos (§4.4, D21) | (shader) |
| `Assets/Shaders/Map/RoWater.shadergraph` | `Uninarok/RoWater`, o shader da água (§4.10, D23) | (shader) |
| `Assets/Editor/RoImport/Core/Water/` | `RoWaterMesh` (malha da água a partir do terreno e dos settings), `RoWaterAnimation` (troca de quadro e fase da onda, referência pura dos testes), `RoWaterRules` | `Uninarok.RoImport.Core` |
| `Assets/Editor/RoImport/Editor/Water/` | `RoWaterTextureConverter` (32 quadros → `Texture2DArray` por tipo), `RoWaterPrefabBuilder` (malha, material e prefab por mapa) | `Uninarok.RoImport.Editor` |

Saídas (por `RoOutputPaths.Scene`, PLAN-0002 §4.5), para uma origem `<name>.rsw` na raiz de dados (T0.1, D16):

| Saída | Caminho |
|---|---|
| Cena gerada (pertence ao ledger, reescrita pela conversão) | `Assets/Scenes/Maps/<name>.unity` (`RoOutputPaths.Scene`; **decisão D5**, resposta do owner à OQ-2) |
| Cena aditiva (feita à mão, **nunca** criada nem escrita pelo importer, mesma pasta) | `Assets/Scenes/Maps/<name>.additive.unity` (`RoOutputPaths.AdditiveScene`) |
| Dados do mapa | `Assets/Data/map/<name>.asset` (PLAN-0005) |

## 4. Contratos dos componentes

### 4.1 Leitura: `RoRswReader` e o tipo de dados `RoRsw`

Satisfaz FR-1, FR-7, FR-9.

```csharp
public sealed class RoRsw
{
    public int VersionMajor, VersionMinor, Build;
    public string GndFile, GatFile;                          // como armazenados; conferidos com o nome do mapa (abaixo)
    public RoRswWater Water;                                 // nível, tipo, altura/velocidade/pitch da onda; do RSW (<= 2.5) ou do GND (2.6)
    public RoRswLight Light;                                 // longitude, latitude (graus), RGB difuso, RGB ambiente, opacidade da sombra
    public IReadOnlyList<RoRswModel> Models;                 // ordem do arquivo
    public IReadOnlyList<RoRswPointLight> Lights;
    public IReadOnlyList<RoRswSound> Sounds;
    public IReadOnlyList<RoRswEffect> Effects;
}
public readonly struct RoRswModel { public string Name; public int AnimType; public float AnimSpeed; public int Collision; public string File, Node; public Vector3 Position, Rotation, Scale; }
public readonly struct RoRswPointLight { public string Name; public Vector3 Position; public Color Color; public float Range; }
public readonly struct RoRswSound { public string Name, File; public Vector3 Position; public float Volume, Range, Interval; public int Width, Height; }
public readonly struct RoRswEffect { public string Name; public Vector3 Position; public int Preset; public float Delay; public float A, B, C, D; }
public static class RoRswReader { public static bool TryRead(RoPath path, byte[] bytes, out RoRsw rsw, out string reason); }
```

- Os valores são **brutos**, não convertidos; nenhuma regra do §4.3 é aplicada aqui. A ordem é a ordem do arquivo de cada lista (isso torna a cena determinística).
- O adaptador nunca lança exceção; uma leitura rejeitada retorna `false` com o motivo do GRF.
- Uma versão que o GRF lê mas para a qual este plano não tem linha na tabela de regras gera um issue `UnsupportedRswVersion` e nenhuma saída; os três mapas de referência fixam a primeira linha da tabela.
- Os arquivos de terreno e de caminhabilidade nomeados no RSW são conferidos com o nome do mapa: se diferirem de `<name>.gnd` e `<name>.gat` na raiz de dados, o converter usa os nomes do RSW se os arquivos existirem; caso contrário, reporta `RswFileMismatch` uma vez.
- **Verificação de mapeamento (T0.2).** A tarefa imprime o cabeçalho e o primeiro e o último objeto de cada tipo pelo GRF e depois escreve nesta seção uma linha por campo de `RoRsw` com o membro do GRF que o fornece, anotando qualquer membro que o GRF derive e que não deva ser usado. Os valores do GRF são tomados como estão; não são conferidos com os bytes do arquivo (D11).

**Mapa de campos (T0.2, 2026-11-18).** GRF `GRF.FileFormats.RswFormat.Rsw`, construído com `new Rsw((MultiType)bytes)` enquanto `EncodingService.DisplayEncoding` é `Korean` (os nomes são CP949, como em GND e RSM), e depois restaurado.

| Campo de `RoRsw` | Membro do GRF | Nota |
|---|---|---|
| `VersionMajor`, `VersionMinor` | `Header.MajorVersion`, `Header.MinorVersion` | os três mapas de referência são **2.1** |
| `Build` | `Header.BuildNumber` | 0 abaixo da 2.2 (ausente no arquivo) |
| `GndFile`, `GatFile` | `Header.GroundFile`, `Header.AltitudeFile` | `<name>.gnd`, `<name>.gat` nos três mapas |
| `Water` (nível, tipo, altura da onda, velocidade, pitch) | `Water.Level`, `.Type`, `.WaveHeight`, `.WaveSpeed`, `.WavePitch` | lido do RSW na 2.1; `.TextureCycling` é o período da animação (mantido para uma spec posterior, não usado) |
| `Light` longitude, latitude | `Light.Longitude`, `Light.Latitude` | graus inteiros (45/45, 45/45, 70/20) |
| `Light` difusa, ambiente | `Light.DiffuseRed/Green/Blue`, `Light.AmbientRed/Green/Blue` | floats de 0 a 1 |
| `Light` opacidade da sombra | `Light.Intensity` | o GRF a chama de `Intensity` (0.5, 0.5, 0.6) |
| listas de objetos | `Objects` (`List<RswObject>`), dividida por `RswObject.Type` (`Model`=1, `Light`=2, `Sound`=3, `Effect`=4), ordem do arquivo mantida | |
| `RoRswModel.Name`, `File`, `Node` | `Model.Name`, `Model.ModelName`, `Model.NodeName` | `ModelName` é o caminho sob `model/` com separadores `\` |
| `RoRswModel.AnimType`, `AnimSpeed` | `Model.AnimationType`, `Model.AnimationSpeed` | vistos: tipo 0 (prt_fild08, todos) e 2 (prontera, izlude, todos); velocidade 1, e 0.01 nas duas torres do relógio de prontera |
| `RoRswModel.Collision` | `Model.BlockType` | lido mas **não usado**: na 2.1 os valores são memória não inicializada (centenas de números distintos, grandes e negativos) |
| `Position`, `Rotation`, `Scale` (todos os tipos) | `RswObject.Position`, `Model.Rotation`, `Model.Scale` (`TkVector3` `.X .Y .Z`) | rotação em graus (0 a 360) |
| `RoRswPointLight.Name`, `Color`, `Range` | `Light.Name`, `Light.ColorVector`, `Light.Range` | `ColorVector` guarda os floats do arquivo (0.2, 0.05, 0) |
| `RoRswSound.*` | `Sound.Name`, `.WaveName`, `.Volume`, `.Width`, `.Height`, `.Range`, `.Cycle` | |
| `RoRswEffect.*` | `Effect.Name`, `.EffectNumber` (preset), `.EmitSpeed` (atraso), `.Param[0..3]` (A a D) | |

Membros que não devem ser usados: `Light.Color` (bytes derivados de `ColorVector`), `Light.RealRange()`, `Light.Custom_Range`, `Custom_Intensity`, `Custom_CutOff`, `Gives_Shadow` (extensões de editor, não campos de arquivo da 2.1), `Rsw.WaterLevel(byte[])`, `Rsw.Ground` (a bounding box não usada, lixo na izlude), `QuadTree`, `ModelResources`, `LubEffects`, `WindEffects`, `StrEffects`, `EvilsPawEffects` (vazios nos três), `Effect.LubEffectAttached`, `Header.IniFile`, `SourceFile`, `UnknownData`.

Contagens observadas (GRF):

| Mapa | Versão | Modelos (arquivos distintos) | Luzes | Sons | Efeitos | `NodeName` não vazio | Instâncias espelhadas (eixos) |
|---|---|---|---|---|---|---|---|
| prt_fild08 | 2.1 | 570 (23) | 0 | 51 | 0 | 570 | 9 (X 1, Z 2, XZ 6) |
| prontera | 2.1 | 1303 (62) | 0 | 25 | 152 | 1303 | 289 (X 120, Z 90, XZ 79) |
| izlude | 2.1 | 552 (90) | 5 | 110 | 12 | 552 | 97 (X 26, Z 45, XZ 21, Y 3, XY 2) |

Os conteúdos notáveis do §4 de `reference-models.md` coincidem exatamente (prt_fild08: 덤불02 32, 버섯01 5, 버섯02 3, 넝쿨01 1; prontera: 시계탑 2, 교역소 1, 도구점 1, 분수대 1, 게시판 3; izlude: 덤불02 13, 넝쿨01 2, iz_bridge01 6, iz_smelter, iz_enchant, 비공정, 퀴즈경기장, 프론아레나 1 cada). Os totais do §4 eram maiores que os do GRF e foram corrigidos para as contagens do GRF por decisão do owner (2026-11-18). Todo arquivo de modelo referenciado existe em `model/`.

### 4.2 Dependências: terreno, dados do mapa e modelos sob demanda

Satisfaz FR-1, FR-2, FR-10 (usa SPEC-0002 FR-6).

- `RoJobKind.Map` é adicionado ao enum e ao registro, com `RoImport.Map(string mapName)`; `RoImportContext` ganha `Model(RoPath)` (o PLAN-0003 adiciona o converter, este plano o método de contexto se ainda não existir), `Ground(RoPath)` (PLAN-0004) e `MapData(RoPath)` (PLAN-0005).
- Os modelos são pedidos **uma vez por arquivo distinto** (um mapa tem centenas de instâncias de algumas dezenas de modelos: prontera tem 1303 referências a 62 modelos distintos), em ordem do arquivo, de modo que o trabalho e o log sejam pequenos e determinísticos.
- Um modelo ausente ou que falha na conversão gera um único aviso `ModelMissing` nomeando o modelo e o mapa; todo objeto que o usa vira um objeto vazio nomeado com um `MapMissingModelMarker` (dados no §4.6), de modo que contagens e posições sejam preservadas (FR-10).
- Texturas e materiais são assunto dos próprios modelos (PLAN-0003); este plano nunca os pede.

### 4.3 Posicionamento: `RoRswRules`, `RoRswPlacement`

Satisfaz FR-2, FR-3, FR-4.

```csharp
public readonly struct RoRswRules                       // as escolhas que os dados devem confirmar (T0.3), cada uma uma constante nomeada
{
    public float PositionScale;                         // 1 (T0.3; a T0.3 do PLAN-0004 verificou o offset)
    public RoAxisOrder RotationOrder;                   // Z·X·Y como produto de matrizes (Y aplicado primeiro), T0.3
    public float RotationSignX, RotationSignY, RotationSignZ;   // +1, +1, +1 (T0.3)
    public float ScaleYSign;                            // +1 (T0.3: -1 faz as ferramentas espelhadas da izlude flutuarem acima da bancada)
    public bool NodeNameSelectsRoot;                    // false (T0.3: o nó é sempre a raiz, ou um nó que não existe)
    public static readonly RoRswRules V1;
}
public static class RoRswPlacement
{
    public static Matrix4x4 ModelMatrixRo(in RoRswModel m, RoMapSpace space, in RoRswRules rules);   // espaço Ragnarok, vetores coluna
    public static void ToUnity(Matrix4x4 ro, out Vector3 position, out Quaternion rotation, out Vector3 scale);   // F·M·F via RoSpace
}
```

- **Uma cadeia de matrizes no espaço Ragnarok, como no PLAN-0003.** O posicionamento de um modelo é `M = T(centreOffset + position·PositionScale) · R(rotation) · S(scale)` com `centreOffset = RoMapSpace.CentreOffsetRo` (as posições do RSW são relativas ao centro do mapa; o offset é definido uma única vez, no PLAN-0004 §4.2, de modo que terreno, caminhabilidade e objetos nunca discordem), `R` construída com a ordem e os sinais da tabela de regras e `S` com o sinal de Y. A matriz é convertida para Unity com a conjugação única do PLAN-0002 §4.3 (`F·M·F`, escala 0.1) e decomposta uma vez; nada neste plano converte um componente isoladamente.
- **Escala espelhada (negativa).** Uma escala negativa em um ou três eixos inverte o winding. A decomposição mantém o sinal negativo no componente de escala e os materiais do modelo são de face única, então uma instância espelhada fica do avesso a menos que o renderer inverta o winding: o Unity faz isso sozinho para um determinante negativo de `lossyScale` (o renderer inverte o culling), então nenhum trabalho extra é necessário; um teste confirma isso em um modelo espelhado sintético. Os dados têm 395 instâncias espelhadas (T0.2), em X e Z e, na izlude, em Y; o owner as comparou (T0.3).
- **A transformação da instância é apenas o posicionamento.** As transformações do próprio prefab do modelo já contêm a recentralização do PLAN-0003 (a raiz do prefab não tem nenhuma própria e sua origem é o centro da base dos bounds), então a instância recebe exatamente `M` e nada é acrescentado.
- **`NodeName`.** Ignorado (o modelo inteiro é desenhado), decisão do owner (T0.3). Não é vazio em toda instância: em 2.416 de 2.425 ele nomeia o nó raiz do modelo, nas outras 9 um nó que não existe, nunca um nó filho. `RswNodeNameIgnored` é reportado uma vez por mapa, com uma contagem, apenas para instâncias cujo `NodeName` nomeia um nó **filho** (nenhuma nos dados de referência).
- **Animação.** `AnimType` 0 significa um prop estático: o `Animator` da instância (presente apenas em prefabs de modelo animados) é desabilitado; `AnimType` 2 o mantém habilitado; qualquer outro valor é reportado uma vez como `RswUnknownAnimType` e tratado como 2. Visto (T0.3): tipo 0 em todo o prt_fild08, tipo 2 em todo o prontera e izlude. O tempo próprio do modelo (1000 ticks = 1 s, PLAN-0003 D4) é a velocidade da animação. `AnimSpeed` é 1 em todo lugar exceto 0.01 nas duas torres do relógio de prontera; ele multiplica a velocidade do modelo: `Animator.speed = AnimSpeed`, mantido por um componente `MapModelAnimation` (runtime, `Uninarok.Map`) que o aplica quando habilitado, porque o Unity não salva `Animator.speed` em uma cena (D17) (decisão do owner, 2026-11-18; a animação de 768 s das torres do relógio então roda 100 vezes mais devagar). `Collision` não é usado nesta entrega (nenhum collider é gerado) e não é mantido: na 2.1 ele guarda memória não inicializada (T0.2).
- **Contato com o terreno (FR-4).** `RoGroundSampler` (PLAN-0005 §4.4) fornece a altura do terreno sob a origem de uma instância. O teste compara, para pelo menos 20 modelos dos mapas de referência, a distância vertical entre o ponto mais baixo do modelo e o terreno com a distância esperada registrada em `Assets/Tests/EditMode/RoImport/Rsw/ground-contact.json`. Esse arquivo é feito pela T0.4 a partir do visualizador de referência: para cada modelo de amostra ele registra a distância que o original mostra (zero para um barril na rua, a profundidade afundada da base de uma fonte, e assim por diante), de modo que modelos que flutuam ou afundam no original são verificados contra o que o original mostra, não contra uma suposição.
- Tudo isso é puro: structs entram, structs saem; recebe `RoMapSpace` como parâmetro.

### 4.4 Iluminação: `RoRswLighting`

Satisfaz FR-8.

```csharp
public static class RoRswLighting
{
    public static Color Ambient(in RoRswLight l);                       // cor para RenderSettings
    public static Color Sun(in RoRswLight l);                           // cor da luz direcional
    public static Quaternion SunRotation(in RoRswLight l);              // a partir de longitude e latitude
    public static float ShadowStrength(in RoRswLight l);                // a partir da opacidade da sombra
}
```

- A cena recebe iluminação ambiente em modo de cor plana (`RenderSettings.ambientMode = Flat`, `ambientLight`) e **uma** luz direcional em tempo real chamada `Sun` com sombras suaves, porque a iluminação é em tempo real (decisão do owner sobre a OQ-2 da SPEC-0004). As duas cores são as do RSW, tomadas como armazenadas (floats de 0 a 1, sem fator): `ambientLight = (AmbientR, G, B)`, `Sun.color = (DiffuseR, G, B)`, `Sun.intensity = 1`, `Sun.shadowStrength = 1 - opacity` (a opacidade é o `Light.Intensity` do GRF). O owner comparou prontera com essa regra (T0.3).
- A direção do sol é construída a partir de longitude e latitude (graus) no espaço Ragnarok e convertida com `RoSpace`; a latitude é medida a partir do zênite. O vetor em direção à luz no espaço Ragnarok é `(-cos lon · sin lat, -cos lat, sin lon · sin lat)`; `Sun.forward` é o menos de seu `RoSpace.Direction`. Em prontera (45, 45) o sol vem do noroeste, 45° acima. Verificado com o owner (T0.3).
- **Limite da luz (D21).** O cliente soma `ambiente + max(0, N·L) · difusa` por canal e limita a 1; o URP Lit não limita (no chão plano de prontera a soma é 1,26). Os materiais do terreno e dos modelos (PLAN-0002 §4.6) usam o shader `Uninarok/RoLit`, que reaproveita o URP e só limita a soma:
  - entrada, vértice, `InputData` e os passes `ShadowCaster`, `DepthOnly` e `DepthNormals` são os do URP Simple Lit (includes e `UsePass`), com as mesmas propriedades;
  - o passe `UniversalForward` chama a função de luz do URP (`UniversalFragmentBlinnPhong`) com albedo branco e sem especular, o que dá a soma de ambiente, sol (com a sombra em tempo real) e luzes adicionais; a cor é `albedo · min(1, soma)`, depois a neblina do URP.
  - A luz é por pixel e não por vértice como no cliente; em faces planas dá o mesmo.
- **O que o ecossistema oferece e por que não basta** (regra do CLAUDE.md): o URP Lit e o Simple Lit somam a luz sem limite e não têm ponto de extensão para isso (o Lit ainda multiplica o albedo por 0,96, a refletância dielétrica); o Shader Graph com alvo Lit faz a luz depois do grafo, então não a limita; o Shader Graph Unlit com uma função própria teria de refazer à mão as keywords e a amostragem de sombra, mais código que o shader acima e com outras propriedades de material; calibrar a cor do sol por mapa (experimento da T9.1) acerta só o chão plano e escurece faces pouco iluminadas, e o owner não o escolheu.
- O FR-8 é um Should; se a T0.3 não conseguir estabelecer a regra, a etapa de iluminação é deixada de fora e a cena recebe a iluminação padrão do Unity com uma nota registrada, sem bloquear os outros requisitos.

### 4.5 Valores do mapa inteiro: preenchendo `MapData.settings`

Satisfaz FR-7.

- O `MapData` do PLAN-0005 já tem o campo `settings` (`MapSettings`: largura e altura em cubos, zoom, nível da água em unidades Unity, tipo de água e valores de onda, cor ambiente, cor do sol, longitude, latitude, opacidade da sombra, versões de origem do GND, GAT e RSW). Este plano estende `RoMapDataConverter` de modo que, quando o RSW existir, ele também o leia (por `RoRswReader`) e preencha `settings`, defina `hasSettings` e registre o hash do RSW entre suas dependências. Se o RSW estiver ausente, o asset é convertido sem settings (a SPEC-0005 se sustenta sozinha).
- **Nome da música.** Não lido e não armazenado: a música de fundo está fora de escopo (spec §6, D12). O RSW não o guarda, e a tabela de música do cliente não é usada.
- Água: o nível do plano e os valores de onda são armazenados em unidades Unity, mais o período de troca da textura (`TextureCycling`, quadros de 60 Hz, novo campo `waterAnimPeriod`; §4.10). A água é desenhada pelo §4.10 (FR-14, FR-31). A fonte (RSW, ou GND com zonas) é escolhida pelo reader, regras no §4.10.

### 4.6 A cena: `RoMapConverter`, `RoMapSceneBuilder`

Satisfaz FR-1, FR-2, FR-5, FR-6, FR-9, FR-10, FR-11, FR-12.

```csharp
public sealed class RoMapConverter : IRoConverter       // registra RoJobKind.Map; caminho de origem <name>.rsw na raiz de dados (D16)
{
    public const int RulesVersion = 1;
    public RoResult<UnityEngine.Object> Convert(RoImportContext ctx, RoPath path);   // retorna o SceneAsset
}
```

- **Hierarquia (FR-1, FR-5).** A cena tem um objeto raiz `Map_<name>` carregando `MapRoot` (nome do mapa e a referência a `MapData`, FR-1), com estes filhos nesta ordem, cujos nomes são um **contrato estável** com a cena aditiva:
  - `Ground`: uma instância do prefab do terreno (PLAN-0004 §4.6) na origem;
  - `Models`, `Lights`, `Sounds`, `Effects`: grupos. A hierarquia deve mostrar a contagem de cada grupo (FR-5), então o nome do objeto é `Models (1303)`; o nome base é a parte estável e a contagem vem depois de um espaço e um parêntese de abertura, de modo que uma busca por prefixo (`Models`) sempre funcione. `RoMapNames.Group(kind)` e `RoMapNames.FindGroup(root, kind)` são o único código que constrói ou busca esses nomes, e as buscas da cena aditiva estão documentadas para usá-los.
  - `Sun` (a luz direcional) diretamente sob a raiz do mapa.
- **Instâncias (FR-2).** Cada objeto de modelo é `PrefabUtility.InstantiatePrefab(modelPrefab)` (uma instância de prefab, não uma cópia, de modo que editar o modelo ou seu material muda todas as instâncias); seu nome é o nome do objeto no RSW (os nomes não precisam ser únicos; a ordem é a ordem do arquivo, que é a ordem dos irmãos), sua transformação é o posicionamento do §4.3, e ele é filho de `Models`. As instâncias são criadas sem overrides por instância além de nome, transformação, flags estáticas e, para modelos animados, a velocidade ou o estado habilitado do `Animator`.
- **Placeholders (FR-9).** Luzes, sons e efeitos viram objetos vazios com o nome e a posição do objeto sob seu grupo, cada um com seu marcador de dados: `MapLightMarker` (cor, alcance), `MapSoundMarker` (arquivo, volume, alcance, intervalo, largura, altura), `MapEffectMarker` (id de preset, atraso, quatro parâmetros). Eles guardam parâmetros e não fazem nada em runtime (não objetivo). Um modelo que não pôde ser convertido vira um objeto vazio com o nome e a transformação da instância e um `MapMissingModelMarker` (arquivo do modelo), de modo que o mapa mantenha sua estrutura (FR-10).
- **Configuração estática (FR-6).** Os chunks do terreno e todas as instâncias de modelo recebem as flags estáticas de editor para contribuição ao lightmap, batching e reflection probes, de modo que o static batching funcione sem trabalho do usuário (sem flags de oclusão, D18). A flag de lightmap (`ContributeGI`) apenas marca os objetos para a iluminação global do próprio Unity caso ela venha a ser usada; nada é baked (spec FR-6, D19). **Exceções:** instâncias de modelos animados (tipo de animação diferente de 0 e o prefab tem um `Animator`) não recebem flag de batching, porque um objeto em movimento não pode ser agrupado por static batching. Marcadores e grupos não são estáticos. Isso é uma flag em cada objeto da cena, não no prefab.
- **Flags de sombra por modelo (OQ-1, D4).** Nenhuma sobrescrita por modelo na primeira entrega: todo renderer projeta e recebe sombras como seu prefab diz (PLAN-0003: ambos ligados). Quem quiser uma sobrescrita a faz na cena aditiva (§4.7) ou no prefab do modelo.
- **Salvamento (FR-11).** O converter cria uma nova cena em memória (`EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive)`), constrói a hierarquia, aplica as configurações de iluminação (§4.4) e a salva com `EditorSceneManager.SaveScene(scene, path)` no **mesmo caminho**, o que substitui o conteúdo do arquivo e mantém o `.meta` e o GUID, de modo que a entrada nas build settings e qualquer vínculo com a cena sobrevivam. A cena temporária é fechada em um `finally`. A entrada do ledger (categoria `map`) lista como saídas a cena (e, por suas próprias entradas, o terreno, os dados do mapa e os modelos) e como dependências o hash do RSW, do GND e do GAT (por meio do terreno e dos dados do mapa) e toda origem de modelo. Todas as saídas são gravadas depois que a cena é construída em memória (nenhuma saída parcial em caso de falha).
- **Determinismo (PLAN-0002 FR-16).** A ordem das instâncias e dos grupos da cena é a ordem do arquivo e nenhum timestamp é gravado; os ids internos de objeto do arquivo de cena são do Unity e podem diferir entre execuções, então o teste de idempotência compara a cena **por estrutura** (hierarquia, nomes, transformações, referências, componentes, flags) e não por bytes; um mapa inalterado é pulado pelo ledger, o que mantém o controle de versão silencioso (risco R3).

### 4.7 A camada aditiva: `RoMapOpener`

Satisfaz FR-11 (usa PLAN-0002 §4.13).

- A cena gerada e a cena aditiva ficam lado a lado em `Assets/Scenes/Maps/` (PLAN-0002 §4.13). O importer nunca cria, escreve, renomeia nem exclui `Assets/Scenes/Maps/<name>.additive.unity`, e não grava nenhum arquivo nessa pasta além do `<name>.unity` pertencente ao ledger; uma pessoa faz a cena aditiva com **File > New Scene** e a salva nesse caminho. O importer garante que os nomes do §4.6 (`Map_<name>`, `Ground`, os nomes base dos grupos `Models`, `Lights`, `Sounds`, `Effects` (a contagem após eles pode mudar), `Sun`) e a ordem das instâncias não mudem entre conversões, de modo que um objeto personalizado adicionado sob esses nomes, ou que se refira a eles, continue funcionando.
- `Tools/Ragnarok/Open Map` abre um mapa no editor: a cena gerada como cena única e depois a cena aditiva por cima, se existir. Em runtime, carregar ambas é trabalho do carregamento de cenas do jogo (fora de escopo aqui); o importer documenta os dois caminhos.
- **Verificação de sobrevivência (FR-11).** O teste cria uma cena aditiva descartável com um objeto personalizado, reconverte o mapa e verifica que a cena aditiva é idêntica byte a byte e que seu objeto personalizado ainda resolve sob os mesmos nomes.

### 4.8 Lote e menu

Satisfaz FR-12.

- O menu e a janela ganham o tipo `Map` e `Tools/Ragnarok/Convert All Maps` (todo `.rsw` na raiz de dados, como o menu de dados do mapa do PLAN-0005; D16). Uma execução de `RoBatch` sobre todo `.rsw` converte os mapas em ordem ordenada; cada mapa é um job (PLAN-0002 §4.10), as dependências compartilhadas são convertidas uma vez pela memoização, e o lote termina com a lista de resultados (FR-12). Como um mapa puxa seus modelos, o lote de mapas também é um lote de modelos; seu tempo é dominado pelos primeiros mapas.
- Chunks de 200 jobs são medidos em mapas e em dependências aninhadas; o lote salva os ledgers a cada 200 jobs de qualquer tipo (PLAN-0002 §4.10).

### 4.9 Gizmos: `RoMapGizmos`

Satisfaz FR-13.

- `[DrawGizmo(GizmoType.Selected | GizmoType.InSelectionHierarchy, typeof(MapRoot))]` desenha, para um objeto de mapa selecionado, o retângulo do mapa (a partir de `MapData.settings`), a origem e os eixos (X, para cima e a direção das linhas, rotulados) e o centro. Retorna imediatamente quando nada do mapa está selecionado; lê apenas o `MapData` que já está no projeto. Somente editor (FR-14 da SPEC-0002).

### 4.10 Água: `RoWaterMesh`, `RoWaterTextureConverter`, `Uninarok/RoWater`

Satisfaz FR-14, FR-31, FR-32. O RSM não participa: os modelos só ficam sobre a água.

**Fonte dos valores (levantamento de 2026-12-18, `evidence/water-survey.md`).** Gerado por `RoMapWaterSurvey` (`Tools/Ragnarok/Reports/Map Water Survey…`), que lê `data.grf` e `event.grf` do cliente completo pela biblioteca GRF: 994 mapas, 0 falhas de leitura.

| RSW | Mapas | GND | Água |
|---|---|---|---|
| 1.9 | 2 (alb_ship, moc_pryd03) | 1.7 | sem cubo sob o nível |
| 2.1 | 856 | 1.7 | no RSW; tipos 0 a 9 |
| 2.2 a 2.5 | 71 | 1.7 | no RSW |
| 2.6 e 2.7 | 65 | 1.8 e 1.9 (45 com zonas) ou sem GND no GRF (20) | **nível 0 no RSW; a água está no GND** |

Consequências para o plano:
- **Nenhum RSW anterior à 1.9**; as regras abaixo de 1.8 do D22 são só defensivas. O período de troca (1.9 em diante) existe em todos os mapas: 934 usam 3, os outros de 1 a 15, então o campo `waterAnimPeriod` é necessário.
- **RSW 2.6 e 2.7 (65 mapas, 6,5%) não têm nível de água no RSW** (todos 0): o reader **não pode** usar a água do RSW nessas versões, ou criaria água fantasma onde o terreno passa de 0 (D22). A água deles é do GND 1.8 e 1.9 (45 mapas com zonas; as divisões vistas são 1×1, 3×3, 4×4, 7×8, 8×8, 3×9 e 10×9): fora desta entrega, issue `WaterSourceUnsupported`.
- **453 mapas com RSW anterior à 2.6 têm cubo sob o nível**; o maior é iz_dun02 (31.044 cubos). Tipos usados: 0 (275 mapas), 1 (34), 2 (40), 3 (60), 4 (7), 5 (23), 6 (3), 7 (1), 8 (6), 9 (4). **Os 10 tipos precisam de 32 quadros** (320 arquivos), e os opacos (4 e 6) são 10 mapas.
- **22 mapas RSW anteriores à 2.6 (21 em 2.1 e `1@herbs` em 2.2) têm nível 0 e cubos sob ele** (por exemplo bra_fild01, gon_fild01, dic_in01, payg_cas01). O owner conferiu no cliente original (2026-12-18, dez mapas de campo, interior e castelo): **todos mostram água visível**. Logo o nível 0 é um nível válido e a regra de cubo vale para ele; nenhuma exceção para nível 0 (D25).
- 22 mapas (variantes `_a`/`_b`/`_c`, `vr_*`, `itemmall`) não têm o GND com o nome do RSW dentro dos GRFs; o relatório os lista sem contagem de cubos.

Regras (D22): RSW < 1.3 sem água; de 1.3 a 1.7 só o nível, com os demais valores padrão (tipo 0, altura 0,2, velocidade 2, pitch 50, período 3); de 1.8 em diante, tudo do arquivo; a 1.9 acrescenta o período; **RSW a partir da 2.6, ou GND com zonas, sem água por enquanto** (`WaterSourceUnsupported` uma vez e o mapa converte).

**Dados.** `RoRswWater` ganha `TextureCycling`; `MapSettings` ganha `waterAnimPeriod` (`Assign` e `RoMapSettingsBuilder` o preenchem; `RoMapDataConverter.RulesVersion` sobe). `WaveHeight` já fica em unidades Unity; velocidade e pitch ficam como armazenados.

**Malha (FR-14), pura.** `RoWaterMesh.Build(RoGnd gnd, MapSettings s)`: um quad por cubo com topo texturizado (`TileUp >= 0`) em que algum canto tem altura GND `> nível − altura da onda` (as duas grandezas em unidades Ragnarok, antes da conversão; o eixo Y do Ragnarok aponta para baixo, então altura maior é terreno mais fundo). Vértices compartilhados entre quads vizinhos (malha indexada), na altura constante do nível convertido por `RoMapSpace`; UV contínua `cubo / 5` com a textura em modo `Repeat` (repete a cada 5 cubos). Uma malha por mapa, formato de índice automático. Sem cubo que passe na regra, não há malha nem prefab.

**Animação (FR-31), no shader, sem script.** `RoWaterAnimation` é a versão em C# das duas fórmulas, usada nos testes e na comparação; o shader as repete com `_Time`:
- quadro da textura = `floor(t · 60 / período) mod 32`;
- fase em graus = `(t · 60 · velocidade mod 360) − 180 + pitch · (cx + cz)`, com `cx, cz` o cubo em unidades Unity (um cubo é uma unidade); deslocamento vertical = `sin(fase) · altura`.
O sinal de `cz` (linhas para o norte) e a constante de fase são ajustados pela comparação lado a lado (T11.8). Nenhum componente atualiza nada por quadro: o shader lê o tempo, então não há alocação (FR-31).

**Shader e material (D23).** `Uninarok/RoWater` é um Shader Graph para o URP, Unlit, com `Texture2DArray` (32 quadros), deslocamento de vértice, opacidade e a neblina do URP; sem luz do sol (FR-31). Um material por mapa (`water_<mapa>.mat`: o array do tipo, altura, velocidade, pitch e período do mapa), porque as ondas mudam de mapa para mapa mesmo com o mesmo tipo. Tipos 4 e 6: superfície Opaque; os outros: Transparent com opacidade 0,6 (ajuste pela comparação). Sem sombra projetada nem recebida.

**Texturas (FR-32).** `RoWaterTextureConverter` lê `texture/워터/water{tipo}{NN}.jpg`, NN de 00 a 31, pelo leitor de texturas do PLAN-0002 (nenhum parsing próprio) e grava **um `Texture2DArray` por tipo** em `Art/Imported`, uma dependência do mapa por `ctx` (memoizada: o tipo é convertido uma vez por lote) e do ledger (hash dos 32 arquivos). Um quadro ausente gera o issue `WaterTextureMissing` uma vez por tipo, nomeando o quadro; o mapa converte sem a água. As texturas de água ainda precisam ser extraídas à mão (spec §6): a T11.5 não começa antes.

**Cena e saídas.** O builder cria, depois de `Effects` e antes de `Sun`, uma instância de prefab chamada `Water` diretamente sob a raiz do mapa (sem grupo e sem contagem), sem flags estáticas (o shader move os vértices). O prefab é por mapa, `Assets/Art/Imported/Water/<mapa>.prefab`, com malha (`<mapa>.mesh.asset`) e material próprios; a instância não tem overrides além do nome. `RoMapNames` ganha `Water` (contrato estável com a cena aditiva, §4.7) e `RoMapConverter.RulesVersion` sobe. A entrada do ledger lista malha, material e prefab como saídas, e o hash do array de texturas como dependência.

**Fora desta revisão.** FR-15 (unidade coberta pela água) continua pendente: precisa de confirmação no cliente original (spec §6).

## 5. Threading e ciclo de vida

Satisfaz FR-12.

- Thread principal, síncrono, dentro do lote do PLAN-0002 §4.10. A cena é construída em memória por job e fechada ao fim do job (`finally`); `EditorUtility.UnloadUnusedAssetsImmediate` roda a cada 200 jobs. Um mapa de 1400 instâncias são alguns MB de objetos de cena; nenhum estado sobrevive a um job.
- Em runtime nada deste plano roda: o player tem apenas a cena, os prefabs, o terreno, os dados do mapa e os componentes marcadores.

## 6. Plano de testes

Satisfaz todo FR da spec. Testes NUnit de EditMode em `Uninarok.RoImport.Tests` (comando em `CLAUDE.md` §2). Testes que precisam de dados reais são marcados com `[Category("NeedsData")]`; testes puros constroem objetos `RoRsw` em código e usam uma raiz de saída descartável.

| Classe de teste | FR | Verificações |
|---|---|---|
| `RoRswPlacementTests` | 3 | um modelo no centro do mapa, em um canto e no canto de um mapa não quadrado; uma rotação em torno de cada eixo (ordem e sinais da tabela de regras fixados); escala espelhada em um e três eixos (sinal do determinante, a instância não fica do avesso); posições relativas ao centro iguais a `RoMapSpace.FromRswRo`; mapas não quadrados não são trocados |
| `RoRswLightingTests` | 8 | cores de ambiente e sol, intensidade da sombra, rotação do sol para uma tabela de valores de longitude e latitude |
| `RoLitShaderTests` | 8 | `Uninarok/RoLit` compila sem mensagens; um quad renderizado com soma abaixo de 1 dá `albedo · soma`, com soma acima de 1 dá o albedo; os passes de sombra e profundidade existem |
| `RoMapSceneTests` | 1, 2, 5, 6, 9 | um mapa sintético converte em uma cena com `Map_<name>`, `Ground`, os quatro grupos com contagens e `Sun`; cada objeto de modelo é uma instância de prefab do prefab do modelo (mudar o material do prefab o muda em toda instância); nomes e ordem das instâncias são a ordem do arquivo; luzes, sons e efeitos são marcadores com seus parâmetros; flags estáticas são definidas no terreno e nas instâncias e não em instâncias animadas, marcadores e grupos |
| `RoMapMissingModelTests` | 10 | um modelo ausente gera um aviso nomeando modelo e mapa, o objeto é um placeholder com o nome e a transformação da instância, o mapa converte e suas outras instâncias não são afetadas |
| `RoMapSettingsTests` | 7 | os settings são iguais ao RSW (nível da água, valores de iluminação, tamanho); RSW ausente converte sem settings |
| `RoMapIdempotencyTests` | 11, (0002 FR-5) | a segunda conversão é `Skipped`; uma segunda conversão forçada produz uma cena idêntica por estrutura e GUIDs inalterados para cena, dados do mapa, terreno e modelos; a entrada nas build settings sobrevive |
| `RoMapAdditiveTests` | 11 | uma cena aditiva com um objeto personalizado é idêntica byte a byte após a reconversão e seu objeto ainda resolve sob os nomes estáveis |
| `RoMapBatchTests` | 12 | um lote de três mapas sintéticos com um modelo compartilhado converte o modelo uma vez, termina com uma lista de resultados completa, um mapa com falha não impede os outros, um segundo lote não muda nada |
| `RoWaterMeshTests` | 14 | um quad por cubo com topo texturizado e algum canto abaixo de `nível − altura`; cubo sem topo ou todo acima fica de fora; vértices compartilhados e todos na altura do nível; UV `cubo / 5`; nenhum cubo qualificado → malha vazia |
| `RoWaterRulesTests` | 14, 31 | por versão do RSW: < 1.3 sem água, 1.3 a 1.7 com os padrões, ≥ 1.8 com os valores do arquivo (arquivos sintéticos de `RswTestFiles`); água no GND com zonas reporta `WaterSourceUnsupported` uma vez e converte sem água; `waterAnimPeriod` chega ao `MapSettings` |
| `RoWaterAnimationTests` | 31 | quadro 0 a 31 e volta (período 3: 96 quadros por ciclo); fase e deslocamento para uma tabela de tempos, velocidades, pitches e posições; altura 0 não desloca |
| `RoWaterTextureTests` (`NeedsData`) | 32 | cada um dos tipos 0 a 9 gera um `Texture2DArray` de 32 quadros; um quadro ausente gera `WaterTextureMissing` uma vez e o mapa converte sem água; a segunda conversão é `Skipped` |
| `RoWaterShaderTests` | 31 | `Uninarok/RoWater` compila sem mensagens; um quad com altura de onda 0 mostra o quadro do tempo dado; os tipos 4 e 6 saem opacos e os outros com opacidade 0,6; a malha não recebe luz do sol |
| `RoMapSceneTests` (ampliado) | 14 | mapa com cubo sob o nível tem `Water` entre `Effects` e `Sun`, instância do prefab, sem flags estáticas; mapa sem cubo sob o nível não tem `Water` |
| `RoRswReaderTests` (`NeedsData`) | 1, 3 | os três mapas de referência são lidos pelo GRF com as contagens de `reference-models.md` §4 (1303, 552 e 570 referências de modelo, 62, 90 e 23 modelos distintos); uma cópia truncada retorna false com um motivo e nunca lança exceção |
| `RoMapGroundContactTests` (`NeedsData`) | 4 | os 20 ou mais modelos de amostra de `ground-contact.json` ficam à distância vertical registrada do terreno dentro da tolerância registrada |
| `RoMapReferenceTests` (`NeedsData`) | 1 a 12 | cada mapa de referência converte sem falha; o número de instâncias por grupo é igual às contagens do arquivo; todo modelo distinto convertido; um segundo lote pula tudo |

**Verificações manuais** (registradas no PR com capturas de tela):

- FR-3: capturas de tela de câmera fixa (topo, frente e uma oblíqua) de prt_fild08, prontera e izlude contra o visualizador de referência, incluindo os quatro modelos reportados antes como mal posicionados, as duas torres do relógio animadas e o grupo de controle de `reference-models.md`.
- FR-4: as 20 ou mais amostras de contato com o terreno, com os números.
- FR-6: static batching no prt_fild08 e a luz e as sombras em tempo real, sem mudar nada à mão (sem bake, D19).
- FR-8: iluminação de cada mapa de referência ao lado da do cliente de referência.
- FR-11: adicionar um objeto personalizado na cena aditiva, reconverter, abrir com `Tools/Ragnarok/Open Map`.
- FR-13: selecionar o objeto do mapa e ver o retângulo, a origem e os eixos.
- FR-14, FR-31: prt_fild08 (tipo 1, onda lenta), prontera (fontes e canais) e izlude (mar) lado a lado com o cliente original: margem, ritmo da troca de textura, amplitude e ritmo das ondas, opacidade; iz_int sem água. Zero alocação por quadro parado no mapa com água (Profiler).

## 7. Migração e compatibilidade

- `RswImporter.cs` (um `ScriptedImporter` em `.rsw` que busca prefabs de modelo) é excluído pela última tarefa deste plano; uma vez que a pasta de origem esteja oculta do Unity (PLAN-0002 §7), ele fica inerte. Sua lógica não é aproveitada: a transformação global apenas na raiz, o uso das posições derivadas do GRF e a ordem de rotação fixa são substituídos pelo §4.3.
- Cenas feitas pelo importer antigo (se commitadas) são substituídas pelas cenas regeneradas; a lista dessas cenas e de seus usuários é registrada pela T0.1.
- T8.5 (2026-11-18): `RswImporter.cs` é excluído; não tinha usuários e não fez nenhuma cena commitada (T0.1), e `UtilExtensions.cs` já tinha sumido (TASKS-0004 T8.4). Os únicos importers antigos restantes, compilados fora, são `RsmImpoter.cs` e `RsmImpoter.bkp.cs` (listados no BACKLOG).
- O FR-3 do PLAN-0003 (recentralização do modelo / contato com o terreno) é encerrado pela tarefa de contato com o terreno daqui.
- As regras de `.gitattributes` do PLAN-0002 §7 não cobrem as cenas geradas `*.unity` em `Assets/Scenes/Maps/`; as cenas permanecem em texto e não vão para LFS a menos que a T7.2 mostre um problema de tamanho (uma cena com 1400 instâncias de prefab tem algumas centenas de KB).
- Contrato com o PLAN-0007: nenhum (sprites não são objetos de mapa aqui). Uma spec posterior posiciona NPCs e monstros em células do mapa usando `MapData`.

## 8. Decisões

| # | Decisão | Alternativas rejeitadas |
|---|---|---|
| D1 | Uma cadeia de matrizes no espaço Ragnarok, offset de `RoMapSpace`, convertida uma vez; a tabela de regras (escala de posição, ordem e sinais de rotação, sinal de Y da escala) é verificada pela T0.3 contra o visualizador de referência antes de qualquer código do builder | Conversão por componente (a transformação apenas na raiz do importer antigo e as posições derivadas, a causa dos modelos mal posicionados); escolher convenções de rotação de memória |
| D2 | Placeholders são marcadores de runtime apenas de dados em `Uninarok.Map` | Componentes exclusivos de editor (não podem ser distribuídos em uma cena); objetos reais `Light` e `AudioSource` do Unity para cada tocha e som (centenas de luzes, o comportamento está fora de escopo) |
| D3 | As instâncias são instâncias de prefab do prefab do modelo, sem overrides por instância exceto nome, transformação, flags e velocidade do animator | Cópias do modelo (o FR-2 proíbe) |
| D4 (OQ-1) | Sem sobrescritas de sombra por modelo nesta entrega; os padrões vêm do prefab do modelo; sobrescritas personalizadas pertencem à cena aditiva | Ler e aplicar flags por modelo (o RSW não tem nenhuma nas versões vistas; uma spec futura pode adicioná-las) |
| D5 (OQ-2) | Resposta do owner: a cena gerada é armazenada em `Assets/Scenes/Maps/<name>.unity`, ao lado do `<name>.additive.unity` feito à mão; o importer só escreve o `<name>.unity` pertencente ao ledger (o PLAN-0002 §4.13 é atualizado para dizer isso, e ganha uma raiz de saída `Scenes`) | Colocar a cena gerada em `Art/Imported` (a proposta anterior, rejeitada pelo owner) |
| D6 | Um converter é dono de `MapData`, estendido aqui para preencher `settings` | Um segundo asset ou um segundo dono (dois escritores em um asset) |
| D7 | A cena é salva no lugar com `SaveScene` no mesmo caminho; a cena é comparada por estrutura, não por bytes | Excluir e recriar a cena (novo GUID, vínculos quebrados) |
| D8 | A iluminação é em tempo real: cor ambiente mais uma luz direcional em tempo real | Lightmaps baked a partir do arquivo (decisão do owner sobre a OQ-2 da SPEC-0004) |
| D9 | A verificação de contato com o terreno compara com distâncias registradas do visualizador de referência, não com a suposição de "tocar" | Afirmar que todo modelo toca o terreno (muitos props flutuam ou afundam no original) |
| D10 | Flags estáticas nas instâncias da cena, não nos prefabs; instâncias animadas não entram em batching | Tornar os prefabs estáticos (afeta todo uso do modelo, inclusive os animados) |
| D11 | Decisão do owner (2026-11-18): os valores do RSW são tomados da biblioteca GRF como ela os fornece; a T0.2 apenas mapeia campos para membros do GRF | Comparar os valores do GRF com uma leitura manual dos bytes do arquivo |
| D12 | Decisão do owner (2026-11-18): sem nome de música; a tabela de música não é lida e `MusicNameMissing` não existe | Ler `data/mp3nametable.txt` (ainda não há música disponível e a música não faz parte da spec) |
| D13 | T0.3 (2026-11-18): rotação `Rz·Rx·Ry`, todos os sinais +1, escala usada como armazenada (sinal de Y +1) no espaço Ragnarok. Verificado pela inclinação dos 36 arbustos inclinados do prt_fild08 contra a normal do terreno (média 20.9°, contra 35.6° sem rotação e ≥ 21.1° para as outras 47 escolhas de ordem e sinal), pelas paredes diagonais da torre do relógio de prontera (sinal de Y), pelo machado e martelo espelhados da izlude sobre a bancada (sinal de Y da escala; diagonal sobre a bancada, como no visualizador de referência) e pela comparação do owner de prt_fild08, izlude e prontera com o visualizador de referência | Sinal de Y da escala -1 (o do BrowEdit3, que pertence ao seu próprio flip de Y; faz as ferramentas flutuarem acima da bancada); as outras ordens (elas põem as ferramentas de pé) |
| D14 | Decisão do owner (2026-11-18): o `AnimSpeed` do RSW é aplicado como `Animator.speed` | Ignorá-lo (toda instância na velocidade própria do modelo) |
| D15 | T4.1 (2026-11-18): um arquivo por componente marcador em vez de um único `MapMarkers.cs` | Um arquivo para os quatro marcadores (o Unity não consegue resolver o script de um componente salvo em uma cena a menos que o arquivo tenha o nome da classe) |
| D16 | T0.1 (2026-11-18): a origem do mapa é `<name>.rsw` na raiz de dados, como o GND e o GAT (PLAN-0004 D11, PLAN-0005 D9); o menu pega todo `.rsw` ali | `map/<name>.rsw` (o conjunto de dados não tem pasta `map/`) |
| D17 | T5.3 (2026-11-18): a velocidade de animação de uma instância é um campo de um pequeno componente de runtime, `MapModelAnimation`, aplicado em `OnEnable` | Definir `Animator.speed` na instância (não serializado: perdido quando a cena é salva); um animator controller por velocidade (um por valor de velocidade, mais assets) |
| D18 | T5.3 (2026-11-18): sem flags estáticas de occluder ou occludee | Defini-las (obsoletas no Unity 6.7, que avisa em tempo de compilação e aponta para o GPU occlusion culling, que não precisa de flag por objeto) |
| D19 | Decisão do owner (2026-11-19): sem iluminação baked; o FR-6 é static batching mais o sol e as sombras em tempo real | Baking de lightmap do Unity (precisa de um segundo conjunto de UV sem sobreposição; gerá-lo divide vértices nas costuras e dá as bordas de iluminação duras que o owner rejeita) |
| D20 | (revisão 2026-12-10, espaço de cor) Com o projeto em Gamma (`docs/color-space.md`), ambiente e sol continuam as cores do RSW como armazenadas: o Unity as soma em gama, como o cliente. Ajuste só se a comparação de antes e depois afastar o mapa do original, e ele vai em `RoRswLighting`, com reconversão das cenas | Compensar no código a mudança de Linear para Gamma (as cores do RSW já são valores de gama) |

| D21 | Decisão do owner (2026-12-10): a luz do terreno e dos modelos é limitada a 1 por canal, como no cliente, por um shader próprio pequeno (`Uninarok/RoLit`) que reaproveita o URP Simple Lit e a função de luz do URP; os materiais existentes são refeitos pelo importador (regras do material 2, reconversão forçada de modelos e terrenos). Substitui o ajuste em `RoRswLighting` previsto na D20 | Manter o URP Lit (chão claro demais em prontera e izlude); calibrar o sol por mapa (só acerta o chão plano); cópia do URP Lit inteiro (centenas de linhas para mudar uma); Shader Graph (não limita, §4.4) |
| D22 | (owner aprovou 2026-12-18) Regras por versão: RSW < 1.3 sem água; 1.3 a 1.7 só o nível, com os padrões; RSW a partir da 2.6 ou GND com zonas (65 e 45 mapas do cliente completo) sem água por enquanto, com issue; água do GND é uma spec ou revisão futura. Os mapas abaixo da 1.9 não existem nos GRFs; os testes dessas versões usam arquivos sintéticos | Aplicar nível 0 a RSW antigos (água fantasma onde o terreno passa de 0); suportar vários planos do GND já (nenhum dado para verificar) |
| D23 | (owner aprovou 2026-12-18) A água é um Shader Graph URP Unlit com `Texture2DArray` e deslocamento de vértice, animado só por `_Time`; um material por mapa | Script que troca textura e fase por quadro (alocação e custo por mapa, contra FR-31); shader escrito à mão (o Shader Graph já cobre vértice, array, opacidade e neblina; regra de ecossistema do CLAUDE.md, conferir na T11.1 que o URP do projeto não traz água pronta que sirva); uma textura por quadro com material por quadro |
| D24 | (owner aprovou 2026-12-18) Um prefab de água por mapa (malha e material do mapa), instanciado como `Water` sob a raiz, sem grupo | Um prefab único com malha trocada por instância (override por instância, contra D3); a água dentro do prefab do terreno (o terreno é independente do RSW, PLAN-0004) |
| D25 | Decisão do owner (2026-12-18): nível de água 0 no RSW (< 2.6) é água de verdade; a regra de cubo do §4.10 vale sem exceção. Conferido no cliente original em dez mapas de campo, interior e castelo (bra_fild01, gon_fild01, cmd_fild03, dic_in01, payg_cas01, yuno_in03, pvp_2vs2, alde_dun04, arug_cas02, lhz_dun04) | Tratar nível 0 como "sem água" (esconderia a água de 22 mapas) |

Itens para o owner: D22 a D25 aprovadas em 2026-12-18; aprovar D4 (sem flags de sombra por modelo) e D8, e os novos componentes marcadores de runtime.

## 9. Riscos

| Risco | Mitigação |
|---|---|
| A tabela de regras (escala de posição, ordem e sinais de rotação, sinal da escala) difere dos candidatos (resolvido pela T0.3: o sinal de Y da escala diferiu) | A T0.3 compara cada regra com o visualizador de referência nos três mapas e nos quatro modelos reportados; cada regra é uma constante com um teste que a fixa |
| A tolerância de contato com o terreno está errada ou as distâncias registradas estão erradas | A T0.4 as registra a partir do visualizador de referência com o owner; o arquivo é dado de teste commitado |
| Arquivos de cena não são idênticos byte a byte em um novo salvamento forçado | O ledger pula mapas inalterados; o teste de determinismo compara por estrutura; registrado como limite conhecido do FR-16 para cenas |
| Um mapa com 1400 instâncias deixa `InstantiatePrefab` e o salvamento lentos | Medido na T7.2; as instâncias são criadas em ordem do arquivo em uma única passada; o chunking por 200 jobs limita a memória; se for lento demais, o fallback é criar a cena por batching de `PrefabUtility.LoadPrefabContents` (decisão registrada então) |
| `SaveScene` em um caminho existente enquanto essa cena está aberta no editor | O converter fecha ou recarrega primeiro uma cópia aberta (e avisa uma vez); execuções em lote travam o editor (PLAN-0002 §4.10) |
| A versão do RSW de um mapa tem um layout que o GRF lê errado | Valores errados aparecem como modelos mal posicionados na T0.3 e nos testes de referência; a versão é conferida na tabela de regras e uma desconhecida é reportada uma vez |
| A malha de água do maior mapa (iz_dun02, 31.044 cubos, cerca de 31 mil quads) pesa demais ou estoura o índice de 16 bits | Malha indexada de vértices compartilhados com formato de índice automático; medido na T11.8 (alocação e custo de GPU parado, em iz_dun02 e izlude) |
| A fórmula de fase, o sinal de `cz` ou a opacidade vindos do roBrowser diferem do cliente original | São constantes nomeadas em `RoWaterRules` ajustadas na comparação lado a lado (T11.8); a spec já registra os números como pista |
| Texturas de água não extraídas (tipos 0 a 9, 320 arquivos) | A T11.5 só começa com `texture/워터` povoada; sem ela o mapa converte sem água, com `WaterTextureMissing` |
| Muitos modelos ausentes ou com falha | Um aviso por modelo, os placeholders mantêm a estrutura, o lote os lista uma vez |

## 10. Rastreabilidade

| FR | Seções do plano | Evidência (TASKS-0006) |
|---|---|---|
| FR-1 | 2, 3, 4.1, 4.2, 4.6, 6 | `RoRswReaderTests`, `RoMapSceneTests` (raiz, `MapRoot` → `MapData`, terreno, grupos, sol), `RoMapReferenceTests` (três mapas, sem falha); T7.2 |
| FR-2 | 4.2, 4.6, 6 | `RoMapSceneTests.Models_ArePrefabInstances…`, `…Instances_ShareThePrefabMaterial_WithNoRendererOverride`; `RoMapReferenceTests` |
| FR-3 | 4.3, 6 | `RoRswPlacementTests` (regras da T0.3, D13), `RoMapSceneTests.Instances_ArePlacedByTheRules`; comparações do owner T0.3 e T8.1 |
| FR-4 | 4.3, 6 | `RoMapGroundContactTests` (29 amostras da T0.4); tabela da T8.2 |
| FR-5 | 4.6, 6 | `RoMapNamesTests`, `RoMapSceneTests.TheScene_HasTheMapRoot_WithItsChildrenInOrder` |
| FR-6 | 4.6, 6 | `RoMapSceneTests.StaticFlags_…`; T8.3 (739/739 renderers com static batching em Play Mode; sol e sombras em tempo real; sem bake, D19) |
| FR-7 | 4.5, 6 | `RoMapSettingsTests`; T7.2 (três assets de dados do mapa com settings) |
| FR-8 | 4.4, 6, D20, D21 | `RoRswLightingTests`, `RoMapSceneTests.TheSunAndAmbient_FollowTheRswLight`, `RoLitShaderTests`, `RoMaterialTests`; comparação do owner T0.3, T8.1; antes e depois de Gamma, T9.1; antes e depois do limite, T10.4 |
| FR-9 | 4.6, 6 | `MapMarkerTests`, `RoMapSceneTests.LightsSoundsAndEffects_AreMarkersWithTheirParameters` |
| FR-10 | 4.2, 4.6, 6 | `RoMapMissingModelTests`, `RoMapBatchTests` (um aviso por execução) |
| FR-11 | 4.6, 4.7, 6 | `RoMapIdempotencyTests`, `RoMapAdditiveTests`, `RoMapBatchTests.OpenMap_…`; verificação do owner T8.4 |
| FR-12 | 4.8, 6 | `RoMapBatchTests`, `RoMapReferenceTests`; T7.2 (todos os mapas, a segunda execução pula tudo) |
| FR-13 | 4.9, 6 | T6.1 (gizmos no prt_fild08, 0 µs sem nada selecionado); owner T8.4 |
| FR-14 | 4.5, 4.6, 4.10, 6, D22, D24 | `RoWaterMeshTests`, `RoWaterRulesTests`, `RoMapSceneTests` (ampliado); comparação do owner T11.8 |
| FR-31 | 4.10, 6, D23 | `RoWaterAnimationTests`, `RoWaterShaderTests`; comparação do owner e Profiler T11.8 |
| FR-32 | 4.10, 6 | `RoWaterTextureTests`; T11.8 |

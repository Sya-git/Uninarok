# PLAN-0006: RSW Map Scene

| | |
|---|---|
| **Implementa** | [spec.md](spec.md) (SPEC-0006) |
| **Status** | Implemented (revisão de 2026-12-20: FR-15 a FR-30, FR-33 e FR-34 implementados, com a aceitação visual do dono pendente; FR-1 a FR-14, FR-31 e FR-32 Implementados) |
| **Público** | Arquitetos, desenvolvedores seniores, agentes de IA |

> Este arquivo define o **como**. Os IDs de requisito (`FR-n`) remetem a `spec.md`. As regras compartilhadas (caminhos, unidades e eixos, texturas, materiais, writer, ledger, resultados, lote, a camada aditiva) vêm do [PLAN-0002](../0002-ro-import-foundation/plan.md). Os prefabs de modelo vêm do [PLAN-0003](../0003-rsm-models/plan.md), o terreno e `RoMapSpace` do [PLAN-0004](../0004-gnd-ground/plan.md), o asset de dados do mapa, `MapRoot` e o assembly de runtime `Uninarok.Map` do [PLAN-0005](../0005-gat-map-data/plan.md). Mapas e modelos de referência: [`../0003-rsm-models/reference-models.md`](../0003-rsm-models/reference-models.md).

## 1. Restrições e premissas

- O código fica nos assemblies de editor do PLAN-0002 em `Core/Rsw/`, `Core/Formats/` (adaptador) e `Editor/Map/`; os pequenos componentes de dados que a cena guarda (marcadores de luzes, sons e efeitos) são **código de runtime** em `Uninarok.Map` (PLAN-0005 §3), porque um componente de um assembly exclusivo de editor não pode ser salvo em uma cena que é distribuída (PLAN-0002 §4.14).
- **Os arquivos RSW são lidos pela biblioteca GRF** (a classe `Rsw` de `GRF.dll`) por meio de um único adaptador, `RoRswReader` (PLAN-0002 §1). Depois do adaptador, tudo trabalha sobre nosso próprio tipo `RoRsw`.
- Fatos de formato usados aqui, do documento da comunidade sobre RSW: o arquivo começa com `GRSW` e uma versão (1.9 a 2.6, com número de build a partir da 2.2); contém um plano de água (movido para o arquivo GND a partir da 2.6), iluminação global (luz direcional por longitude e latitude em graus, cores difusa e ambiente, opacidade da sombra), uma bounding box do terreno que parece não ser usada, uma lista de objetos de cena e uma quad tree (ausente na 1.9) usada pelo cliente para culling. Um objeto de cena é de um de quatro tipos: **modelo** (nome, tipo e velocidade de animação, flags de colisão, arquivo do modelo, nome do nó, posição, rotação, escala), **luz** (nome, posição, cor, alcance), **som** (nome, arquivo, posição, volume, largura, altura, alcance, intervalo de ciclo) e **efeito** (nome, posição, id de preset, atraso de emissão, quatro parâmetros de lançamento). O documento **não** dá nenhuma convenção de unidade, eixo ou rotação (nem offset do centro do mapa, nem sinal de Y, nem ordem ou unidades de rotação). Elas são a tabela de regras do §4.3, verificada pela T0.3. A quad tree não é lida.
- Os valores do mapa inteiro do FR-7 (tamanho, nível da água, valores de iluminação) vão para o campo `settings` do asset `MapData` do PLAN-0005, que este plano preenche (§4.5); há um único converter dono desse asset.
- OQ-1 (flags de sombra por modelo) e OQ-2 (localização da cena) da spec são **decididas neste plano** (§8, D4 e D5) e listadas para o owner na aprovação.
- A reconversão nunca toca a cena aditiva (PLAN-0002 §4.13).
- **Revisão de 2026-12-20 (§4.11 a §4.18).** A iluminação é 100% dinâmica: nenhuma sombra, luz ou cor cozida do RSW, do RSM ou do GND é usada (decisão do owner; reforça D19). Os arquivos Lua `.lub` (`effecttool`, `mapskydata`) são lidos só pelo adaptador GRF que já existe, `RoLubReader` (`Core/Formats`, PLAN-0008), que devolve texto Lua; o texto passa pelo `RoLuaReader` (`Core/Catalog/Lua`, PLAN-0008 §4.1), puro, que **já existe** e é reaproveitado, não reescrito. Nenhum byte de arquivo RO é lido à mão e nenhum tipo GRF sai de `Core/Formats` (`RoArchitectureTests`).
- `Uninarok.Map` não referencia nenhum assembly. O código de runtime que precisa de efeitos, de unidades ou do mundo vai para o assembly novo `Uninarok.MapLife` (§3) e para `Uninarok.World.View`, que já referencia `Uninarok.Map`, `Uninarok.Effects` e `Uninarok.Units`.
- O que a revisão reaproveita de outras specs: o player de efeitos por caminho (SPEC-0012: `EffectSystem`, `EffectBlend`), a tabela de efeitos por id e `SkillMoments.StartEffect` (SPEC-0014, SPEC-0015), `MapSceneLoader` e `WorldBootstrap.CompleteMap`/`LeaveMap` (SPEC-0010) e o shader `Uninarok/RoSprite` (SPEC-0007, SPEC-0009). O que **não existe** nelas (pacote de clima e de noite do servidor, ids de efeito de clima na tabela, ponto com altura em `SkillPlace`) está em §8 (D34, D36) e §9, e vai ao owner antes da fase correspondente.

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

**Vida do mapa (revisão de 2026-12-20; satisfaz FR-15 a FR-30, FR-33, FR-34).** O importador põe tudo o que o runtime precisa em dados do mapa e na cena; o runtime não lê Lua nem GRF.

```mermaid
flowchart LR
  subgraph Editor["Importador (RoMapConverter, RoMapDataConverter)"]
    GND["RoGndReader: zonas de água"] --> WP["RoWaterPlan + RoWaterMesh por plano"]
    LUB["RoLubReader + RoLuaReader"] --> ET["RoEffectToolTable"]
    LUB --> SK["RoSkyTable"]
    RSW["RoRsw: luzes, efeitos"] --> LM["Light por lâmpada"]
  end
  WP --> Cena[("cena + MapData")]
  ET --> Cena
  SK --> Cena
  LM --> Cena
  subgraph Run["Runtime"]
    Cena --> BD["MapBackdrop (fundo)"]
    Cena --> EM["MapEmitters (efeitos do RSW e effecttool)"]
    Cena --> SY["MapSky (nuvens, estrelas)"]
    Cena --> LA["RoLit e RoSprite (lâmpadas, água na unidade)"]
    SV["WorldSession: portais, clima, noite"] --> PO["MapPortals"]
    SV --> AT["MapAtmosphere, MapWeatherVolume, MapNight"]
  end
```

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
| `Assets/Editor/RoImport/Editor/Water/` | `RoWaterTextureConverter` (32 quadros → `Texture2DArray` por tipo), `RoWaterPrefabBuilder` (malha, material e prefab por mapa; por grupo de plano, §4.11) | `Uninarok.RoImport.Editor` |
| `Assets/Editor/RoImport/Core/Gnd/Data/RoGndWater.cs`, `Core/Formats/RoGndReader.cs` | (revisão) blocos de água do GND (§4.11); o reader passa a copiá-los | `Uninarok.RoImport.Core` |
| `Assets/Editor/RoImport/Core/Water/RoWaterPlan.cs`, `RoWaterZones.cs` | (revisão) fonte da água (RSW ou GND), planos e cubo → plano | Core |
| `Assets/Editor/RoImport/Core/MapLife/` | (revisão) `RoEmitterInfo`, `RoEffectToolTable`, `RoSkyEntry`, `RoSkyTable`, `RoLampRules`: interpretam o chunk Lua e entregam dados puros (§4.15) | Core |
| `Assets/Editor/RoImport/Editor/Map/RoMapLifeSurvey.cs`, `Core/Formats/RoGrfMapSurveyReader.cs` | (revisão) relatório `Tools/Ragnarok/Reports/Map Life Survey…` (lâmpadas, emissores, céu e zonas por mapa; evidência de planejamento e de FR-28) | Editor / Core |
| `Assets/Scripts/Map/MapWaterZone.cs`, `MapEmitter.cs`, `MapSkyData.cs` | (revisão) dados serializados (§4.11, §4.12, §4.15); `MapSettings` e `MapData` os guardam | `Uninarok.Map` |
| `Assets/Scripts/MapLife/` (novo `Uninarok.MapLife.asmdef`; referencia `Uninarok.Map`, `Uninarok.Effects`) | `MapBackdrop`, `MapEmitters`, `MapSky`, `MapCloudField`, `MapAtmosphere`, `MapWeatherVolume`, `MapWeatherSettings`, `MapNight`, `MapLampSwitch` (só dev) | `Uninarok.MapLife` |
| `Assets/Scripts/World/View/Map/MapPortals.cs`, `UnitWaterTint.cs`, `MapLifeBinder.cs` | (revisão) ligação ao presenter e ao `WorldBootstrap` | `Uninarok.World.View` |
| `Assets/Scripts/World/Dev/MapDevCommands.cs` | `/lamps` (só editor e build de desenvolvimento) | `Uninarok.World.Dev` |
| `Assets/Shaders/Sprites/RoSprite.shader`, `Assets/Shaders/Map/RoLit.shader` | (revisão) água na unidade (§4.13), lâmpadas (§4.14), neblina | (shader) |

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
- Água: o nível do plano e os valores de onda são armazenados em unidades Unity, mais o período de troca da textura (`TextureCycling`, quadros de 60 Hz, novo campo `waterAnimPeriod`; §4.10). A água é desenhada pelo §4.10 (FR-14, FR-31). A fonte (RSW, ou GND com zonas) é escolhida pelas regras do §4.11 (revisão de 2026-12-20: o GND passa a ser lido).
- **Revisão de 2026-12-20.** `MapSettings` ganha: a divisão e a lista de planos de água do GND (`waterSplitWidth`, `waterSplitHeight`, `MapWaterZone[] waterZones`, §4.11) e `backgroundColor` (§4.12). `MapData` ganha `MapEmitter[] emitters` (effecttool, §4.15) e `MapSkyData sky` (mapskydata, §4.12). `RoMapDataConverter` continua o único dono do asset (D6): lê também o GND (água), o `effecttool/<mapa>.lub` e o `mapskydata.lub`, e registra o hash de cada um como dependência; `RulesVersion` sobe. Os valores do GND e dos `.lub` são lidos só pelos adaptadores GRF (`RoGndReader`, `RoLubReader`).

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
| 2.6 e 2.7 | 65 | 1.8 e 1.9 (45 com zonas) ou sem GND no GRF (20) | **nível 0 no RSW; a água está no GND** (§4.11, FR-33) |

Consequências para o plano:
- **Nenhum RSW anterior à 1.9**; as regras abaixo de 1.8 do D22 são só defensivas. O período de troca (1.9 em diante) existe em todos os mapas: 934 usam 3, os outros de 1 a 15, então o campo `waterAnimPeriod` é necessário.
- **RSW 2.6 e 2.7 (65 mapas, 6,5%) não têm nível de água no RSW** (todos 0): o reader **não pode** usar a água do RSW nessas versões, ou criaria água fantasma onde o terreno passa de 0 (D22). A água deles é do GND 1.8 e 1.9 (45 mapas com zonas; as divisões vistas são 1×1, 3×3, 4×4, 7×8, 8×8, 3×9 e 10×9): desenhada por plano a partir da revisão de 2026-12-20 (§4.11, FR-33). Os 20 mapas sem GND nos GRFs seguem sem água, com o aviso `WaterSourceMissing`.
- **453 mapas com RSW anterior à 2.6 têm cubo sob o nível**; o maior é iz_dun02 (31.044 cubos). Tipos usados: 0 (275 mapas), 1 (34), 2 (40), 3 (60), 4 (7), 5 (23), 6 (3), 7 (1), 8 (6), 9 (4). **Os 10 tipos precisam de 32 quadros** (320 arquivos), e os opacos (4 e 6) são 10 mapas.
- **22 mapas RSW anteriores à 2.6 (21 em 2.1 e `1@herbs` em 2.2) têm nível 0 e cubos sob ele** (por exemplo bra_fild01, gon_fild01, dic_in01, payg_cas01). O owner conferiu no cliente original (2026-12-18, dez mapas de campo, interior e castelo): **todos mostram água visível**. Logo o nível 0 é um nível válido e a regra de cubo vale para ele; nenhuma exceção para nível 0 (D25).
- 22 mapas (variantes `_a`/`_b`/`_c`, `vr_*`, `itemmall`) não têm o GND com o nome do RSW dentro dos GRFs; o relatório os lista sem contagem de cubos.

Regras (D22, revisada na D26): RSW < 1.3 sem água; de 1.3 a 1.7 só o nível, com os demais valores padrão (tipo 0, altura 0,2, velocidade 2, pitch 50, período 3); de 1.8 em diante, tudo do arquivo; a 1.9 acrescenta o período; **RSW a partir da 2.6: a água vem das zonas do GND** (§4.11); o nível do RSW é ignorado. Um RSW anterior à 2.6 usa sempre o RSW, mesmo que o GND tenha zonas (nenhum caso real; teste sintético). O issue `WaterSourceUnsupported` deixa de existir: `WaterSourceMissing` (aviso, uma vez) cobre RSW ≥ 2.6 sem GND nos dados ou com GND sem zonas, e o mapa converte sem água.

**Dados.** `RoRswWater` ganha `TextureCycling`; `MapSettings` ganha `waterAnimPeriod` (`Assign` e `RoMapSettingsBuilder` o preenchem; `RoMapDataConverter.RulesVersion` sobe). `WaveHeight` já fica em unidades Unity; velocidade e pitch ficam como armazenados.

**Malha (FR-14), pura.** `RoWaterMesh.Build(RoGnd gnd, MapSettings s)`: um quad por cubo com topo texturizado (`TileUp >= 0`) em que algum canto tem altura GND `> nível − altura da onda` (as duas grandezas em unidades Ragnarok, antes da conversão; o eixo Y do Ragnarok aponta para baixo, então altura maior é terreno mais fundo). Vértices compartilhados entre quads vizinhos (malha indexada), na altura constante do nível convertido por `RoMapSpace`; UV contínua `cubo / 5` com a textura em modo `Repeat` (repete a cada 5 cubos). Uma malha por mapa, formato de índice automático. Sem cubo que passe na regra, não há malha nem prefab.

**Animação (FR-31), no shader, sem script.** `RoWaterAnimation` é a versão em C# das duas fórmulas, usada nos testes e na comparação; o shader as repete com `_Time`:
- quadro da textura = `floor(t · 60 / período) mod 32`;
- fase em graus = `(t · 60 · velocidade mod 360) − 180 + pitch · (cx + cz)`, com `cx, cz` o cubo em unidades Unity (um cubo é uma unidade); deslocamento vertical = `sin(fase) · altura`.
O sinal de `cz` (linhas para o norte) e a constante de fase são ajustados pela comparação lado a lado (T11.8). Nenhum componente atualiza nada por quadro: o shader lê o tempo, então não há alocação (FR-31).

**Shader e material (D23).** `Uninarok/RoWater` é um Shader Graph para o URP, Unlit, com `Texture2DArray` (32 quadros), deslocamento de vértice, opacidade e a neblina do URP; sem luz do sol (FR-31). Um material por mapa (`water_<mapa>.mat`: o array do tipo, altura, velocidade, pitch e período do mapa), porque as ondas mudam de mapa para mapa mesmo com o mesmo tipo. Tipos 4 e 6: superfície Opaque; os outros: Transparent com opacidade 0,6 (ajuste pela comparação). Sem sombra projetada nem recebida.

**Texturas (FR-32).** `RoWaterTextureConverter` lê `texture/워터/water{tipo}{NN}.jpg`, NN de 00 a 31, pelo leitor de texturas do PLAN-0002 (nenhum parsing próprio) e grava **um `Texture2DArray` por tipo** em `Art/Imported`, uma dependência do mapa por `ctx` (memoizada: o tipo é convertido uma vez por lote) e do ledger (hash dos 32 arquivos). Um quadro ausente gera o issue `WaterTextureMissing` uma vez por tipo, nomeando o quadro; o mapa converte sem a água. As texturas de água ainda precisam ser extraídas à mão (spec §6): a T11.5 não começa antes.

**Cena e saídas.** O builder cria, depois de `Effects` e antes de `Sun`, uma instância de prefab chamada `Water` diretamente sob a raiz do mapa (sem grupo e sem contagem), sem flags estáticas (o shader move os vértices). O prefab é por mapa, `Assets/Art/Imported/Water/<mapa>.prefab`, com malha (`<mapa>.mesh.asset`) e material próprios; a instância não tem overrides além do nome. `RoMapNames` ganha `Water` (contrato estável com a cena aditiva, §4.7) e `RoMapConverter.RulesVersion` sobe. A entrada do ledger lista malha, material e prefab como saídas, e o hash do array de texturas como dependência.

**Revisão de 2026-12-20.** O FR-15 foi confirmado no cliente original e é o §4.13; a água do GND é o §4.11. A fila do material (`renderQueue`) da água passa a 2900 para que as unidades (fila 3000) sejam desenhadas depois dela (§4.13).

### 4.11 Água por plano do GND: `RoGndWater`, `RoWaterPlan`, `RoWaterMesh.BuildSet` (fase 12)

Satisfaz FR-33 (e FR-14, FR-31, FR-32 para cada plano).

- **Leitura.** `RoGndReader` passa a copiar os blocos de água do GRF (`Gnd.Water`: `WaterSplitWidth`, `WaterSplitHeight`, `Zones`) para o novo `RoGnd.Water`; a nota do reader de que a água do GRF "nunca é usada" é revogada. Os membros de valor de cada zona (nível, tipo, altura, velocidade, pitch, período) são mapeados na T12.1, como a T0.2 fez para o RSW; valores tomados como o GRF os dá (D11).

```csharp
public sealed class RoGndWater { public int SplitWidth, SplitHeight; public RoGndWaterZone[] Zones; }   // ordem do arquivo
public readonly struct RoGndWaterZone { public float Level; public int Type; public float WaveHeight, WaveSpeed, WavePitch; public int TextureCycling; }   // brutos, espaço Ragnarok
// RoGnd.Water: nulo quando o GND (1.7 ou menos) não tem o bloco; Zones vazio quando o bloco não tem zonas
```

- **Fonte (D26).** `RoWaterRules.TryResolve` vira `RoWaterPlan RoWaterRules.Resolve(RoRsw rsw, RoGnd gnd, out RoIssueCode? issue)`. RSW < 2.6: um plano do RSW, pelas regras de versão do §4.10 (divisão 1×1). RSW ≥ 2.6: os planos são as zonas do GND e o nível do RSW é ignorado; sem GND nos dados, sem bloco ou sem zonas: plano vazio e `issue = WaterSourceMissing`. Cada plano vira um `MapWaterZone` (nível em unidades Unity, pela mesma conversão das alturas do terreno).
- **Dados do mapa (FR-7).** `MapSettings` ganha `waterSplitWidth`, `waterSplitHeight` e `MapWaterZone[] waterZones` (`Level`, `Type`, `WaveHeight`, `WaveSpeed`, `WavePitch`, `AnimPeriod`, todos em unidades Unity). Para o RSW os campos escalares atuais continuam sendo o plano único e `waterZones` fica vazio. `bool TryGetWater(int col, int row, out MapWaterZone zone)` devolve o plano do cubo (o do GND, ou o escalar sintetizado). `MapWaterZones.IndexOf(col, row, width, height, splitW, splitH)` é estático e puro em `Uninarok.Map`: o importador, a malha e o runtime (§4.13) usam a mesma função.
- **Cubo → plano (decisão do owner, 2026-12-20).** O cubo pertence ao plano da célula da grade onde cai: `zx = min(splitW−1, col·splitW / width)`, `zy = min(splitH−1, row·splitH / height)` (divisão inteira), `índice = zy·splitW + zx`. Sem parede e sem quad na divisa. A origem das linhas (sul ou norte) e o arredondamento do tamanho da célula são constantes nomeadas de `RoWaterZones`, ajustadas pela comparação lado a lado em icecastle (planos de nível 20 e 7).
- **Malha.** `RoWaterMesh.BuildSet(RoGnd gnd, MapSettings s)` devolve `RoWaterMeshSet`: uma lista de `RoWaterGroup { RoWaterMaterialKey Key (tipo, altura, velocidade, pitch, período); RoWaterMeshData Mesh }`. Planos com a mesma chave dividem a malha (cada quad na altura do próprio plano); vértices só são compartilhados dentro do mesmo plano. A regra de cubo é a do §4.10, com o nível e a onda do plano do cubo. `RoWaterMesh.Build` atual passa a ser o caso de um plano do `BuildSet` (mesma saída para os mapas de RSW).
- **Prefab e material.** `RoWaterPrefabBuilder` grava, por grupo `n`, `<mapa>.<n>.mesh.asset` e `water_<mapa>_<n>.mat`; o prefab `<mapa>.prefab` tem a raiz vazia e um filho `Water_<n>` por grupo (um só filho nos mapas de plano único; as saídas de FR-14 mudam de nome e `RoMapConverter.RulesVersion` sobe, D27). O material de cada grupo usa o array do tipo (`ctx.WaterTexture(tipo)`); `RoWaterTextureConverter.TypeCount` passa de 10 para 12, porque os planos de icecastle, jor_back3 e 1@iwp usam os tipos 10 e 11 (texturas já extraídas). Um tipo sem quadros dá `WaterTextureMissing` e omite só aquele grupo.
- **Verificar antes (T12.1):** mapear os membros GRF das zonas; ler 1@iwp e bl_grass (plano único), icecastle e jor_back3 (grade) e registrar divisão, ordem das zonas, níveis e tipos em `evidence/life-survey.md`; conferir que nenhum plano usa tipo fora de 0 a 11.

### 4.12 Fundo e céu: `MapBackdrop`, `MapSky` (fases 12 e 18)

Satisfaz FR-34 (fundo preto) e FR-30 (céu do `mapskydata`).

- **Fundo (FR-34).** O que o cliente original mostra entre as casas é a cor de limpeza da tela onde não há geometria. `MapSettings.backgroundColor` (preto por padrão; a `BG_Color` do `mapskydata` quando houver entrada, §4.15) é aplicada à câmera do jogo ao carregar o mapa: `MapBackdrop.Apply(Camera cam, MapSettings s)` guarda o estado anterior da câmera e define `clearFlags = SolidColor` e `backgroundColor`; `Reset(Camera)` restaura. `WorldBootstrap.CompleteMap` chama `Apply` com a câmera das unidades (`UnitSystem.Camera`) e `LeaveMap` chama `Reset`. A cena do mapa fixa `RenderSettings.skybox = null` (o ambiente já é plano, §4.4) para o céu padrão não aparecer. A câmera fica na cena Bootstrap, por isso a aplicação é do runtime e não da cena do mapa. A fase 12 entrega só o preto; a `BG_Color` chega com a fase 18.
- **Céu (FR-30), fase 18.** Dados de `MapData.sky`:

```csharp
[Serializable] public struct MapSkyData { public bool HasEntry; public Color Background; public bool Stars; public bool BackgroundFog; public MapCloudLayer[] Clouds; }
[Serializable] public struct MapCloudLayer { public int Count; public float CullDist; public Color Color; public float Size, SizeExtra, ExpandRate;
    public float AlphaIncTime, AlphaIncTimeExtra, AlphaIncSpeed, AlphaDecTime, AlphaDecTimeExtra, AlphaDecSpeed; public float Height, HeightExtra; }
```

  `MapSky` (runtime, `Uninarok.MapLife`) cria, por camada, um `ParticleSystem` de nuvens (D31): `Count` partículas escalonadas; tamanho sorteado em `[Size, Size + SizeExtra]`; crescimento `ExpandRate`; vida = tempo de subida + permanência + tempo de descida, com `Alpha_Inc_*`/`Alpha_Dec_*` como curva de alfa; altura `Height + sorteio(HeightExtra)` acima do terreno; sumida além de `CullDist`. Estrelas (`Stars`): um sistema de pontos numa esfera longe, que segue a câmera e só existe com `Stars`. Mapa sem entrada: nada muda. `BG_Fog`: semântica no cliente a ser confirmada na T18.1 (provável neblina com a `BG_Color`); sem confirmação, não é desenhada e vai ao owner. A textura das nuvens e a das estrelas são texturas de efeito do cliente, nomes achados na T18.1; ausente: um aviso por arquivo e a camada usa um disco macio gerado.
- **Verificar antes (T18.1):** decompilar `mapskydata.lub`, listar as 80 entradas (16 com estrelas, 16 com neblina de fundo, 26 camadas de nuvens), conferir que o `RoLuaReader` as lê (§4.15) e achar as texturas no cliente.

### 4.13 Unidade na água: `UnitWaterTint`, `RoSprite` (fase 13)

Satisfaz FR-15 (confirmado no cliente original em 2026-12-20: sprite inteiro, parte submersa tingida, sem corte).

- **Como.** O sprite não é cortado nem recebe a água por cima: ele mesmo tinge os pixels abaixo da linha da água. `RoSprite.shader` ganha as propriedades `_WaterLevel` (altura mundial do plano, padrão −1e6 = sem água), `_WaterTint` (cor azulada) e `_WaterStrength`, e a posição mundial no fragmento; abaixo de `_WaterLevel` o fragmento faz `rgb = lerp(rgb, rgb · _WaterTint.rgb, _WaterStrength)`. Os quads do sprite são verticais (SPEC-0009 FR-16), então a altura mundial do fragmento é linear no quad.
- **Constantes.** `RoWaterRules.UnitTint` e `UnitTintStrength` (padrões a ajustar na comparação em izlude, T13.3), como as demais constantes de água.
- **Plano da unidade.** `UnitWaterTint` (`Uninarok.World.View`) atualiza, quando a unidade muda de célula, o `_WaterLevel` do seu `SpriteActor` por um `MaterialPropertyBlock` reutilizado (sem alocação), com `MapSettings.TryGetWater(col, row)` do §4.11; a linha da água é o nível do plano, sem a onda (a onda tem até 0,3 unidade; D28). Célula sem plano: `_WaterLevel` volta ao padrão.
- **Ordem de desenho.** O material da água passa a `renderQueue` 2900, de modo que o sprite (fila 3000, `ZWrite Off`) é desenhado depois e fica inteiro à vista, em vez de a água o cobrir por inteiro. O terreno e os modelos continuam a esconder o que está atrás deles pelo teste de profundidade.
- **Verificação T13.1 (fechada em 2026-12-21):** `SpriteActor.LayerRenderers` é público (um `SpriteRenderer` por camada). Os efeitos da SPEC-0012 usam fila base 3100 (`EffectSettings.AfterEntitiesQueue`), acima da água (2900) e do sprite (3000), então a nova fila da água não os afeta. Cuidado achado: `SpritePalette.Write` usa `GetPropertyBlock`/`SetPropertyBlock` por renderer e, sem paleta, chama `SetPropertyBlock(null)`, o que apagaria `_WaterLevel`. `UnitWaterTint` escreve com o mesmo padrão (`GetPropertyBlock`, muda só `_WaterLevel`, `SetPropertyBlock`), e `SpritePalette.Write` passa a reaplicar o nível de água do ator em vez de zerar o block; renderers criados depois (`EnsureRenderers`) também recebem o nível. Fica coberto pelos testes da T13.2 e da T13.4.

### 4.14 Lâmpadas: `Light` pontual, `RoLit`, `RoSprite`, `MapLampSwitch` (fase 14)

Satisfaz FR-25, FR-26, FR-27, FR-28.

- **Luzes reais da engine (D29).** O `RoMapSceneBuilder` acrescenta a cada objeto do grupo `Lights` um `Light` do URP: `type = Point`, `color` e `range` do `MapLightMarker`, `intensity = RoLampRules.Intensity`, `shadows = None`, `lightmapBakeType = Realtime`, `renderMode = ForcePixel`. O marcador continua guardando os parâmetros (FR-9). Nada é baked. Para que todas as lâmpadas à vista valham ao mesmo tempo, sem o limite por objeto de 4 do asset atual (`m_AdditionalLightsPerObjectLimit`), o renderer do jogo passa ao caminho **Forward+** do URP (mudança de asset do projeto, T14.1; a regra do spec §6 proíbe um limite pequeno por objeto).
- **`RoLit` (soma separada, FR-25, FR-27).** O passe de frente continua dando `albedo · min(1, ambiente + sol)` (D21), mas a luz adicional deixa de entrar na soma limitada: o passe chama o cálculo do URP só com ambiente e sol e soma as luzes adicionais à parte, com o laço do URP compatível com Forward+ (`LIGHT_LOOP_BEGIN`): `cor = albedo · (min(1, ambiente + sol) + lâmpadas)`, com `lâmpadas = Σ cor · distanceAttenuation · lerp(1, saturate(N·L), RoLampRules.NormalWeight)`. A sombra do sol só reduz o sol, como no FR-8. Vale para terreno e modelos (ambos usam `RoLit`).
- **`RoSprite` (FR-26).** A soma das lâmpadas `L` na posição do pivô da unidade (uma amostra por unidade, contínua no espaço, sem salto entre células) vira `k = saturate(max(L.r, L.g, L.b))` e `tom = lerp(1, L / max(L.r, L.g, L.b, ε), k)`; o sprite sai `rgb · tom`, nunca mais claro que a textura. A função é a hipótese do plano (o spec dá só o comportamento) e as constantes de `RoLampRules` (`Intensity`, `NormalWeight`, `LampTintStrength`) são ajustadas pela comparação em iz_int e izlude (T14.5).
- **Chave de dev (FR-28).** `MapLampSwitch` (`Uninarok.MapLife`, só sob `#if UNITY_EDITOR || DEVELOPMENT_BUILD`) liga e desliga os `Light` do grupo (lista em cache, sem alocação) e o global `_RoLampsOn`; `MapDevCommands` (`Uninarok.World.Dev`) registra `/lamps [on|off]` (sem argumento alterna). A linha vai para `docs/devtools-commands.md` na mesma tarefa; em release nem o comando nem `MapLampSwitch` existem.
- **Orçamento (FR-28).** Medido no mapa com mais lâmpadas do cliente completo, na pior vista, a 1920×1080, lâmpadas ligadas e desligadas (a diferença é o custo), no PC de referência do owner (D35); lixo de memória medido pelo `ProfilerRecorder` de `GC.Alloc`.
- **Resultado parcial da T14.1 (2026-12-21):** (a) fechada: `Map Life Survey` (T12.11) leu 994 mapas, 663 com lâmpadas, 69.107 no total; pior caso `schg_dun01` com 1138, depois `1@tower`, `2@tower` e `3@tower` (835) e `4@tower` (804); izlude e iz_int são os mapas de conferência da T14.6. (b), (c) e (d) são conferidas pelas próprias T14.3 (Forward+ sem regressão), T14.4 (`RoLit` separa sol e lâmpadas) e T14.8 (limite de luzes visíveis, no pior mapa); se alguma falhar o executor para e o desvio vai ao owner, como a linha de risco abaixo manda.
- **Verificar antes (T14.1):** (a) o relatório `Map Life Survey` dá as lâmpadas por mapa e o pior caso; (b) Forward+ no asset do jogo, sem regressão em unidades, efeitos, água e interface; (c) o `RoLit` separa a soma do sol da das lâmpadas com o URP 17.7; (d) o limite de luzes visíveis do Forward+ na plataforma alvo. Se (b) ou (c) falharem, o desvio é registrado em D e a alternativa é um arranjo global de lâmpadas com seleção por CPU (rejeitado na D29 por reescrever o culling que o URP já tem).

### 4.15 Leitores de `effecttool` e `mapskydata`: `RoEffectToolTable`, `RoSkyTable` (fase 15)

Satisfaz FR-17, FR-29, FR-30 (leitura) e FR-34 (`BG_Color`).

- **Cadeia (sem parser novo).** `ctx.Source` entrega os bytes de `luafiles514/lua files/effecttool/<mapa>.lub` e `luafiles514/lua files/mapskydata/mapskydata.lub`; `RoLubReader.TryRead(path, bytes, RoLubEncoding.Cp949, out lua, out reason)` (GRF, `Core/Formats`) devolve o texto Lua decompilado; `RoLuaReader.TryRead(lua, options, imports, out chunk, out reason)` (puro) devolve o `RoLuaChunk`. Os intérpretes novos recebem o chunk e entregam dados puros:

```csharp
public readonly struct RoEmitterInfo { public Vector3 Dir1, Dir2, Gravity, Pos; public float Radius, Rate, Size, Life, Speed;
    public Color Color; public string Texture; public int SrcMode, DestMode, MaxCount; public bool ZEnable; }   // brutos (espaço Ragnarok)
public static class RoEffectToolTable { public static bool TryParse(RoLuaChunk chunk, string map, out RoEmitterInfo[] emitters, out string reason); }   // tabela _<mapa>_emitterInfo
public static class RoSkyTable { public static bool TryParse(RoLuaChunk chunk, string map, out RoSkyEntry entry, out string reason); }   // MapSkyData["<mapa>.rsw"]; entry nulo: mapa sem entrada
```

- **Se o `RoLuaReader` recusar o arquivo.** Se `MapSkyData["x.rsw"] = { ... }` (atribuição com chave de índice no topo), expressões ou outro trecho dos `.lub` forem recusados, o `RoLuaReader` é estendido (com teste em `RoLuaReaderTests`), sem criar um segundo parser (D30). O que o GRF decompilar de forma ilegível vira um aviso por arquivo (`CorruptFile`) e o mapa converte sem aquele dado.
- **Ausência não é erro.** Um mapa sem `effecttool/<mapa>.lub` na pasta de dados, ou sem entrada no `mapskydata`, não tem emissor nem céu e não gera aviso (o cliente tem 189 e 80; a pasta de trabalho do owner tem 179 `effecttool`, SPEC-0012 §6).
- **Dados do mapa.** `RoMapDataConverter` converte `RoEmitterInfo` em `MapEmitter` (posição e vetores no espaço Unity por `RoSpace`; `SrcMode`/`DestMode` mantidos como códigos de mistura do D3D, os mesmos que o `EffectBlend` da SPEC-0012 lê) e grava `MapData.emitters`; `RoSkyEntry` vira `MapData.sky`, e a `BG_Color` vai a `MapSettings.backgroundColor` (§4.12). Os hashes dos dois `.lub` entram como dependências do ledger.
- **Verificar antes (T15.1):** decompilar `prontera.lub`, `bl_grass.lub`, `sec_in03.lub` e o `mapskydata.lub` pelo `RoLubReader`, passar o texto ao `RoLuaReader` e registrar em `evidence/life-survey.md` a forma exata das tabelas, as unidades e se as entradas do `effecttool` têm nome ou id que as ligue aos efeitos do RSW (insumo da deduplicação do §4.16).
- **Resultado T15.1 (2026-12-21):** pela cadeia `RoLubReader` (Cp949) → `RoLuaReader` (sem extensão), 183 dos 184 `.lub` de `effecttool` leem (o `data.grf` tem 189 entradas na pasta: 184 `.lub` mais 5 `.wav` em `wav\`; o `event.grf` não tem nenhuma) e o `mapskydata.lub` lê inteiro (80 entradas, 0 chamadas de topo). O `RoLubReader` não recusa nenhum arquivo. **Única recusa:** `1@def03.lub`, linha 15, "long strings ([[ ]]) are not supported" (28 textos `texture = [[smoke2.bmp]]`); pede estender `RoLuaLexer`/`RoLuaReader` para strings longas `[[...]]` (tarefa nova, com teste em `RoLuaReaderTests`, sem parser novo, D30).
  - **`effecttool`, forma real.** Tabela `_<mapa>_emitterInfo`, com `<mapa>` = nome do arquivo sem o `@` (`1@4cdn.lub` dá `_14cdn_emitterInfo`); 159 arquivos têm essa tabela. Os emissores têm chave inteira `[0]..[n-1]` contígua: ficam em `RoLuaTable.Indexed` (não em `Items`), então o intérprete lê por `TryGet(long)`. Todo valor é uma tabela posicional de números, até os escalares: `dir1`, `dir2`, `gravity`, `pos`, `radius` = `{x,y,z}`; `color` = `{r,g,b,a}` (0 a 255, prontera `{5,15,20,50}`); `rate`, `size`, `life` = `{min,max}`; `speed`, `srcmode`, `destmode`, `maxcount`, `zenable` = `{n}`; `texture` = string (`effect\\smoke1.bmp`; 2195 de 6157 emissores contados vêm sem o prefixo `effect\`, como `smoke2.bmp`). `zenable` falta em 36 de 6157. Contagem: 6157 emissores nos 95 arquivos cujo nome não tem `@`; os com `@` têm a mesma forma.
  - **Diferenças em relação ao struct do §4.15:** `Radius` é vetor `{x,y,z}` (não `float`); `Rate`, `Size` e `Life` são pares `{min,max}` (não `float`); `Speed` e `MaxCount` vêm em tabela de 1 número. Campos que o plano não prevê: `billboard_off {n}` (3021), `rotate_angle {x,y,z}` (3021), `scale {sx,sy}` (474), `eternity {n}` (286). O `RoEmitterInfo` precisa de `Vector2` para os pares, `Vector3` para `Radius` e dos campos extras (ou eles são ignorados por decisão).
  - **Outras tabelas no mesmo arquivo (todas leem):** `_effect_version` (169 arquivos, valor 2), `_animatedEmitterInfo` (14 arquivos, 142 entradas, mesmos campos mais `billboard_off`/`rotate_angle`), `_windEffectInfo` (10, 56 entradas: `pos`, `particleNum`, `color`, `radius`, `thickness`, `height`, `speed`, `fullAngle`, `rotateVector`, `srcMode`, `destMode`, `texture`), `_magicfloorInfo` (6, 21 entradas), `_Effect` (6), `_evilsPawInfo`, `_ez2strInfo`; fora do escopo do FR-29, que só usa `_emitterInfo`. 24 arquivos não têm `_emitterInfo`: utilitários (`effectfunc`, `effectmsgid`, `effecttoolutil`, `effecttoolutil_ver_2`, `forcerendereffect`, com globais `MSG_SET_*`) e mapas como `gef_f10_a`, `moc_para0a`, `prt_mk`, `vr_clo1` (não investigados um a um): ausência não é erro.
  - **Ligação com o RSW:** os emissores não têm nome nem id, só `pos`. Prontera tem 3 emissores `effect\smoke1.bmp` em `(12,-7,31.5)`, `(-0.6,-3,53.9)` e `(-3.9,-3,26.9)`; na mesma escala dos `Position` que o GRF devolve para os efeitos do RSW, o marcador RSW mais próximo de cada um (qualquer id) fica a 19, 33 e 24 unidades, ou seja, longe de 1 célula: a regra de proximidade do §4.16 não descartaria nenhum deles em prontera (a escala igual é suposição, a conferir na T16.1).
  - **`mapskydata`, forma real.** `MapSkyData["mapa.rsw"]` com 80 chaves em `Fields`; `BG_Color` `{r,g,b}` 0 a 255 em 72 (8 sem); `Star_Effect` booleano em 29 (16 `true`, 13 `false`); `BG_Fog` booleano em 16 (todas `true`); `Cloud_Effect` em 16 mapas, 26 camadas ao todo, como `[1]`, `[2]` (em `Indexed`), cada uma com campos numéricos `Num`, `CullDist`, `Size`, `Size_Extra`, `Expand_Rate`, `Alpha_Inc_Time`, `Alpha_Inc_Time_Extra`, `Alpha_Inc_Speed`, `Alpha_Dec_Time`, `Alpha_Dec_Time_Extra`, `Alpha_Dec_Speed`, `Height`, `Height_Extra` e `Color {r,g,b}`. **Campo não previsto:** `Old_Cloud_Effect = { n }` em 54 entradas (valores 0 a 15; 1 em 24, 2 em 14, 5 em 5), nunca junto de `Cloud_Effect`. prontera, izlude e prt_fild08 não têm entrada (sem céu, sem aviso).

### 4.16 Emissores: `MapEmitters` (fase 15)

Satisfaz FR-17 (efeitos do RSW) e FR-29 (`effecttool`).

- **Efeitos do RSW (FR-17).** Para cada `MapEffectMarker`, `MapEmitters` pede à tabela da SPEC-0014 o efeito do `Preset` e o toca em laço na posição do marcador por `SkillMoments.StartEffect(presetId, SkillPlace.Point(posição), agora, grupo, loop: true)`. O efeito do RSW fica no ponto do marcador, com a altura dele (a fumaça da chaminé sai no topo, não no chão); como `SkillPlace` só tem tipos de célula e de unidade, ele ganha o tipo `Point` com um `Vector3` (mudança pequena e testada em `Uninarok.World`, D36). O intervalo de repetição é `Delay / 60` s do relógio do jogo (D41; se o efeito ainda toca, no mínimo a duração dele); `A` a `D` são repassados como os parâmetros de lançamento do marcador (significado confirmado na T16.1). Um preset ausente da tabela dá **um** aviso por id nomeando o mapa (agregado por `MapEmitters`), e o mapa segue.
- **Emissores do `effecttool` (FR-29).** Cada `MapEmitter` vira um `ParticleSystem` do Unity (D31), criado uma vez ao carregar o mapa e destruído ao sair: forma esfera de raio `Radius`; `emission.rateOverTime = Rate`; vida `Life`; tamanho `Size`; cor `Color`; `maxParticles = MaxCount`; velocidade `Speed` sorteada entre as direções `Dir1` e `Dir2` (`velocityOverLifetime` em modo de duas constantes); `Gravity` por `forceOverLifetime`; simulação em espaço mundial; mistura pelo par `SrcMode`/`DestMode` (tabela do `EffectBlend`); `ZEnable` define o teste de profundidade do material; textura de efeito pelo catálogo da SPEC-0012. `cullingMode = Pause` fora da vista e emissores a mais de `MapEmitters.ActiveCells` (25 células, a pista do spec §6) do foco da câmera ficam parados. Textura ausente: um aviso por arquivo e um disco macio. O catálogo carrega o asset de forma assíncrona, então a primeira busca costuma voltar vazia: o sistema nasce com o disco e se registra em `MapTexturePending` (emissores, clima, nuvens e estrelas); a cada 250 ms, só enquanto houver pendência, a busca se repete e o material é trocado pelo real quando a textura chega, sem alocar depois (o aviso sai uma vez, no nascimento).
- **Sem duplicar (FR-29).** Um emissor do `effecttool` é descartado quando um marcador do RSW toca, a menos de 1 célula dele, um efeito cujas partes usam a mesma textura do emissor; a regra e o raio são `RoEmitterDedupe` (puro, testado) e ajustados pela comparação em prontera (3 emissores de fumaça `effect\smoke1.bmp`); a regra é a hipótese do plano, confirmada na T16.1 com o que o `effecttool` e o RSW trazem (ver §9).
- **Verificar antes (T16.1):** abrir o RSW e o `effecttool` de prontera, listar os ids de preset dos 152 efeitos e quais existem na tabela da SPEC-0014, e fixar o significado de `Delay`, `A` a `D`.
- **Resultado T16.1 (2026-12-21):** (a) **Campos.** O `RswObjects.Effect` do GRF tem `Name`, `Position`, `EffectNumber` (o preset), `EmitSpeed` e `Param[4]`; não há campo de laço nem `param1..4` soltos. `Delay` do marcador é o `EmitSpeed` e `A` a `D` são `Param[0..3]` (`RoRswReader`). No roBrowserLegacy (`World.js`, `Map/Effects.js`) o `delay` é o `EmitSpeed` (guardado vezes 10 e dividido de volta) e é o **intervalo de relançamento** do efeito, em ticks de 60 Hz do cliente (a unidade vem do roBrowser, não do cliente original); o efeito relança só com o jogador perto (130 células) e o primeiro disparo é adiantado de um valor aleatório para os marcadores não saírem juntos. Os `Param[0..3]` são repassados sem interpretação ao efeito (a leitura depende de cada efeito). Nos dados: prontera e izlude usam `A` em {0, 1, 35}, `B` em {0, 35}, `C = D = 0`; efeito 44 com `Delay` 40 e `{35,35,0,0}`; efeito 165 com `Delay` 126 e `{1,0,0,0}`; `Delay` distintos: 1, 40, 126 (prontera) e 40, 126, 200, 300 (izlude). **Ajuste ao §4.16:** `Delay` é intervalo em ticks de 1/60 s, não duração (D41).
  (b) **Ids.** prontera tem 180 marcadores (não 152): id 44 x151, 165 x15, 974 x14. izlude, 35: 44 x10, 94 x2, 165 x23. prt_fild08, 0. A tabela (`Assets/Data/Skills/EffectTable.asset`, 699 entradas) tem 94 (2 partes) e 165 (1 parte); **faltam 44** (`EF_SMOKE`, fumaça das chaminés de prontera, 3D/sprite no roBrowser) **e 974** (também ausente da tabela do roBrowser, que pula de 967 para 975; sem efeito no cliente). Sem o 44, 151 dos 180 marcadores de prontera e 10 dos 35 de izlude não tocam nada: o 44 passa a ser criado na T15.8a (D40).

### 4.17 Portais: `MapPortals` (fase 16)

Satisfaz FR-16.

- `MapPortals` (`Uninarok.World.View`, ligado ao `WorldPresenter.Sync` pelo `MapLifeBinder`): para cada entidade de job 45 que aparece, `SkillMoments.StartEffect(321, SkillPlace(Cell, x, y), agora, grupo, loop: true, unit: true)` uma vez por id de entidade; quando a entidade some ou o mapa muda (`LeaveMap`), `EndGroup`. O job 139 (portal oculto) não gera nada. A unidade é "à vista" enquanto o servidor a mantém na lista de entidades; o custo é o do FR-9 da SPEC-0012. O sprite do job 45 continua sem desenho (SPEC-0009 FR-2): só o efeito aparece.
- O efeito 321 já está na tabela (SPEC-0014 FR-4: partes `ring_blue` e `pok1`, SPEC-0012 FR-7); a T16.1 confirma isso no banco antes de ligar.
- **Resultado T16.1 (2026-12-21):** o 321 está em `EffectTable.asset` (`FirstPart` 279, 3 partes) e `Assets/Editor/RoImport/Skills/Data/effects/success.csv` (autorado pela SPEC-0014 T7.3: `ring_outer.cylinder`, `ring_inner.cylinder` e `sparkle.quad`, em `_authored/warp_portal/`; a descrição "`ring_blue` e `pok1`" deste item vem da tabela do roBrowser, com 2 cilindros e 1 modelo 3D, e não é o que a SPEC-0014 guardou). `SkillMoments.StartEffect` o aceita: consulta `TryGetEffect(321)` (achado), com `unit: true` as partes com duração recomeçam a cada `DurationMs − UnitRestartLeadMs` e a parte `Once` toca uma vez; `SkillPlace(Cell, x, y)` já existe (só o tipo `Point` do §4.16 é novo).
- **Ajuste visual (2026-12-21).** Na comparação do dono em prontera o 321 saía como cúpula azul que sobe; o cliente original mostra um disco chato no chão com anéis concêntricos claros e um brilho no centro. Os valores da tabela do roBrowser (`Height` 1,1, `RadiusScale` 1 a 0, `HeightScale` 0 a 1 a 0, tom azul) davam a cúpula. Os dois anéis autorados (`ring_outer`, `ring_inner`) passaram a `Height` 0,1 e `HeightScale` 1 constante; o brilho (`sparkle`) ficou sobre o disco (subia no máximo 0,4 célula; revisto abaixo). Na segunda revisão do dono em jogo o portal estava muito maior, claro demais e com os anéis abrindo para fora: os raios ficaram em 0,6 dos da tabela (`ring_outer` 1,2 a 2, `ring_inner` 1,15 a 1,9 células; borda visível a cerca de 1,5 célula), o `RadiusScale` voltou ao 1 a 0 da tabela (os anéis se fecham em direção ao centro), o tom passou ao azul (0,392; 0,392; 1) dos anéis `ring_blue` do 317 do `effects.txt`, `MaxAlpha` 0,25, e o brilho nasce em x e y em [-1,2; 1,2]. Na terceira revisão as faíscas iam ao centro rente ao chão: a caixa final (x e y 0, como na tabela, que não define `posxEnd`/`posyEnd`) estava certa, mas a altura final de 0,4 célula as deixava no chão. No vídeo do dono do cliente original elas sobem enquanto se fecham para o centro, cerca de 1,5 vez a abertura inicial; a altura final passou a z em [0; 1,8] células (tabela: [0; 4]). Só dados (assets autorados; CSV intacto); os valores novos são ajustados à captura do dono, não medidos (cada um está em `Doubtful`). A textura `ring_blue` é um gradiente vertical de chama, então os anéis são faixas lisas e não os traços finos do cliente: se a comparação pedir, trocar a textura é o próximo passo.
- **Nasce completo (2026-12-21).** Os anéis são 4 cópias, uma por segundo, e o meio levava 3 s para preencher; no cliente o portal já aparece completo. `MapPortals` pede o efeito com `warm: true`: cada cópia começa na idade que teria se o laço já viesse tocando (`ISkillEffects.Seek`).
- **Orientação e faíscas (2026-12-22).** O `WriteCylinder` gravava v 1 no anel de baixo (convenção do roBrowser) e a chama do `ring_blue` saía de cabeça para baixo; passou a v 0 embaixo, o que vale para todo cilindro autorado. Com a base da chama por dentro e as pontas para fora, os anéis têm os traços nítidos do cliente. Os anéis importados (`EffectRowPart`) tinham a mesma inversão e foram corrigidos junto. Faíscas com altura final em z [2; 4] células (todas sobem). Ajustado à referência do dono.

### 4.18 Clima e noite: `MapAtmosphere`, `MapWeatherVolume`, `MapNight` (fase 17)

Satisfaz FR-18 a FR-24.

- **Entrada.** O servidor pede o clima com o pacote de efeito sobre o personagem (`@snow`, `@fog`, `@sakura`, `@leaves`, `@clouds`) e a noite pelo estado do personagem. Nenhuma spec decodifica esses pacotes hoje (`ZC_NOTIFY_EFFECT` e o estado de noite não estão no `WorldSession`; D34): a T17.1 confere no código do Hercules (`PACKETVER` 20220406) quais pacotes são e o plano trata a decodificação mínima, para o `WorldSession` levantar `MapEffectRequested(unitId, effectId)` e `NightChanged(bool)`, como parte do FR-18. Fica como pendência do owner (§9).
- **Estado (puro, testado).** `MapAtmosphere` guarda o conjunto de climas ativos (`Snow` 162, `Rain` 161, `Sakura` 163, `Leaves` 333, `Fog` 515, `Clouds` 233 e 516) e `Night`. `Request(int effectId)` devolve `Started`, `AlreadyActive` (pedido repetido não duplica), `OneShot` (fogos 297, 299 e 301) ou `Ignored`; climas diferentes se somam; `Reset()` (chamado em `LeaveMap`) apaga tudo. O clima dura até sair do mapa (FR-18).
- **Neve, chuva, folhas (FR-19 a FR-21).** `MapWeatherVolume` (`Uninarok.MapLife`) tem um `ParticleSystem` por clima (D31) num suporte que segue o foco da câmera, com forma de caixa sobre a área visível (`AreaFor(Camera)` calcula a caixa a partir do frustum no chão), de modo que a área visível fica coberta enquanto o personagem anda. Valores (textura de efeito do cliente, taxa, velocidade, vento, tamanho, cor, mistura) ficam em `MapWeatherSettings` (ScriptableObject), ajustáveis sem código. Os ids 161, 162, 163 e 333 identificam o pedido e não precisam existir na tabela da SPEC-0014 (§9).
- **Neblina (FR-22).** Neblina do `RenderSettings` (linear) com cor e distâncias de `MapWeatherSettings`; o `RoLit` e a água já recebem a neblina do URP, e o `RoSprite` ganha `MixFog` para as unidades se enevoarem junto. A interface (UI Toolkit, desenhada à parte) não é afetada. Reset restaura a neblina do mapa. A intensidade é incerta (spec §6) e é ajustada na comparação.
- **Noite (FR-23).** `MapNight` cria um `Volume` global com um `VolumeProfile` (`Assets/Data/Map/NightProfile.asset`: `Color Adjustments` com filtro de cor e exposição) e leva o peso de 0 a 1 em `NightFadeSeconds` ao receber `NightChanged(true)`, e de volta a 0 com `false`. Escurece o que a câmera do mundo desenha (terreno, modelos, sprites, efeitos, água) e não a interface. A câmera do jogo precisa de pós-processamento ligado; a T17.1 verifica e mede o custo.
- **Nuvens e fogos (FR-24).** As nuvens dos efeitos 233 e 516 são o componente `MapCloudField` (§4.12) com a configuração padrão de `MapWeatherSettings`; os fogos tocam pelo efeito do id (`SkillMoments.StartEffect(id, SkillPlace(Unit, personagem))`) e, se o id não estiver na tabela, dão um aviso uma vez.
- **Verificar antes (T17.1):** pacotes e estado de noite no Hercules; quais assets do cliente desenham cada clima (o `rustnarok` cita sprites de efeito em `weather.rs`, SPEC-0014 `rustnarok-paths.md`); pós-processamento na câmera.
- **Resultado T17.1 (2026-12-21):** conferido no Hercules local (`E:\Dev\Uninarok\Hercules-2026.09`, `PACKETVER` 20220406 em `src/common/mmo.h:67`), no `rustnarok` (`Tools/refs/rustnarok-client/src/fx/weather.rs`, `fx/sky.rs`), no roBrowserLegacy (GitHub, `src/Renderer/Effects/`) e no `data.grf`/`event.grf` (listados pela biblioteca GRF).
  - **Pacote do clima = `ZC_NOTIFY_EFFECT` 0x01F3 (10 bytes), não 0x019B nem 0x0ABE nem o `EFFECT3`.** `clif_specialeffect_single` (`src/map/clif.cpp:9503`) e `clif_specialeffect` (`:9483`) escrevem `WORD 0x01F3`, `DWORD aid` (offset 2), `DWORD effectId` (offset 6). Os `@comandos` (`atcommand.cpp` `ACMD(snow)` linha ~6501, `sakura`, `clouds`, `clouds2`, `fog`, `leaves`, `fireworks`, `clearweather`) só ligam/desligam `map->list[m].flag.*` e chamam `clif->weather(m)`, que reenvia a todos do mapa o `clif_weather_check` (`clif.cpp:1535`): neve 162, `clouds` 233, `clouds2` 516, `fog` 515, `fireworks` 297 + 299 + 301 (nessa ordem), `sakura` 163, `leaves` 333; `aid` é o do próprio personagem. **Confirmados os ids do plano.** O mesmo `clif_weather_check` roda ao entrar no mapa (`clif.cpp:9774`, `LoadEndAck`), por isso o clima do mapa chega pelo mesmo pacote depois do carregamento. Cada reenvio repete os ids ainda ligados (o `@fog` com neve ligada reenvia 162 e 515): o `MapAtmosphere.Request` precisa mesmo ser idempotente. **Não há pacote de "desligar":** `@snow` de novo só para de enviar o 162, e o cliente original só limpa na troca de mapa; o `@clearweather` também não manda nada além dos ids que sobraram. O efeito 161 (chuva) **não** sai de nenhum `@comando` nem de `clif_weather_check`: só chega por `@effect 161` ou `specialeffect 161` de script (mesmo pacote 0x01F3). `0x019B` (`ZC_NOTIFY_EFFECT`) é o efeito de level up/job e não leva clima. `ZC_NOTIFY_EFFECT3` para 20220406 é 0x0B69 (18 bytes: `aid`, `effectId`, `num` de 64 bits; `packets_struct.h:4485`), não 0x0284 e não 0x0ABE.
  - **Noite não é pacote próprio: é o ícone de estado `SI_SKE` (160, `db/constants.conf:4385`) no `ZC_MSG_STATE_CHANGE2` 0x0983 (29 bytes para 20220406; `packets_struct.h:63,927`).** `ACMD(night)`/`ACMD(day)` (`atcommand.cpp:3246,3261`) chamam `pc->map_night_timer`/`map_day_timer`, que mudam `map->night_flag` e, por jogador, `pc_daynight_timer_sub` (`pc.cpp:11114`) manda `clif->status_change(&sd->bl, SI_SKE, ..., flag = night_flag)`, ou seja, `index` 160, `state` 1 (noite) ou 0 (dia), `Total`/`Left` 0 e `val1..3` 0. **Só vale em mapa com a flag `nightenabled`** (`pc.cpp:11114`, `clif.cpp:11460`); ao entrar num mapa já de noite o `LoadEndAck` manda o 0x0983 com estado 1 (`clif.cpp:11460-11466`). Como o envio é `AREA`, o jogador recebe também o 160 de outros jogadores: filtrar por `UnitId == AccountId` (como o `OnStatusChange` já faz com o `PostDelayIcon`). Ao sair de um mapa com noite o Hercules não envia o estado 0: o `MapNight` precisa zerar a noite no `LeaveMap`/troca de mapa e esperar o estado do novo mapa.
  - **O que o projeto já decodifica (SPEC-0010 `WorldSession`):** `STATUS_CHANGE` 0x0983 (`PacketIds.cs:206`, decodificador em `Networking/Runtime/Packets/In/Map/STATUS_CHANGE.cs`, `Index`/`UnitId`/`State`) e `STATUS_CHANGE_END` 0x0196 já existem e têm handler em `WorldSession.cs:792-806`; a noite só precisa de um ramo novo em `OnStatusChange` para `Index == 160` (**sem decodificador novo**, divergência do D34, que previa decodificar a noite). **0x01F3 não tem ID em `PacketIds.cs`, nem struct, nem handler, nem linha no `CATALOG.md`/`INDEX.md` da SPEC-0001**; só o tamanho (10) está em `hercules-packetlen-20220406.json`. O `NOTIFY_EFFECT` novo precisa ser criado (struct, ID, doc do catálogo no mesmo commit, teste de decodificação) e o `MapEffectRequested(unitId, effectId)` sai dele. 0x043F (`ZC_MSG_STATE_CHANGE2` antigo) não é usado em 20220406 (o `status_changeType` é 0x0983).
  - **Assets (todos existem no `data.grf`):** *neve (162):* `data\sprite\이팩트\ef_snow.spr/.act`; *sakura (163):* `data\sprite\이팩트\sakura01.spr/.act`; *folhas (333):* `data\sprite\이팩트\단풍.spr/.act`; *nuvens e neblina (233, 515, 516)* são o sistema de céu (`Sky`): `data\texture\effect\cloud1.tga`, `cloud2.tga`, `cloud4.tga` (nuvens), `fog1.tga`, `fog2.tga`, `fog3.tga` (neblina) e, para os campos de nuvens do `mapskydata`, `cloud1` a `cloud4.tga`; *fogos (297/299/301):* `data\texture\effect\pok1.tga` (faísca) e `data\wav\effect\폭죽.wav`; `data\etcinfo.txt` e `data\luafiles514\lua files\mapskydata\mapskydata.lub` também existem. **Chuva (161): não há asset no GRF** (só `item_rain.spr`, que é efeito de item); o `rain_gnd.tga` do cliente antigo foi removido (a chuva saiu do cliente por volta de 2004) e o `rustnarok` não implementa 161; o roBrowser gera tudo por código (gradiente 1x16, respingo 16x16, poça 64x64).
  - **Parâmetros de referência.** *rustnarok (tick de 16 ms, fiel ao cliente):* neve 2 flocos por tick, vida 320 ticks (alfa 0 a 254 em 10 ticks, fixo até 256, cai a 0 em 320), escala (25 a 39)/50, cai 0,5 por tick, disco de raio 1 a 300 em torno do jogador, 200 acima do chão (`snow_world_y`); sakura 1 pétala a cada 2 ticks nos 300 primeiros (150 pétalas), 10 quadros por ação e 3 ações, escala 0,22 a 0,27, queda 0,2 ou 0,3, balanço (0,24; 0,30), alfa 200/255, troca de quadro a cada 4 ticks; folhas 1 a cada 2 ticks nos 200 primeiros (100), 20 quadros, ação 0, escala 0,35 a 0,40, queda 0,06 a 0,15, balanço (0,12; 0,15); pétala que passa do pé do jogador volta a 200 acima, dentro de um quadrado de 300 em volta (`ABOVE` 200, `beside` ±150); todos de frente para a câmera. *roBrowser:* neve 2 flocos por tick de 25 ms (cerca de 640 vivos), vida 8 s, raio 60 células, escala 0,5 a 0,8, queda 4 células/s, alfa com fade, mistura alfa normal e sem teste de profundidade; sakura 1 folha a cada 150 ms, vida 15 s, raio 70 células, escala 0,5 a 0,8, alfa máximo 0,5 (folha 1,0); chuva 10 gotas por tick, máximo 1100, três camadas (0,55/0,30/0,15) com vento; nuvens/neblina: textura e quantidade vêm do `SkySim` (rustnarok `sky.rs`: tipo 2 = id 233, 160 nuvens; tipo 3 = id 515 neblina, 320 puffs de `fog*.tga`; tipo 4 = id 516, 320 nuvens); fogos 1 a 3 lançamentos, 5 cores (azul, vermelho, verde, amarelo, rosa), parte de 297. Os valores do rustnarok vêm de engenharia reversa do cliente e valem como padrão do `MapWeatherSettings`; a comparação final é com o cliente (spec §6).
  - **Pós-processamento (por leitura, sem medir):** `PC_Renderer` (`m_RenderingMode: 2`, Forward+) e `Mobile_Renderer` (`m_RenderingMode: 0`, Forward) já apontam o mesmo `postProcessData`; os dois `RPAsset` têm `m_SupportsHDR: 1`, `m_VolumeFrameworkUpdateMode: 0` e `m_VolumeProfile` = `SampleSceneProfile.asset` (Bloom, Vignette, Tonemapping, SSAO e MotionBlur desligado). **A câmera do jogo é criada por `RoCameraRig.Create` com `AddComponent<Camera>()` (`CameraRig/RoCameraRig.cs:22`), e o `UniversalAdditionalCameraData` criado em tempo de execução nasce com `renderPostProcessing` falso: o `Volume` da noite não faz nada até a T17.x ligar `GetUniversalAdditionalCameraData().renderPostProcessing = true` e, no `Volume`, usar a máscara de camada certa.** Efeitos: ligar o pós-processamento obriga o URP a renderizar a câmera numa textura intermediária e a fazer o passe final de composição (no PC, que já pede textura de opaco e de profundidade, o custo extra é pequeno; no mobile, `m_IntermediateTextureMode: 0` passa a ter textura intermediária e HDR 16 bits, o que custa em banda). Atenção: o `m_VolumeProfile` do `RPAsset` é global e passa a valer na câmera quando o pós-processamento liga (Bloom, Vignette, SSAO do `SampleSceneProfile`): conferir se ele fica neutro ou trocar por um perfil vazio, senão o jogo muda de aparência mesmo de dia. A interface UI Toolkit é um painel `ScreenSpaceOverlay` desenhado depois do pós-processamento, então não escurece (D32 confirmado), mas o `RenderTexture` das miniaturas de personagem (`CharacterPortraits`, `EquipmentPortrait`, `SkillWindowPortrait`) usa câmeras próprias sem pós-processamento e não escurece.
  - **Precisa do dono / divergências com o plano:** (1) D34 falava em decodificar o estado de noite: ele é o 0x0983 já decodificado (ícone 160), só o 0x01F3 é novo; (2) chuva (161) não tem textura no GRF: decidir se a chuva fica em FR-20 como `ParticleSystem` com textura gerada (como o roBrowser) ou sai do escopo (o cliente atual não a desenha); (3) o servidor só envia a noite em mapa com `nightenabled`; (4) o clima não tem pacote para desligar: o único fim é a troca de mapa, o que casa com o FR-18; (5) o `m_VolumeProfile` global precisa ser conferido ao ligar o pós-processamento.

## 5. Threading e ciclo de vida

Satisfaz FR-12.

- Thread principal, síncrono, dentro do lote do PLAN-0002 §4.10. A cena é construída em memória por job e fechada ao fim do job (`finally`); `EditorUtility.UnloadUnusedAssetsImmediate` roda a cada 200 jobs. Um mapa de 1400 instâncias são alguns MB de objetos de cena; nenhum estado sobrevive a um job.
- Até a revisão de 2026-12-20 nada deste plano rodava em runtime: o player tinha só a cena, os prefabs, o terreno, os dados do mapa e os marcadores. Da revisão em diante, rodam na thread principal (API do Unity): `MapBackdrop`, `MapEmitters`, `MapSky`, `MapWeatherVolume` e `MapNight` (criados ao carregar o mapa e destruídos em `LeaveMap`), `MapPortals` e `UnitWaterTint` (no `Sync` do presenter) e `MapLampSwitch` (só dev). A leitura de `.lub` (GRF e `RoLuaReader`) é só do importador; o runtime lê dados serializados. Sem alocação por quadro: `MaterialPropertyBlock` reutilizado, listas em cache, `ParticleSystem` criados uma vez por mapa; a decodificação dos pacotes de clima e de noite roda onde o `WorldSession` já decodifica (SPEC-0010).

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
| `RoWaterRulesTests` | 14, 31 | por versão do RSW: < 1.3 sem água, 1.3 a 1.7 com os padrões, ≥ 1.8 com os valores do arquivo (arquivos sintéticos de `RswTestFiles`); RSW ≥ 2.6 com zonas no GND usa as zonas e ignora o nível 0 do RSW; RSW ≥ 2.6 sem GND ou sem zonas reporta `WaterSourceMissing` uma vez e converte sem água; RSW < 2.6 com zonas no GND usa o RSW; `waterAnimPeriod` chega ao `MapSettings` |
| `RoWaterAnimationTests` | 31 | quadro 0 a 31 e volta (período 3: 96 quadros por ciclo); fase e deslocamento para uma tabela de tempos, velocidades, pitches e posições; altura 0 não desloca |
| `RoWaterTextureTests` (`NeedsData`) | 32 | cada um dos tipos 0 a 9 gera um `Texture2DArray` de 32 quadros; um quadro ausente gera `WaterTextureMissing` uma vez e o mapa converte sem água; a segunda conversão é `Skipped` |
| `RoWaterShaderTests` | 31 | `Uninarok/RoWater` compila sem mensagens; um quad com altura de onda 0 mostra o quadro do tempo dado; os tipos 4 e 6 saem opacos e os outros com opacidade 0,6; a malha não recebe luz do sol |
| `RoMapSceneTests` (ampliado) | 14 | mapa com cubo sob o nível tem `Water` entre `Effects` e `Sun`, instância do prefab, sem flags estáticas; mapa sem cubo sob o nível não tem `Water` |
| `RoRswReaderTests` (`NeedsData`) | 1, 3 | os três mapas de referência são lidos pelo GRF com as contagens de `reference-models.md` §4 (1303, 552 e 570 referências de modelo, 62, 90 e 23 modelos distintos); uma cópia truncada retorna false com um motivo e nunca lança exceção |
| `RoMapGroundContactTests` (`NeedsData`) | 4 | os 20 ou mais modelos de amostra de `ground-contact.json` ficam à distância vertical registrada do terreno dentro da tolerância registrada |
| `RoMapReferenceTests` (`NeedsData`) | 1 a 12 | cada mapa de referência converte sem falha; o número de instâncias por grupo é igual às contagens do arquivo; todo modelo distinto convertido; um segundo lote pula tudo |

Testes da revisão de 2026-12-20 (`[Ignore("pending Tn")]` até a tarefa de implementação, como na fase 11; **test-first**: os puros e os de shader; os de PlayMode e de dados vêm com a implementação):

| Classe de teste | FR | Verificações |
|---|---|---|
| `RoGndWaterReaderTests` (`NeedsData`) | 33 | 1@iwp e bl_grass têm um plano; icecastle e jor_back3 têm a grade do levantamento (divisão e número de zonas); valores de cada zona iguais aos do GRF; GND 1.7 não tem bloco |
| `RoWaterZonesTests` | 33 | `IndexOf` nas bordas e nos cantos, mapa não quadrado, divisão não exata (200 por 7); todo cubo em um só plano; `MapSettings.TryGetWater` devolve o plano certo e o sintetizado no RSW |
| `RoWaterMeshTests` (ampliado) | 33, 14 | dois planos de níveis 20 e 7: cada cubo em um só plano, sem quad duplicado, sem quad ou parede na divisa, quad na altura do próprio plano; grupos por chave de material; plano único igual ao `Build` anterior |
| `RoWaterTextureTests` (ampliado, `NeedsData`) | 32, 33 | os tipos 10 e 11 geram `Texture2DArray` de 32 quadros; tipo 12 é recusado |
| `RoMapSceneTests` (ampliado) | 33 | mapa de grade tem `Water` com um filho por grupo e nenhum `Water` num RSW 2.6 sem zonas; mapa de plano único com um filho |
| `MapBackdropTests` | 34 | `Apply` põe cor sólida preta, ou a `BG_Color`; `Reset` devolve o estado anterior da câmera; cena do mapa sem skybox |
| `RoSpriteWaterShaderTests` | 15 | compila sem mensagens; fragmento acima de `_WaterLevel` fica igual; abaixo, tingido pela cor e pela força; sem corte (alfa igual); `_WaterLevel` padrão não muda nada; a fila da água é menor que a do sprite |
| `UnitWaterTintTests` | 15 | mudar de célula entre planos muda o nível; célula sem plano volta ao padrão; sem alocação |
| `RoLuaReaderTests` (ampliado, se a T15.1 exigir) | 17, 29, 30 | atribuição `Nome["chave"] = {...}` no topo e os trechos que os `.lub` reais usam |
| `RoEffectToolTableTests`, `RoSkyTableTests` | 29, 30, 34 | texto Lua de amostra (os campos `emitterInfo` e `MapSkyData` do spec §6) vira os dados esperados; entrada ausente; campo faltando usa o padrão e avisa; `BG_Color` |
| `RoEffectToolTableDataTests`, `RoSkyTableDataTests` (`NeedsData`) | 29, 30 | prontera tem 3 emissores com `effect\smoke1.bmp`; `mapskydata` tem 80 entradas, 16 com estrelas, 16 com neblina de fundo, 26 camadas de nuvens; 189 `effecttool` legíveis |
| `RoMapLifeSurveyTests` (`NeedsData`) | 25 a 30, 33 | o relatório lista lâmpadas, emissores, céu e zonas por mapa e dá o mesmo texto em duas execuções |
| `RoLitLampShaderTests` | 25, 27 | lâmpada soma depois do limite do sol (chão ao sol continua a mudar de cor); a sombra do sol não reduz a lâmpada; alcance e posição; modelo e terreno recebem; desligada, o resultado é o de antes |
| `RoSpriteLampShaderTests` | 26 | tom muda dentro do alcance e volta fora; nunca mais claro que a textura; contínuo ao andar (sem degrau entre duas posições vizinhas) |
| `MapLampsTests` | 25, 28 | o builder cria um `Light` por lâmpada, com cor e alcance do marcador, sombras desligadas, tempo real; `MapLampSwitch` liga e desliga todos; `/lamps` registrado só em dev |
| `MapLampsPlayTests` (PlayMode, `NeedsData`) | 28 | no mapa com mais lâmpadas, nenhuma some ao mover a câmera; GPU ligado menos desligado ≤ 1 ms; `GC.Alloc` por quadro 0 |
| `MapEmitterTests` | 17, 29 | o `ParticleSystem` criado reflete taxa, vida, tamanho, cor, máximo, gravidade e mistura do `MapEmitter`; `RoEmitterDedupe`: descarta o do `effecttool` junto de um do RSW com a mesma textura e mantém os demais; preset ausente dá um aviso por id |
| `MapEmitterPlayTests` (PlayMode) | 17, 29 | parado em prontera com os emissores: 0 B por quadro; a fumaça repete |
| `MapPortalsTests` | 16 | job 45 começa o efeito 321 em laço na célula; job 139 nada; entidade que some ou troca de mapa termina o grupo; um por entidade |
| `MapAtmosphereTests` | 18 a 24 | pedido repetido não duplica; climas diferentes se somam; `Reset` apaga; fogos são `OneShot`; id desconhecido é `Ignored`; noite liga e desliga |
| `MapWeatherVolumeTests` | 19 a 22 | a caixa de `AreaFor(Camera)` cobre o frustum no chão e acompanha o foco; taxa proporcional à área; neblina liga e restaura; a interface não é afetada (o `Volume` só age sobre a câmera do mundo) |
| `MapSkyTests` | 30 | camada de nuvens cria um sistema com a quantidade e a vida esperadas; mapa sem entrada não cria nada; estrelas só com `Stars` |

**Verificações manuais** (registradas no PR com capturas de tela):

- FR-3: capturas de tela de câmera fixa (topo, frente e uma oblíqua) de prt_fild08, prontera e izlude contra o visualizador de referência, incluindo os quatro modelos reportados antes como mal posicionados, as duas torres do relógio animadas e o grupo de controle de `reference-models.md`.
- FR-4: as 20 ou mais amostras de contato com o terreno, com os números.
- FR-6: static batching no prt_fild08 e a luz e as sombras em tempo real, sem mudar nada à mão (sem bake, D19).
- FR-8: iluminação de cada mapa de referência ao lado da do cliente de referência.
- FR-11: adicionar um objeto personalizado na cena aditiva, reconverter, abrir com `Tools/Ragnarok/Open Map`.
- FR-13: selecionar o objeto do mapa e ver o retângulo, a origem e os eixos.
- FR-14, FR-31: prt_fild08 (tipo 1, onda lenta), prontera (fontes e canais) e izlude (mar) lado a lado com o cliente original: margem, ritmo da troca de textura, amplitude e ritmo das ondas, opacidade; iz_int sem água. Zero alocação por quadro parado no mapa com água (Profiler).
- Revisão de 2026-12-20, sempre com a imagem do cliente original ao lado (memória do owner: mostrar a comparação): FR-33 em 1@iwp ou bl_grass (plano único) e em icecastle e jor_back3 (grade; margem e ritmo de cada plano, sem fresta nem sobreposição); FR-34 no mapa inicial (preto entre as casas); FR-15 numa parte rasa de izlude; FR-25 a FR-27 em izlude e iz_int, lâmpadas ligadas e desligadas; FR-16 em prontera (warp sul); FR-17 e FR-29 em prontera (fumaça das chaminés, cada efeito uma vez); FR-18 a FR-24 num Hercules local com `@snow`, `@fog`, `@sakura`, `@leaves`, `@clouds` e `@night`/`@day` (clima repetido, soma, warp para mapa sem clima, interface nítida); FR-30 num mapa com entrada em `mapskydata`. Medições: FR-28 (GPU e `GC.Alloc`) e zero alocação parado com emissores, portais e clima.

## 7. Migração e compatibilidade

- `RswImporter.cs` (um `ScriptedImporter` em `.rsw` que busca prefabs de modelo) é excluído pela última tarefa deste plano; uma vez que a pasta de origem esteja oculta do Unity (PLAN-0002 §7), ele fica inerte. Sua lógica não é aproveitada: a transformação global apenas na raiz, o uso das posições derivadas do GRF e a ordem de rotação fixa são substituídos pelo §4.3.
- Cenas feitas pelo importer antigo (se commitadas) são substituídas pelas cenas regeneradas; a lista dessas cenas e de seus usuários é registrada pela T0.1.
- T8.5 (2026-11-18): `RswImporter.cs` é excluído; não tinha usuários e não fez nenhuma cena commitada (T0.1), e `UtilExtensions.cs` já tinha sumido (TASKS-0004 T8.4). Os únicos importers antigos restantes, compilados fora, são `RsmImpoter.cs` e `RsmImpoter.bkp.cs` (listados no BACKLOG).
- O FR-3 do PLAN-0003 (recentralização do modelo / contato com o terreno) é encerrado pela tarefa de contato com o terreno daqui.
- As regras de `.gitattributes` do PLAN-0002 §7 não cobrem as cenas geradas `*.unity` em `Assets/Scenes/Maps/`; as cenas permanecem em texto e não vão para LFS a menos que a T7.2 mostre um problema de tamanho (uma cena com 1400 instâncias de prefab tem algumas centenas de KB).
- Contrato com o PLAN-0007: nenhum (sprites não são objetos de mapa aqui). Uma spec posterior posiciona NPCs e monstros em células do mapa usando `MapData`.
- **Revisão de 2026-12-20.** Reconverter regenera cenas e assets de água (nomes de saída da água mudam, D27); a cena aditiva não é tocada. `RoMapDataConverter` e `RoMapConverter` sobem `RulesVersion`. O issue `WaterSourceUnsupported` é removido de `RoIssueCode` e `WaterSourceMissing` entra no lugar; nenhum teste commitado deve depender do antigo. `RoRswLighting`, `RoLit` e `RoSprite` mudam de contrato só pelo que o §4.13 e o §4.14 descrevem; os materiais existentes continuam válidos.
- **Código de outras specs que a revisão altera:** `SkillPlace` ganha o tipo `Point` (SPEC-0015, D36); `WorldSession` ganha dois eventos e o decodificador dos pacotes de clima e de noite (SPEC-0010, D34); `RoSprite.shader` (SPEC-0007, SPEC-0009); o asset do renderer URP passa a Forward+ (D29). Cada uma é uma tarefa pequena, testada e listada nos commits.
- **Documentação (mesmo commit do código).** `docs/devtools-commands.md`: `/lamps` (seção de mapa, SPEC-0006). `docs/editor-tools.md`: `Tools/Ragnarok/Reports/Map Life Survey…`. A aceitação de SPEC-0012 FR-7 ("unidades de job 45 continuam sem desenhar nada") passa a valer só para o sprite: o portal do FR-16 desenha o efeito, não o sprite.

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
| D22 | (owner aprovou 2026-12-18; a parte do GND foi substituída pela D26 em 2026-12-20) Regras por versão: RSW < 1.3 sem água; 1.3 a 1.7 só o nível, com os padrões; RSW a partir da 2.6 ou GND com zonas: sem água por enquanto (agora: D26). Os mapas abaixo da 1.9 não existem nos GRFs; os testes dessas versões usam arquivos sintéticos | Aplicar nível 0 a RSW antigos (água fantasma onde o terreno passa de 0) |
| D23 | (owner aprovou 2026-12-18) A água é um Shader Graph URP Unlit com `Texture2DArray` e deslocamento de vértice, animado só por `_Time`; um material por mapa | Script que troca textura e fase por quadro (alocação e custo por mapa, contra FR-31); shader escrito à mão (o Shader Graph já cobre vértice, array, opacidade e neblina; regra de ecossistema do CLAUDE.md, conferir na T11.1 que o URP do projeto não traz água pronta que sirva); uma textura por quadro com material por quadro |
| D24 | (owner aprovou 2026-12-18) Um prefab de água por mapa (malha e material do mapa), instanciado como `Water` sob a raiz, sem grupo | Um prefab único com malha trocada por instância (override por instância, contra D3); a água dentro do prefab do terreno (o terreno é independente do RSW, PLAN-0004) |
| D25 | Decisão do owner (2026-12-18): nível de água 0 no RSW (< 2.6) é água de verdade; a regra de cubo do §4.10 vale sem exceção. Conferido no cliente original em dez mapas de campo, interior e castelo (bra_fild01, gon_fild01, cmd_fild03, dic_in01, payg_cas01, yuno_in03, pvp_2vs2, alde_dun04, arug_cas02, lhz_dun04) | Tratar nível 0 como "sem água" (esconderia a água de 22 mapas) |

Revisão de 2026-12-20 (spec aprovada pelo owner nesse dia; FR-15 a FR-30, FR-33, FR-34). Cada decisão abaixo é nova e vai ao owner na aprovação do plano; as que dependem de uma tarefa de verificação dizem qual.

| # | Decisão | Alternativas rejeitadas |
|---|---|---|
| D26 | Água do GND por plano: com RSW ≥ 2.6 as zonas do GND são os planos e o nível do RSW é ignorado; o cubo pertence ao plano da célula da grade onde cai (divisão inteira, constantes ajustadas em icecastle), sem parede nem quad na divisa (decisão do owner); `WaterSourceMissing` no lugar de `WaterSourceUnsupported` | Parede ou quad de transição entre planos de níveis diferentes (o owner decidiu que não há); um plano só com o primeiro nível (errado em icecastle); manter a água do GND fora (FR-33 é Must) |
| D27 | Um filho `Water_<n>` por grupo de material (tipo, altura, velocidade, pitch, período) sob a raiz do prefab de água; planos com o mesmo grupo dividem uma malha, cada quad na altura do seu plano. Os nomes das saídas de água mudam e `RulesVersion` sobe | Um prefab por plano (até 90 renderers e materiais por mapa); manter a raiz com o renderer e filhos só nos mapas de grade (dois formatos para testar) |
| D28 | Unidade na água: o próprio `RoSprite` tinge os pixels abaixo do nível do plano (`_WaterLevel` por unidade, constante, sem a onda), e a água é desenhada antes dos sprites (fila 2900) | Deixar o sprite atrás da água translúcida (a água cobre o sprite inteiro, tingindo também a parte de cima); recorte por plano ou stencil (o spec proíbe corte); desenhar o sprite duas vezes (custo e ordem); seguir a onda (0,3 unidade de diferença, sem ganho visível) |
| D29 | Lâmpadas como `Light` pontuais do URP em Forward+ (culling e aglomeração da engine), somadas em separado no `RoLit` e no `RoSprite`, fora do limite do FR-8; `/lamps` desliga os `Light`. Forward+ é mudança de asset do projeto, medida na T14.1 | Arranjo global de lâmpadas com seleção por CPU e laço no shader (reescreve o culling da engine e tem teto; fica como plano B, registrado como desvio se a T14.1 falhar); mapa de luz 2D gerado na carga (perde a altura e parece lightmap, o que a regra do owner evita); subir o limite por objeto do URP (o spec §6 diz que um limite pequeno não atende ao FR-28) |
| D30 | Lua só pela cadeia existente `RoLubReader` (GRF) → `RoLuaReader` (puro) → intérpretes novos de tabela; se o `RoLuaReader` recusar um trecho dos `.lub`, ele é estendido, sem parser novo | Um parser de tabelas novo (duplica o de PLAN-0008); ler os bytes do `.lub` à mão (proibido: arquivos RO só via GRF) |
| D31 | Partículas do mapa (emissores do `effecttool`, clima, nuvens e estrelas) são `ParticleSystem` do Unity criados uma vez por mapa. Avaliados: VFX Graph (a SPEC-0012 o recusou por usar compute shader, risco em mobile; o projeto tem o asset URP Mobile); o player de efeitos da SPEC-0012 (quads com keyframes, sem modelo de emissão, custo por partícula); sistema próprio com instancing (reescreve o que o Shuriken já faz, com pool e culling) | Os três acima |
| D32 | Noite por `Volume` global do URP (`Color Adjustments`): escurece só o que a câmera do mundo desenha, sem tocar a interface, e cobre sprites, efeitos e água sem mexer em shader; neblina pelo `RenderSettings` com `MixFog` no `RoSprite` | Reduzir luzes e ambiente (sprites e efeitos não são lit e não escurecem); quad preto translúcido na frente da câmera (não é iluminação e some no ângulo); um multiplicador global em cada shader (4 shaders a manter) |
| D33 | Fundo preto como cor de limpeza da câmera do jogo (`MapBackdrop`), definida ao carregar o mapa com `MapSettings.backgroundColor` (preto, ou `BG_Color`) | Um quad preto grande sob o mapa (aparece sobre o céu e custa fill rate); skybox preto (um asset a mais e o ambiente é plano) |
| D34 | Clima e noite: o plano inclui a decodificação mínima dos pacotes (eventos no `WorldSession`) porque o FR-18 diz "ao chegar o pedido" e nenhuma spec a faz; os ids 161, 162, 163, 333, 515 e outros identificam o pedido, e o visual do clima é do `MapWeatherSettings`, não da tabela de efeitos da SPEC-0014 | Esperar uma spec de pacotes de efeito do servidor (o FR-18 a FR-24 ficaria sem como acontecer); desenhar o clima como efeitos da tabela (os ids não estão nela e a área visível não é âncora de efeito) |
| D35 | O "PC de referência" do FR-28 é o PC do owner (a SPEC-0012 FR-9 mede no PC do owner); o pior mapa em lâmpadas sai do relatório `Map Life Survey` | Escolher um mapa sem medir |
| D36 | Efeitos do RSW tocam por `SkillMoments.StartEffect` com um novo tipo `SkillPlace.Point(Vector3)`, para guardar a altura do marcador | Usar a célula (a fumaça sairia no chão); chamar `EffectSystem.Play` por parte e refazer atrasos, cópias e "uma vez" (duplica o `SkillMoments`) |
| D37 | `RoRswRules.TryGet` devolve `V1` para toda versão RSW 2.x (2.0 a 2.7), sem conferir o posicionamento por versão (decisão do dono, 2026-12-20). Versões 1.x e 3.x seguem recusadas com `UnsupportedRswVersion` | Linha só para 2.6/2.7 conferida em icecastle ou 1@iwp (mais lenta); uma linha por versão |
| D38 | `RoGndRules.TryGet` aceita GND 1.8 e 1.9 com as mesmas regras do 1.7: a geometria dos cubos é a mesma, só entra o bloco de água depois deles (decisão do dono, 2026-12-20). Versões fora de 1.7 a 1.9 seguem recusadas | Linha própria conferida por versão (mais lenta) |
| D39 | Texturas soltas do cliente (`star01.bmp`; `cloud1`, `cloud2` e `cloud4.tga`) chegam ao runtime como entradas **autoradas mínimas** do catálogo de efeitos da SPEC-0012 (Efeitos): uma por textura, com `TextureNames` = o caminho completo (`texture/effect/star01.bmp` etc.), seguida de `Rebuild Effect Index`, para o `catalog.TryResolve(caminho)` de `MapEmitters.CatalogTextures` (`MapCloudField`, `MapSky`) achar a textura. A SPEC-0012 já cobre (FR-4 e FR-5: entradas autoradas e `Data/Effects/Authored/`); `RoEffectFolderImport.Run` já aceita caminho completo: nenhuma mudança de spec nem de importador (decisão do dono, 2026-12-21). Neblina `fog*.tga` fica fora: é do `RenderSettings` | Importador próprio de textura solta; mudar a SPEC-0012; manter o disco macio |
| D40 | O efeito 44 (`EF_SMOKE`, fumaça das chaminés: 151 de 180 marcadores em prontera, 10 de 35 em izlude) é criado como efeito **autorado/procedural** da SPEC-0012 (`Data/Effects/Authored/.../*.proc.asset`) e entra na `EffectTable` da SPEC-0014 (Dados de skills), usada pelo `SkillMoments`. Comportamento do cliente (rustnarok `prims/map_looks.rs`, ciclo de 0,80 s medido no vídeo do cliente original): partículas do sprite `이팩트\굴뚝연기` (64 px, escala 1,5, alpha misturado, branco), nascidas juntas a cada 50 ticks, 9 unidades RO acima do marcador, sobem 0,29 a 0,5 e correm até 0,13 unidade por tick, giram 0,75° por tick, opacas até o tick 34 e perdem 15 de alpha por tick até o 49; o cliente sorteia 1 a 4 baforadas por ciclo, aqui 2 fixas (a família não sorteia a contagem). `A` a `D` do marcador não são lidos (o cliente não os usa no `EF_SMOKE`). O 974 segue sem efeito, como no cliente (decisão do dono, 2026-12-21) | Esperar a SPEC-0012 ter um tipo novo; tratar o 44 como emissor do `effecttool` |
| D41 | `Delay` do marcador RSW é o intervalo de relançamento em ticks de 60 Hz (`EmitSpeed`), convertido em segundos reais (`Delay / 60`); a repetição usa o relógio do jogo, não a contagem de quadros, e não depende dos FPS. Substitui `max(Delay, duração)`: relança a cada `Delay / 60` s e, se o efeito ainda toca, o intervalo mínimo é a duração do efeito (não empilha) (decisão do dono, 2026-12-21) | `max(Delay, duração)` com `Delay` lido como duração; contar quadros |
| D42 | A escala de `size` e `speed` dos emissores do `effecttool` mantém `RoUnits.Scale`; o ajuste fica na comparação visual do dono (lista de aceitação) (decisão do dono, 2026-12-21) | Fator próprio antes da comparação |
| D43 | Os efeitos dos marcadores do RSW só relançam dentro de um raio do foco da câmera (`MapEmitters.EffectCells`, **26 células** = 130 unidades de mundo, como o cliente original (rustnarok `map_effects.rs`: o relógio de cada marcador segue contando fora do raio e, ao voltar, dispara na hora, por isso chaminés vistas depois de uma caminhada saem de fase); o roBrowser usa 130 células. Todos os marcadores nascem com o relógio zerado, sem sorteio de atraso: no cliente original, ao relogar, as chaminés estão em fase (observado pelo dono). Constante ajustável); fora dele o marcador não lança nem gasta carrier do `SkillEffectPlayer` (152 marcadores de prontera a cada 2400 ms esgotavam os 256). O efeito em laço já lançado que ficou fora termina sozinho pela duração (decisão do dono, 2026-12-21) | Lançar todos e subir o limite de carriers; atrasar o relançamento dos de fora |

Itens para o owner: D22 a D25 aprovadas em 2026-12-18; aprovar D4 (sem flags de sombra por modelo) e D8, e os novos componentes marcadores de runtime. **Revisão de 2026-12-20:** aprovar D26 a D36, em especial D29 (Forward+), D32 (pós-processamento na câmera), D34 (decodificação dos pacotes dentro desta spec) e D36 (mudança em `SkillPlace`); as respostas vão para §8, sem tabela à parte.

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
| (2026-12-20) Cubo → plano da água do GND (origem das linhas, arredondamento da célula) difere do cliente | Constantes nomeadas de `RoWaterZones`, ajustadas na comparação em icecastle (T12.5) e conferidas em jor_back3 |
| (2026-12-20) Os membros GRF das zonas do GND não batem com o esperado | A T12.1 os mapeia e registra antes de qualquer código; nenhum parsing próprio |
| (2026-12-20) Forward+ regride unidades, efeitos ou água, ou o `RoLit` não separa lâmpadas do sol | T14.1 mede antes; plano B (arranjo global + seleção por CPU) registrado como desvio na D29 |
| (2026-12-20) Mapa não convertido com muitas lâmpadas passa o limite de luzes visíveis do Forward+ | `Map Life Survey` dá o pior caso; se passar, as mais fracas e distantes caem e o owner decide (FR-28 pede todas) |
| (2026-12-20) A função do tom da unidade (FR-26) e a curva de queda (FR-25) não coincidem com o original | Constantes em `RoLampRules` ajustadas na comparação (T14.5); o spec já assume "parecido, não idêntico" |
| (2026-12-20) O `RoLuaReader` recusa algum `.lub` decompilado | T15.1 testa os 189 e os 80; extensão do leitor com teste, sem parser novo |
| (2026-12-20) 10 mapas têm `effecttool` no cliente mas não na pasta de dados do owner (189 contra 179) | Mapa sem arquivo não tem emissor e não avisa; o owner extrai os que faltam antes da comparação de FR-29 |
| (2026-12-20) A regra de "sem duplicar" do FR-29 (mesma textura a menos de 1 célula) é só uma hipótese | T16.1 olha o RSW e o `effecttool` de prontera; sem uma ligação clara entre os dois, o owner decide a regra |
| (2026-12-20) Ids de preset dos efeitos do RSW (152 em prontera) ausentes da tabela da SPEC-0014 | Um aviso por id; a lista vai ao owner (autorar o efeito é trabalho da SPEC-0014, não desta) |
| (2026-12-20) Os pacotes de clima e de noite do Hercules e os assets que desenham cada clima não estão confirmados | T17.1 antes de qualquer código; sem confirmação, o FR-18 a FR-24 param e vão ao owner (D34) |
| (2026-12-20) Pós-processamento ligado na câmera do jogo custa em mobile | T17.1 mede com o `Volume` em peso 0 e em 1; o `Volume` só é criado quando há noite |
| (2026-12-20) Texturas de nuvem e estrela, e a semântica de `BG_Fog`, não estão nos dados conhecidos | T18.1 as acha no cliente; sem elas, disco macio gerado e `BG_Fog` fica fora, com pedido ao owner |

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
| FR-15 | 4.13, 6, D28 | `RoSpriteWaterShaderTests`, `UnitWaterTintTests`; comparação do owner em izlude (fase 13) |
| FR-16 | 4.17, 6 | `MapPortalsTests`; comparação do owner em prontera (fase 16) |
| FR-17 | 4.15, 4.16, 6, D30, D31, D36, D43 | `RoEffectToolTableTests` (preset e parâmetros), `MapEmitterTests`, `MapEmitterPlayTests`; comparação em prontera (fase 16) |
| FR-18 | 4.18, 6, D34 | `MapAtmosphereTests`, decodificação dos pacotes; Hercules local (fase 17) |
| FR-19 | 4.18, 6, D31 | `MapWeatherVolumeTests`, `MapAtmosphereTests`; `@snow` (fase 17) |
| FR-20 | 4.18, 6, D31 | `MapWeatherVolumeTests`, `MapAtmosphereTests`; efeito 161 (fase 17) |
| FR-21 | 4.18, 6, D31 | `MapWeatherVolumeTests`, `MapAtmosphereTests`; `@sakura` e `@leaves` (fase 17) |
| FR-22 | 4.18, 6, D32 | `MapWeatherVolumeTests` (neblina e interface nítida); `@fog` (fase 17) |
| FR-23 | 4.18, 6, D32 | `MapAtmosphereTests` (noite), teste do `Volume` que não toca a interface; `@night` e `@day` (fase 17) |
| FR-24 | 4.12, 4.18, 6, D31 | `MapAtmosphereTests` (nuvens e fogos), `MapSkyTests` (camada de nuvens padrão); `@clouds` (fase 17) |
| FR-25 | 4.14, 6, D29 | `RoLitLampShaderTests`, `MapLampsTests`; comparação em izlude e iz_int (fase 14) |
| FR-26 | 4.14, 6, D29 | `RoSpriteLampShaderTests`; comparação em iz_int (fase 14) |
| FR-27 | 4.14, 6, D29 | `RoLitLampShaderTests` (modelos); liga e desliga em iz_int (fase 14) |
| FR-28 | 4.14, 6, D29, D35 | `MapLampsTests` (`/lamps` só em dev), `MapLampsPlayTests` (GPU e `GC.Alloc`); `RoMapLifeSurveyTests` (pior mapa) |
| FR-29 | 4.15, 4.16, 6, D30, D31 | `RoEffectToolTableTests`, `RoEffectToolTableDataTests`, `MapEmitterTests` (`RoEmitterDedupe`); comparação em prontera (fase 16) |
| FR-30 | 4.12, 4.15, 6, D31 | `RoSkyTableTests`, `RoSkyTableDataTests`, `MapSkyTests`; comparação num mapa com entrada (fase 18) |
| FR-31 | 4.10, 6, D23 | `RoWaterAnimationTests`, `RoWaterShaderTests`; comparação do owner e Profiler T11.8 |
| FR-32 | 4.10, 4.11, 6 | `RoWaterTextureTests` (tipos 0 a 11); T11.8 |
| FR-33 | 4.5, 4.10, 4.11, 6, D26, D27 | `RoGndWaterReaderTests`, `RoWaterZonesTests`, `RoWaterMeshTests` (ampliado), `RoWaterRulesTests`, `RoMapSceneTests`; comparação em 1@iwp, icecastle e jor_back3 (fase 12) |
| FR-34 | 4.12, 4.15, 6, D33 | `MapBackdropTests`, `RoSkyTableTests` (`BG_Color`); mapa inicial (fases 12 e 18) |

### Fases da revisão de 2026-12-20

Cada fase é fechada com seus testes, a comparação do owner e a atualização do FR (coluna Status) no mesmo ciclo; o `tasks.md` as detalha em tarefas atômicas. Em cada fase a tarefa de verificação (T*.1) vem primeiro e os testes puros ou de shader vêm antes da implementação.

Nomes fechados na aprovação (2026-12-20): o componente de nuvens de runtime é `MapCloudField` (o struct de dados continua `MapCloudLayer`); a força do tom da unidade pela água é `RoWaterRules.UnitTintStrength` e a das lâmpadas é `RoLampRules.LampTintStrength`; `MapWeatherSettings` fica em `Assets/Data/Map/`; testes sem nome antes: `RoSkillPlacePointTests` (T15.2), `MapLifeBinderTests` (T17.10 e T18.4) e `RoMapLifeSurveyTests` ampliado com emissores e céu (T15.11).

| Fase | Conteúdo | FR | Seção | Depende de |
|---|---|---|---|---|
| 12 | Água do GND por plano e fundo preto | FR-33, FR-34 | 4.11, 4.12 | nada novo |
| 13 | Unidade na água | FR-15 | 4.13 | fase 12 só para o plano por célula |
| 14 | Lâmpadas | FR-25 a FR-28 | 4.14 | `Map Life Survey` (T12.1 ou T14.1) |
| 15 | Leitor Lua e emissores | FR-17, FR-29 (e dados de FR-30, FR-34) | 4.15, 4.16 | leitores existentes (PLAN-0008) |
| 16 | Portais e comparação dos emissores | FR-16, FR-17, FR-29 | 4.16, 4.17 | fase 15; efeito 321 (SPEC-0014) |
| 17 | Clima e noite; cria o componente `MapCloudField` (as nuvens do FR-24 e a base do FR-30) | FR-18 a FR-24 | 4.18, 4.12 | D34 aprovada |
| 18 | `mapskydata`: fundo, estrelas e nuvens (alimenta o `MapCloudField` com os dados do mapa) | FR-30 (e `BG_Color` do FR-34) | 4.12 | fases 15 e 17 |

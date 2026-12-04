# Modelos e mapas de referência para SPEC-0003 / SPEC-0004 / SPEC-0006

| | |
|---|---|
| **Status** | Draft |
| **Criado em** | 2026-11-16 |
| **Usado por** | SPEC-0003 FR-2, FR-3, FR-5, FR-9; SPEC-0004 FR-4, FR-6; SPEC-0006 FR-3, FR-4 |

Lista normativa dos modelos e mapas contra os quais as verificações de aceitação são executadas. Atualize-a no mesmo commit de qualquer mudança nas verificações.

**Como isto foi construído.** 148 arquivos `.rsm` da pasta de dados de origem do projeto foram varridos com um leitor rápido do layout RSM 1.4. Ele consumiu todos os arquivos até os mesmos 8 bytes finais, então as contagens são confiáveis o bastante para escolher amostras, mas o plano deve reverificá-las com o parser real antes que sejam tratadas como fatos. Os tamanhos dos mapas e as referências de modelos vêm dos arquivos GND e RSW dos três mapas de referência.

**O que os dados contêm.** Todos os 148 modelos são RSM versão 1.4. Todo modelo carrega um tipo de sombreamento (os três valores ocorrem: 0 nenhum, 1 flat, 2 smooth, que é o mais comum) e números de grupo de suavização por face. Nenhum modelo tem escala espelhada (negativa).

## 1. Modelos reportados como errados (devem passar primeiro)

Os quatro são um único nó com ângulo de rotação diferente de zero e posição diferente de zero. O resultado errado é visto quando o modelo é posicionado através do seu mapa.

| Modelo (caminho sob `model/`) | O que é | Problema reportado | Instâncias nos mapas de referência |
|---|---|---|---|
| 나무잡초꽃/버섯02 | cogumelo | posição e rotação erradas ao ser posicionado | prt_fild08 (3) |
| 나무잡초꽃/버섯01 | cogumelo | igual a 버섯02 | prt_fild08 (5) |
| 나무잡초꽃/넝쿨01 | trepadeira | a rotação pode estar errada | prt_fild08 (1), izlude (2) |
| 나무잡초꽃/덤불02 | arbusto | posição e rotação desalinhadas | prt_fild08 (32), izlude (13) |

## 2. Grupo de controle (mesmo arranjo, não reportado como errado)

Mesmo formato de dados da seção 1 (um único nó, ângulo de rotação e posição diferentes de zero). Compará-los com a seção 1 isola o que difere.

나무잡초꽃/덤불01, 나무잡초꽃/야자수01, 프론테라/성_기둥, 프론테라/휘장, 외부소품/이정표01.

## 3. Amostras de cobertura

| Arranjo | Amostras |
|---|---|
| Um único nó, posição definida, sem rotação | 나무잡초꽃/나무01, 나무잡초꽃/선인장01, 프론테라/성_다리 |
| Um único nó, sem posição, sem rotação | 나무잡초꽃/나무기둥01, 프론테라/프론테라성기둥 |
| Deslocamento (offset) do nó diferente de zero | 나무잡초꽃/나뭇잎01, 외부소품/벤치01, 외부소품/동굴입구, 프론테라/성_앞문, 프론테라/입구초소, 라헬/분수, 외부소품/게시판, 외부소품/프론아레나 |
| Nós pai e filho, sem animação | izlude/iz_bridge01 (9 nós), dewata/다약화로01 (2 nós), izlude/iz_fruitshop (2 nós) |
| Nós pai e filho, animados | 프론테라/시계탑 (5 nós, 108 keyframes, duração de animação muito longa), izlude/iz_smelter (16 nós, 246 keyframes), izlude/iz_enchant (4 nós, 101 keyframes, sombreamento nenhum), 아인브로크/비공정 (7 nós, 126 keyframes), 외부소품/퀴즈경기장 (6 nós, 29 keyframes), 라헬/분수 (23 nós, 1078 keyframes; não está em um mapa de referência, caso de estresse) |
| Dois nós com apenas alguns keyframes | 프론테라/교역소, 프론테라/도구점, 외부소품/게시판, 외부소품/프론아레나 (5 keyframes cada) |
| Tipo de sombreamento nenhum | 외부소품/이즈루드초소, izlude/iz_enchant |
| Tipo de sombreamento flat | 나무잡초꽃/넝쿨01, 외부소품/동굴입구, izlude/iz_bridge01 |
| Muitas faces de dois lados | 프론테라/입구초소 (147), 나무잡초꽃/야자수01 (114), 나무잡초꽃/나무01 (48) |
| Maior geometria | 프론테라/프론테라성입구, 라헬/분수 |

## 4. Mapas de referência

| Mapa | Tamanho do terreno (cubos) | Referências de modelos | Conteúdo notável | Uso |
|---|---|---|---|---|
| prontera | 156 x 196 (não quadrado) | 1303 (62 modelos distintos) | 시계탑 (2, animado), 교역소, 도구점, 분수대, 게시판 (3) | terreno não quadrado, cidade grande, hierarquia animada |
| izlude | 134 x 150 (não quadrado) | 552 (90 modelos distintos) | 덤불02 (13), 넝쿨01 (2), iz_smelter, iz_enchant, iz_bridge01 (6), 비공정, 퀴즈경기장, 프론아레나 | terreno não quadrado, muitas hierarquias e modelos animados |
| prt_fild08 | 200 x 200 | 570 (23 modelos distintos) | 버섯01 (5), 버섯02 (3), 넝쿨01 (1), 덤불02 (32) | primeiro mapa para verificar o posicionamento; contém todos os modelos reportados como errados |

prt_fild08 é o mapa de referência confirmado (a menção anterior a prt_fild09 foi substituída).

As referências de modelos e os arquivos de modelo distintos são as contagens do GRF (TASKS-0006 T0.2, 2026-11-18; os totais anteriores 1367/67, 579/93 e 616/26 estavam errados, o conteúdo notável estava certo). Os mapas também contêm 0/0/5 luzes, 25/110/51 sons e 152/12/0 efeitos (prontera/izlude/prt_fild08).

## 5. Lacunas (não cobertas pelos dados atuais)

- Nenhum modelo com escala espelhada (negativa) nos 148 modelos varridos (a pasta completa é varrida por TASKS-0003 T0.3).
- Nenhuma versão de RSM além da 1.4 nos 148 modelos varridos. A pasta completa tem outras versões (§6).
- Nenhum mapa muito grande além de 200 x 200 cubos.

## 6. Verificação dos dados completos (TASKS-0003 T0.1, 2026-11-17)

Pasta de origem: `Uninarok-client/Assets/Editor/GRF Resources~/data/`.

- Todos os modelos das seções 1 a 3 existem sob `model/` (34 de 34). Os três mapas de referência existem com `.rsw`, `.gnd` e `.gat`.
- Depois que o responsável reduziu a pasta de origem (2026-11-17), `model/` contém **140 arquivos `.rsm`, todos versão 1.4, e nenhum `.rsm2`**. Todos os 140 carregam pelo GRF e toda textura que eles referenciam existe sob `texture/`.
- Antes da redução, a pasta continha os dados completos: 7.044 `.rsm` (6.554 da 1.4, 490 da 1.5) e 1.893 `.rsm2` (258 da 2.2, 1.635 da 2.3). As versões 1.5, 2.2 e 2.3 portanto existem nos dados completos do jogo, mas não estão no conjunto de dados de trabalho; a §5 ainda se aplica a ele.

## 7. Valores esperados (TASKS-0003 T1.2)

Contados por uma leitura bruta dos arquivos que não usa o GRF (um script descartável da T1.2), de modo que os testes do leitor verificam o adaptador do GRF contra uma fonte independente. Os valores por nó (nomes, pais, vértices, coordenadas de textura, faces, chaves) estão em `Uninarok-client/Assets/Tests/EditMode/RoImport/Rsm/Fixtures~/reference-nodes.csv`; esta tabela os soma por modelo. Tipo de sombreamento: 0 nenhum, 1 flat, 2 smooth.

| Modelo | Versão | Sombreamento | Nós | Vértices | Faces | Chaves de rotação |
|---|---|---|---|---|---|---|
| 나무잡초꽃/버섯02 | 1.4 | 2 | 1 | 21 | 26 | 0 |
| 나무잡초꽃/버섯01 | 1.4 | 2 | 1 | 21 | 26 | 0 |
| 나무잡초꽃/넝쿨01 | 1.4 | 1 | 1 | 4 | 2 | 0 |
| 나무잡초꽃/덤불02 | 1.4 | 2 | 1 | 72 | 64 | 0 |
| 나무잡초꽃/덤불01 | 1.4 | 2 | 1 | 54 | 48 | 0 |
| 나무잡초꽃/야자수01 | 1.4 | 2 | 1 | 144 | 114 | 0 |
| 프론테라/성_기둥 | 1.4 | 2 | 1 | 128 | 182 | 0 |
| 프론테라/휘장 | 1.4 | 2 | 1 | 4 | 2 | 0 |
| 외부소품/이정표01 | 1.4 | 2 | 1 | 20 | 16 | 0 |
| 나무잡초꽃/나무01 | 1.4 | 2 | 1 | 70 | 64 | 0 |
| 나무잡초꽃/선인장01 | 1.4 | 2 | 1 | 161 | 232 | 0 |
| 프론테라/성_다리 | 1.4 | 2 | 1 | 104 | 114 | 0 |
| 나무잡초꽃/나무기둥01 | 1.4 | 2 | 1 | 84 | 127 | 0 |
| 프론테라/프론테라성기둥 | 1.4 | 2 | 1 | 80 | 102 | 0 |
| 나무잡초꽃/나뭇잎01 | 1.4 | 2 | 1 | 9 | 10 | 0 |
| 외부소품/벤치01 | 1.4 | 2 | 1 | 20 | 14 | 0 |
| 외부소품/동굴입구 | 1.4 | 1 | 1 | 130 | 170 | 0 |
| 프론테라/성_앞문 | 1.4 | 2 | 1 | 45 | 64 | 0 |
| 프론테라/입구초소 | 1.4 | 2 | 1 | 130 | 147 | 0 |
| 라헬/분수 | 1.4 | 0 | 23 | 799 | 1071 | 1078 |
| 외부소품/게시판 | 1.4 | 2 | 2 | 53 | 80 | 5 |
| 외부소품/프론아레나 | 1.4 | 2 | 2 | 440 | 552 | 5 |
| izlude/iz_bridge01 | 1.4 | 1 | 9 | 158 | 144 | 0 |
| dewata/다약화로01 | 1.4 | 2 | 2 | 76 | 105 | 0 |
| izlude/iz_fruitshop | 1.4 | 2 | 2 | 108 | 158 | 0 |
| 프론테라/시계탑 | 1.4 | 2 | 5 | 131 | 142 | 108 |
| izlude/iz_smelter | 1.4 | 2 | 16 | 339 | 395 | 246 |
| izlude/iz_enchant | 1.4 | 0 | 4 | 810 | 1536 | 101 |
| 아인브로크/비공정 | 1.4 | 2 | 7 | 781 | 932 | 126 |
| 외부소품/퀴즈경기장 | 1.4 | 2 | 6 | 387 | 484 | 29 |
| 프론테라/교역소 | 1.4 | 2 | 2 | 201 | 219 | 5 |
| 프론테라/도구점 | 1.4 | 2 | 2 | 234 | 293 | 5 |
| 외부소품/이즈루드초소 | 1.4 | 0 | 1 | 120 | 114 | 0 |
| 프론테라/프론테라성입구 | 1.4 | 2 | 1 | 452 | 548 | 0 |

## 8. Resultados do lote (TASKS-0003 T7.1)

`RsmReferenceConversionTests` converte todos os modelos de referência por meio de `RoImport.Model` e toda a pasta `model/` em um único lote (raiz de saída descartável, ledger temporário), 2026-11-18:

```
[RoImport] Created 140, Updated 0, Skipped 0, Failed 0, Warnings 1
  OutputCollision texture/izlude/iz_rookie_06.tga (referenced by model/izlude/iz_enchant.rsm):
  'texture/izlude/iz_rookie_06.bmp' has the same output and is preferred; it is used instead
```

140 modelos, todos versão 1.4, nenhuma falha, nenhum `LogError`. O único aviso é uma observação sobre os dados: `iz_enchant` nomeia um `.tga` que tem um `.bmp` de mesmo nome ao lado, e o `.bmp` é usado (PLAN-0002 D19). O primeiro lote também mostrou duas chaves de material (`.tga` e `.bmp`) donas de um mesmo arquivo de material; o conversor agora nomeia o `.bmp` preferido na chave do material (teste `TextureNamedAsTgaWithABmpBeside_SharesTheBmpsMaterial_WithoutACollision`).

### Pasta inteira no projeto (TASKS-0003 T7.2, 2026-11-18)

Mesmo caminho da janela (`RoImportJobs.Expand("model/", Model)` → `RoImport.Run`), raízes e ledger padrão:

```
run 1: [RoImport] Created 140, Updated 0, Skipped 0, Failed 0, Warnings 1   (the iz_rookie_06.tga note above)
run 2: [RoImport] Created 0, Updated 1, Skipped 139, Failed 0, Warnings 0   (iz_enchant stale: .tga dependency with empty hash -> D12)
run 3: [RoImport] Created 0, Updated 1, Skipped 139, Failed 0, Warnings 0   (after the D12 fix: iz_enchant rebuilt once with the .bmp dependency)
run 4: [RoImport] Created 0, Updated 0, Skipped 140, Failed 0, Warnings 0
```

Entre a execução 3 e a execução 4, nenhum dos 2.348 arquivos sob `Assets/Art` e `Assets/Editor/RoImport/Ledger` mudou (SHA-256 de cada arquivo comparado). As saídas não são commitadas; ficam sem rastreamento (untracked) como a própria pasta (a decisão é do responsável).

# SPEC-0006: RSW Map Scene

| | |
|---|---|
| **Status** | Implemented |
| **Criado em** | 2026-11-16 |
| **Owner** | _(preencher)_ |
| **Plano** | [plan.md](plan.md) |
| **Tarefas** | [tasks.md](tasks.md) |

## 1. Por quê

Um mapa é o terreno (GND), a caminhabilidade (GAT) e uma lista de objetos posicionados (RSW). O cliente precisa de um mapa jogável no formato de cena do Unity, de modo que tenha lightmapping, batching e culling, com os dados do mapa inteiro mantidos separadamente. Erros de posicionamento (offset errado, rotação errada, modelos flutuando ou afundados) são os defeitos de importação mais visíveis.

O mapa também tem vida própria: água, portais de warp, efeitos como a fumaça das chaminés e clima (neve, chuva, neblina, folhas, noite). Tem também lâmpadas, que tingem de cor o chão e os personagens em volta, e, em alguns mapas, céu com nuvens e estrelas.

## 2. Objetivos

1. Uma conversão produz um mapa completo: cena, terreno, modelos posicionados e dados do mapa.
2. Todo modelo posicionado fica onde fica no cliente original.
3. O resultado suporta lightmaps, batching e culling, e reconversão.
4. O mapa mostra água, portais, efeitos e clima como no cliente original.
5. A luz das lâmpadas do mapa e o seu céu têm o aspecto do cliente original.

## 3. Não objetivos

- Lógica de mapa do lado do servidor (warps, spawns, NPCs). O visual do portal está no FR-16.
- Sons de mapa e música: SPEC-0016.
- Importação e tabela dos efeitos em si: SPEC-0012 e SPEC-0014.
- A skill Warp Portal do Acolyte: SPEC-0014 e SPEC-0015.
- Opção do jogador para desligar efeitos.
- Streaming de mapas em runtime.
- Usar os lightmaps do arquivo do mapa, mesmo só para a cor das lâmpadas.

## 4. Requisitos

Prioridade: **M** = deve (must), **S** = deveria (should).

| ID | Pri | Status | Requisito | Aceitação (observável) |
|---|---|---|---|---|
| FR-1 | M | Implementado | Converter um mapa pelo nome produz uma cena contendo o terreno (SPEC-0004), todos os modelos posicionados e um vínculo com o asset de dados do mapa (SPEC-0005). | Abrir a cena gerada mostra um mapa completo, e o asset de dados do mapa é alcançável a partir dela. |
| FR-2 | M | Implementado | Cada modelo posicionado é uma instância do modelo convertido (SPEC-0003), não uma cópia, de modo que editar o modelo atualiza todas as instâncias. As instâncias mantêm o nome dado no arquivo do mapa. | Mudar o material de um modelo muda todas as suas instâncias. |
| FR-3 | M | Implementado | Posição, rotação e escala de cada instância coincidem com o cliente original, incluindo posições relativas ao centro do mapa, qualquer rotação e escala espelhada (negativa). | No mapa de referência, capturas de tela de câmeras fixas coincidem com o visualizador de referência. Os modelos do conjunto de referência não mostram deslocamento, inclinação nem espelhamento. |
| FR-4 | M | Implementado | As instâncias ficam sobre o terreno como no original: uma amostra de pelo menos 20 modelos no mapa de referência toca o terreno dentro de uma tolerância pequena, e nenhum está enterrado ou flutuando além do que o original mostra. | A verificação passa na amostra. |
| FR-5 | M | Implementado | As instâncias são organizadas em grupos por categoria (modelos, luzes, sons, efeitos) para que a cena seja fácil de ler. | A hierarquia mostra grupos com contagens. |
| FR-6 | M | Implementado | As instâncias e o terreno são configurados para static batching, e o mapa é iluminado em tempo real (sem iluminação baked; decisão do owner, 2026-11-19). | O static batching funciona no mapa sem nenhuma mudança do usuário, e a luz e as sombras em tempo real funcionam. |
| FR-7 | M | Implementado | Os valores do mapa inteiro (tamanho, nível da água, valores de iluminação) são armazenados no asset de dados do mapa. | Os valores de um mapa de referência são iguais aos da fonte. |
| FR-8 | S | Implementado | Os valores de iluminação do mapa criam luzes de cena correspondentes (ambiente e direcional principal). A luz que chega ao terreno e aos modelos é limitada como no cliente original: `min(1, ambiente + difusa · sol)` por canal, com as sombras em tempo real reduzindo só a parte do sol (decisão do owner, 2026-12-10). | A iluminação de um mapa de referência se assemelha à do cliente de referência. No chão plano de prontera e izlude, onde a soma passa de 1, o chão mostra a cor da textura, sem clarear além dela. |
| FR-9 | S | Implementado | Luzes, fontes de som e emissores de efeito do mapa viram objetos placeholder nomeados que guardam seus parâmetros. | Um mapa com tochas lista um objeto de luz por tocha, com sua cor e alcance. |
| FR-10 | M | Implementado | Um modelo ausente gera um único aviso nomeando o modelo e o mapa, e o mapa ainda converte. | Um mapa que referencia um modelo ausente converte e o aviso aparece uma vez. |
| FR-11 | M | Implementado | Reconverter um mapa regenera a cena gerada sem quebrar os vínculos para ela, e as mudanças personalizadas mantidas em uma cena aditiva separada sobrevivem (decidido). | Um objeto personalizado em uma cena aditiva permanece após a reconversão. |
| FR-12 | M | Implementado | Todo mapa da pasta de origem converte em lote (SPEC-0002 FR-10). | O lote termina com uma lista completa de resultados. |
| FR-13 | S | Implementado | Selecionar o objeto do mapa mostra seus limites e os eixos do mapa como gizmos. | Os gizmos mostram o retângulo do mapa e a origem. |
| FR-14 | M | Implementado | Um mapa com água mostra a superfície no nível de água do mapa (`MapSettings`, FR-7), como um prefab de água instanciado na cena sob um grupo `Water`. A malha tem um quad por cubo do terreno, só nos cubos com algum canto de topo abaixo do nível mais a altura da onda; nenhum cubo fica sem quad dentro dessa regra. Um mapa sem água, ou sem nenhum cubo sob o nível, não tem o prefab. Este requisito cobre a água definida no RSW (plano único). A água guardada no GND (mapas de RSW 2.6 e 2.7) é do FR-33. | Em prontera, prt_fild08 e izlude, a margem coincide com o cliente original. Um mapa sem cubo sob o nível não mostra superfície. |
| FR-31 | M | Implementado | A água é animada como no original: a textura troca entre 32 quadros, no ritmo do valor de animação do mapa, e a superfície sobe e desce em onda com a altura, a velocidade e o pitch do mapa (fase por posição, igual para toda a água). Os tipos 4 e 6 são opacos; os demais, translúcidos. A textura repete a cada 5 cubos. A água recebe a neblina do mapa e não a luz do sol. Não há alocação por quadro. | Lado a lado com o cliente original, as ondas e a troca de textura têm o mesmo ritmo e a mesma amplitude. Parado num mapa com água, nenhum quadro aloca. |
| FR-32 | M | Implementado | Os 32 quadros de cada tipo de água usado pelos mapas convertidos viram assets (textura e material compartilhados por tipo). Um quadro ausente gera um aviso por tipo, e o mapa converte sem água daquele tipo. | O material do tipo 1 tem 32 quadros em prt_fild08. Remover um quadro gera um aviso e o mapa converte. |
| FR-33 | M | Parcial | Um mapa com água guardada no GND (RSW 2.6 e 2.7) mostra a água por plano: o GND divide o mapa numa grade de até 10×9 planos, e cada plano tem o seu nível, tipo, altura, velocidade e pitch da onda e período de troca. Cada plano segue o FR-14 (um quad por cubo do plano com algum canto sob o seu nível mais a altura da onda) e o FR-31 com os valores do próprio plano. Todo cubo pertence a um só plano, sem quad duplicado nem fresta na divisa. O nível 0 do RSW desses mapas não vira água. Os valores de cada plano ficam no asset de dados do mapa (FR-7). Os tipos usados pelos planos entram no FR-32. Um mapa de GND sem zonas de água, ou sem GND nos dados, converte sem água e com um aviso. | Em um mapa de plano único do GND (por exemplo 1@iwp ou bl_grass) e em um de grade (icecastle, jor_back3), a margem e o ritmo de cada plano coincidem com o cliente original, sem fresta nem sobreposição entre planos. Um mapa de RSW 2.6 sem zonas não mostra água fantasma. |
| FR-34 | M | Parcial | Onde o mapa não tem terreno nem objeto (por exemplo, o vão entre as casas de um mapa interno), o fundo é preto, como no cliente original, e não a cor do céu da câmera. Um mapa com entrada em `mapskydata.lub` usa a `BG_Color` dela (FR-30). | No mapa inicial, o vão entre as casas aparece preto, como no cliente original. |
| FR-15 | S | Parcial | Uma unidade dentro da água é desenhada por baixo da superfície translúcida: o sprite inteiro continua visível e a parte sob a linha da água toma o tom azulado da água, sem corte (conferido pelo owner no cliente original, 2026-12-20). | Andando numa parte rasa de izlude, a parte de baixo do personagem aparece tingida pela água, como no cliente original. |
| FR-16 | M | Parcial | Cada unidade de portal de warp (job 45) mostra o efeito de portal (efeito 321), em laço, na sua célula, enquanto estiver à vista. O portal oculto (job 139) continua sem desenho. | Em prontera, o warp sul mostra o portal girando: anéis com as chamas para fora e faíscas que sobem. Entrar nele troca de mapa e o portal antigo some. |
| FR-17 | M | Parcial | Cada emissor de efeito do mapa toca o seu efeito na sua posição, repetindo conforme o intervalo e os parâmetros do emissor. Um efeito sem assets dá um aviso por efeito e o mapa continua. | Em prontera, a fumaça sai das chaminés nos mesmos pontos do cliente original e se repete. |
| FR-18 | M | Parcial | O clima pedido pelo servidor começa ao chegar o pedido e dura até o personagem sair do mapa. Cobre a área visível enquanto ele anda. Um pedido repetido não duplica o clima. Climas diferentes podem se somar. | Depois de `@snow` e `@fog`, há uma só neve, com neblina. Após um warp para um mapa sem clima, nada resta. |
| FR-19 | M | Parcial | Neve: flocos caem sobre a área visível (efeito 162). | `@snow` mostra a neve como no cliente original. |
| FR-20 | M | Parcial | Chuva: a chuva cai sobre a área visível (efeito 161). | `@effect 161` mostra a chuva. |
| FR-21 | M | Parcial | Folhas: pétalas de cerejeira (efeito 163) e folhas secas (efeito 333) caem sobre a área visível. | `@sakura` e `@leaves` mostram cada um o seu. |
| FR-22 | M | Parcial | Neblina: a visão fica enevoada (efeito 515). | `@fog` enevoa o mapa. A interface continua nítida. |
| FR-23 | M | Parcial | Noite: quando o servidor marca o personagem como na noite, o mundo escurece. Quando a marca sai, o dia volta. A interface não escurece. | Em um mapa com noite, `@night` escurece a tela e `@day` a restaura. |
| FR-24 | S | Parcial | Nuvens (efeitos 233 e 516) e fogos de artifício (efeitos 297, 299 e 301) pedidos pelo servidor são mostrados. | `@clouds` mostra nuvens sobre o mapa. |
| FR-25 | M | Parcial | As luzes pontuais do mapa iluminam o terreno ao redor, com a posição, a cor e o alcance do mapa, enfraquecendo com a distância. Como no original, a cor da lâmpada se soma ao chão já iluminado: não entra no limite do FR-8 nem é reduzida pela sombra do sol. | Em izlude (5 luzes) e iz_int (21), as manchas de luz têm o lugar, a cor e o tamanho das do cliente original, inclusive em chão ao sol. Com as lâmpadas desligadas, elas somem e o resto não muda. |
| FR-26 | M | Parcial | Uma unidade (sprite) ao alcance de uma lâmpada toma o tom dela, como no original, sem ficar mais clara que a própria textura. Vale parada ou andando. | Em iz_int, o personagem muda de tom ao entrar na luz e volta ao sair, sem salto visível entre células. Lado a lado com o original, o tom coincide. |
| FR-27 | M | Parcial | As lâmpadas iluminam também os modelos do mapa (paredes, móveis) ao seu alcance, mesmo que o cliente original não o faça (decisão do owner, 2026-12-12). | Ligar e desligar as lâmpadas muda a cor de um modelo encostado numa delas. |
| FR-28 | M | Parcial | Todas as lâmpadas à vista valem ao mesmo tempo, dentro do orçamento: no mapa com mais lâmpadas, na pior vista, a 1920×1080 no PC de referência, elas custam no máximo 1 ms de GPU por quadro e não geram lixo de memória. Um comando de desenvolvedor liga e desliga as lâmpadas; ele existe só no editor e em builds de desenvolvimento. | Nenhuma lâmpada aparece ou some quando a câmera anda. A medição com as lâmpadas ligadas e desligadas fica dentro de 1 ms. Num build de release o comando não existe. |
| FR-29 | S | Parcial | Os emissores de partículas que o cliente original define por mapa em `effecttool/<mapa>.lub` (posição, direção, gravidade, cor, taxa, tamanho, vida, textura e modo de mistura) tocam como os do FR-17. Eles se somam aos efeitos do arquivo do mapa (decisão do owner, 2026-12-20), sem duplicar os que já vêm de lá. | Em prontera, os efeitos aparecem nos mesmos pontos do cliente original, cada um uma vez. |
| FR-30 | S | Parcial | Um mapa com entrada em `mapskydata.lub` (80 mapas) mostra o céu dela: cor de fundo, neblina de fundo, estrelas ligadas ou não (só visual do céu noturno, sem relação com classe) e uma ou mais camadas de nuvens (quantidade, cor, tamanho, tempos de surgir e sumir, altura). Um mapa sem entrada não muda. | Num mapa com entrada, fundo, nuvens e estrelas coincidem com o cliente original. |

**Status "Parcial"** (FR-15 a FR-30, FR-33 e FR-34): o código e os testes estão feitos; falta só a aceitação visual do dono, lado a lado com o cliente original (lista em `tasks.md`, "Acceptance by the owner"). Exceções: FR-28 também depende da medição de GPU no PC do dono; FR-29 ainda não descarta os emissores repetidos no runtime (`RoEmitterDedupe` não ligado; ver `BACKLOG.md`).

## 5. Critérios de sucesso

- Os mapas de referência coincidem com o visualizador de referência em capturas de tela de câmera fixa.
- Todos os mapas convertem em um lote; um segundo lote não muda nada.
- Num Hercules local, o responsável compara água, portal, emissores, lâmpadas, céu e cada clima com o cliente original.
- Parados num mapa com água, portais, emissores, lâmpadas e clima, não há lixo de memória por frame.

## 6. Premissas e restrições

- As regras compartilhadas (unidades e eixos, texturas, materiais, idempotência, lotes) estão na SPEC-0002 e valem aqui.
- Os modelos são convertidos primeiro ou sob demanda (SPEC-0002 FR-6).
- As fontes de som do mapa continuam como placeholders aqui (SPEC-0016). Os emissores de efeito são do FR-17 e as luzes, dos FR-25 a FR-28.
- Portais, emissores e clima usam os efeitos da SPEC-0012 e a tabela da SPEC-0014. Os efeitos que o original gera por código precisam ser autorados.
- **Onde a água é definida.** O RSM não define água: os modelos só ficam sobre ela. A água vem do RSW (a partir da versão 1.3: nível; a partir da 1.8: tipo, altura, velocidade e pitch da onda; a partir da 1.9: período de troca da textura) e, nos RSW mais novos, do GND (`PLAN-0006` §4.1 fixa a fonte pelo reader; os mapas de referência são RSW 2.1 e já têm o bloco no RSW). O GND pode ter vários planos de água, cada um com seus valores, dividindo o mapa em grade (45 mapas, como icecastle): é o FR-33. O plano único do RSW (FR-14) é o caso de referência.
- **Valores nos mapas do cliente completo** (levantamento de 2026-12-18, 994 mapas dos GRFs, `evidence/water-survey.md`): nenhum RSW é anterior à 1.9; 856 são 2.1 e 71 vão de 2.2 a 2.5, todos com GND 1.7 e água no RSW (tipos 0 a 9, período de troca de 1 a 15, sendo 3 em 934). Os 65 de 2.6 e 2.7 têm nível 0 no RSW e a água no GND (1.8 e 1.9, 45 mapas com zonas, divididos em até 10×9 planos): são o FR-33. Os outros 20 não têm GND nos GRFs e convertem sem água. Para os mapas de referência, prt_fild08 tem nível 47, tipo 1, onda 0,3 / 3 / 100 (altura / velocidade / pitch). O nível usa a mesma unidade das alturas do GND, e a conversão para Unity é a de `MapSettings`.
- **Desenho no original (pista do roBrowserLegacy, a confirmar no cliente original):** um quad por cubo, só onde o terreno fica sob o nível; textura `texture/워터/water{tipo}{NN}.jpg`, NN de 00 a 31 (tipo sem zero à esquerda); troca de quadro a cada `período` quadros de 60 Hz (padrão 3, ciclo de 1,6 s); onda por vértice `sin(fase + 0,5 · pitch · (x + z)) · altura`, com a fase avançando `velocidade` graus por quadro de 60 Hz; opacidade 0,6, e 1,0 nos tipos 4 e 6; sem iluminação, só neblina. Os números exatos (opacidade, margem do limiar de cubo) são ajustados pela comparação lado a lado.
- O responsável extrai à mão as texturas de água (pré-requisito do FR-14, FR-32): a pasta `texture/워터` dos dados de trabalho está vazia, e são necessários os tipos 0 a 9 (32 quadros cada).
- O clima e a noite vêm do Hercules (`PACKETVER` 20220406). Desligar um clima no servidor não avisa o cliente: ele some na próxima troca de mapa.
- Incerto, a confirmar no cliente original: a intensidade da neblina e o tom da noite.
- O roBrowserLegacy só toca emissores a menos de 25 células do personagem. É uma pista para o custo, não um requisito.
- A iluminação é em tempo real: nenhum lightmap é baked, nem pelo Ragnarok nem pelo Unity (decisão do owner, 2026-11-19; um lightmap baked exigiria um segundo conjunto de UV que divide os vértices da malha).
- O cliente original não desenha as luzes do arquivo do mapa: desenha o lightmap que o editor do mapa gravou a partir delas. O arquivo guarda só posição, cor e alcance. A curva de queda e as sombras das lâmpadas não estão nele, então o resultado é parecido, não idêntico. Os valores são ajustados pela comparação lado a lado.
- Mapas de referência: prontera, prt_fild08 e int_land não têm luz pontual; izlude tem 5 e iz_int tem 21, com alcance de 3 a 20 células. Um brilho que o original mostre onde não há luz no arquivo não é reproduzido. Mapas não convertidos podem ter muito mais luzes (não verificado): o orçamento do FR-28 é medido no que tiver mais.
- As lâmpadas do original não piscam e não têm halo próprio. Chama, fumaça e brilho na fonte vêm das texturas dos modelos e dos emissores (FR-17, FR-29).
- Sombras projetadas pelas lâmpadas não são exigidas. Se a comparação mostrar luz atravessando paredes, o requisito é revisto.
- Um pedaço de terreno pode estar ao alcance de muitas lâmpadas: um limite pequeno de luzes por objeto não atende ao FR-28.
- **Fontes do `effecttool` e do `mapskydata` (conferido nos GRFs em 2026-12-20):** `data.grf` tem 189 arquivos `data/luafiles514/lua files/effecttool/<mapa>.lub` (um por mapa, como `bl_grass.lub` e `sec_in03.lub`) e um `data/luafiles514/lua files/mapskydata/mapskydata.lub`; o `event.grf` não tem nenhum. Os dois são Lua compilado; o projeto ainda não tem leitor de `.lub` (o `Check Effect Data` da SPEC-0014 só os conta).
- **O que os dados do cliente guardam (lidos pela biblioteca GRF em 2026-12-20).** `mapskydata.lub` tem uma entrada por mapa (80, 16 com estrelas, 16 com neblina de fundo, 26 camadas de nuvens): `BG_Color`, `Star_Effect`, `BG_Fog` e `Cloud_Effect[n]` com `Num`, `CullDist`, `Color`, `Size`, `Size_Extra`, `Expand_Rate`, os tempos e velocidades de `Alpha_Inc` e `Alpha_Dec`, `Height` e `Height_Extra`. Cada `effecttool/<mapa>.lub` (189 mapas) é uma tabela `emitterInfo` de emissores de partículas; o de prontera tem 3, de fumaça (`effect\\smoke1.bmp`). A biblioteca GRF decompila os dois para Lua (`Lub.Decompile`); o projeto ainda não tem esse leitor.
- Planos de água do GND com níveis diferentes (decisão do owner, 2026-12-20): o cubo pertence ao plano da célula da grade onde cai, sem parede nem quad na divisa; ajusta-se pela comparação lado a lado em icecastle (planos de nível 20 e 7). Os planos usam também o tipo 10 (icecastle, jor_back3, 1@iwp); as texturas dos tipos 10 e 11 já estão extraídas.
- A música de fundo está fora de escopo: ainda não há dados de música disponíveis, então o nome da música do mapa não é consultado nem armazenado (decisão do owner, 2026-11-18).

## 7. Questões em aberto

| # | Questão | Bloqueia |
|---|---|---|

## 8. Revisões

| Data | Mudança | FRs afetados |
|---|---|---|
| 2026-12-12 | Decisão do owner: portais de warp e efeitos de mapa entram nesta spec (água, portal, emissores, clima e noite). Sons de mapa ficam na SPEC-0016. Não objetivos, objetivos, critérios e premissas ajustados. Status volta a Draft. | FR-14 a FR-24 (novos) |
| 2026-12-12 | Pedido do owner: trazer a iluminação do mapa. As luzes pontuais deixam de ser só placeholders. OQ-3 aceita: entram os emissores do `effecttool` e o céu de `mapskydata`. Contexto, objetivos, não objetivos, critérios e premissas ajustados. | FR-25 a FR-30 (novos) |

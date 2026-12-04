# SPEC-0002: Fundação de Importação do Ragnarok

| | |
|---|---|
| **Status** | Implemented |
| **Criado em** | 2026-11-16 |
| **Responsável** | _(preencher)_ |
| **Plano** | [plan.md](plan.md) |
| **Tarefas** | [tasks.md](tasks.md) |

Parte da família de importadores: 0002 fundação (esta), 0003 modelos (RSM), 0004 terreno (GND), 0005 dados do mapa (GAT), 0006 cena do mapa (RSW), 0007 sprites (SPR/ACT/PAL). Os requisitos compartilhados por todas elas ficam aqui.

## 1. Por quê

O conteúdo do jogo (modelos, mapas, texturas, sprites) existe apenas em formatos do Ragnarok. O cliente precisa dele como assets normais do Unity. A primeira tentativa converte os arquivos dentro de importadores por extensão: os resultados são armazenados dentro do asset do arquivo de origem (então os materiais são somente leitura), a lógica é duplicada entre os importadores, o posicionamento e a rotação estão errados em alguns modelos, e os dados de mapa não podem ser criados de forma confiável. O importador precisa cobrir o jogo inteiro, então precisa de uma fundação confiável: regras de conversão compartilhadas, saídas previsíveis, execuções repetíveis.

## 2. Objetivos

1. Qualquer arquivo suportado do Ragnarok pode ser convertido sob demanda, por código ou pelo editor, pelo seu caminho do Ragnarok.
2. As saídas são assets de projeto comuns e editáveis, em lugares previsíveis.
3. Reexecutar uma conversão nunca duplica nem quebra nada que referencie as saídas.
4. Uma única definição compartilhada de unidades, eixos, texturas e materiais é usada por todos os conversores.
5. O jogo inteiro pode ser convertido em um único lote.

## 3. Não objetivos

- Importar em tempo de execução ou em builds de player (somente editor).
- Ler o próprio arquivo GRF (os arquivos vêm de uma pasta em disco).
- Converter áudio, efeitos (EFST/STR) ou assets de UI (specs futuras).
- Regras individuais de cada formato (ver 0003 a 0007).

## 4. Requisitos

Prioridade: **M** = obrigatório (must), **S** = desejável (should).

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | Os arquivos de origem são lidos de uma pasta configurada em disco. Um arquivo é encontrado pelo seu caminho do Ragnarok independentemente de maiúsculas/minúsculas, direção da barra ou nomes de pasta em coreano. | Pedir `data\texture\...` e `DATA/Texture/...` para o mesmo arquivo retorna o mesmo arquivo. Uma textura em uma pasta de nome coreano é encontrada. |
| FR-2 | M | Toda conversão pode ser iniciada por código a partir do caminho do Ragnarok, sem nenhuma UI, e retorna o(s) asset(s) resultante(s) ou uma falha clara. O editor oferece as mesmas conversões por um menu, para um item e para um lote. | Um script de teste converte um modelo e um mapa pelo caminho. O menu converte uma lista selecionada. |
| FR-3 | M | Converter um arquivo nunca acontece de forma implícita (copiar um arquivo ou abrir o projeto não dispara nada). | Colocar um arquivo de origem no projeto não cria nenhum asset gerado. |
| FR-4 | M | As saídas (meshes, materiais, texturas, prefabs, cenas, dados) são assets de projeto independentes, nunca partes somente leitura de outro asset, armazenadas em três áreas (assets de dados na área de dados do projeto, todos os assets visuais na sua área de arte importada, e cenas de mapa na pasta de cenas de mapa do projeto, onde também ficam as cenas aditivas feitas à mão) em um layout que espelha o caminho do Ragnarok. | Um material de um modelo importado pode ser editado e salvo. Dois arquivos com o mesmo nome em pastas diferentes do Ragnarok não colidem. |
| FR-5 | M | Converter a mesma entrada duas vezes é idempotente: sem duplicatas, e os objetos que referenciam uma saída (cenas, prefabs, dados) mantêm suas referências. Entradas inalteradas são ignoradas. | Converter um mapa duas vezes deixa o mesmo conjunto de assets, identidades e referências inalterados. A segunda execução reporta "skipped". |
| FR-6 | M | As dependências são convertidas sob demanda. Pedir um mapa converte seus modelos, texturas e materiais que estiverem faltando. | Converter um mapa em uma pasta de saída vazia produz um mapa completo e funcional. |
| FR-7 | M | Uma única convenção compartilhada de coordenadas e unidades é usada em todo lugar: o conteúdo do Ragnarok aparece com lateralidade (handedness) correta (não espelhado, não invertido por dentro), direção para cima correta, e em uma escala fixa em que um cubo de terreno tem exatamente uma unidade Unity de largura. | Um modelo de referência e um mapa de referência coincidem com o visualizador de referência lado a lado, incluindo textos em placas lidos corretamente. Um cubo de terreno mede 1 unidade. |
| FR-8 | M | Texturas: a cor de transparência do Ragnarok vira transparência real, sem franja colorida nas bordas quando filtrada ou à distância. As configurações de textura dependem do uso (modelo, terreno, sprite/UI), não da extensão do arquivo. Os formatos de origem suportados são BMP, PNG, JPG e TGA; uma textura em qualquer outro formato gera um aviso nomeando o arquivo e quem o referencia, e a conversão continua com um placeholder visível. | Uma textura de folha não mostra borda rosa de perto nem de longe. Uma textura de sprite não é tratada como textura de modelo e vice-versa. Uma textura BMP, uma PNG, uma JPG e uma TGA convertem cada uma. Uma textura com extensão não suportada produz um aviso e um placeholder. |
| FR-9 | M | Os materiais são iluminados (lit), compartilhados e desduplicados: a mesma textura e o mesmo modo de superfície (opaco, cutout, dupla face) sempre resolvem para um único material. | 1000 modelos que usam uma textura referenciam um material. Uma face de dupla face é renderizada dos dois lados. |
| FR-10 | M | Um lote continua após falhas, mostra progresso e termina com uma lista dos itens que falharam e os motivos. Um arquivo de origem ou textura ausente produz um aviso nomeando o item e quem o referencia, e a conversão continua com um placeholder visível. | Um lote com um arquivo corrompido termina o resto e lista o corrompido uma vez. Uma textura ausente mostra um placeholder, não um crash. |
| FR-11 | M | Condições informativas e esperadas não são registradas como erros no log. | Um lote limpo não produz entradas de log de erro. |
| FR-12 | S | Alterações feitas à mão colocadas em uma camada separada (cena adicional ou variante) sobrevivem à reconversão do conteúdo gerado. | Reconverter um mapa mantém inalterada uma cena aditiva com objetos personalizados. |
| FR-13 | M | As regras de conversão que não precisam do editor (conversão de coordenadas, regras de texto e de caminho, color keying, desduplicação) são testáveis por testes automatizados. | Os testes rodam em batch mode. |
| FR-14 | M | O código do importador e seus dados são somente de editor e ausentes dos builds de player. | Um build não contém código do importador. |
| FR-15 | M | Manter os arquivos de origem dentro do projeto não faz o Unity importá-los por conta própria: copiar ou atualizar o conjunto completo de dados não cria assets gerados pelo Unity, não causa importação longa e não adiciona nada aos builds. | Copiar o conjunto completo de dados para a pasta de origem não inicia nenhuma importação desses arquivos. Um build não contém nenhum arquivo de origem. |
| FR-16 | M | Os arquivos gerados são determinísticos: converter a mesma entrada com as mesmas regras duas vezes produz arquivos idênticos, de modo que o controle de versão mostra uma mudança apenas quando uma entrada ou uma regra mudou. | Converter um mapa duas vezes e comparar as duas saídas não mostra diferenças. |

## 5. Critérios de sucesso

- Os modelos, texturas e mapas do jogo inteiro convertem em um único lote com uma lista de falhas vazia ou totalmente explicada.
- Um segundo lote completo não altera nada.
- Todo item de aceitação da seção 4 é coberto por um teste automatizado, exceto comparações visuais (manuais, registradas com capturas de tela).

## 6. Premissas e restrições

- O pipeline alvo é URP; os materiais usam sombreamento lit (decidido).
- A pasta de origem fica dentro do projeto Unity, na sua área somente de editor (decidido; a localização exata é definida no plano). Ela contém os arquivos do jogo já extraídos (por exemplo as pastas `model`, `texture`, `luafiles514`), com nomes de pasta em coreano armazenados como nomes Unicode normais. Estar dentro do projeto significa que o Unity enxerga esses arquivos, o que o FR-15 trata.
- Os arquivos de origem nunca são modificados.
- A subpasta `data` da pasta de origem é a raiz dos caminhos do Ragnarok, como no editor de GRF (decidido).
- O controle de versão pode conter os arquivos binários gerados que forem commitados; o armazenamento de arquivos grandes está sendo habilitado pelo responsável do projeto (como é configurado é assunto do plano).
- O conteúdo gerado é commitado no controle de versão (decidido). Os assets de dados (como os dados de mapa) vão para a área de dados do projeto, e a arte importada (modelos, meshes, materiais, texturas) para a área de arte importada; as pastas exatas são definidas no plano.
- O conteúdo gerado é regenerado livremente. As pessoas o editam apenas por meio do FR-12.
- As APIs do Unity são usadas somente na thread principal.
- Seguindo o CLAUDE.md, novas bibliotecas de terceiros precisam de uma entrada no plano. Uma biblioteca de leitura de formatos já está no projeto e seu uso é decidido no plano.

## 7. Questões em aberto

| # | Questão | Bloqueia |
|---|---|---|
| OQ-1 | Nenhuma em aberto. Os formatos de textura são BMP, PNG, JPG e TGA (decidido; JPG adicionado pelo responsável em 2026-11-18, depois que os dados do jogo se mostraram conter texturas JPG); os demais geram aviso. |  |

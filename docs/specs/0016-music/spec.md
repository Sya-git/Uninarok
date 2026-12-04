# SPEC-0016: Música

| | |
|---|---|
| **Status** | Draft |
| **Created** | 2026-11-30 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0002](../0002-ro-import-foundation/spec.md) (família de importadores e seus menus, dados de jogo de trabalho, decodificação de nomes), [SPEC-0010](../0010-world-session/spec.md) (entrada no mapa FR-1 com o nome do mapa, troca de mapa FR-15, desconexão, linha de comando de desenvolvimento), [SPEC-0013](../0013-audio/spec.md) (apenas o volume mestre e as categorias de volume de suas configurações de som, FR-5 e FR-12, às quais a categoria "música" se junta; nada mais: nenhuma regra de sound cue, catálogo, preload, voz ou espacial) |
| **Plan** | plan.md (não escrito) |
| **Tasks** | tasks.md (não escrito) |

## 1. Por quê

O cliente não tem música de fundo. Cada mapa do cliente original tem uma faixa de fundo, escolhida pela tabela mapa→música do cliente. A SPEC-0006 decidiu (D12) não ler essa tabela porque não havia música disponível. O responsável agora colocou à mão no projeto as 196 faixas de fundo, então elas podem ser ouvidas. A música é longa e estéreo, toca uma faixa por vez e atravessa trocas de mapa, por isso precisa de regras de importação próprias e de um canal próprio, em vez dos sons curtos, mono e em pool da SPEC-0013.

## 2. Objetivos

1. As faixas de fundo que o responsável colocou, importadas com regras para música, cada uma mantida como uma referência de faixa carregada sob demanda, e a tabela mapa→música do cliente lida dos dados de trabalho para uma tabela que resolve nomes para essas referências.
2. Um canal de música: a faixa do mapa toca ao entrar no mapa, repete em loop, faz crossfade na troca e sobrevive a uma troca de mapa quando a faixa é a mesma; uma faixa que não está mais tocando é descarregada.
3. Música ouvida em volume mestre × volume de música, compartilhando o volume mestre da SPEC-0013, e tocável a pedido do servidor.
4. Tudo testável offline, sem hardware de áudio, e sem lixo por frame.

## 3. Fora de escopo

- Uma janela de opções de som, salvar volumes entre sessões, playlists, shuffle ou faixas aleatórias.
- Qual faixa as telas de título ou de login tocam: não existe spec dessas telas; esta spec oferece o pedido de tocar uma faixa sem mapa.
- Extrair música de um GRF: nada é extraído; as faixas são arquivos do responsável.
- Efeitos sonoros, sound cues, seu catálogo, preload, vozes e regras espaciais: SPEC-0013. Esta spec não usa nenhum deles e não muda nenhum; apenas adiciona a categoria "música" ao lado das da SPEC-0013. Música não é um sound cue.
- Emissores de som do mapa (os marcadores de som do arquivo de mapa com seus loops, intervalos e alcances), sons ambiente e sons de construções: não são música e estão fora de escopo. Pertencem à expansão da SPEC-0006 com portais e efeitos de mapa (BACKLOG).
- Conversão de mapas: SPEC-0006 (o texto dela sobre música é um acompanhamento lá, §6).
- Efeitos de mapa, água, clima, portais: não aqui.

## 4. Requisitos

Prioridade: **M** = deve, **S** = deveria. Durações e distâncias são padrões mantidos como dados, alterados sem código.

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | Importação de música: toda faixa que o responsável colocou na pasta de música de fundo do projeto (nomes numéricos como `01.mp3`, `100.mp3`, `997.mp3`; 196 hoje) é importada por regras de música mantidas como dados em um só lugar: comprimida, em streaming enquanto toca (não carregada inteira na memória), sem preload, estéreo mantido, taxa de amostragem nunca elevada, loop contínuo (seamless). Cada faixa é um asset de dados com uma referência Addressables lazy para seu clipe, em um grupo de música próprio: nada carrega na inicialização, uma faixa só carrega quando é pedida para tocar (FR-4) e é descarregada quando para (FR-4, FR-5). Nada toca uma faixa por nome de arquivo; nomes existem apenas nas fronteiras (FR-3). Um relatório informa a contagem, o tamanho total e a lista de faixas que a tabela mapa→música (FR-2) nomeia mas que a pasta não tem, uma vez cada; um arquivo ilegível é reportado e o restante termina. | O relatório lista 196 faixas com seu tamanho e os nomes ausentes; as configurações importadas de uma faixa de amostra coincidem com as regras; mudar uma regra nos dados e reimportar muda as configurações de todas as faixas; um arquivo corrompido é listado uma vez; na inicialização, antes de qualquer faixa ser pedida, o memory profiler não mostra nenhum clipe de música carregado. |
| FR-2 | M | Tabela mapa→música: o `mp3nametable.txt` do cliente (raiz de dados dos dados de trabalho) é lido offline para um asset de tabela que o cliente distribui; ele mapeia o nome de um mapa (`prt_fild08.rsw`) para o asset de faixa do FR-1 nomeado pela linha (`bgm\\12.mp3`), com os nomes do cliente mantidos ao lado da referência para relatórios e busca. Uma linha cuja faixa está ausente da pasta mantém seu nome, não tem referência e está na lista de ausentes do FR-1. Linhas que começam com `//` são comentários; os comentários em coreano são decodificados como a SPEC-0002 decodifica nomes; uma linha malformada é reportada, não fatal; um mapa listado duas vezes mantém a última linha e é reportado. Isto reverte a D12 da SPEC-0006 (tabela de música não lida). | O relatório informa o número de mapas lidos (o arquivo tem hoje 1.246 linhas nomeando uma faixa, incluindo as comentadas); `prt_fild08` dá `12.mp3`, `prontera` dá `210.mp3`, `izlude` dá `26.mp3`; linhas comentadas (`//prontera.rsw#bgm\\215.mp3#`) são ignoradas; editar a tabela e relê-la muda o resultado sem mudança de código. |
| FR-3 | M | Busca de faixa, a única fronteira onde existem nomes: um nome de mapa, o nome da tabela (`bgm\\12.mp3`), um nome de arquivo (`12.mp3`), um número (`12`) ou o nome do pacote do servidor (FR-8) resolve, pelo asset de tabela, para uma referência de faixa, sem diferenciar maiúsculas de minúsculas, com qualquer barra; tudo depois da busca (tocar, crossfade, verificação de mesma faixa) trabalha sobre a referência. Uma busca não aloca nada. Um mapa desconhecido ou uma faixa ausente dá silêncio e um aviso por nome por sessão. | `bgm\\12.mp3`, `BGM/12.MP3`, `12.mp3` e `12` resolvem para a mesma faixa; um mapa ausente da tabela, pedido 50 vezes, dá um aviso e silêncio; uma faixa nomeada pela tabela mas ausente da pasta dá um aviso e silêncio. |
| FR-4 | M | Canal de música: um canal lógico de música, separado das vozes de som da SPEC-0013 (a música nunca toma nem perde uma voz para um efeito sonoro, e efeitos sonoros nunca para a música; música não é um sound cue da SPEC-0013). Ao entrar no mapa (SPEC-0010 FR-1 e FR-15) a faixa do mapa é pedida durante o carregamento do mapa, então toca e repete em loop. Quando a faixa muda, a antiga faz fade out enquanto a nova faz fade in (crossfade, padrão 1,5 s); a faixa antiga é descarregada quando seu fade termina, de modo que no máximo duas faixas ficam carregadas, e apenas durante um crossfade. Se o mapa seguinte tem a mesma faixa, ela continua sem reiniciar e não é recarregada (opção, padrão ligada; desligada reinicia). Iniciar uma faixa, incluindo seu carregamento, nunca trava o frame. | Offline, com um relógio simulado: entrar em prt_fild08 inicia `12.mp3` em loop; uma troca para um mapa com outra faixa dá as duas faixas por 1,5 s, a antiga caindo a 0 e a nova subindo ao máximo, e depois do fade só a nova faixa está carregada; prontera para um mapa com `210.mp3` também mantém a posição da faixa e não carrega nada; com a opção desligada a faixa reinicia; a primeira reprodução de uma faixa não mostra travamento da thread principal acima de 1 ms no profiler. |
| FR-5 | M | Saída: ao desconectar ou voltar à tela inicial, a música faz fade out (padrão 1 s), para e sua faixa é descarregada; um mapa sem faixa (FR-3) faz a atual sair em fade e a descarrega. A música também pode ser pedida por nome ou número sem mapa (para as telas iniciais); esse pedido usa o mesmo crossfade. | Offline: desconectar faz fade para silêncio em 1 s e não deixa voz de música nem faixa carregada; um pedido de `01` sem mapa carregado a toca em loop; entrar em um mapa então faz crossfade para a faixa do mapa. |
| FR-6 | M | Volume: a música é ouvida em mestre × música, com o volume mestre compartilhado com a SPEC-0013 e "música" uma categoria de volume adicionada às configurações de som da SPEC-0013 (FR-12) ao lado de efeitos, unidades e UI, com seu volume padrão mantido ali como dado; mudar qualquer um dos valores muda a faixa que está tocando de imediato, e 0 a silencia mantendo sua posição. | Offline: mestre 0,5 × música 0,5 dá 0,25; música 0 silencia só a música; efeitos 0 deixa a música no máximo. |
| FR-7 | S | Perda de foco: uma opção (padrão desligada) pausa a música enquanto a janela do cliente não está em foco e a retoma no mesmo ponto ao voltar. | Com a opção ligada, perder o foco pausa e refocar retoma na mesma posição (±0,1 s); com ela desligada, a música continua tocando. |
| FR-8 | S | Pacote de música do servidor: o pedido do servidor para tocar uma faixa de fundo (`ZC_PLAY_NPC_BGM`, `0x07FE` em `PACKETVER` 20220406: apenas um nome de faixa) tem seu nome resolvido pelo FR-3 para uma referência de faixa e toca essa faixa pelo crossfade do FR-4, em loop, no lugar da faixa do mapa até a próxima troca de mapa. Um nome desconhecido segue o FR-3. | O comando de script `playbgm` no Hercules local com `12` toca `12.mp3` com crossfade; após um warp a faixa do novo mapa toca; um nome desconhecido dá um aviso e a faixa atual continua. |
| FR-9 | S | Ferramentas de desenvolvimento, compiladas apenas no editor e em builds de desenvolvimento e ausentes de builds de release: `/music <nome ou número>` resolve o nome pelo FR-3 e toca a faixa (crossfade do FR-4), `/music stop` faz fade out dela, `/volume music <0..1>` define o volume de música (ao lado do `/volume` da SPEC-0013), na linha de comando de desenvolvimento (SPEC-0010), listados no `docs/devtools-commands.md` compartilhado (seção 1.6), que o código desta spec mantém atualizado; uma linha de debug mostra a faixa atual, a que entra durante um crossfade com seu progresso, sua posição, o volume de música e o número de faixas carregadas. | `/music 26` faz crossfade para `26.mp3` e a linha de debug mostra as duas faixas durante o fade; `/music stop` deixa silêncio; `/volume music 0` silencia só a música; um build de release não tem tal comando, linha ou código. |
| FR-10 | M | Custo: com um crossfade em andamento, a música não aloca nada por frame; seu tempo de frame é medido e reportado (referência 0,1 ms no PC do responsável), não uma meta de aprovação/reprovação. | Uma captura do profiler durante um crossfade mostra 0 B de alocação GC por frame vinda da música; o tempo é registrado com a evidência. |
| FR-11 | M | Teste offline: leitura da tabela, busca de faixa a partir de cada forma de nome até uma referência, as regras de crossfade e de mesma faixa com carga e descarga de faixa, saída, o produto de volume e o tratamento do pacote são testados sem servidor, sem cena e sem hardware de áudio; a música roda sem dispositivo de áudio e não registra erro. | Os testes rodam no test runner do editor e cobrem FR-2 a FR-6 e FR-8; uma execução com áudio desabilitado passa sem erro registrado. |

## 5. Critérios de sucesso

- A partir do Bootstrap, em um Hercules local: entrar em prontera toca sua faixa; entrar no warp sul faz crossfade para `12.mp3` em prt_fild08; voltar a prontera faz crossfade de volta. O responsável confirma de ouvido; sem comparação com o cliente original.
- O relatório de importação de música e o relatório da tabela (faixas ausentes, linhas malformadas, duplicatas) são salvos com a evidência.
- FR-10: 0 B por frame sob sua carga.
- Os testes do FR-11 passam com o áudio desabilitado.

## 6. Premissas e restrições

- As faixas são arquivos do responsável no projeto, não dados de trabalho de um GRF; o FR-1 importa o que está lá. O arquivo de tabela está hoje nos dados de trabalho (`data/mp3nametable.txt`, 1.246 linhas nomeando uma faixa contando as comentadas, seu comentário de cabeçalho escreve `mp3NameTable.txt`); ele é distribuído como uma tabela importada porque os dados de trabalho não fazem parte de um build.
- As regras de música diferem das da SPEC-0013 de propósito (estéreo, streaming); as regras da SPEC-0013 permanecem como estão para efeitos sonoros. Música não é um sound cue: não tem configurações de cue, nem limite por cue, nem lugar no conjunto de preload da SPEC-0013, nem voz da SPEC-0013. Ela compartilha com a SPEC-0013 apenas a regra de que nomes vivem nas fronteiras de dados e a reprodução trabalha sobre referências de assets, e o volume mestre × categoria.
- As faixas de música são carregadas de forma lazy por Addressables, em seu próprio grupo, e descarregadas na troca de mapa quando o crossfade termina; o plano decide o layout do grupo e como um asset de faixa se relaciona com o clipe importado.
- A SPEC-0013 é uma dependência apenas pelo volume: o volume mestre deve ser um único valor para efeitos sonoros e música, e as configurações de som da SPEC-0013 já guardam o volume mestre e as categorias como dados que outras specs podem estender (seus FR-5, FR-12). A categoria "música" é nova e pertence a esta spec; ela se junta ao produto mestre × categoria sem mudar as outras categorias. A música não usa nenhuma outra parte da SPEC-0013, e a SPEC-0013 já exclui a pasta de música de fundo de sua importação (seu FR-1).
- O nome do mapa e os eventos de entrada no mapa, troca de mapa e desconexão vêm da SPEC-0010; a música não precisa de nada da cena do mapa em si.
- `PACKETVER` 20220406 (Hercules): `ZC_PLAY_NPC_BGM` é `0x07FE`, 26 bytes, um nome de 24 bytes e sem tipo de reprodução (o tipo de loop, uma vez ou parar só vem com `0x0B8C` a partir de 20220504); o plano o confere com `packets_struct.h`, `clif.cpp` e uma captura, com seu doc de pacote na mesma mudança, e descobre qual forma de nome o servidor envia (`12` ou um nome de arquivo).
- Acompanhamento, não feito aqui: a linha da §6 da SPEC-0006 sobre música de fundo e a D12 do plano dela dizem que a tabela não é lida; o responsável revisa a redação delas quando esta spec for aprovada.
- Código exclusivo de desenvolvimento é removido dos builds de release (regra do projeto).

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|

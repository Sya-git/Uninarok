# SPEC-0001: Networking Core

| | |
|---|---|
| **Status** | Implemented |
| **Criado em** | 2026-11-16 |
| **Responsável** | _(preencher)_ |
| **Plano** | [plan.md](plan.md) |
| **Tarefas** | [tasks.md](tasks.md) |

> Este arquivo define **o quê** e **por quê**. Não contém nomes de classes, caminhos de arquivos nem escolhas de bibliotecas. Isso fica no `plan.md`.

## 1. Por quê

O cliente alcança o jogo por meio de três servidores Hercules em sequência: login, personagem e mapa. Ele precisa de uma única camada de rede que leve o jogador das credenciais até um mapa carregado e o mantenha sincronizado depois. Todo o resto (entidades, movimento, inventário, UI) é construído sobre ela, e a quantidade de pacotes vai crescer para as centenas, então a camada precisa estar certa antes que as funcionalidades se acumulem sobre ela.

A camada deve:

- **Nunca travar em silêncio.** Dados fragmentados, mesclados ou malformados são tratados, e toda falha é reportada uma única vez e termina em um estado definido.
- **Nunca deixar um fluxo pendurado.** Login, seleção de personagem e entrada no mapa sempre terminam em um estado conhecido dentro de um tempo limitado, e um login recusado nunca é repetido em loop.
- **Ser barata em tempo de execução.** Ler, despachar e enviar pacotes não gera lixo por pacote na thread principal, de modo que tráfego intenso não causa travadas de frame.
- **Limpar depois de si mesma.** As assinaturas de eventos são liberadas junto com seus donos.
- **Ser testável.** O núcleo de leitura de pacotes e a lógica de protocolo de cada servidor rodam em testes automatizados, sem o jogo e sem um servidor, inclusive contra sessões reais gravadas.

## 2. Objetivos

1. A leitura de pacotes é correta, não importa como a rede divida ou mescle os dados.
2. Qualquer falha de protocolo ou de transporte é detectada, reportada uma única vez, e leva a um estado definido e recuperável.
3. O fluxo login → personagem → mapa sempre termina em um estado conhecido (progredindo, falho ou desconectado) dentro de um tempo limitado.
4. O núcleo de leitura de pacotes e a lógica de protocolo de cada servidor podem ser testados automaticamente, com sessões reais gravadas.

## 3. Não objetivos

- Criptografia de pacotes ou ofuscação de IDs de pacote (não necessárias para a versão alvo, veja a seção 6).
- Tratamento de entidades, movimento ou inventário (specs futuras; esta spec só garante que seus pacotes possam ser recebidos e enviados).
- Login, seleção de personagem ou UI do jogo.

## 4. Requisitos

Prioridade: **M** = deve (must), **S** = deveria (should).

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | Os pacotes são lidos corretamente sob qualquer segmentação TCP: divididos, agrupados, de tamanho fixo e de tamanho variável. | Reproduzir a mesma sessão gravada dividida em blocos de 1, 2, 3, 7, 64 bytes e inteira produz sequências de pacotes idênticas. |
| FR-2 | M | Falhas de protocolo (ID de pacote desconhecido, ID zero, tamanho inválido, limite de buffer excedido) são detectadas, reportadas uma única vez com um diagnóstico (motivo + os próximos bytes), e a conexão é fechada. | Alimentar cada falha produz exatamente um log de erro e uma conexão fechada. Sem logs repetidos. |
| FR-3 | M | Bytes brutos que não são pacotes (o eco de 4 bytes do ID da conta no servidor de personagem) são descartados de forma confiável, mesmo quando chegam em pedaços ou contêm zeros. | O descarte funciona com blocos de 1 byte e com `00 00 00 00`. |
| FR-4 | M | Um handler que falha, ou um pacote cujo conteúdo não pode ser decodificado, nunca trava o fluxo de pacotes nem impede que os outros handlers do mesmo pacote sejam executados. | Um handler que lança exceção não bloqueia o próximo handler nem o próximo pacote. Um payload malformado é reportado uma única vez e o próximo pacote ainda é tratado. |
| FR-5 | M | Todos os pacotes recebidos são processados na thread principal, uma vez por frame, em ordem determinística, com uma quantidade limitada de trabalho por frame. | Uma rajada de 1000 pacotes é distribuída por vários frames. Os handlers só executam na thread principal. |
| FR-6 | M | Em regime estável, enquadrar, despachar e enviar pacotes não aloca memória gerenciada por pacote na thread principal. Pacotes com conteúdo inerentemente variável (nomes, listas) podem alocar durante a decodificação, mas pacotes de alta frequência (movimento, spawn, ping) não podem. | Testes de alocação com 1000 pacotes de tamanho fixo recebidos e 1000 pacotes enviados mostram zero bytes alocados na thread principal. Uma captura do profiler em dispositivo de 60 s de jogo não mostra alocação por pacote vinda da camada de rede. |
| FR-7 | M | O jogo consegue saber, a partir da thread principal e logo em seguida, que uma conexão foi fechada (por nós, pelo servidor, por erro ou por falha) e por quê. Uma desconexão intencional não registra erro. Pacotes já recebidos antes de um fechamento ainda são entregues primeiro. | O servidor fecha o socket: o fechamento é observado em até 1 s. Uma recusa de login enviada logo antes de o servidor fechar ainda é tratada. |
| FR-8 | M | Enviar nunca bloqueia a thread principal e não lança exceção por problemas de conexão. Um envio que não pode ser enfileirado reporta falha ao chamador. Se o backlog não enviado exceder seu limite, a conexão é fechada com um motivo. Envios vazios são inofensivos. | Enviar após o fechamento reporta falha. Encher demais o backlog fecha a conexão com um motivo. Um envio vazio não faz nada. Os pacotes chegam na ordem em que foram enviados, sem pacotes parciais ou intercalados. |
| FR-9 | M | As assinaturas de eventos são sempre liberadas quando seu dono deixa de estar ativo. | Ativar e desativar um dono 100 vezes deixa a contagem de assinantes inalterada. |
| FR-10 | M | O fluxo login → personagem → mapa é uma máquina de estados explícita com estados de falha e de desconectado. Toda tentativa de conexão e toda espera por resposta do servidor tem um timeout. Nenhum estado pode ficar preso. | Conectar a uma porta fechada, ou a um servidor silencioso, chega a um estado de falha dentro dos timeouts configurados. |
| FR-11 | M | Um login recusado nunca dispara uma nova tentativa automática ilimitada. | Credenciais erradas produzem exatamente uma requisição de login (ou no máximo o número configurado). |
| FR-12 | M | Os dados passados de um servidor ao próximo (conta, códigos de autorização, personagem selecionado, endereço do mapa) vivem em um único registro de sessão compartilhado e com tipos corretos. As portas cobrem toda a faixa de 0–65535. | Uma porta de mapa acima de 32767 conecta corretamente. |
| FR-13 | M | O estado do PIN é "desconhecido" até o servidor informá-lo. Tanto o sucesso quanto a falha na criação de personagem levam a um estado a partir do qual o usuário pode continuar, e a falha expõe seu motivo. | A falha na criação retorna à seleção de personagem com um motivo. |
| FR-14 | M | Keepalives são enviados enquanto uma conexão está propensa a ficar ociosa: no servidor de mapa `HEARTBEAT_REQUEST` (0x0360, respondido por `SERVER_HEARTBEAT_RESPONSE` 0x007F) a cada 10 s com um timestamp monotônico em milissegundos, começando quando a sessão está em jogo; no servidor de personagem `CHARACTER_SERVER_PING` (0x0187) a cada 12 s. Ambos param ao desconectar. | Um servidor de teste recebe keepalives bem formados no intervalo configurado (mapa: timestamps crescentes), e nenhum após a desconexão ou após sair daquele servidor. |
| FR-15 | S | Uma ferramenta de auto-login de desenvolvimento conduz o fluxo em testes locais: ela emite cada ação uma única vez por entrada de estado, toda configuração que expõe tem efeito, não guarda credenciais commitadas e está ausente de builds de release. | Um build de release não contém a ferramenta de auto-login. Cada ação é enviada uma única vez. |
| FR-16 | S | O rastreamento por pacote é opt-in em tempo de build. Eventos informativos não são registrados como erros. | Sem a opção de trace, não resta nenhum custo de log por pacote. |
| FR-17 | M | O núcleo de leitura de pacotes pode ser testado automaticamente fora do jogo em execução, inclusive com sessões reais gravadas. | A suíte de testes roda no test runner do editor e em modo batch. |
| FR-18 | M | O tamanho declarado de cada pacote registrado corresponde ao tamanho do servidor para PACKETVER 20220406, e todo decodificador de pacote recebido consome exatamente seu payload. (Um tamanho errado dessincroniza todo o fluxo.) | Um teste automatizado compara todos os tamanhos registrados com a tabela de tamanhos do Hercules. Decodificar uma amostra real de cada pacote recebido implementado não deixa bytes sem ler. |
| FR-19 | M | Um pacote que o servidor pode enviar e que o cliente ainda não trata é pulado pelo seu tamanho conhecido e nunca fecha a conexão. Apenas um ID ausente da tabela de tamanhos do servidor é uma falha de protocolo. | Alimentar um ID conhecido mas não tratado (por exemplo, um pacote informativo no estilo 0x0ADE) não gera erro e o próximo pacote decodifica corretamente. |
| FR-20 | M | O jogo fala com os servidores por um único ponto de conexão. A lógica de protocolo de cada servidor (login, personagem, mapa) e o fluxo que leva o jogador de um servidor ao próximo nunca tocam o socket diretamente, e podem ser exercitados em testes automatizados sem um socket. | A lógica de protocolo de cada servidor e toda transição do fluxo são cobertas por testes que rodam com uma conexão simulada. Apenas o ponto de conexão abre sockets. |

## 5. Critérios de sucesso

- Uma execução local completa (login, criar ou selecionar um personagem, entrar no mapa, 60 s ocioso com heartbeat, desligamento do servidor) termina sem exceção não tratada e sem logs de erro repetidos.
- Todo item de aceitação da seção 4 é coberto por um teste automatizado, exceto a verificação de build de release do FR-15 (manual).
- Os testes de replay passam para sessões gravadas de login, personagem e mapa.

## 6. Premissas e restrições

- Os servidores são Hercules; a versão de pacotes alvo é `20220406`.
- As APIs da Unity só podem ser usadas a partir da thread principal.
- As definições de pacotes vêm da referência de pacotes (`Packets/`), que é verificada contra o Hercules e é normativa para IDs, tamanhos e layouts de campos.
- A sessão está `InGame` quando o cliente enviou `MAP_LOADED` (0x007D) após `AUTHENTICATION_ACCEPTED`; o keepalive do mapa começa então.
- Keepalives: servidor de mapa `HEARTBEAT_REQUEST` (0x0360) a cada 10 s; servidor de personagem `CHARACTER_SERVER_PING` (0x0187, ID da conta) a cada 12 s; nenhum no servidor de login após `ACCEPT_LOGIN`. O Hercules fecha sockets ociosos após `stall_time` = 60 s (`conf/common/socket.conf`).
- A ofuscação de ID de pacote não é necessária: `packet_obfuscation` é 2 em `conf/map/battle/client.conf`, mas para PACKETVER 20220406 `packets_keys_main.h` define as três chaves como 0, então o XOR é uma operação nula. Reavaliar apenas se o servidor for compilado com `OBFUSCATIONKEY1..3`.
- Um login recusado termina em um estado de falha. Não há nova tentativa automática; o usuário tenta de novo por ação.
- Pacotes de alta frequência (hot) para o FR-6: `UNIT_MOVE_ENTRY`, `UNIT_NEW_ENTRY`, `UNIT_STAND_ENTRY`, `UNIT_VANISH`, `UNIT_STOP_MOVE`, `UNIT_HP`, `DAMAGE`, `ITEM_FALL_ENTRY`, `ITEM_DISAPPEAR`, `REQUEST_ACT`, `USE_SKILL_TO_ID`. Mornos (warm): movimento do jogador local, chat, status, pickups, keepalives. Pacotes hot não podem alocar.
- O texto trafegado na rede é convertido em um único lugar compartilhado. A codificação padrão é Windows-1252 (idêntica ao ASCII para nomes comuns); é uma única configuração, a ser alterada se os dados do cliente não forem ocidentais (por exemplo, CP949).
- `REQUEST_ENTER_MAP` é 0x0436 (23 bytes) e o keepalive do mapa é 0x0360: `packets_shuffle_main.h` sobrescreve `packets.h` para esta versão.

## 7. Questões em aberto

| # | Questão | Bloqueia |
|---|---|---|
| — | Nenhuma em aberto. | — |

# Comandos e ferramentas de desenvolvimento

> **Nota:** os comandos `@` e `#`, as teclas de debug e os HUDs só existem ao abrir a cena `Bootstrap`. A cena `Login` não os tem. Os comandos `/` de jogo (seção 1.2) existem nas duas cenas.

A referência única dos comandos digitados (`/…`, `@…`, `#…`) e de tudo que existe apenas no editor e em builds de desenvolvimento: comandos de dev, teclas de debug e outros pontos de entrada de dev. A seção 1.2 contém os **comandos de cliente do jogo** (pertencem a todas as builds); todo o resto aqui é apenas de dev. Não pertence a nenhuma spec; toda spec que adiciona um comando ou tecla de dev adiciona sua linha aqui **no mesmo commit do código** (CLAUDE.md, documentos de referência). Uma build de release não tem nenhuma das partes exclusivas de dev (CLAUDE.md, código exclusivo de dev; a guarda é `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, ou um `defineConstraints` em nível de assembly para `Uninarok.World.Dev`).

**Status:** `implemented` = no código hoje; `planned` = em uma spec Draft ou Approved, ainda não codificado. Uma linha planned pode ser alterada livremente até que sua spec seja implementada.

## 1. Comandos digitados

Os comandos, de jogo e de dev, são digitados no campo de mensagem do chat (SPEC-0022 T3.3 e T3.7, FR-31); não há mais uma linha de comando separada. A primeira palavra escolhe o comando, sem diferenciar maiúsculas; o restante é o texto de argumentos. Um comando do jogo tem a vez; o que o chat não conhece é tentado nos comandos de dev, registrados em `DevCommandLine` (`Add`, `AddWithArguments`), que o chat acha no objeto do `WorldBootstrap` (`IChatCommandSource`). A resposta aparece no chat, como linha de aviso. Um comando desconhecido gera um aviso no chat e não é enviado; no release não há nenhum comando de dev. Uma spec adiciona os seus a partir de sua classe de ferramentas de dev, chamada de `WorldDevTools.Attach`.

### 1.1 Prefixos

| Prefixo | Significado |
|---|---|
| `/name args` | Um comando de cliente: um comando de jogo (seção 1.2) ou um comando de dev (seções 1.3 a 1.8). |
| `@name args` | Um comando de servidor Hercules, também uma funcionalidade do jogo; a linha é enviada como mensagem de chat (SPEC-0010 FR-20). Exige um personagem em jogo. Ainda não documentado comando a comando: vale a lista do próprio servidor. |
| `#name args` | Igual a `@`, para os comandos `#` do servidor. |

### 1.2 Comandos de cliente do jogo (SPEC-0010, SPEC-0022 e SPEC-0031; toda build)

Estes são comandos de jogo, não ferramentas de dev. Os de ação (`/sit`, `/doridori`, `/bangbang`, `/bingbing`), os de ignorados (`/ex`, `/in`, `/exall`, `/inall`), o de modo do chat (`/bm`), os de grupo (`/organize`, `/invite`, `/leave`), os de sala (`/chat`, `/q`) e os de informação (`/where`, `/who`, `/help`) são registrados no chat (`ChatCommands`, SPEC-0022). As linhas planned ainda não respondem no chat.

| Comando | Faz | Status |
|---|---|---|
| `/doridori` | Giro de cabeça: para a direita se estiver à esquerda, senão para a esquerda (uma mudança por comando). | implemented (toda build; digitável no campo do chat, SPEC-0022 T3.3) |
| `/bangbang` | Corpo um passo no sentido horário, cabeça reta. | implemented (idem) |
| `/bingbing` | Corpo um passo no sentido anti-horário, cabeça reta (SPEC-0022 FR-17). | implemented (toda build; digitável no campo do chat, SPEC-0022 T3.3) |
| `/sit` | Senta; digitado de novo, levanta. Não existe `/stand`. | implemented (idem a `/doridori`) |
| `/ex <nome>` | Bloqueia os sussurros desse nome; a resposta do servidor aparece no chat. Nada é guardado no computador (SPEC-0022 FR-12). | implemented (toda build; digitável no campo do chat, SPEC-0022 T3.3) |
| `/ex` | Pede ao servidor a lista dos nomes bloqueados e a mostra no chat. | implemented (idem) |
| `/in <nome>` | Libera os sussurros desse nome; sem nome, mostra o uso. | implemented (idem) |
| `/exall` | Bloqueia os sussurros de todos. | implemented (idem) |
| `/inall` | Libera os sussurros de todos (e, sem bloqueio geral, apaga a lista de bloqueados, como o servidor faz). | implemented (idem) |
| `/bm`, `/battlemode` | Alterna o campo de mensagem entre o modo do `Enter` (padrão) e o sempre focado, diz qual ficou e lembra neste computador (SPEC-0022 FR-32, FR-33). | implemented (idem) |
| `/where` | Mostra o mapa e a célula do personagem, sem pedir nada ao servidor (SPEC-0022 FR-18). | implemented (idem) |
| `/who`, `/w` | Pede ao servidor o número de jogadores online e o mostra no chat. | implemented (idem) |
| `/help`, `/h` | Lista os comandos registrados no chat, um por linha, sem os apelidos. | implemented (idem) |
| `/noctrl`, `/nc` | Alterna "um clique simples ataca sem parar" e diz o novo estado (SPEC-0011 FR-2, SPEC-0024 FR-14). Opção de jogo (`GameOptions`), lembrada neste computador; a janela de opções lê a mesma. | implemented (toda build) |
| `/noshift`, `/ns` | Alterna "curar monstros sem Shift" (skill de suporte em alvo monstro) e diz o novo estado: "Curar monstros sem Shift ligado/desligado" (SPEC-0024 FR-9, FR-14). | implemented (toda build) |
| `/bgm`, `/sound` | Liga e desliga o canal de áudio Música e o canal Efeitos, diz o novo estado e lembra neste computador; a música desligada não toca nem no login (SPEC-0024 FR-12, FR-14). `/sound` age só em Efeitos; unidades, interface e ambiente têm canais próprios (janela de áudio). | implemented (toda build) |
| `/effect`, `/quake`, `/miss`, `/monsterhp` | Liga e desliga os efeitos de skill, o tremor de tela, o texto de erro e a barra de HP dos monstros (SPEC-0024 FR-8, FR-14). `/effect` desligado não pede os efeitos (o som segue); `/miss` esconde o texto de erro. Avisos: "Tremor de tela ligado/desligado", "Barra de HP dos monstros ligada/desligada". Opções de jogo, lembradas neste computador. | implemented (toda build) |
| `/skillfail`, `/nm` | Liga e desliga as mensagens de falha de skill e as falas públicas no chat (SPEC-0022 FR-19). `/skillfail` esconde a linha e o rótulo sobre o personagem; `/nm` esconde as falas do chat, sem tirar os balões. | implemented (toda build) |
| `/bv <0-127>`, `/v <0-127>` | Volume do canal Música e do canal Efeitos, lembrado neste computador; fora de 0 a 127 (por exemplo `/bv 128`) é recusado e responde o uso, sem mudar o volume (SPEC-0024 FR-14). | implemented (toda build) |
| `/!`, `/?`, `/ho`, `/lv`, `/swt`, `/gg`, `/dice` e os demais emotes, com os apelidos (`/e1` etc.) | Faz o emote. Os comandos são os que o cliente declara (`Assets/Data/UI/ChatEmotes.asset`, que os lista todos); `/dice` pede o primeiro dado e o servidor sorteia o resultado. A recusa do servidor (habilidade básica ou intervalo) vira linha de falha no chat, escondida por `/skillfail` (SPEC-0022 FR-21). | implemented (toda build) |
| `/emotion` | Abre a lista de emotes, a mesma janela de `Alt+L` (que também a fecha); o clique num emote o faz (SPEC-0022 FR-21). | implemented (toda build) |
| `/chat` | Abre a criação de sala de chat, a mesma janela de `Alt+C` (SPEC-0022 FR-23); dentro de uma sala não abre. | implemented (toda build) |
| `/q` | Sai da sala de chat (SPEC-0022 FR-28); fora de uma, nada faz. | implemented (toda build) |
| `/savechat` | Salva a aba atual, sem marcação, em `<persistentDataPath>/chat/chat-yyyyMMdd-HHmmss.txt` e mostra o caminho no chat; falha de escrita vira linha de erro (SPEC-0022 FR-30). | implemented (toda build) |
| `/organize <nome>` | Cria um grupo com esse nome, com coleta de itens "cada um" e divisão "individual"; o nome é todo o resto da linha. Sem nome, mostra o uso (SPEC-0031 FR-13). | implemented (toda build) |
| `/invite <nome>` | Convida o jogador com esse nome para o grupo; sem nome, mostra o uso (SPEC-0031 FR-13). | implemented (toda build) |
| `/leave` | Sai do grupo, sem pedir confirmação (SPEC-0031 FR-13). | implemented (toda build) |

### 1.3 Personagem próprio, apenas dev (SPEC-0010)

| Comando | Faz | Status |
|---|---|---|
| `/drop` | Lista o inventário (itens não vestidos, por id e quantidade). | implemented |
| `/drop <item> [amount]` | Solta esse item como se arrastado para fora do inventário; a quantidade padrão é 1. | implemented |

### 1.4 Combate (SPEC-0011)

Sem comando de dev: o `/noctrl` é um comando do jogo (seção 1.2).

### 1.5 Efeitos (SPEC-0012)

| Comando | Faz | Status |
|---|---|---|
| `/fx <path> [loop]` | Toca o efeito no personagem próprio. | implemented |
| `/fx <path> <x> <y> [loop]` | Toca-o em uma célula. O caminho pode conter espaços (interpretado a partir do fim) e pode estar entre aspas. | implemented |
| `/fx <path> [<x> <y>] [on=<unidade>] [other=<unidade ou x,y>] [hits=<n>] [loop]` | Como acima, escolhendo a âncora (`on`), a outra ponta (`other`, para projéteis; `self` é o personagem próprio) e o número de golpes. `<unidade>` é `self` ou o id de servidor de uma unidade à vista (senão: "unit <id> not in sight" e nada toca); `x,y` é uma célula; `<n>` vai de 1 a 999 (padrão 1). As opções vêm em qualquer ordem depois do caminho e da célula; com `on=`, a âncora é a unidade, mesmo que uma célula também seja dada. | implemented |
| `/fx <pasta>/ [<x> <y>] [on=…] [other=…] [hits=<n>] [loop]` | Um caminho terminado em `/` toca todo asset do catálogo sob a pasta, com o mesmo contexto, e informa a contagem. | implemented |
| `/fx stop` | Para todo efeito que as ferramentas de dev iniciaram. Um caminho chamado `stop` deve estar entre aspas. | implemented |

### 1.6 Som (SPEC-0013 e SPEC-0016)

Os nomes passam pelo catálogo de sons (sem distinção de maiúsculas, qualquer barra, com ou sem `.wav`). `<category>` é `effects`, `units`, `ui`, `music`, `ambient` ou `master` onde indicado. As mudanças de configuração feitas aqui duram a sessão; o asset de configurações de som nunca é escrito.

| Comando | Faz | Status |
|---|---|---|
| `/playsound <name>` | Toca esse som no personagem próprio. Os nomes podem estar entre aspas. Imprime `playing <key> (priority n)`, ou o motivo de não tocar (som desconhecido, sem personagem). | implemented (0013) |
| `/playsound <name> <x> <y>` | Toca-o em uma célula; recusado sem mapa ou com uma célula fora do mapa. | implemented (0013) |
| `/volume <category\|master> <0..1>` | Define o volume desse mixer. `0` é mudo. Imprime o novo valor. | implemented (0013); `music` e `ambient` pela 0016 |
| `/soundrange <both-ears> <full-pan> <silent>` | Define as três distâncias espaciais, em células. Exige both-ears < full-pan ≤ silent, senão é recusado com o motivo. | implemented (0013) |
| `/soundrange reset` | Volta às distâncias, ao decaimento e ao formato de mistura das configurações. | implemented (0013) |
| `/soundfalloff linear\|<x:y> <x:y> …` | Decaimento do volume com a distância (x, y de 0 a 1; pelo menos dois pontos, x crescente). Os sons em reprodução o seguem na hora. | implemented (0013) |
| `/soundblend linear\|<x:y> <x:y> …` | Formato da mistura espacial com a distância, mesmos argumentos. | implemented (0013) |
| `/soundpreload <name> …` | Pede um preload dessas cues e mantém seu handle (escopo de sessão). Um nome desconhecido recusa a linha inteira. | implemented (0013) |
| `/soundrelease` | Libera os preloads abertos com `/soundpreload`. | implemented (0013) |
| `/soundload on\|off` | Carga sintética: 300 fontes em movimento e 64 requisições por frame; `off` a remove. | implemented (0013) |
| `/music <name or number>` | Toca essa faixa de música, dentro ou fora de mapa (um número é o número do mp3; `.mp3` é opcional). Imprime `playing <file>`, ou `unknown track: x`; sem música configurada, `music is off`. | implemented (0016) |
| `/music stop` | Para a música na hora; ela continua parada nas trocas de mapa. Imprime `music stopped`. | implemented (0016) |

### 1.7 Skills (SPEC-0015)

Apenas dev. Os comandos agem sobre as skills que o servidor deu ao personagem (a lista própria); `@skpoint` é um comando de GM e exige uma conta GM no servidor (R14 do plano).

| Comando | Faz | Status |
|---|---|---|
| `/skill <id ou nome> [nível]` | Escolhe a skill como se fosse pela barra: de unidade ou de chão, fica armada (clique no alvo); de si mesmo, o pedido sai na hora. A chave é o id, o `IdName` com ou sem prefixo (`SM_BASH`, `BASH`) ou o nome sem espaços (`magnumbreak`), sem diferenciar maiúsculas, e só entre as skills aprendidas. Nível ausente ou `0`: o aprendido; maior que o aprendido é recusado (`level 11 above learned 10`). Nome ambíguo lista os `IdName` possíveis; desconhecido diz `unknown skill`. | implemented (0015) |
| `/skills` | Abre ou fecha a janela de skills (uGUI): as do job do personagem e as dos jobs-pai, com ícone, nome, nível aprendido, SP, alcance e tipo. `Learn` (ativo só quando o servidor deixa subir a skill) envia `@skpoint 1` e depois `UPGRADE_SKILL`; `-`/`+` escolhem o nível (1 até o aprendido) e `Use` o usa, com o resultado na linha. As linhas são refeitas quando a lista de skills ou o job muda. | implemented (0015) |

### 1.8 Interface (SPEC-0018)

Apenas dev.

| Comando | Faz | Status |
|---|---|---|
| `/uisample` | Abre (ou, com as duas abertas, fecha) duas janelas de exemplo: uma com ícones arrastáveis (peças da skin), botão de minimizar (só visual) e lista com rolagem; outra com um slot que aceita (borda verde), um que recusa (borda vermelha) e o botão da skin, que a fecha. O resultado de cada soltura aparece na janela e no log. Imprime `uisample open` ou `uisample closed`. | implemented (0018) |

### 1.9 Mapa (SPEC-0006)

Apenas dev (editor e builds de desenvolvimento).

| Comando | Faz | Status |
|---|---|---|
| `/lamps [on\|off]` | Liga ou desliga as lâmpadas do mapa (os `Light` do grupo `Lights` e a soma das lâmpadas no `RoLit`), para medir o custo da diferença. Sem argumento, alterna. Imprime `lamps on` ou `lamps off`; outro argumento imprime `usage: /lamps [on\|off]`. | implemented (0006) |

## 2. Teclas de debug

Cada uma alterna uma leitura em texto (e, para Ctrl+Shift+F9, o desenho no mapa). Uma tecla por ferramenta; uma spec que adiciona uma tecla usa a próxima livre nesta tabela.

| Tecla | Leitura | Spec | Status |
|---|---|---|---|
| Ctrl+Shift+F7 | Skills: skills próprias com cooldowns, skill armada e estado do uso, cast próprio e bloqueio de andar, delay, unidades de skill à vista, últimas recusas e os últimos 20 eventos de skill como chegaram (cast, uso, golpe, chão, unidades, recusa), com os valores dos pacotes. | 0015 | implemented |
| Ctrl+Shift+F8 | Som: sons em reprodução com distância, valores de curva, configurações da fonte, prioridade; contadores; preloads; cues carregadas; lista sob demanda; volumes do mixer; memória residente. | 0013 | implemented |
| Ctrl+Shift+F9 | Mundo: toda entidade (id, tipo, célula, estado), estimativa do horário do servidor e round trip, caminho próprio e a célula do servidor do personagem próprio. | 0010 | implemented |
| Ctrl+Shift+F10 | Combate: golpes recebidos e o estado de combate do personagem próprio. | 0011 | implemented |
| F11 | Efeitos: efeitos ativos com local, quantidade de partes e idade. | 0012 | implemented |

F12 é do jogo, não de dev: cicla a visibilidade da barra de atalhos (SPEC-0020 FR-7). A próxima tecla de debug livre pula o F12 para outra.

F1 a F9 também são do jogo: usam os slots 1 a 9 da primeira barra (SPEC-0022 FR-34). Os HUDs de F7 a F10 saíram dessas teclas e agora usam Ctrl+Shift; F11 fica como está.

## 3. Outros pontos de entrada de dev

Não são comandos digitados nem teclas; listados para serem encontrados. Os menus do Unity Editor ficam em [editor-tools.md](editor-tools.md).

| Ferramenta | Como é usada | Spec | Status |
|---|---|---|---|
| Auto-login de dev | Ao iniciar, faz login, escolhe um servidor e um personagem sem mostrar as telas de entrada. As credenciais vêm das prefs do editor ou de um `dev-login.json` fora do repositório, nunca do repositório; sem elas, a tela de login aparece. Se o PIN precisar ser digitado, ou o login desistir, as telas assumem; depois de uma queda não há novo login automático. | 0001 FR-15, 0023 FR-20 | implemented |
| Sonda de rede | O player iniciado com `-uninarok-probe <mode>` executa uma sonda de rede. | 0001 | implemented |
| Sandbox de entidades | Uma cena que gera unidades em células do mapa com um painel (gerar, giros de cabeça e corpo, carga de estresse). | 0009 | implemented |

## 4. Regras para adicionar a este documento

- Adicione a linha no mesmo commit do código; um comando implemented que falta aqui é um defeito.
- Um comando ou tecla de dev está ausente das builds de release (CLAUDE.md); um comando de jogo (seção 1.2) não está. Uma spec diz qual é qual em seu FR; este documento lista o que o FR produziu.
- Um comando é a primeira palavra e seus argumentos: mantenha o nome curto, em minúsculas, um comando por assunto; responda com uma linha.
- O FR da spec diz para que serve a ferramenta; este documento diz como digitá-la. Onde divergirem, corrija o que estiver errado no mesmo commit.

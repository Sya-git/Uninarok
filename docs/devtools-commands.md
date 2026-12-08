# Comandos e ferramentas de desenvolvimento

A referência única dos comandos digitados (`/…`, `@…`, `#…`) e de tudo que existe apenas no editor e em builds de desenvolvimento: comandos de dev, teclas de debug e outros pontos de entrada de dev. A seção 1.2 contém os **comandos de cliente do jogo** (pertencem a todas as builds); todo o resto aqui é apenas de dev. Não pertence a nenhuma spec; toda spec que adiciona um comando ou tecla de dev adiciona sua linha aqui **no mesmo commit do código** (CLAUDE.md, documentos de referência). Uma build de release não tem nenhuma das partes exclusivas de dev (CLAUDE.md, código exclusivo de dev; a guarda é `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, ou um `defineConstraints` em nível de assembly para `Uninarok.World.Dev`).

**Status:** `implemented` = no código hoje; `planned` = em uma spec Draft ou Approved, ainda não codificado. Uma linha planned pode ser alterada livremente até que sua spec seja implementada.

## 1. Linha de comando de dev

Pressione **Enter** no jogo para abri-la (a entrada do personagem próprio fica pausada enquanto ela está aberta), digite uma linha, Enter a executa, Escape a fecha. A primeira palavra escolhe o comando; o restante é o texto de argumentos. Uma resposta (ou um erro como `unknown command: x`) aparece por alguns segundos. Os comandos são registrados em `DevCommandLine` (`Add`, `AddWithArguments`); uma spec adiciona os seus a partir de sua classe de ferramentas de dev, chamada de `WorldDevTools.Attach`.

### 1.1 Prefixos

| Prefixo | Significado |
|---|---|
| `/name args` | Um comando de cliente: um comando de jogo (seção 1.2) ou um comando de dev (seções 1.3 a 1.6). |
| `@name args` | Um comando de servidor Hercules, também uma funcionalidade do jogo; a linha é enviada como mensagem de chat (SPEC-0010 FR-20). Exige um personagem em jogo. Ainda não documentado comando a comando: vale a lista do próprio servidor. |
| `#name args` | Igual a `@`, para os comandos `#` do servidor. |

### 1.2 Comandos de cliente do jogo (SPEC-0010; toda build)

Estes são comandos de jogo, não ferramentas de dev. Hoje são registrados apenas na linha de comando de dev, portanto existem somente no editor e em builds de desenvolvimento; tornar a linha de comando e estes comandos disponíveis em builds de release ainda não está especificado.

| Comando | Faz | Status |
|---|---|---|
| `/doridori` | Giro de cabeça: para a direita se estiver à esquerda, senão para a esquerda (uma mudança por comando). | implemented (apenas em builds de dev até agora) |
| `/bangbang` | Corpo um passo no sentido horário, cabeça reta. | implemented (apenas em builds de dev até agora) |
| `/sit` | Senta; digitado de novo, levanta. Não existe `/stand`. | implemented (apenas em builds de dev até agora) |

### 1.3 Personagem próprio, apenas dev (SPEC-0010)

| Comando | Faz | Status |
|---|---|---|
| `/drop` | Lista o inventário de dev (itens por id e quantidade). | implemented |
| `/drop <item> [amount]` | Solta esse item como se arrastado para fora do inventário; a quantidade padrão é 1. | implemented |

### 1.4 Combate (SPEC-0011)

| Comando | Faz | Status |
|---|---|---|
| `/noctrl` | Alterna "um clique simples ataca sem parar" durante a sessão; imprime o novo estado. | implemented |

### 1.5 Efeitos (SPEC-0012)

| Comando | Faz | Status |
|---|---|---|
| `/effect <path> [loop]` | Toca o efeito no personagem próprio. | implemented |
| `/effect <path> <x> <y> [loop]` | Toca-o em uma célula. O caminho pode conter espaços (interpretado a partir do fim) e pode estar entre aspas. | implemented |
| `/effect <path> [<x> <y>] [on=<unidade>] [other=<unidade ou x,y>] [hits=<n>] [loop]` | Como acima, escolhendo a âncora (`on`), a outra ponta (`other`, para projéteis; `self` é o personagem próprio) e o número de golpes. `<unidade>` é `self` ou o id de servidor de uma unidade à vista (senão: "unit <id> not in sight" e nada toca); `x,y` é uma célula; `<n>` vai de 1 a 999 (padrão 1). As opções vêm em qualquer ordem depois do caminho e da célula; com `on=`, a âncora é a unidade, mesmo que uma célula também seja dada. | implemented |
| `/effect <pasta>/ [<x> <y>] [on=…] [other=…] [hits=<n>] [loop]` | Um caminho terminado em `/` toca todo asset do catálogo sob a pasta, com o mesmo contexto, e informa a contagem. | implemented |
| `/effect stop` | Para todo efeito que as ferramentas de dev iniciaram. Um caminho chamado `stop` deve estar entre aspas. | implemented |

### 1.6 Som (SPEC-0013 e SPEC-0016)

Os nomes passam pelo catálogo de sons (sem distinção de maiúsculas, qualquer barra, com ou sem `.wav`). `<category>` é `effects`, `units`, `ui` (e `music` quando a SPEC-0016 for implementada) ou `master` onde indicado. As mudanças de configuração feitas aqui duram a sessão; o asset de configurações de som nunca é escrito.

| Comando | Faz | Status |
|---|---|---|
| `/sound <name>` | Toca esse som no personagem próprio. Os nomes podem estar entre aspas. Imprime `playing <key> (priority n)`, ou o motivo de não tocar (som desconhecido, sem personagem). | implemented (0013) |
| `/sound <name> <x> <y>` | Toca-o em uma célula; recusado sem mapa ou com uma célula fora do mapa. | implemented (0013) |
| `/volume <category\|master> <0..1>` | Define o volume desse mixer. `0` é mudo. Imprime o novo valor. | implemented (0013); `music` adicionado pela 0016 |
| `/soundrange <both-ears> <full-pan> <silent>` | Define as três distâncias espaciais, em células. Exige both-ears < full-pan ≤ silent, senão é recusado com o motivo. | implemented (0013) |
| `/soundrange reset` | Volta às distâncias, ao decaimento e ao formato de mistura das configurações. | implemented (0013) |
| `/soundfalloff linear\|<x:y> <x:y> …` | Decaimento do volume com a distância (x, y de 0 a 1; pelo menos dois pontos, x crescente). Os sons em reprodução o seguem na hora. | implemented (0013) |
| `/soundblend linear\|<x:y> <x:y> …` | Formato da mistura espacial com a distância, mesmos argumentos. | implemented (0013) |
| `/soundpreload <name> …` | Pede um preload dessas cues e mantém seu handle (escopo de sessão). Um nome desconhecido recusa a linha inteira. | implemented (0013) |
| `/soundrelease` | Libera os preloads abertos com `/soundpreload`. | implemented (0013) |
| `/soundload on\|off` | Carga sintética: 300 fontes em movimento e 64 requisições por frame; `off` a remove. | implemented (0013) |
| `/music <name or number>` | Toca essa faixa de música (um número é o número do mp3). | planned (0016) |
| `/music stop` | Para a música. | planned (0016) |

### 1.7 Skills (SPEC-0015)

Apenas dev. Os comandos agem sobre as skills que o servidor deu ao personagem (a lista própria); `@skpoint` é um comando de GM e exige uma conta GM no servidor (R14 do plano).

| Comando | Faz | Status |
|---|---|---|
| `/skill <id ou nome> [nível]` | Escolhe a skill como se fosse pela barra: de unidade ou de chão, fica armada (clique no alvo); de si mesmo, o pedido sai na hora. A chave é o id, o `IdName` com ou sem prefixo (`SM_BASH`, `BASH`) ou o nome sem espaços (`magnumbreak`), sem diferenciar maiúsculas, e só entre as skills aprendidas. Nível ausente ou `0`: o aprendido; maior que o aprendido é recusado (`level 11 above learned 10`). Nome ambíguo lista os `IdName` possíveis; desconhecido diz `unknown skill`. | implemented (0015) |
| `/skills` | Abre ou fecha a janela de skills (uGUI): as do job do personagem e as dos jobs-pai, com ícone, nome, nível aprendido, SP, alcance e tipo. `Learn` (ativo só quando o servidor deixa subir a skill) envia `@skpoint 1` e depois `UPGRADE_SKILL`; `-`/`+` escolhem o nível (1 até o aprendido) e `Use` o usa, com o resultado na linha. As linhas são refeitas quando a lista de skills ou o job muda. | implemented (0015) |

## 2. Teclas de debug

Cada uma alterna uma leitura em texto (e, para F9, o desenho no mapa). Uma tecla por ferramenta; uma spec que adiciona uma tecla usa a próxima livre nesta tabela.

| Tecla | Leitura | Spec | Status |
|---|---|---|---|
| F7 | Skills: skills próprias com cooldowns, skill armada e estado do uso, cast próprio e bloqueio de andar, delay, unidades de skill à vista, últimas recusas e os últimos 20 eventos de skill como chegaram (cast, uso, golpe, chão, unidades, recusa), com os valores dos pacotes. | 0015 | implemented |
| F8 | Som: sons em reprodução com distância, valores de curva, configurações da fonte, prioridade; contadores; preloads; cues carregadas; lista sob demanda; volumes do mixer; memória residente. | 0013 | implemented |
| F9 | Mundo: toda entidade (id, tipo, célula, estado), estimativa do horário do servidor e round trip, caminho próprio e a célula do servidor do personagem próprio. | 0010 | implemented |
| F10 | Combate: golpes recebidos e o estado de combate do personagem próprio. | 0011 | implemented |
| F11 | Efeitos: efeitos ativos com local, quantidade de partes e idade. | 0012 | implemented |

## 3. Outros pontos de entrada de dev

Não estão na linha de comando nem em uma tecla; listados para serem encontrados.

| Ferramenta | Como é usada | Spec | Status |
|---|---|---|---|
| Auto-login de dev | Ao iniciar, faz login, escolhe um servidor e um personagem sem UI. As credenciais vêm das prefs do editor ou de um `dev-login.json` fora do repositório, nunca do repositório. | 0001 FR-15 | implemented |
| Sonda de rede | O player iniciado com `-uninarok-probe <mode>` executa uma sonda de rede. | 0001 | implemented |
| Sandbox de entidades | Uma cena que gera unidades em células do mapa com um painel (gerar, giros de cabeça e corpo, carga de estresse). | 0009 | implemented |
| Listagem de dados de skills | Menu do editor `Tools/Ragnarok/Skills/Print Skill Data Listing`: constrói os dados de skills e imprime a listagem no console; não escreve nenhum asset. Apenas editor (ausente de toda build). | 0014 FR-9 | implemented |
| Inventário de caminhos do rustnarok | Menu do editor `Tools/Ragnarok/Skills/Update Rustnarok Path Inventory`: lê os `*.rs` da cópia local do rustnarok e regrava `docs/specs/0014-skill-data/rustnarok-paths.md` só quando o conteúdo muda; sem a cópia ou os dados de trabalho, um aviso e nada é escrito. Apenas editor (ausente de toda build). | 0014 FR-12 | implemented |
| Lista de conferência visual de skills | Menu do editor `Tools/Ragnarok/Skills/Update Visual Check List`: regrava `docs/specs/0014-skill-data/visual-check.md` mesclando o arquivo existente; se a mesclagem não é válida, cita as linhas e não escreve. Apenas editor (ausente de toda build). | 0014 FR-12 | implemented |
| Visualizador de dados de skills | Menu do editor `Tools/Ragnarok/Skills/Skill Data Viewer`: uma janela somente leitura com uma aba por tabela (skills, jobs, motions, effects, skill effects, messages, constants, report), um filtro (id, nome, job, origem) e um alternador "only to check"; uma skill selecionada mostra seus jobs, motions, refs de efeito e o arquivo e a linha de autoria de cada valor. Constrói os dados ao abrir e em Refresh; não escreve nenhum asset. Apenas editor (ausente de toda build). | 0014 FR-9 | implemented |

## 4. Regras para adicionar a este documento

- Adicione a linha no mesmo commit do código; um comando implemented que falta aqui é um defeito.
- Um comando ou tecla de dev está ausente das builds de release (CLAUDE.md); um comando de jogo (seção 1.2) não está. Uma spec diz qual é qual em seu FR; este documento lista o que o FR produziu.
- Um comando é a primeira palavra e seus argumentos: mantenha o nome curto, em minúsculas, um comando por assunto; responda com uma linha.
- O FR da spec diz para que serve a ferramenta; este documento diz como digitá-la. Onde divergirem, corrija o que estiver errado no mesmo commit.

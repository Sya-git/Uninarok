# SPEC-0043: Cenas de entrada

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-12-15 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0001](../0001-networking-core/spec.md) (auto-login de dev, FR-15), [SPEC-0006](../0006-rsw-map-scene/spec.md) (cenas de mapa), [SPEC-0010](../0010-world-session/spec.md) (entrada no mapa), [SPEC-0023](../0023-game-entry/spec.md) (telas de entrada) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

Hoje o build tem uma só cena, `Bootstrap`. Ela guarda o login real (telas da SPEC-0023) e também o auto-login de desenvolvimento e as ferramentas de dev. Um build de release carrega, por isso, objetos de dev cujo código não existe nele (item do BACKLOG), e não há uma entrada limpa para o jogador. Decisão do responsável: `Bootstrap` passa a ser a cena de desenvolvimento, e uma nova cena de login comum é a entrada do release.

## 2. Objetivos

1. O release entra por uma cena sem nada de desenvolvimento.
2. O desenvolvedor continua entrando direto no mapa, pela cena `Bootstrap`.
3. As duas cenas mostram as mesmas telas e se comportam igual, exceto pelo que é de dev.

## 3. Fora de escopo

- Telas de entrada, PIN, seleção e carregamento: SPEC-0023. Esta spec só decide em qual cena elas vivem.
- Conteúdo, comandos `@`/`#` e janelas de dev: ficam como estão (SPEC-0001, 0010 e demais); só mudam de cena se necessário. Os comandos `/` não são de dev e não mudam.
- Novas telas, mudança de aparência e mudança de rede.
- Voltar ao login a partir do jogo (SPEC-0024).

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Implementado, ou com aceite do dono pendente (ver tasks.md).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | A cena `Bootstrap` é a cena de desenvolvimento: tem as telas de entrada, o auto-login de dev (com suas credenciais e o slot do personagem) e as ferramentas de dev. Ela só existe no editor e em builds de desenvolvimento. | No editor, `Bootstrap` com credenciais de dev configuradas chega ao mapa sem mostrar as telas. Sem credenciais, para no login. | Implementado |
| FR-2 | M | Existe uma cena de login comum, `Assets/Scenes/Login.unity`, sem auto-login de dev, sem credenciais e sem ferramentas de dev, onde o jogador digita usuário e senha. É a cena de entrada do build de release. | Abrir só essa cena mostra a tela de login. Nenhum comando `@` ou `#`, tecla de debug ou HUD de dev responde. Os comandos `/` de jogo (como `/sit`, `/doridori`, `/bangbang`) funcionam no jogo a partir dela. | Implementado |
| FR-3 | M | Os Build Settings de release listam só a cena de login comum (`Assets/Scenes/Login.unity`), e ela é a primeira. `Bootstrap` não entra em build de release. Um build de desenvolvimento pode listar as duas, com `Bootstrap` como primeira. | Um build de release iniciado abre no login. Nele, `Bootstrap` não existe. No editor, abrir `Bootstrap` dá login automático e ferramentas de dev; um build de desenvolvimento, se existir, abre em `Bootstrap`. | Implementado; aceite do dono pendente |
| FR-4 | M | As duas cenas usam os mesmos assets de tela e skins (UXML, USS, `FrontSkin`, `UiSkin`). Alterar um deles muda as duas cenas, sem copiar assets. | Mudar um estilo ou um UXML aparece nas duas cenas. Nenhum asset de tela está duplicado. | Implementado |
| FR-5 | M | A cena de login comum tem tudo o que o jogo precisa para ir do login ao mapa e jogar, exceto o que é de dev: telas de entrada, conexão, carregamento de mapa, câmera, entrada de teclado e mouse, interface do jogo, som e música. Nenhuma tela ou sistema falta nela em relação a `Bootstrap`. | Comparando as duas cenas, o que existe em `Bootstrap` e falta no login é só o que a FR-6 lista como de dev. | Implementado |
| FR-6 | M | Tudo o que é de dev (auto-login, credenciais, sondas, comandos `@` e `#`, teclas de debug, janelas e HUDs de dev) vive só em `Bootstrap`, atrás da guarda `#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD`, e está ausente do release. Nenhuma cena de release referencia um componente de dev. | Um build de release não contém o código de dev, e carregar sua cena de login não registra script ausente. Um build de desenvolvimento a partir de `Bootstrap` tem as ferramentas. Os comandos `/` não são de dev: são de release e existem nas duas cenas. | Implementado |
| FR-7 | M | Nenhuma credencial é commitada em nenhuma das duas cenas. As de dev vêm só das prefs do editor ou de um arquivo local fora do repositório. | Procurar usuário e senha de dev nos arquivos das cenas não acha nada. | Implementado |
| FR-8 | M | A partir da cena de login comum, o fluxo completo funciona: login, lista de servidores, PIN quando pedido, seleção ou criação de personagem, carregamento e entrada no mapa. | Num Hercules local, em build de release, o jogador digita usuário e senha e chega ao mapa do personagem, andando e vendo o mundo. | Implementado; aceite do dono pendente |
| FR-9 | M | A partir de `Bootstrap`, o mesmo fluxo funciona de duas formas: pelo auto-login de dev, que o conduz até o mapa, e pelas telas, digitando à mão quando não há credenciais configuradas. | As duas formas chegam ao mesmo mapa e estado de jogo que a FR-8. | Implementado; aceite do dono pendente |
| FR-10 | M | Depois de escolher o personagem, o mapa carrega do mesmo jeito a partir de qualquer das duas cenas: a cena do mapa entra por cima da cena de entrada, que continua viva (rede, câmera, interface, som). Trocas de mapa seguintes (warp) fazem o mesmo. | Entrando por uma cena ou pela outra, o mapa é o mesmo, o warp para outro mapa funciona e a conexão continua. | Implementado; aceite do dono pendente |
| FR-11 | M | Queda de conexão, expulsão ou erro (SPEC-0023 FR-18) leva ao login na mesma cena em que o jogador está, sem janelas, sons ou unidades da sessão anterior e sem novo login automático. | Fechar o servidor no meio do jogo mostra o aviso e depois o login, nas duas cenas. | Implementado; aceite do dono pendente |
| FR-12 | S | As cenas e a regra de qual entra em cada build ficam listadas em `docs/editor-tools.md` (ou onde o plano disser), para o desenvolvedor saber por qual abrir. | O documento diz qual cena abre em cada situação. | Implementado |

## 5. Critérios de sucesso

- Um build de release, com a cena de login comum como única cena, vai do login ao mapa num Hercules local e volta ao login após queda de conexão.
- O mesmo build não tem script ausente, nem código ou objetos de dev.
- No editor, `Bootstrap` com auto-login continua levando ao mapa como hoje.
- Os testes existentes de entrada passam sem servidor, e cada cena é aberta nos testes sem erros.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406. Mapas são carregados por Addressables, de forma aditiva (SPEC-0010).
- A guarda de dev é a do projeto, `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, e é a única.
- Esta spec resolve o item do BACKLOG sobre `DevAutoLogin` em cena de release e a falha de compilação do build sem dev que ele esconde, só no que toca as cenas de entrada.
- Como evitar a duplicação do que as cenas têm em comum é decisão do plano.

## 7. Perguntas em aberto

| # | Pergunta | Bloqueia |
|---|---|---|

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|

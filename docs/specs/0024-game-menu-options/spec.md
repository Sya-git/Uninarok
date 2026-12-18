# SPEC-0024: Menu do jogo e opções

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0022](../0022-chat/spec.md) (comandos `/`, emotes, digitação), [SPEC-0023](../0023-game-entry/spec.md) (seleção de personagem), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, `Esc`), [SPEC-0011](../0011-combat/spec.md) (aviso de morte, barras, miss, `/noctrl`), [SPEC-0012](../0012-effects/spec.md) (efeitos, tremor), [SPEC-0013](../0013-audio/spec.md) e [SPEC-0016](../0016-music/spec.md) (volumes), [SPEC-0015](../0015-skills/spec.md) (mira, `Shift`), [SPEC-0009](../0009-unit-display/spec.md) (câmera), [SPEC-0020](../0020-hotbar/spec.md) (teclas das barras) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

`Esc` abre o menu do jogo. Dele o jogador volta à seleção de personagem, sai, ajusta jogo, vídeo, áudio e atalhos de teclado. Quando o personagem morre, o mesmo menu oferece voltar ao ponto de retorno.

## 2. Objetivos

1. O jogador sai do personagem ou do jogo com segurança.
2. O jogador ajusta o cliente e as escolhas continuam valendo.
3. O jogador troca as teclas de atalho.

## 3. Fora de escopo

- Skins, replay e IA de homúnculo e mercenário.
- Opções do original que não entram: aura, névoa, sombras, ocultar jogadores e invocações, snaps, atalhos rápidos de mouse, comparação de itens.
- Recusar trocas, chat ou amizades por opção.
- O menu de botões da tela (SPEC-0025).

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | Cada `Esc` faz só uma coisa, nesta ordem: sai do campo de texto em uso; cancela a mira de skill; fecha a janela ou conversa da frente (SPEC-0018 FR-3); abre ou fecha o menu. | Com uma janela aberta, o primeiro `Esc` a fecha e o segundo abre o menu. | Implementado |
| FR-2 | M | O menu usa os botões do cliente original: configurações de jogo, de vídeo, de áudio e de atalho, selecionar personagem, sair do jogo e continuar. Com ele aberto o mundo segue rodando. A engrenagem do menu da tela abre este mesmo menu, como o `Esc`. | Continuar e `Esc` fecham o menu; a engrenagem o abre. | Implementado |
| FR-3 | M | Selecionar personagem leva à seleção (SPEC-0023), sem novo login, sem nada da sessão do mapa. | Voltar, escolher outro personagem e entrar funciona. | Implementado |
| FR-4 | M | Sair do jogo encerra a sessão no servidor e fecha o cliente. | O personagem some para os outros jogadores. | Implementado |
| FR-5 | M | Quando o servidor recusa sair ou voltar (até 10 s após lutar), um aviso diz para esperar e o jogo continua. | Sair logo após apanhar mostra o aviso. | Implementado |
| FR-6 | M | Ao morrer, o menu aparece sozinho como aviso de morte (SPEC-0011 FR-8): voltar ao ponto de retorno, selecionar personagem, sair e continuar. `Esc` o fecha e o reabre. Uma ressurreição o fecha. | Morto, voltar ao ponto de retorno põe o personagem vivo no ponto salvo. | Implementado |
| FR-7 | S | Morto e com um item de ressurreição própria (Token de Siegfried), o menu mostra também `Ressuscitar`. | Usar o botão levanta o personagem no lugar e consome o item. | Implementado |
| FR-8 | M | As configurações de jogo ligam e desligam: efeitos de skill e item, tremor de tela, `miss` e barra de HP dos monstros. Tudo vem ligado. | Sem efeitos, uma skill causa dano sem desenhar o efeito. | Implementado |
| FR-9 | M | As preferências de controle são: atacar sem `Ctrl`, curar monstros sem `Shift` e prender o mouse na janela. Vêm desligadas. | Com atacar sem `Ctrl`, um clique simples ataca sem parar. | Implementado |
| FR-10 | S | Uma opção de zoom afastado deixa a câmera ir mais longe que o normal. | Ligada, a roda do mouse mostra uma área maior. | Implementado |
| FR-11 | M | O vídeo oferece resolução e tela cheia ou janela, aplicadas ao confirmar. Se o jogador não mantiver a mudança em 15 s, volta a anterior. | Escolher uma resolução e não confirmar restaura a antiga. | Implementado |
| FR-12 | M | O áudio tem uma barra de volume e um liga/desliga para cada categoria (geral, música, ambiente, efeitos, unidades e interface) e a opção de silenciar sem foco (SPEC-0016 FR-6). A mudança se ouve na hora. | Música desligada não afeta os efeitos sonoros. | Implementado |
| FR-13 | M | Opções e atalhos são lembrados neste computador e valem desde a tela de login. Cada janela restaura seus padrões, após confirmação. | Reabrir o jogo mantém o volume escolhido. | Implementado |
| FR-14 | S | Os comandos `/effect`, `/quake`, `/miss`, `/monsterhp`, `/nc` (`/noctrl`), `/ns` (`/noshift`), `/bgm`, `/sound`, `/bv 0-127` e `/v 0-127` mudam as mesmas opções, avisam o novo estado e existem em build de release. `/bgm` e `/bv` atuam em música; `/sound` e `/v`, em efeitos. | `/nc` digitado no jogo muda a opção na janela. | Implementado |
| FR-15 | M | A janela de atalhos lista ação e tecla em três abas: barras de atalhos, interface (janelas e ações do personagem) e emotes. Só aparecem ações que o jogo tem. | As teclas mostradas são as que funcionam. | Implementado |
| FR-16 | M | O jogador escolhe uma ação e pressiona a nova tecla ou combinação. `Esc` cancela. Teclas reservadas são recusadas. Tecla já usada pede confirmação e sai da outra ação. | Mudar o slot 1 para outra tecla faz ela usar a skill. | Implementado |
| FR-17 | M | A tecla nova vale em todo o jogo, inclusive nos tooltips. | O tooltip do slot mostra a tecla nova. | Implementado |
| FR-18 | S | `Alt+O` abre as configurações de jogo sem passar pelo menu (a engrenagem da tela é o menu do `Esc`, não este atalho). As janelas de opções seguem a SPEC-0018. | `Alt+O` abre e fecha a janela. | Implementado |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador troca de personagem, morre e volta ao ponto de retorno, muda volumes, resolução e uma tecla, reabre o jogo e tudo continua.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Menu e janelas abertos e parados não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- O tempo de espera para sair (FR-5) é do servidor.
- FR-6 amplia o aviso de dois botões da SPEC-0011.
- As teclas das specs anteriores (SPEC-0020 FR-1 e as de cada janela) passam a ser os padrões remapeáveis.
- `/effect` e `/sound` são do jogador (FR-14): os comandos de desenvolvimento com esses nomes mudam de nome.
- O original mostra só `Música` e `Som`. Aqui há uma barra por categoria, porque as categorias já existem separadas.
- Fonte: browiki (cliente atual LATAM). `Esc` abre o menu com as janelas `Configurações do Jogo` e `Teclas de Atalho`; as configurações ajustam música, efeitos sonoros, efeitos gráficos, idioma e skin. Comandos `/v n` e `/bv n` (0-127), `/bgm`, `/sound`, `/effect`, `/quake`, `/miss`, `/monsterhp`, `/nc` e `/ns` batem com o FR-14. Imagens de referência: `https://media.browiki.org/thumb/0/0a/Settingwnd.png/350px-Settingwnd.png` (configurações), `https://media.browiki.org/thumb/3/31/Hotkeyteclas.png/350px-Hotkeyteclas.png` (atalhos) e `https://media.browiki.org/0/0a/ESCbutau.png` (menu `Esc`).
- Idioma e skin do original ficam fora (seção 3). `F10`-`F12`, `Alt+Q`, `Alt+Home` e `Alt+End` do original não entram aqui; o que já existe segue as specs de origem.
- Não confirmados (irowiki fora do ar, HTTP 521): botões de cada estado do menu, saída sem confirmação, teclas reservadas, confirmação de vídeo (o original pede reinício) e `Alt+O`. Valem como padrões deste texto até o responsável conferir com as imagens acima.
- O aviso de morte da SPEC-0011 já existe e já fecha e reabre com `Esc` (prioridade mais baixa da pilha); FR-1 e FR-6 o ampliam, sem criar outro.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|

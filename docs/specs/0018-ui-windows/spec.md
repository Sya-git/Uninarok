# SPEC-0018: Base de janelas

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-12-08 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0010](../0010-world-session/spec.md) (sessão, input, cursor), [SPEC-0002](../0002-ro-import-foundation/spec.md) (importação de imagens) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

O jogo não tem uma base de janelas. Sem ela, cada tela resolveria sozinha arrasto, aparência e input. Esta spec cria uma base única para as janelas do jogo.

## 2. Objetivos

1. Toda janela se comporta da mesma forma.
2. A interface tem a aparência do cliente original.

## 3. Fora de escopo

- O conteúdo de qualquer janela do jogo.
- O comportamento de minimizar (cada janela define o seu), redimensionar janelas, janela de opções, remapear teclas.

## 4. Requisitos

**M** = deve, **S** = deveria.

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | Uma janela tem barra de título e botão de fechar, e pode mostrar um botão de minimizar, cujo efeito é definido por ela. É arrastada pelo título, a menos que ela desligue isso, e nunca sai da tela, nem quando muda de tamanho. Um clique a traz para a frente. Sair do jogo fecha todas. | Arrastar além da borda para na borda. Uma janela com o arrasto desligado não se move pelo título. Clicar numa janela coberta a mostra por cima. Voltar à seleção de personagem não deixa janela aberta. |
| FR-2 | S | A posição de cada janela é lembrada neste computador. | Mover, fechar o jogo e voltar mostra a janela no mesmo lugar. |
| FR-3 | M | `Esc` fecha a janela da frente, uma por vez. | Com duas janelas abertas, cada `Esc` fecha uma. |
| FR-4 | M | Janelas, botões e slots usam as imagens do cliente original, importadas dos dados do cliente. Imagem ausente vira um quadro simples, com um aviso. | Uma janela tem título e botões do cliente original. Sem uma imagem, ela continua utilizável. |
| FR-5 | M | A interface escala junto com a altura da tela (100% em 1080p), sem distorcer, com um mínimo de 100%. Uma configuração do projeto multiplica essa escala (padrão 1). | Em 4K tudo tem o dobro do tamanho de 1080p, e os cliques acertam. Em 720p fica em 100%. Em ultrawide nada estica. |
| FR-6 | M | Clique, arrasto e rolagem sobre a interface não chegam ao mundo nem à câmera. Atalhos de interface só valem dentro do jogo e nunca enquanto se digita. A moldura dos diálogos modais e a do menu de contexto são declaradas em `UI/Window/Dialog.uxml` e `ContextMenu.uxml`. | Clicar numa janela não anda nem gira a câmera. `Esc` na linha de comando dev não fecha janelas. |
| FR-7 | M | Um ícone pode ser arrastado de um lugar da interface a outro e segue o cursor. Só arrasta o que a tela marca como arrastável (por exemplo itens e skills). O destino aceita ou recusa. Soltar depois de arrastar não conta como clique. | Soltar num destino que recusa não muda nada. Um elemento não marcado não arrasta. Soltar um ícone sobre a própria origem não a clica. |
| FR-8 | M | Uma janela de exemplo, com ícones arrastáveis, abre por um comando dev, só no editor e em builds de desenvolvimento (ausente do release). O comando é listado em `docs/devtools-commands.md`. | O comando abre a janela. O build de release não o tem. |

## 5. Critérios de sucesso

- O responsável confirma o visual e o comportamento no jogo, com a janela de exemplo.
- Os testes rodam sem servidor.
- Janelas abertas e paradas não geram lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity. Interface em UI Toolkit.
- As imagens vêm de `texture/유저인터페이스/`, nos dados do cliente do responsável.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|

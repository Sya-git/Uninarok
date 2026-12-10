# Espaço de cor do projeto

## Decisão

**2026-12-10, dono:** o projeto inteiro passa de **Linear** para **Gamma** (solução 1 abaixo).

## Contexto

Na conferência visual das skills (SPEC-0014), os efeitos aditivos saíam mais fracos e esmaeciam mais devagar que nos GIFs de referência. O client original mistura as cores em gama; o Unity em Linear converte antes de misturar, e o mesmo alfa soma menos brilho sobre um fundo claro.

O defeito foi medido na Brandir Lança (`brandish2.str`, efeito 144), com a luminância média ao lado dos pés, sobre a cor do chão do GIF (165, 148, 130):

| Quadro do GIF | GIF | Linear | Mistura em gama |
|---|---|---|---|
| +150 ms | 252 / 240 | 191 / 192 | 233 / 237 |
| +60 ms | 225 / 229 | 163 / 162 | 180 / 176 |

O teste usou cópias temporárias dos shaders que convertiam a textura para gama num alvo sem sRGB. Nada do projeto foi mudado para ele.

## Opções avaliadas

| Opção | Ganho | Custo e consequências |
|---|---|---|
| **1. Projeto inteiro em Gamma** (escolhida) | Efeitos, sprites e UI misturam como o original; sem código de renderização próprio | A iluminação em tempo real de mapas e modelos muda e pode precisar de ajuste; HDR e pós-processo ficam menos corretos; as conferências visuais aprovadas em Linear precisam ser refeitas |
| 2. Linear, com os efeitos num buffer em gama (Renderer Feature do URP) | Só os efeitos mudam | Duas cópias de tela cheia por quadro (estimativa de 0,1 a 0,3 ms no desktop, mais no mobile); decalques de chão continuariam em Linear; depende de MSAA, HDR e da API do URP; esforço médio a alto |
| 3. Correção só no shader `RoEffect` | Pouco trabalho | Só fica certa sobre fundo escuro; precisa de calibragem por medição |

Nas opções 1 e 2 aparece a borda quadrada de alguns brilhos (a cauda de alfa da textura), que pede limpeza (`AlphaFloor` na entrada, ou a textura).

## Como voltar atrás

Mudar `Project Settings > Player > Color Space` para `Linear` e desfazer o commit que fez a troca (ele leva junto os ajustes de iluminação e de alfa feitos para Gamma). O Unity reimporta os assets afetados. Se a volta for para manter os efeitos fiéis, a opção 2 é o caminho.

## O que foi feito

Preenchido ao fim da troca.

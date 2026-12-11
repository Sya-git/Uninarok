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

2026-12-10, na branch `fix/0014-visual-check`:

- **Troca** (TASKS-0012 T21.1, PLAN-0012 D68): `m_ActiveColorSpace` 0; o Unity desliga junto `m_LightsUseLinearIntensity`. Nenhuma textura reimportou e nenhum shader ou código convertia cor; as texturas mantêm a flag sRGB (sem efeito em Gamma, certa se voltar a Linear). Os testes de render dão o mesmo que em Linear.
- **Sombra das unidades** (TASKS-0009 T12.1, PLAN-0009 D41): alfa 0x80, o valor do ACT; o 0,69 era a compensação de Linear.
- **Borda quadrada dos brilhos** (TASKS-0012 T21.2, PLAN-0012 D69): só apareceu na Brandir Lança; cinco texturas BMP com o gradiente aceso na borda ganham borda esmaecida pelo importador (lista `EdgeFade` em `effect-textures.json`).
- **Reconferência** (TASKS-0014 T22.1): nove skills do Cavaleiro e seis das primeiras classes; brilho e alfa dos efeitos agora como nos GIFs. As diferenças que sobraram não são do espaço de cor e estão no BACKLOG.
- **Iluminação dos mapas** (TASKS-0006 T9.1 e fase 10, PLAN-0006 D20 e D21): o owner escolheu limitar a luz como o cliente. Terreno e modelos usam o shader `Uninarok/RoLit` (o Simple Lit do URP com `albedo · min(1, ambiente + difusa · sol)` por canal; sombras em tempo real mantidas, sem baking do RO). Luminância média do chão só (modelos desligados), antes → depois, e a textura pura (luz = 1): prontera 237,6 → 212,8 (textura 212,8), izlude 213,6 → 189,0 (189,0), prt_fild08 120,9 → 122,8 (124,9), iz_int 36,3 → 36,2. Onde a soma passava de 1 o chão é agora a cor da textura, como no cliente. Ainda difere: as sombras dos modelos no chão claro de prontera e izlude ficam fracas (na sombra a soma é cerca de 0,9, contra 1 ao sol), porque no cliente a sombra do chão vem do lightmap do GND, que não usamos; a luz é por pixel e não por vértice. **Dono (2026-12-10):** as sombras fracas ficam como estão.

Ficou pior com Gamma: HDR e pós-processo, se usados um dia, ficam menos corretos. O chão claro demais de prontera e izlude foi resolvido pelo `Uninarok/RoLit` (acima).

# SPEC-0019: Janela de skills

| | |
|---|---|
| **Status** | Approved |
| **Created** | 2026-12-06 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0018](../0018-ui-windows/spec.md) (janelas, aparência, input), [SPEC-0015](../0015-skills/spec.md) (lista de skills, uso), [SPEC-0014](../0014-skill-data/spec.md) (catálogo), [SPEC-0010](../0010-world-session/spec.md) (sessão, cursor), [SPEC-0008](../0008-sprite-catalog/spec.md) (ícones), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

Em build de release ninguém aprende nem usa uma skill: só as ferramentas dev da SPEC-0015 fazem isso. Esta spec dá ao jogador a janela de skills.

## 2. Objetivos

1. O jogador vê, aprende e usa suas skills em build de release.

## 3. Fora de escopo

- Comportamento e aparência das janelas: SPEC-0018.
- Regras de uso, alcance, delay e recusa: SPEC-0015.
- Barra de atalhos: SPEC-0020.
- Árvore de pré-requisitos, descrições e tooltips de skills.

## 4. Requisitos

**M** = deve, **S** = deveria.

| ID | Pri | Requisito | Aceitação (observável) |
|---|---|---|---|
| FR-1 | M | `Alt+S` abre e fecha a janela de skills. Ela lista as skills do job e dos jobs anteriores: ícone, nome, nível aprendido (vazio se 0) e SP. | Um swordsman vê as skills de novice e de swordsman. |
| FR-2 | M | A janela mostra os pontos de skill que o servidor envia, sem calculá-los. Lista e pontos se atualizam sem reabrir. | Após aprender, o valor é igual ao de `@stats`. |
| FR-3 | M | O botão `+` fica habilitado na skill que pode subir, enquanto há pontos. Um clique pede ao servidor um nível (`0x0112`). O nível só muda com a resposta. | Com 0 pontos nenhum `+` está habilitado. Um clique em Bash gera um só pedido. |
| FR-4 | M | Algumas skills permitem escolher um nível menor que o aprendido, conforme os dados do cliente. Nelas, a janela tem setas para escolher de 1 ao aprendido, começando no aprendido. As outras usam sempre o aprendido, sem setas. | Fire Bolt tem as setas. Endure e Warp Portal não. |
| FR-5 | M | Duplo clique numa skill ativa aprendida a usa no nível escolhido, como na SPEC-0015. Passivas não têm uso. | Endure é usada na hora. Fire Bolt com nível 3 escolhido arma o cursor e lança o 3. |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: um novice sobe de nível, aprende skills pela janela e as usa.
- O responsável confirma o visual no jogo.
- Os testes rodam sem servidor.
- Com a janela aberta e parada, a interface não gera lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406 (Hercules). Interface em UI Toolkit.
- A interface não envia nem recebe pacotes: mostra o estado do jogo e repassa os pedidos do jogador.
- Na troca de mapa o servidor não reenvia os pontos de skill (`clif.cpp`, `connect_new`).
- A escolha de nível vem do campo `bSeperateLv` dos dados de skills do cliente, que o catálogo da SPEC-0014 ainda não guarda; esta spec o acrescenta.
- As ferramentas dev da SPEC-0015 continuam como estão.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|

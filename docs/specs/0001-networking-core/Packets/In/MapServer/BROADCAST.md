# BROADCAST

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_BROADCAST` |
| **ID do pacote** | `0x009A` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_broadcast` (verificado em 2026-12-14, SPEC-0022 T1.3). Captura: não |
| **Aloca** | pacote frio: aloca seu texto |

**Uso no Hercules:** Enviado por `clif_broadcast` (`@kami`, `@kamib`, `announce`, Guerra do Emperium, `loudhailer`).

**Descrição:** Anúncio sem fonte, no chat e no topo da tela (SPEC-0022 FR-13, FR-14).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x009A`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| Text | texto | n bytes | Texto em Windows-1252 terminado em NUL, com um prefixo de cor opcional de 4 bytes. |

**Leitura:** pacote variável; `Text` é o restante do payload até o primeiro NUL (`WireText.ReadString`).

| Prefixo | Origem no Hercules | Cor (`0xRRGGBB`) |
|---|---|---|
| (nenhum) | `BC_YELLOW`, `@kami` | `FFFF00` |
| `blue` | `BC_BLUE`, `@kamib` | `00FFFF` |
| `ssss` | `BC_WOE` | `FFC800` |
| `micc` | `BC_MEGAPHONE`, `loudhailer` | `FFFFFF` |

As cores são uma escolha do cliente; o Hercules só envia o prefixo. O prefixo não faz parte de `Text`. No `micc`, o `loudhailer` põe depois do prefixo o nome (24 bytes) e a cor (6 caracteres hexadecimais) antes da mensagem; esse cabeçalho ainda não é lido (ver `docs/specs/BACKLOG.md`).

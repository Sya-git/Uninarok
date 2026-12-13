# IDENTIFY_LIST

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ITEMIDENTIFY_LIST` |
| **ID do pacote** | `0x0177` |
| **Tamanho declarado** | Variável (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_item_identify_list` (verificado em 2026-12-13, SPEC-0026 T1.3). Captura: não |
| **Aloca** | sim: o array `Indices` |

**Uso no Hercules:** Resposta ao pedido da skill `MC_IDENTIFY`. Sem item não identificado, nada é enviado.

**Descrição:** Itens do inventário que podem ser identificados.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0177`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| Indices | `ushort[]` | 2 por item | Slot mais 2 de cada item, até o fim do pacote. |

**Leitura:** `Indices` na ordem do fio; um resto ímpar é erro.

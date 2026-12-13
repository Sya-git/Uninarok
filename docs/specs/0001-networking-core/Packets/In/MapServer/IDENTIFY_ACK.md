# IDENTIFY_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ACK_ITEMIDENTIFY` |
| **ID do pacote** | `0x0179` |
| **Tamanho declarado** | 5 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_item_identified` (verificado em 2026-12-13, SPEC-0026 T1.3). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Depois de `0x0178` ou `0x0A35`. No cancelamento da lista o Hercules responde com índice `0xFFFF` e resultado `1`; o rAthena não responde.

**Descrição:** Resultado de uma identificação.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0179`. |
| Index | `ushort` | 2 bytes | Slot do inventário mais 2. |
| Result | `byte` | 1 byte | `0`: identificado. |

**Leitura:** leia todos os campos; termina com `Remaining == 0`.

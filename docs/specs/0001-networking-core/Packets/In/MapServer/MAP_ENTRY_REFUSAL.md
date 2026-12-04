# MAP_ENTRY_REFUSAL

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_REFUSE_ENTER` |
| **ID do pacote** | `0x0074` |
| **Tamanho declarado** | 3 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; `clif_authrefuse`, `clif.cpp` (3 bytes) |
| **Aloca** | não |

**Uso no Hercules:** Enviado pelo Hercules quando uma tentativa de conexão ao servidor de mapa é recusada.

**Descrição:** Informa que o servidor de mapa recusou a tentativa de conexão do cliente.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0074`. |
| ErrorCode | `byte` | 1 byte | Código de recusa. O Hercules documenta os valores 0–4 para divergência de cliente, divergência de ID ou estados de cliente móvel. |

**Leitura:** `ErrorCode` é o único byte de payload após o ID do pacote.

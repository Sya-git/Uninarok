# SERVER_HEARTBEAT_RESPONSE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_TIME` |
| **ID do pacote** | `0x007F` |
| **Tamanho declarado** | 6 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; `clif_notify_time`, `clif.cpp` (tick de 4 bytes no offset 2) Servidor real 2026-11-17 (Hercules compilado para 20220406): decodificado a partir das capturas `Login/Character/Map-20261117-124252.bin` sem sobra (`RealCaptureDecodeTests`). |
| **Aloca** | não |

**Uso no Hercules:** Enviado pelo Hercules em resposta a um pedido de horário do cliente.

**Descrição:** Devolve o valor atual do tick do servidor de mapa.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x007F`. |
| ServerTimestamp | `uint` | 4 bytes | Tick atual do servidor devolvido em resposta a um pedido de horário. |

**Leitura:** resposta a `HEARTBEAT_REQUEST` (0x0360). Não é `0x0188`, que o Hercules usa para `ZC_ACK_ITEMREFINING`.

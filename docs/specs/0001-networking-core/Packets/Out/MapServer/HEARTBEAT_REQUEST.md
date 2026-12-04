# HEARTBEAT_REQUEST

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQUEST_TIME2` (`CZ_REQUEST_TIME` em versões de pacotes mais antigas) |
| **ID do pacote** | `0x0360` |
| **Tamanho declarado** | 6 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `clif->pTickSend` (offset 2) registrado em 0x0360 em `packets_shuffle_main.h` Servidor real 2026-11-17 (Hercules compilado para 20220406): aceito pelo servidor durante um login completo até o mapa e 62 s em jogo (`Captures/`). |
| **Aloca** | não |

**Nota sobre o ID do pacote:** `0x0360` (20220406); legado `0x007E`

**Uso no Hercules:** O Hercules trata este pedido como `0x0360` para PACKETVER 20220406; versões mais antigas usam `0x007E`.

**Descrição:** Pede o valor do tick do servidor e inclui o tick do cliente.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0360` para PACKETVER 20220406, ou o legado `0x007E`. |
| ClientTimestamp | `uint` | 4 bytes | Valor do tick do cliente. |

**Serialização:** o pedido ativo em 20220406 é `0x0360` (verificado em `packets_shuffle_main.h`); `0x0187` é o ping do servidor de personagem, não um pacote do servidor de mapa. Resposta: `SERVER_HEARTBEAT_RESPONSE` (0x007F).

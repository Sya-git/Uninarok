# CHARACTER_SERVER_PING

| | |
|---|---|
| **Direção** | Cliente para o servidor de personagem |
| **Nome do pacote no Hercules** | `CH_PING` (comentário "client keep-alive packet (every 12 seconds)" em `char.cpp`) |
| **ID do pacote** | `0x0187` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm (a cada 12 segundos enquanto conectado ao servidor de personagem) |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `char_parse_char_ping` em 0x0187 em `char.cpp` |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `chr->parse_char_ping`. Evita que a conexão atinja `stall_time` (60 s em `conf/common/socket.conf`) enquanto o jogador permanece na tela de seleção de personagem.

**Descrição:** Keepalive do servidor de personagem. Não é um pacote do servidor de mapa: o keepalive do mapa é `HEARTBEAT_REQUEST` (0x0360).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0187`. |
| AccountId | `uint` | 4 bytes | ID da conta recebido no login (`ACCEPT_LOGIN`). |

**Serialização:** `WireSize = 6`. Enviado a cada 12 segundos por `CharacterManager.Tick` enquanto o fluxo está em um estado do servidor de personagem; para ao sair dele.

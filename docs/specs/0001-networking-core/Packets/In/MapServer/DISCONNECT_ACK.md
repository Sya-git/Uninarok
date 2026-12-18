# DISCONNECT_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ACK_REQ_DISCONNECT` |
| **ID do pacote** | `0x018B` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com `packetLen(0x018b, 4)` do Hercules 2026.09 (`src/common/packets/packets2022_len_main.h`) e com `HerculesPacketTable.g.cs` (verificado em 2026-12-17, SPEC-0024 T1.2). Envio em `clif_disconnect_ack` (`clif.cpp:11878`, `WFIFOW(fd,0) = 0x18b`); sem handler de entrada em `packets.h`. Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_disconnect_ack` como resposta a `CZ_REQ_DISCONNECT` (`QUIT_GAME`): resultado 0 aceita a saída; resultado 1 recusa (luta recente, `prevent_logout`, ou personagem escondido).

**Descrição:** Resposta ao pedido de sair do jogo (SPEC-0024 FR-4, FR-5).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x018B`. |
| Result | `ushort` | 2 bytes | `0` aceito; `1` recusado. |

**Leitura:** leia `Result`; termina com `Remaining == 0`.

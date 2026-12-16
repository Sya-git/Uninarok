# STATUS_UP

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `clif->pStatusUp` (sem struct `CZ_*` no Hercules) |
| **ID do pacote** | `0x00BB` |
| **Tamanho declarado** | 5 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets_len`, verificado em 2026-12-15, SPEC-0027 T1.2); handler `clif->pStatusUp` (offsets 2 e 4) registrado para este ID em `packets.h`. Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_StatusUp`. O servidor responde com `STATUS_UP_ACK` (`0x00BC`) e depois envia o valor novo em `0x0141` (SPEC-0027 E5).

**Descrição:** Pede para subir um atributo, gastando pontos.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00BB`. |
| StatusId | `ushort` | 2 bytes | Id do atributo: `SP_STR` (13) a `SP_LUK` (18). |
| Amount | `byte` | 1 byte | Quantidade de pontos a gastar. |

**Escrita:** escreve exatamente `WireSize` (5) bytes. SPEC-0027 FR-8.

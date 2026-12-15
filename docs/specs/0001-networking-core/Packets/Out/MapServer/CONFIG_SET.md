# CONFIG_SET

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `clif->p_cz_config` (sem struct `CZ_*` no Hercules) |
| **ID do pacote** | `0x02D8` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets_len`, verificado em 2026-12-15, SPEC-0027 T1.2); handler `clif->p_cz_config` registrado para este ID em `packets.h`. Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_cz_config`. Não há resposta: o estado vem de `0x02DA` (`CONFIG_NOTIFY`), só com `display_config_messages & 0x20` (SPEC-0027 E6).

**Descrição:** Muda uma opção guardada no servidor. Usado para `Exibir Equip` (tipo 0).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02D8`. |
| Type | `uint` | 4 bytes | Tipo da opção; `0` é `Exibir Equip`. |
| Value | `uint` | 4 bytes | Valor da opção. |

**Escrita:** escreve exatamente `WireSize` (10) bytes. SPEC-0027 FR-10.

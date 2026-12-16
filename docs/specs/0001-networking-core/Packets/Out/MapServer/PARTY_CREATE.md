# PARTY_CREATE

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_MAKE_GROUP2` |
| **ID do pacote** | `0x01E8` |
| **Tamanho declarado** | 28 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pCreateParty2` registrado para este ID em `packets.h` (verificado em 2026-12-16, SPEC-0031 T1.6). Captura: não |
| **Aloca** | pacote frio: guarda o texto |

**Uso no Hercules:** Tratado por `clif_parse_CreateParty2` (offsets 2, 26 e 27). Responde com [PARTY_CREATE_ACK](../../In/MapServer/PARTY_CREATE_ACK.md).

**Descrição:** Cria um grupo (SPEC-0031 FR-2).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x01E8`. |
| Name | texto | 24 bytes | Nome do grupo. |
| Pickup | `byte` | 1 byte | Coleta de itens: 0 cada um, 1 grupo. |
| Share | `byte` | 1 byte | Divisão de itens: 0 individual, 1 compartilhada. |

**Escrita:** escreve exatamente `WireSize` (28) bytes. O nome é escrito em Windows-1252, cortado em 23 bytes e completado com zeros. SPEC-0031 FR-2.

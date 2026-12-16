# CONFIG_NOTIFY

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | sem struct (`clif_equpcheckbox`, escrita direta no buffer) |
| **ID do pacote** | `0x02DA` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets_len`, verificado em 2026-12-15, SPEC-0027 T1.4); layout de `clif.cpp` `clif_equpcheckbox`. Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado na entrada no mapa, só com `display_config_messages & 0x20` (SPEC-0027 E6).

**Descrição:** Estado inicial de `Exibir Equip`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02DA`. |
| ShowEquip | `byte` | 1 byte | `1` = outros jogadores podem ver o equipamento. |

**Leitura:** leia o byte; termina com `Remaining == 0`. SPEC-0027 FR-10.

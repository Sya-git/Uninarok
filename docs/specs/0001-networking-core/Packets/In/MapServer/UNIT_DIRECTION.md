# UNIT_DIRECTION

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_CHANGE_DIRECTION` |
| **ID do pacote** | `0x009C` |
| **Tamanho declarado** | 9 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_changed_dir` (verificado em 2026-11-22, SPEC-0010 T0.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_changed_dir`. Após o próprio `CHANGE_DIRECTION` de um jogador, vai para a área **sem** o jogador (`clif_parse_ChangeDir`, `AREA_WOS`); giros feitos pelo servidor (`unit_set_dir`) vão para a área.

**Descrição:** Uma unidade virou o corpo ou a cabeça.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x009C`. |
| UnitId | `uint` | 4 bytes | ID do objeto da unidade. |
| HeadDirection | `ushort` | 2 bytes | `0` reta, `1` direita (sentido horário), `2` esquerda (sentido anti-horário); `0` para unidades que não são jogadores. |
| Direction | `byte` | 1 byte | Direção do corpo, 0 a 7 (`UninarokDirection`). |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.

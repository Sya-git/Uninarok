# EXP_GAIN

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_EXP2` |
| **ID do pacote** | `0x0ACC` |
| **Tamanho declarado** | 18 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_displayexp` (sem struct) (verificado em 2026-11-22, SPEC-0011 T0.1). Captura: sim, SPEC-0010 `world-prt_fild08.bin` (16) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_displayexp` a partir de `pc_gainexp` a cada ganho, um pacote para a EXP base e um para a EXP de job (cada um apenas quando diferente de 0).

**Descrição:** EXP ganha pelo próprio personagem. Serve apenas para exibição; os totais vêm de `LONG_PARAMETER_CHANGE`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0ACC`. |
| UnitId | `uint` | 4 bytes | ID do próprio objeto. |
| Amount | `long` | 8 bytes | EXP ganha. |
| VarId | `ushort` | 2 bytes | `1` EXP base, `2` EXP de job. |
| Quest | `ushort` | 2 bytes | `1` EXP de quest (mostrada em outra cor), `0` caso contrário. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.

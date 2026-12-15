# STATUS_INITIAL

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `clif->initialstatus` (sem struct `ZC_*` no Hercules) |
| **ID do pacote** | `0x00BD` |
| **Tamanho declarado** | 44 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets_len`, verificado em 2026-12-15, SPEC-0027 T1.3); offsets de `clif_initialstatus` (`clif.cpp` 4087-4143). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_initialstatus` na entrada no mapa. Em seguida vêm `STATUS_VALUE` (`0x0141`) por atributo e `ATTACK_RANGE` (`0x013A`) (SPEC-0027 E3).

**Descrição:** Pontos livres, os seis atributos com o custo do próximo ponto e os valores de combate do próprio personagem.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00BD`. |
| Points | `short` | 2 bytes | Pontos de atributo livres. |
| Str, StrCost | `byte`, `byte` | 2 bytes | Valor de Str (limitado a 255) e custo do próximo ponto. |
| Agi, AgiCost | `byte`, `byte` | 2 bytes | Idem para Agi. |
| Vit, VitCost | `byte`, `byte` | 2 bytes | Idem para Vit. |
| Int, IntCost | `byte`, `byte` | 2 bytes | Idem para Int. |
| Dex, DexCost | `byte`, `byte` | 2 bytes | Idem para Dex. |
| Luk, LukCost | `byte`, `byte` | 2 bytes | Idem para Luk. |
| Atk | `ushort` | 2 bytes | `pc_leftside_atk`. |
| Atk2 | `ushort` | 2 bytes | `pc_rightside_atk`. |
| Matk | `ushort` | 2 bytes | `pc_rightside_matk`. |
| Matk2 | `ushort` | 2 bytes | `pc_leftside_matk`. |
| Def | `ushort` | 2 bytes | `pc_leftside_def`. |
| Def2 | `ushort` | 2 bytes | `pc_rightside_def`. |
| Mdef | `ushort` | 2 bytes | `pc_leftside_mdef`. |
| Mdef2 | `ushort` | 2 bytes | `pc_rightside_mdef`. |
| Hit | `ushort` | 2 bytes | `hit`. |
| Flee | `ushort` | 2 bytes | `flee`. |
| Flee2 | `ushort` | 2 bytes | `flee2 / 10`. |
| Crit | `ushort` | 2 bytes | `cri / 10`. |
| Aspd | `ushort` | 2 bytes | `amotion` (a exibição é calculada no cliente, plan §4.3). |
| plusASPD | `ushort` | 2 bytes | Sempre `0`; pulado. |

**Leitura:** leia os campos na ordem, pule `plusASPD`; termina com `Remaining == 0`. SPEC-0027 FR-8, FR-9.

# ITEM_SKILL

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_AUTORUN_SKILL` |
| **ID do pacote** | `0x0147` |
| **Tamanho declarado** | 39 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_item_skill` (verificado em 2026-12-13, SPEC-0026 T1.3). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado pelo script `itemskill` de um item, como a lupa (`itemskill MC_IDENTIFY,1`).

**Descrição:** Manda o cliente usar uma skill vinda de um item.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0147`. |
| SkillId | `ushort` | 2 bytes | ID da skill. |
| Type | `uint` | 4 bytes | `inf` da skill: tipo de alvo (`4`, no próprio personagem). |
| Level | `ushort` | 2 bytes | Nível da skill. |
| sp | `ushort` | 2 bytes | Custo de SP. Pulado. |
| range | `ushort` | 2 bytes | Alcance. Pulado. |
| name | `char[24]` | 24 bytes | Nome interno da skill. Pulado. |
| upFlag | `char` | 1 byte | O Hercules envia `0`. Pulado. |

**Leitura:** só `SkillId`, `Type` e `Level`; o resto é pulado.

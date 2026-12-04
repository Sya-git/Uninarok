# ATTACK_RANGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ATTACK_RANGE` |
| **ID do pacote** | `0x013A` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` (`PACKET_ZC_ATTACK_RANGE`) (verificado em 2026-11-22, SPEC-0011 T0.1). Captura: sim, SPEC-0010 `world-*.bin` (6, alcance 1 de mãos nuas) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_updatestatus` (`SP_ATTACKRANGE`) na entrada no mapa e quando o equipamento muda o alcance.

**Descrição:** O alcance de ataque básico do próprio personagem, em células.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x013A`. |
| Range | `short` | 2 bytes | Alcance de ataque em células (`currentAttRange`). |

**Leitura:** leia o campo; termina com `Remaining == 0`.

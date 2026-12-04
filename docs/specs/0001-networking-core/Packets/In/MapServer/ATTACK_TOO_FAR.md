# ATTACK_TOO_FAR

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ATTACK_FAILURE_FOR_DISTANCE` |
| **ID do pacote** | `0x0139` |
| **Tamanho declarado** | 16 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` (`PACKET_ZC_ATTACK_FAILURE_FOR_DISTANCE`) (verificado em 2026-11-22, SPEC-0011 T0.1). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_movetoattack` a partir de `unit_attack_timer_sub` quando o alvo do próprio personagem está fora de alcance. O servidor não leva um jogador andando até o alcance: o ataque é interrompido (SPEC-0011 §6).

**Descrição:** O ataque do próprio personagem foi recusado porque o alvo está longe demais. Traz as duas células como o servidor as vê e o alcance de ataque.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0139`. |
| TargetId | `uint` | 4 bytes | ID do objeto do alvo (`targetAID`). |
| TargetX | `short` | 2 bytes | Célula x do alvo no servidor. |
| TargetY | `short` | 2 bytes | Célula y do alvo no servidor. |
| X | `short` | 2 bytes | Célula x do próprio personagem no servidor. |
| Y | `short` | 2 bytes | Célula y do próprio personagem no servidor. |
| Range | `short` | 2 bytes | Alcance de ataque atual (`currentAttRange`). |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.

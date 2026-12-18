# UNIT_STATE_CHANGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_STATE_CHANGE` |
| **ID do pacote** | `0x0229` |
| **Tamanho declarado** | 15 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/packets_struct.h` `PACKET_ZC_STATE_CHANGE` (ramo `PACKETVER >= 7`) e em `src/map/clif.cpp` `clif_changeoption_target` (rathena: `src/map/packets_struct.hpp`, mesmo layout) (verificado em 2026-12-18, SPEC-0028 T8.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_changeoption_target` quando as opções de uma unidade mudam (camuflagem, esconder, cavalgar e semelhantes) e para quem a unidade acabou de entrar em visão. Para unidade disfarçada, o servidor envia dois pacotes: um com o ID negativo e as opções reais, outro com as opções `OPTION_INVISIBLE`. O `0x0119` (opção de 16 bits) é só de PACKETVER anterior a 7 e não é enviado em 20220406.

**Descrição:** Informa o estado da unidade. O cliente usa `EffectState` (bits `OPTION_*`); um NPC com o bit de camuflagem ligado não é desenhado nem recebe clique (SPEC-0028 FR-13).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0229`. |
| UnitId | `uint` | 4 bytes | ID do objeto da unidade. |
| BodyState | `ushort` | 2 bytes | Estado do corpo (`opt1`). Não usado. |
| HealthState | `ushort` | 2 bytes | Estado de saúde (`opt2`). Não usado. |
| EffectState | `int` | 4 bytes | Opções da unidade (`option`, bits `OPTION_*`). |
| Karma | `byte` | 1 byte | Karma do jogador (`isPKModeON`; 0 para NPC). Não usado. |

**Leitura:** leia os campos em ordem, little-endian; termina com `Remaining == 0`. Payload mais curto lança `PacketFormatException`.

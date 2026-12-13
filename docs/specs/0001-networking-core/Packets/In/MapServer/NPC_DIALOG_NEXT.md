# NPC_DIALOG_NEXT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_WAIT_DIALOG` |
| **ID do pacote** | `0x00B5` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/packets_struct.h` `PACKET_ZC_WAIT_DIALOG` e `clif.cpp` `clif_scriptnext` (verificado em 2026-12-13, SPEC-0028 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_scriptnext` para o comando de script `next`.

**Descrição:** Pede o botão Avançar. O cliente responde com `0x00B9`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00B5`. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.

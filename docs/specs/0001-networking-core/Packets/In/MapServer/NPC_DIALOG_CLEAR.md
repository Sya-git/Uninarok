# NPC_DIALOG_CLEAR

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `packet_script_clear` (sem nome `ZC_` no fonte) |
| **ID do pacote** | `0x08D6` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/packets_struct.h` `packet_script_clear` e `clif.cpp` `clif_scriptclear` (verificado em 2026-12-13, SPEC-0028 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_scriptclear` para o comando de script `mesclear`.

**Descrição:** Esvazia o texto da caixa sem esperar o botão Avançar.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x08D6`. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.

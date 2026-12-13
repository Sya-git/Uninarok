# NPC_DIALOG_CLOSE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_CLOSE_DIALOG` |
| **ID do pacote** | `0x00B6` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_scriptclose` (sem struct) (verificado em 2026-12-13, SPEC-0028 T1.4). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_scriptclose` para os comandos de script `close` e `close2`.

**Descrição:** Pede o botão Fechar. O cliente responde com `0x0146`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00B6`. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.

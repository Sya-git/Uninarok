# NPC_INPUT_NUMBER

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_OPEN_EDITDLG` |
| **ID do pacote** | `0x0142` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_scriptinput` (escrita direta no buffer, sem struct) (verificado em 2026-12-13, SPEC-0028 T1.5). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_scriptinput` para o comando de script `input` com variável numérica.

**Descrição:** Pede um número ao jogador. O cliente responde com `0x0143`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0142`. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.

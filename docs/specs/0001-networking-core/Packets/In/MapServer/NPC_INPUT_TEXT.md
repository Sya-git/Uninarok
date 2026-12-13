# NPC_INPUT_TEXT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_OPEN_EDITDLGSTR` |
| **ID do pacote** | `0x01D4` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_scriptinputstr` (escrita direta no buffer, sem struct) (verificado em 2026-12-13, SPEC-0028 T1.5). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_scriptinputstr` para o comando de script `input` com variável de texto.

**Descrição:** Pede um texto ao jogador. O cliente responde com `0x01D5`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x01D4`. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC; o Hercules manda 0 quando o pedido é do megafone. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.

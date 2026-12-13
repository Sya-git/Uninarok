# CHARACTER_DELETE_CANCEL

| | |
|---|---|
| **Direção** | Cliente para o servidor de personagem |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x082B` |
| **Tamanho declarado** | 6 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID, tamanho e layout conferem com `char_delete2_cancel` em `src/char/char.cpp` e com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-12-13). Captura: não |
| **Aloca** | não |

**Descrição:** Cancela a exclusão agendada. Resposta: `0x082C`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x082B`. |
| CharId | `int` | 4 bytes | Personagem do pedido. |

**Serialização:** escreve 6 bytes na ordem da tabela.

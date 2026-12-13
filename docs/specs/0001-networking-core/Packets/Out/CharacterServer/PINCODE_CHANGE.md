# PINCODE_CHANGE

| | |
|---|---|
| **Direção** | Cliente para o servidor de personagem |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x08BE` |
| **Tamanho declarado** | 14 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID, tamanho e layout conferem com `pincode_change` em `src/char/pincode.cpp` e com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-12-13). Captura: não |
| **Aloca** | não |

**Descrição:** Troca o PIN.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x08BE`. |
| AccountId | `int` | 4 bytes | ID da conta. |
| OldPin | `char[4]` | 4 bytes | PIN atual, embaralhado com a seed da sessão. |
| NewPin | `char[4]` | 4 bytes | PIN novo, embaralhado com a seed da sessão. |

**Serialização:** escreve 14 bytes na ordem da tabela. Os campos de PIN têm exatamente 4 bytes, sem terminador NUL.

# CHARACTER_DELETE_ACCEPT

| | |
|---|---|
| **Direção** | Cliente para o servidor de personagem |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x0829` |
| **Tamanho declarado** | 12 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID, tamanho e layout conferem com `char_delete2_accept` em `src/char/char.cpp` e com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-12-13). Captura: não |
| **Aloca** | não |

**Descrição:** Pede a exclusão definitiva, depois de vencido o prazo. Resposta: `0x082A`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0829`. |
| CharId | `int` | 4 bytes | Personagem do pedido. |
| BirthDate | `char[6]` | 6 bytes | Data de nascimento da conta, `AAMMDD`. |

**Serialização:** escreve 12 bytes na ordem da tabela. O nascimento tem exatamente 6 bytes, sem terminador NUL.

# CHARACTER_SLOT_MOVE

| | |
|---|---|
| **Direção** | Cliente para o servidor de personagem |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x08D4` |
| **Tamanho declarado** | 8 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID, tamanho e layout conferem com `char_parse_char_move_character` em `src/char/char.cpp` e com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-12-13). Captura: não |
| **Aloca** | não |

**Descrição:** Move um personagem para outro slot; se o destino estiver ocupado, os dois trocam de lugar.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x08D4`. |
| FromSlot | `ushort` | 2 bytes | Slot atual do personagem. |
| ToSlot | `ushort` | 2 bytes | Slot de destino. |
| Unused | `ushort` | 2 bytes | Sempre 0. |

**Serialização:** escreve 8 bytes na ordem da tabela.

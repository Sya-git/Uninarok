# CHARACTER_SLOT_MOVED

| | |
|---|---|
| **Direção** | Servidor de personagem para o cliente |
| **Nome do pacote no Hercules** | `HC_ACK_CHANGE_CHARACTER_SLOT` |
| **ID do pacote** | `0x0B70` |
| **Tamanho declarado** | variável (`Size = -1`); o Hercules e o rAthena enviam 8 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID, tamanho e layout conferem com `char_change_character_slot_ack` em `src/char/char.cpp` e com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-12-13). Captura: não |
| **Aloca** | não |

**Descrição:** Resposta à mudança de slot (`0x08D4`). No sucesso o Hercules envia em seguida os dados dos personagens.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0B70`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total do pacote (8). |
| Result | `ushort` | 2 bytes | 0 sucesso, 1 falha. |
| Unused | `ushort` | 2 bytes | Não armazenado. O Hercules envia 0; o rAthena envia as mudanças de slot restantes. |

**Leitura:** O construtor recebe os bytes do payload após o cabeçalho de comprimento variável de quatro bytes.

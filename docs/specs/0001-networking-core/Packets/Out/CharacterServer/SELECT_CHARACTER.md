# SELECT_CHARACTER

| | |
|---|---|
| **Direção** | Cliente para o servidor de personagem |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x0066` |
| **Tamanho declarado** | 3 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não Servidor real 2026-11-17 (Hercules compilado para 20220406): aceito pelo servidor durante um login completo até o mapa e 62 s em jogo (`Captures/`). |
| **Aloca** | não |

**Descrição:** Seleciona um slot de personagem.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0066`. |
| Slot | `byte` | 1 byte | Índice do slot de personagem a selecionar. |

**Serialização:** escreve 3 bytes na ordem da tabela.

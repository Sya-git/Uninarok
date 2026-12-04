# HASH_CHALLENGE_REQUEST

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_REQ_HASH` |
| **ID do pacote** | `0x01DB` |
| **Tamanho declarado** | 2 bytes, fixo |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Registrado e processado; o servidor de login gera e envia um desafio de hash.

**Descrição:** Pede o desafio de hash do servidor de login.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x01DB`. |

**Tratamento no Hercules:** O servidor de login gera um desafio de 12 a 15 bytes e responde com `AC_ACK_HASH`.

# HASH_CHALLENGE

| | |
|---|---|
| **Direção** | Servidor de login para o cliente |
| **Nome do pacote no Hercules** | `AC_ACK_HASH` |
| **ID do pacote** | `0x01DC` |
| **Tamanho declarado** | Variável; o cabeçalho mínimo tem 4 bytes |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | pacote frio: pode alocar (arrays); veja a nota de leitura |

**Uso no Hercules:** Enviado pelo servidor de login em resposta a `CA_REQ_HASH`.

**Descrição:** Devolve o desafio de hash do servidor de login em resposta a `CA_REQ_HASH`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x01DC`. |
| PacketLength | `int16` | 2 bytes | Comprimento total do pacote, incluindo este cabeçalho. |
| Secret | `byte[]` | Variável | Bytes do desafio. Atualmente o Hercules gera de 12 a 15 bytes. |

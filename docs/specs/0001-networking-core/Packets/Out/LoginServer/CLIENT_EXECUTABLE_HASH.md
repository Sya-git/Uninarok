# CLIENT_EXECUTABLE_HASH

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_EXE_HASHCHECK` |
| **ID do pacote** | `0x0204` |
| **Tamanho declarado** | 18 bytes, fixo |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Registrado e processado; o handler copia o hash para a sessão de login.

**Descrição:** Envia o hash MD5 de 16 bytes do executável do cliente.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x0204`. |
| HashValue | `byte[16]` | 16 bytes | Hash MD5 do executável do cliente. |

**Tratamento no Hercules:** O servidor de login copia o hash para o campo de hash do cliente da sessão.

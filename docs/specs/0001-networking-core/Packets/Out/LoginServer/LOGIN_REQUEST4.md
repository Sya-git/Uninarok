# LOGIN_REQUEST4

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_LOGIN4` |
| **ID do pacote** | `0x027C` |
| **Tamanho declarado** | 60 bytes, fixo |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Registrado e processado pelo servidor de login; `MacAddress` é atualmente ignorado.

**Descrição:** Pedido de login baseado em MD5 que também carrega o endereço MAC do cliente.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x027C`. |
| Version | `uint32` | 4 bytes | Versão do cliente. |
| Id | array de bytes fixo | 24 bytes | Nome de usuário da conta. |
| PasswordMd5 | `byte[16]` | 16 bytes | Digest MD5 da senha. |
| ClientType | `uint8` | 1 byte | Tipo de cliente. |
| MacAddress | array de bytes fixo | 13 bytes | Campo de endereço MAC. O parser de login do Hercules atualmente deixa este campo sem uso. |

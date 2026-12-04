# LOGIN_REQUEST3

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_LOGIN3` |
| **ID do pacote** | `0x01FA` |
| **Tamanho declarado** | 48 bytes, fixo |
| **Status** | documented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Registrado e processado pelo servidor de login; `ClientInfo` é atualmente ignorado.

**Descrição:** Pedido de login baseado em MD5 com um byte adicional de informações do cliente.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x01FA`. |
| Version | `uint32` | 4 bytes | Versão do cliente. |
| Id | array de bytes fixo | 24 bytes | Nome de usuário da conta. |
| PasswordMd5 | `byte[16]` | 16 bytes | Digest MD5 da senha. |
| ClientType | `uint8` | 1 byte | Tipo de cliente. |
| ClientInfo | `uint8` | 1 byte | Índice de informações do cliente; o Hercules o documenta como um índice no arquivo de informações do cliente, com 10 somado quando a linha de comando contém `pc`. O parser de login atualmente o deixa sem uso. |

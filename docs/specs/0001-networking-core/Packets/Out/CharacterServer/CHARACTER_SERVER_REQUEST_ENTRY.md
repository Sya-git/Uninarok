# CHARACTER_SERVER_REQUEST_ENTRY

| | |
|---|---|
| **Direção** | Cliente para o servidor de personagem |
| **Nome do pacote no Hercules** | sem constante nomeada no código-fonte do Hercules |
| **ID do pacote** | `0x0065` |
| **Tamanho declarado** | 17 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não Servidor real 2026-11-17 (Hercules compilado para 20220406): aceito pelo servidor durante um login completo até o mapa e 62 s em jogo (`Captures/`). |
| **Aloca** | não |

**Descrição:** Pede entrada no servidor de personagem usando as credenciais de login e os atributos da conta.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0065`. |
| AccountId | `uint` | 4 bytes | Identificador da conta. |
| AuthCode | `int` | 4 bytes | Código de autenticação recebido durante o login. |
| UserLevel | `uint` | 4 bytes | Nível de usuário da conta. |
| Reserved | bytes preenchidos com zero | 2 bytes | Escritos como zeros. Seu significado não é especificado. |
| Sex | `byte` | 1 byte | Valor do sexo da conta. |

**Serialização:** escreve 17 bytes na ordem da tabela.

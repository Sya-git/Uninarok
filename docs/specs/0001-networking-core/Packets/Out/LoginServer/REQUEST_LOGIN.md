# REQUEST_LOGIN

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_LOGIN` |
| **ID do pacote** | `0x0064` |
| **Tamanho declarado** | 55 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não Servidor real 2026-11-17 (Hercules compilado para 20220406): aceito pelo servidor durante um login completo até o mapa e 62 s em jogo (`Captures/`). |
| **Aloca** | não |

**Nota sobre o ID do pacote:** `0x0064` (`LOGIN`)

**Uso no Hercules:** Registrado e processado pelo servidor de login como o pedido de login padrão por credenciais.

**Descrição:** Envia as credenciais da conta, a versão de pacotes do cliente e o tipo de cliente para iniciar o login.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0064`. |
| PacketVersion | `uint` | 4 bytes | Valor de `ProtocolInfo.PacketVersion` (20220406). |
| AccountName | string de bytes fixa | 24 bytes | Nome da conta, preenchido com bytes zero ou truncado para a largura fixa. |
| AccountPassword | string de bytes fixa | 24 bytes | Senha da conta, preenchida com bytes zero ou truncada para a largura fixa. |
| ClientType | `byte` | 1 byte | Tipo de cliente; o Hercules o armazena sem interpretá-lo. Padrão `ProtocolInfo.DefaultClientType` (o caractere `'0'`, como o protótipo enviava). |

**Serialização:** escreve 55 bytes na ordem da tabela; os bytes de texto não usados são zero.

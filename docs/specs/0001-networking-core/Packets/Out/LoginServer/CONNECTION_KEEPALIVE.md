# CONNECTION_KEEPALIVE

| | |
|---|---|
| **Direção** | Cliente para o servidor de login |
| **Nome do pacote no Hercules** | `CA_CONNECT_INFO_CHANGED` |
| **ID do pacote** | `0x0200` |
| **Tamanho declarado** | 26 bytes, fixo |
| **Status** | documented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Registrado e aceito como sinal de keep-alive; o handler não processa seus campos.

**Descrição:** Pacote de keep-alive do cliente, usado para indicar que a conexão continua ativa.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x0200`. |
| Id | array de bytes fixo | 24 bytes | Nome de usuário da conta associada à conexão. |

**Tratamento no Hercules:** O handler de login aceita este pacote sem processar mais nenhum campo.

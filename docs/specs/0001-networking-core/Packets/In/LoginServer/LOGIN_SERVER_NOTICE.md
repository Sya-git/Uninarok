# LOGIN_SERVER_NOTICE

| | |
|---|---|
| **Direção** | Servidor de login para o cliente |
| **Nome do pacote no Hercules** | `SC_NOTIFY_BAN` |
| **ID do pacote** | `0x0081` |
| **Tamanho declarado** | 3 bytes, fixo |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não Servidor real 2026-11-17 (Hercules compilado para 20220406): decodificado a partir das capturas `Login/Character/Map-20261117-124252.bin` sem sobra (`RealCaptureDecodeTests`). |
| **Aloca** | não |

**Uso no Hercules:** Enviado pelo servidor de login ao informar erros/estado da conexão.

**Descrição:** Notifica o cliente de um erro ou estado da conexão com o servidor de login.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x0081`. |
| ErrorCode | `uint8` | 1 byte | Motivo da conexão/estado; o Hercules usa `1` para servidor fechado e `8` quando o servidor ainda reconhece o login anterior. |

**Nota de compatibilidade:** O Hercules identifica `0x0081` como `SC_NOTIFY_BAN` e define um pacote de 3 bytes. Não é o `LOGIN_REFUSAL` de 23 bytes (`0x006A`); o cliente trata ambos, e `REFUSE_LOGIN_3`, como recusas de login.

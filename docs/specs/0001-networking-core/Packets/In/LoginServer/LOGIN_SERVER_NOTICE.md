# LOGIN_SERVER_NOTICE

| | |
|---|---|
| **Direção** | Servidor de login, de personagem ou de mapa para o cliente |
| **Nome do pacote no Hercules** | `SC_NOTIFY_BAN` |
| **ID do pacote** | `0x0081` |
| **Tamanho declarado** | 3 bytes, fixo |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não Servidor real 2026-11-17 (Hercules compilado para 20220406): decodificado a partir das capturas `Login/Character/Map-20261117-124252.bin` sem sobra (`RealCaptureDecodeTests`). |
| **Aloca** | não |

**Uso no Hercules:** Enviado pelos três servidores (`lclif`, `chr->authfail_fd`, `clif->authfail_fd`) ao encerrar a sessão: servidor fechado, login duplicado, expulsão.

**Descrição:** Notifica o cliente de que a sessão acabou. Em qualquer servidor o `NetworkFlow` fecha a conexão na hora e encerra o fluxo com `FailureCode.RemoteClosed` e `ReasonSource.ServerNotice` (SPEC-0023 plano 4.3): `Disconnected` no jogo, `Failed` antes disso.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `int16` | 2 bytes | Identificador do pacote `0x0081`. |
| ErrorCode | `uint8` | 1 byte | Motivo da conexão/estado; o Hercules usa `1` para servidor fechado e `8` quando o servidor ainda reconhece o login anterior. |

**Nota de compatibilidade:** O Hercules identifica `0x0081` como `SC_NOTIFY_BAN` e define um pacote de 3 bytes. Não é o `LOGIN_REFUSAL` de 23 bytes (`0x006A`); o `0x0081` não é uma recusa de login.

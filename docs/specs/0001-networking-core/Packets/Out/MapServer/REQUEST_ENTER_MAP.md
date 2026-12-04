# REQUEST_ENTER_MAP

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_ENTER2` |
| **ID do pacote** | `0x0436` |
| **Tamanho declarado** | 23 bytes, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). O servidor real compilado para 20220406 aceita este layout de 23 bytes (veja o achado abaixo). Captura: não; handler `clif->pWantToConnection` offsets 2, 6, 10, 18, 22 at 0x0436 in `packets_shuffle_main.h` Servidor real 2026-11-17 (Hercules compilado para 20220406): aceito pelo servidor durante um login completo até o mapa e 62 s em jogo (`Captures/`). |
| **Aloca** | não |

**Uso no Hercules:** Interpretado pelo Hercules como o pedido de conexão do cliente ao servidor de mapa para `PACKETVER 20220406`.

**Descrição:** Pede entrada no servidor de mapa usando os valores de conta, personagem, autenticação e timestamp.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Identificador do pacote `0x0436`. |
| AccountId | `uint` | 4 bytes | Identificador da conta. |
| CharId | `int` | 4 bytes | Identificador do personagem. |
| AuthCode | `int` | 4 bytes | Código de autenticação. |
| Reserved | `byte[4]` | 4 bytes | Preenchimento nos offsets 14–17 do pacote embaralhado de 20220406; o Hercules lê o tick do cliente a partir do offset 18. |
| Timestamp | `uint` | 4 bytes | Valor do tick do cliente. |
| Sex | `byte` | 1 byte | Valor do sexo da conta. |

**Achado em servidor real (2026-11-17), resolvido:** um servidor de mapa compilado para um `PACKETVER` mais antigo (o `bin/map-server.exe` desatualizado, cuja tabela de pacotes é o bloco do Hercules para versões até `20210616`) lê `0x0436` como a forma de 19 bytes (`Timestamp` em 14, `Sex` em 18). Ao receber o layout de 23 bytes abaixo, consumiu 19 bytes e desconectou nos 4 restantes. Um servidor compilado para `PACKETVER 20220406` (o `build/map-server.exe` mais novo) aceita o layout de 23 bytes abaixo: do login ao mapa levou 113 ms e a sessão ficou em jogo por 62 s. O cliente, portanto, exige um servidor compilado para 20220406.

**Serialização:** offsets no pacote embaralhado de 20220406: `AccountId` 2, `CharId` 6, `AuthCode` 10, `Reserved` 14 a 17 (escreva zeros), `Timestamp` 18, `Sex` 22; verificado contra `packets_shuffle_main.h`. O pacote tem 23 bytes; omitir a região reservada dessincroniza o servidor.

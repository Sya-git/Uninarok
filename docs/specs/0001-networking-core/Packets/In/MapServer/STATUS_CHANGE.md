# STATUS_CHANGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | struct `packet_status_change` |
| **ID do pacote** | `0x0983` |
| **Tamanho declarado** | 29 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | documented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; layout de `packets_struct.h` (`packet_status_change`) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_status_change` e relacionados.

**Descrição:** Um efeito de estado (buff, debuff, alteração de estado) começa ou termina em uma unidade, com o tempo restante.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| index | `short` | 2 bytes | ID do ícone de estado (`SI_*`). |
| AID | `uint` | 4 bytes | ID da unidade. |
| state | `byte` | 1 byte | `1` início, `0` fim. |
| Total | `uint` | 4 bytes | Duração total (ms). |
| Left | `uint` | 4 bytes | Duração restante (ms). |
| val1 | `int` | 4 bytes | Valor de estado 1. |
| val2 | `int` | 4 bytes | Valor de estado 2. |
| val3 | `int` | 4 bytes | Valor de estado 3. |

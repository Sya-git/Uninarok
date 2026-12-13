# UNIT_NAME_ACK_NPC

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ACK_REQNAMEALL_NPC` |
| **ID do pacote** | `0x0ADF` |
| **Tamanho declarado** | 58 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-12-12). Captura: não; layout de `packets_struct.h` (`PACKET_ZC_ACK_REQNAMEALL_NPC`) |
| **Aloca** | não |

**Uso no Hercules:** Enviado pelos `clif_*name_ack` de unidades que não são jogadores (NPC, monstro comum, pet e companheiros). Jogadores são respondidos com [`ZC_ACK_REQNAMEALL`](UNIT_NAME_ACK.md) (`0x0A30`).

**Descrição:** Resposta a `REQUEST_UNIT_NAME` para uma unidade que não é jogador. O cliente usa só o ID e o nome.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| gid | `int` | 4 bytes | ID do objeto consultado. Se vier negativo, o cliente usa o valor positivo. |
| groupId | `int` | 4 bytes | Ignorado pelo cliente. |
| name | string ASCII fixa | 24 bytes | Nome da unidade. |
| title | string ASCII fixa | 24 bytes | Ignorado pelo cliente. |

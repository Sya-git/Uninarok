# UNIT_NAME_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ACK_REQNAMEALL` (`ZC_ACK_REQNAMEALL2`) |
| **ID do pacote** | `0x0A30` |
| **Tamanho declarado** | 106 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; layout de `packets_struct.h` (`PACKET_ZC_ACK_REQNAMEALL`) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_pcname_ack`. Unidades que não são jogadores são respondidas com [`ZC_ACK_REQNAMEALL_NPC`](UNIT_NAME_ACK_NPC.md) (`0x0ADF`, 58 bytes).

**Descrição:** Resposta a `REQUEST_UNIT_NAME` para um jogador: nome mais os nomes do grupo, da guild e do cargo na guild.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| gid | `int` | 4 bytes | ID do objeto consultado. Negativo para o próprio personagem disfarçado; o cliente usa o valor positivo. |
| name | string ASCII fixa | 24 bytes | Nome do personagem. |
| party_name | string ASCII fixa | 24 bytes | Nome do grupo (vazio se não houver). |
| guild_name | string ASCII fixa | 24 bytes | Nome da guild (vazio se não houver). |
| position_name | string ASCII fixa | 24 bytes | Cargo na guild (vazio se não houver). |
| title_id | `int` | 4 bytes | ID do título. |

# UNIT_HP

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | struct `packet_monster_hp` |
| **ID do pacote** | `0x0977` |
| **Tamanho declarado** | 14 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | documented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; layout de `packets_struct.h` (`packet_monster_hp`) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_monster_hp_bar` somente sob `#if PACKETVER >= 20120404 && PACKETVER < 20131223` (`mob.cpp`). **Nunca enviado em PACKETVER 20220406**: o HP do monstro vem em `UNIT_MOVE_ENTRY` (`0x09FD`) (verificado em 2026-11-22, SPEC-0011 T1.1). Não implementado.

**Descrição:** HP atual e máximo de um monstro (barra de HP).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| GID | `uint` | 4 bytes | ID do objeto do monstro. |
| HP | `int` | 4 bytes | HP atual. |
| MaxHP | `int` | 4 bytes | HP máximo. |

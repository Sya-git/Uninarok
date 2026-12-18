# RESTART

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_RESTART` |
| **ID do pacote** | `0x00B2` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com `packetLen(0x00b2, 3)` do Hercules 2026.09 (verificado em 2026-12-17, SPEC-0024 T1.2). Handler `clif->pRestart` registrado para este ID em `src/map/packets.h:54` (`clif_parse_Restart`); `packets_shuffle_main.h` não tem este id. Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_Restart` (offset 2). O tipo 0 chama `pc_respawn`: uma troca de mapa para o save point (também no mesmo mapa), ou `RESURRECTION` no lugar quando o warp falha (SPEC-0011 H12).

**Descrição:** Respawn ou retorno à seleção de personagem após a morte.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00B2`. |
| Type | `byte` | 1 byte | `0` respawn no save point (`SavePoint`), `1` voltar à seleção de personagem (`CharacterSelect`); o servidor autoriza com `RESTART_ACK` (0x00B3). |

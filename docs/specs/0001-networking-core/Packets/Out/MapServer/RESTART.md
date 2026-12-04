# RESTART

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_RESTART` |
| **ID do pacote** | `0x00B2` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `clif->pRestart` registrado para este ID em `packets_shuffle_main.h` |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_Restart` (offset 2). O tipo 0 chama `pc_respawn`: uma troca de mapa para o save point (também no mesmo mapa), ou `RESURRECTION` no lugar quando o warp falha (SPEC-0011 H12).

**Descrição:** Respawn ou retorno à seleção de personagem após a morte.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00B2`. |
| Type | `byte` | 1 byte | `0` respawn no save point (`SavePoint`), `1` voltar à seleção de personagem (não enviado pela SPEC-0011). |

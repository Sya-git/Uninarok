# STANDING_RESURRECTION

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_STANDING_RESURRECTION` |
| **ID do pacote** | `0x0292` |
| **Tamanho declarado** | 2 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com `packetLen(0x0292, 2)` do Hercules 2026.09 (`src/common/packets/packets2022_len_main.h`) e com `HerculesPacketTable.g.cs` (verificado em 2026-12-17, SPEC-0024 T1.2). Handler `clif->pAutoRevive` registrado para este ID em `src/map/packets.h:542` (`clif_parse_AutoRevive` em `clif.cpp:17604`); `packets_shuffle_main.h` não tem este id. Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_AutoRevive`. Levanta o personagem morto no lugar e consome um item da cadeia `ITMCHAIN_SIEGFRIED` (ids 7621, 6293, 6316).

**Descrição:** Ressuscitar no lugar, sem voltar ao ponto de retorno (SPEC-0024 FR-7).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0292`. Sem campos depois dele. |

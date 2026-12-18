# QUIT_GAME

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQ_DISCONNECT` |
| **ID do pacote** | `0x018A` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com `packetLen(0x018a, 4)` do Hercules 2026.09 (`src/common/packets/packets2022_len_main.h`) e com `HerculesPacketTable.g.cs` (verificado em 2026-12-17, SPEC-0024 T1.2). Handler `clif->pQuitGame` registrado para este ID em `src/map/packets.h:130` (`clif_parse_QuitGame` em `clif.cpp:11896`); `packets_shuffle_main.h` não tem este id. Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_QuitGame`.

**Descrição:** Pede para sair do jogo; o servidor responde `ZC_ACK_REQ_DISCONNECT` (0x018B).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x018A`. |
| Type | `ushort` | 2 bytes | `0` sair. |

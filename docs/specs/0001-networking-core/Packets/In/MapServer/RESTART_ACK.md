# RESTART_ACK

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_RESTART_ACK` |
| **ID do pacote** | `0x00B3` |
| **Tamanho declarado** | 3 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com `packetLen(0x00b3, 3)` do Hercules 2026.09 (`src/common/packets/packets2022_len_main.h`) e com `HerculesPacketTable.g.cs` (verificado em 2026-12-17, SPEC-0024 T1.2). Envio em `clif_charselectok` (`clif.cpp:820`, `WFIFOW(fd,0) = 0xb3`); sem handler de entrada em `packets.h`. Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_charselectok` quando o char-server autoriza a volta à seleção de personagem (`CZ_RESTART` tipo 1). Não há recusa por este pacote: a recusa vem em `DISCONNECT_ACK` (0x018B).

**Descrição:** Autorização para voltar à seleção de personagem (SPEC-0024 FR-3).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00B3`. |
| Type | `byte` | 1 byte | `1` seleção de personagem (`RESTART.CharacterSelect`). |

**Leitura:** leia `Type`; termina com `Remaining == 0`.

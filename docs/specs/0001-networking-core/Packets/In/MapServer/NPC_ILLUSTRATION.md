# NPC_ILLUSTRATION

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_SHOW_IMAGE` |
| **ID do pacote** | `0x01B3` |
| **Tamanho declarado** | 67 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/packets_struct.h` `PACKET_ZC_SHOW_IMAGE` e `clif.cpp` `clif_cutin` (verificado em 2026-12-13, SPEC-0028 T1.5). Captura: não |
| **Aloca** | pacote frio: aloca o nome |

**Uso no Hercules:** Enviado por `clif_cutin` para o comando de script `cutin`.

**Descrição:** Mostra ou esconde uma ilustração.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x01B3`. |
| Image | `char[64]` | 64 bytes | Nome da imagem em Windows-1252, terminado em NUL e completado com zeros. |
| Position | `uint8` | 1 byte | 0 a 4: onde mostrar; 255: esconder. |

**Leitura:** `Image` vai até o primeiro NUL dos 64 bytes (`WireText.ReadString`); termina com `Remaining == 0`.

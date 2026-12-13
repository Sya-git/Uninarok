# NPC_DIALOG_TEXT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_SAY_DIALOG` |
| **ID do pacote** | `0x00B4` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/packets_struct.h` `PACKET_ZC_SAY_DIALOG` e `clif.cpp` `clif_scriptmes` (verificado em 2026-12-13, SPEC-0028 T1.4). Captura: não |
| **Aloca** | pacote frio: aloca seu texto |

**Uso no Hercules:** Enviado por `clif_scriptmes` para o comando de script `mes`.

**Descrição:** Uma fala do NPC na caixa de texto.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00B4`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |
| Text | texto | n bytes | Texto em Windows-1252 terminado em NUL, com códigos `^RRGGBB` e tags. |

**Leitura:** pacote variável; `Text` é o restante do payload até o primeiro NUL (`WireText.ReadString`).

# TABLE_MESSAGE_TEXT_COLOR

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_FORMATSTRING_MSG_COLOR` |
| **ID do pacote** | `0x0A6F` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_msgtable_str_color` (verificado em 2026-12-14, SPEC-0022 T1.7). Captura: não |
| **Aloca** | pacote frio: aloca seu texto |

**Uso no Hercules:** Enviado por `clif_msgtable_str_color`.

**Descrição:** Como o `0x02C2`, colorida. Id fora da tabela aparece como `[msg N]` (SPEC-0022 FR-13).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0A6F`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| MessageId | `ushort` | 2 bytes | Índice da linha na tabela de mensagens, base 0. |
| Color | `uint` | 4 bytes | Cor em BGR. |
| Text | texto | n bytes | Texto em Windows-1252 terminado em NUL; o Hercules manda um NUL a mais. |

**Leitura:** pacote variável; `Text` é o restante do payload até o primeiro NUL (`WireText.ReadString`).

**Cor:** o struct lê o campo como BGR e entrega `0x00RRGGBB` (SPEC-0022, plano H6). Ao contrário do `0x09CD`, `clif_msgtable_str_color` copia a cor recebida sem `RGB2BGR`: a cor passada pelo comando de script tende a chegar com vermelho e azul trocados (a conferir ao vivo).

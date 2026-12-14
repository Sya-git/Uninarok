# TABLE_MESSAGE_TEXT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_FORMATSTRING_MSG` |
| **ID do pacote** | `0x02C2` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_msgtable_str` (verificado em 2026-12-14, SPEC-0022 T1.7). Captura: não |
| **Aloca** | pacote frio: aloca seu texto |

**Uso no Hercules:** Enviado por `clif_msgtable_str`.

**Descrição:** Linha no chat com o texto do id, com `Text` no lugar do `%s`. Id fora da tabela aparece como `[msg N]` (SPEC-0022 FR-13).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02C2`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| MessageId | `ushort` | 2 bytes | Índice da linha na tabela de mensagens, base 0. |
| Text | texto | n bytes | Texto em Windows-1252 terminado em NUL; o Hercules manda um NUL a mais. |

**Leitura:** pacote variável; `Text` é o restante do payload até o primeiro NUL (`WireText.ReadString`).

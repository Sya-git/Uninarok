# COLOR_MESSAGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NPC_CHAT` |
| **ID do pacote** | `0x02C1` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | warm (chat) |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_messagecolor` (verificado em 2026-12-14, SPEC-0022 T1.3). Captura: não |
| **Aloca** | pacote frio: aloca seu texto |

**Uso no Hercules:** Enviado por `clif_messagecolor`, pelos canais de chat e pela fala colorida.

**Descrição:** Linha colorida no chat; com `UnitId` diferente de 0, também balão sobre a unidade (SPEC-0022 FR-9, FR-13).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02C1`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| UnitId | `uint` | 4 bytes | ID do objeto de quem fala; 0 sem unidade. |
| Color | `uint` | 4 bytes | Cor em BGR. |
| Text | texto | n bytes | Texto em Windows-1252 terminado em NUL. |

**Leitura:** pacote variável; `Text` é o restante do payload até o primeiro NUL (`WireText.ReadString`).

**Cor:** o Hercules envia `RGB2BGR(cor)` (`0x00BBGGRR`); o struct entrega `0x00RRGGBB` (SPEC-0022, plano H6).

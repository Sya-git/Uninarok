# BROADCAST_COLOR

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_BROADCAST2` |
| **ID do pacote** | `0x01C3` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_broadcast2` (verificado em 2026-12-14, SPEC-0022 T1.3). Captura: não |
| **Aloca** | pacote frio: aloca seu texto |

**Uso no Hercules:** Enviado por `clif_broadcast2` (`@kamic`, `announce` com cor).

**Descrição:** Anúncio com a cor pedida (SPEC-0022 FR-14).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x01C3`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| Color | `uint` | 4 bytes | Cor `0x00RRGGBB`, como o comando a escreveu (sem BGR). |
| FontType | `ushort` | 2 bytes | Ignorado. |
| FontSize | `ushort` | 2 bytes | Ignorado. |
| FontAlign | `ushort` | 2 bytes | Ignorado. |
| FontY | `ushort` | 2 bytes | Ignorado. |
| Text | texto | n bytes | Texto em Windows-1252 terminado em NUL. |

**Leitura:** pacote variável; `Text` é o restante do payload até o primeiro NUL (`WireText.ReadString`). A cor sem inversão está a conferir ao vivo com `@kamic` (SPEC-0022, plano H6).

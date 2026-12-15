# SERVICE_MESSAGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_DEBUGMSG` |
| **ID do pacote** | `0x0ADB` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/packets_struct.h` `PACKET_ZC_DEBUGMSG` e `clif.cpp` `clif_serviceMessageColor` (verificado em 2026-12-14, SPEC-0022 T1.3). Captura: não |
| **Aloca** | pacote frio: aloca seu texto |

**Uso no Hercules:** Enviado por `clif_serviceMessageColor`.

**Descrição:** Linha colorida do servidor, sem unidade (SPEC-0022 FR-13).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0ADB`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| Color | `uint` | 4 bytes | Cor em BGR. |
| Text | texto | n bytes | Texto em Windows-1252 terminado em NUL. |

**Leitura:** pacote variável; `Text` é o restante do payload até o primeiro NUL (`WireText.ReadString`).

**Cor:** o Hercules envia `RGB2BGR(cor)` (`0x00BBGGRR`); o struct entrega `0x00RRGGBB` (SPEC-0022, plano H6).

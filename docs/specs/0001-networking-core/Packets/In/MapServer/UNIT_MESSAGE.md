# UNIT_MESSAGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_CHAT` |
| **ID do pacote** | `0x008D` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | warm (chat) |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` (verificado em 2026-12-14, SPEC-0022 T1.3). Captura: não |
| **Aloca** | pacote frio: aloca seu texto |

**Uso no Hercules:** Enviado por `clif_GlobalMessage`, `clif_disp_overhead` e `clif_process_message`.

**Descrição:** Fala pública de uma unidade ao alcance: balão e linha da janela de chat (SPEC-0022 FR-8, FR-9).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x008D`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| UnitId | `uint` | 4 bytes | ID do objeto de quem fala. |
| Text | texto | n bytes | Texto em Windows-1252 terminado em NUL. |

**Leitura:** pacote variável; `Text` é o restante do payload até o primeiro NUL (`WireText.ReadString`). Para jogadores o texto vem como `Nome : mensagem`.

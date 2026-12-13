# NPC_DIALOG_MENU

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_MENU_LIST` |
| **ID do pacote** | `0x00B7` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_scriptmenu` (sem struct) (verificado em 2026-12-13, SPEC-0028 T1.4). Captura: não |
| **Aloca** | pacote frio: aloca seu texto |

**Uso no Hercules:** Enviado por `clif_scriptmenu` para os comandos de script `menu`, `select` e `prompt`.

**Descrição:** Lista de opções do menu. O cliente responde com `0x00B8`.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00B7`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| NpcId | `uint` | 4 bytes | ID do objeto do NPC. |
| Options | texto | n bytes | Opções separadas por `:`, em Windows-1252, terminadas em NUL. Pode haver opções vazias. |

**Leitura:** pacote variável; `Options` é o restante do payload até o primeiro NUL (`WireText.ReadString`), sem divisão.

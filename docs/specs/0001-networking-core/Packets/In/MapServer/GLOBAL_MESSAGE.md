# GLOBAL_MESSAGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_CHAT` |
| **ID do pacote** | `0x008D` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | documented |
| **Frequência** | warm (chat) |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não (decodifique para um FixedString) |

**Uso no Hercules:** Enviado por `clif_GlobalMessage` e `clif_process_message`.

**Descrição:** Balão de chat público e linha da janela de chat de uma unidade ao alcance.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x008D`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total incluindo o cabeçalho (8 + bytes da mensagem). |
| UnitId | `uint` | 4 bytes | ID do objeto de quem fala. |
| Message | texto | n bytes | Texto terminado em NUL, `PacketLength - 8` bytes incluindo o NUL. |

**Leitura:** pacote variável; `Message` é o restante do payload até o NUL. O texto pode conter `Name : text` para jogadores. A codificação do texto é Windows-1252 por padrão (seção 6 da spec). **Aloca:** ler para `FixedString512Bytes` evita uma `string`.

# HOTKEY_CHANGE

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_SHORTCUT_KEY_CHANGE2` |
| **ID do pacote** | `0x0B21` |
| **Tamanho declarado** | 13 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `map/packets_struct.h` e `clif_parse_Hotkey2` (verificado em 2026-12-12; golden bytes em SPEC-0020 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_Hotkey2`, que grava a entrada em `index + tab × 38`. Só confere que o resultado é menor que 76 (`Assert_retv`), não o conteúdo; um `index` de 38 ou mais na aba 0 cairia na aba 1. Sem resposta. O char server grava os atalhos com o personagem.

**Descrição:** Grava um slot de atalho (SPEC-0020 FR-6). Esvaziar um slot envia a entrada toda zero.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0B21`. |
| Tab | `ushort` | 2 bytes | Aba: 0 ou 1. |
| Index | `ushort` | 2 bytes | Slot na aba: 0 a 37. |
| Entry | [`HotkeyEntry`](../../../../../data/HotkeyEntry.md) | 7 bytes | Conteúdo do slot. |

**Escrita:** escreve exatamente `WireSize` (13) bytes. O pacote não valida `Tab` nem `Index`; quem envia garante as faixas.

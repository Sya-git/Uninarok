# HOTKEY_LIST

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_SHORTCUT_KEY_LIST` (struct `PACKET_ZC_SHORTCUT_KEY_LIST`) |
| **ID do pacote** | `0x0B20` |
| **Tamanho declarado** | 271 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout de `map/packets_struct.h` (`hotkey_data`, `PACKET_ZC_SHORTCUT_KEY_LIST`) e `clif_hotkeys_send` (verificado em 2026-12-12, SPEC-0020 T1.2). Captura: não |
| **Aloca** | pacote frio: aloca o array de 38 entradas |

**Uso no Hercules:** Enviado por `clif_hotkeysAll_send` ao entrar no jogo (`connect_new`), depois da lista de skills: a aba 0 sempre; a aba 1 só se algum slot dela não for todo zero.

**Descrição:** Uma aba de atalhos do personagem (SPEC-0020 FR-6).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0B20`. |
| Rotate | `byte` | 1 byte | Rotação da barra; lida e ignorada. |
| Tab | `ushort` | 2 bytes | Aba: 0 ou 1. |
| Hotkeys | [`HotkeyEntry`](../../../../../data/HotkeyEntry.md)[38] | 266 bytes | 38 entradas de 7 bytes. |

**Leitura:** o payload (sem o ID) tem 269 bytes e termina com `Remaining == 0`; outro comprimento lança `PacketFormatException`. `Tab` e o conteúdo das entradas são guardados como vieram; quem consome valida a faixa.

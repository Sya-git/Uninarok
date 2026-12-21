# NOTIFY_EFFECT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_EFFECT` |
| **ID do pacote** | `0x01F3` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets2022_len_main.h`); layout lido em `src/map/clif.cpp` `clif_specialeffect` e `clif_specialeffect_single` (verificado em 2026-12-21, SPEC-0006 T17.5). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_specialeffect` (para a área da unidade) e `clif_specialeffect_single` (para um só cliente), por exemplo no `specialeffect` de script e no clima do mapa (`clif_weather_check`).

**Descrição:** Pede um efeito visual (neve, folhas, chuva, sakura e outros) numa unidade.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x01F3`. |
| AID | `uint` | 4 bytes | ID da unidade. |
| effectId | `int` | 4 bytes | ID do efeito (`doc/effect_list.txt` do Hercules). |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`. O cliente usa o pacote só para o clima do próprio personagem (`AID == AccountId`); o de outras unidades é ignorado (SPEC-0006 FR-18, PLAN-0006 D34).

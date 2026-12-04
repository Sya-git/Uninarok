# MAP_LOADED

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_NOTIFY_ACTORINIT` (handler `clif_parse_LoadEndAck`) |
| **ID do pacote** | `0x007D` |
| **Tamanho declarado** | 2 bytes no total (somente cabeçalho, sem payload) |
| **Status** | verified |
| **Frequência** | cold (uma vez por carregamento de mapa) |
| **Verificado** | não (a tabela de comprimentos do Hercules 20220406 lista 0x007D = 2; confirme com uma captura) Servidor real 2026-11-17 (Hercules compilado para 20220406): aceito pelo servidor durante um login completo até o mapa e 62 s em jogo (`Captures/`). |
| **Aloca** | não |

**Uso no Hercules:** Enviado pelo cliente quando termina de carregar o mapa. O servidor então faz o spawn do personagem e começa a enviar os arredores. Sem ele o personagem nunca aparece.

**Descrição:** Notificação vazia. Na SPEC-0001 é enviada quando o fluxo sai de `LoadingMap`, o que leva o fluxo a `InGame` (seção 6 da spec).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x007D`. |

**Serialização:** `WireSize = 2`; escreva apenas o ID.

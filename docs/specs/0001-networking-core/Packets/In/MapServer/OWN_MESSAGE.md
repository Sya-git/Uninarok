# OWN_MESSAGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_PLAYERCHAT` |
| **ID do pacote** | `0x008E` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-22). Captura: não; layout de `clif_displaymessage`. Servidor real 2026-11-22 (Hercules compilado para 20220406): enviado e recebido no servidor local (SPEC-0010 T8.6). |
| **Aloca** | pacote frio: aloca seu texto |

**Uso no Hercules:** Enviado por `clif_displaymessage` (respostas de comandos, avisos) e com a própria linha de chat.

**Descrição:** Uma linha para a janela de chat do próprio jogador.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x008E`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| Message | texto | n bytes | Texto em Windows-1252, terminado em NUL (SPEC-0022 FR-8). |

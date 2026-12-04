# STOP_ATTACK

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_CANCEL_LOCKON` |
| **ID do pacote** | `0x0118` |
| **Tamanho declarado** | 2 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pStopAttack` em `packets.h`, e `clif_parse_StopAttack` não lê nada (verificado em 2026-11-22, SPEC-0011 T0.1). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_StopAttack`, que chama `pc_stop_attack`. Sem resposta.

**Descrição:** Interrompe o ataque contínuo do próprio personagem.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0118`. Sem payload. |

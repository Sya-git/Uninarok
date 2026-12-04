# REQUEST_ACT

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQUEST_ACT` |
| **ID do pacote** | `0x0437` |
| **Tamanho declarado** | 7 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; handler `clif->pActionRequest` registrado para este ID em `packets_shuffle_main.h` |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_ActionRequest` (offsets 2 e 6). Um ataque pedido enquanto o jogador anda e fora de `range - 1` é guardado e executado no próximo passo completo; um pedido de caminhada apaga o ataque guardado (SPEC-0011 H4). Um ataque recusado por distância responde `ATTACK_TOO_FAR`; um recusado por linha de visão não responde nada (H1).

**Descrição:** Inicia um ataque a uma unidade, ou senta / levanta.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0437`. |
| TargetId | `uint` | 4 bytes | ID do objeto a atacar; `0` para sentar/levantar. |
| Action | `byte` | 1 byte | `0` atacar uma vez (`Attack`), `7` atacar continuamente (`AttackRepeat`), `2` sentar, `3` levantar. `1` (pegar) não é usado: pegar item tem seu próprio pacote. |

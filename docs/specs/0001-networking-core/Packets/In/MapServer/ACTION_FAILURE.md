# ACTION_FAILURE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ACTION_FAILURE` |
| **ID do pacote** | `0x013B` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_arrow_fail` (sem struct) (verificado em 2026-11-22, SPEC-0011 T0.1). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_arrow_fail`. O tipo 0 vem de `battle_check_arrows` quando um usuário de arco ataca sem flechas, e o ataque é interrompido. Os outros tipos vêm do código de skills (SPEC-0012).

**Descrição:** Uma ação falhou por falta de munição ou motivo semelhante.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x013B`. |
| Type | `ushort` | 2 bytes | `0` sem flechas equipadas (o único que a SPEC-0011 trata); os outros valores são enviados por skills. |

**Leitura:** leia o campo; termina com `Remaining == 0`.

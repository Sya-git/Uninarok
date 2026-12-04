# UNIT_ACT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_ACT` |
| **ID do pacote** | `0x008A` |
| **Tamanho declarado** | 29 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_sitting`, `clif_standing` (verificado em 2026-11-22, SPEC-0010 T0.2) e `clif_takeitem` (verificado em 2026-11-22, SPEC-0011 T0.1). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado para a área, incluindo a própria unidade, por `clif_takeitem` (ação 1: uma unidade pegou um item, a partir de `pc_takeitem`), `clif_sitting` (ação 2) e `clif_standing` (ação 3). O dano usa `DAMAGE` (`0x08C8`) nesta versão.

**Descrição:** Uma unidade pegou um item, sentou ou levantou.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x008A`. |
| UnitId | `uint` | 4 bytes | ID do objeto da unidade. |
| TargetId | `uint` | 4 bytes | ID do objeto do item pego; **válido somente para a ação 1** (não inicializado para 2 e 3). |
| Reserved | `bytes` | 16 bytes | Não usado por estas ações; o Hercules envia bytes **não inicializados**. Ignore (Skip). |
| Action | `byte` | 1 byte | `1` pegar, `2` sentar, `3` levantar. |
| Reserved2 | `bytes` | 2 bytes | Como `Reserved`. |

**Leitura:** `UnitId`, `TargetId`, `Skip(16)`, `Action`, `Skip(2)`; termina com `Remaining == 0`. Nunca interprete os bytes ignorados, nem `TargetId` a menos que `Action` seja 1.

# UNIT_VANISH

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_VANISH` |
| **ID do pacote** | `0x0080` |
| **Tamanho declarado** | 7 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot (toda unidade que sai de visão) |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_clearunit_single` / `clif_clearunit_area`.

**Descrição:** Remove uma unidade do mundo do cliente.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0080`. |
| UnitId | `uint` | 4 bytes | ID do objeto da unidade (jogador, NPC, monstro, pet, homunculus). |
| Type | `byte` | 1 byte | Por que a unidade desaparece: `0` saiu de vista, `1` morreu, `2` deslogou / respawn, `3` teleportou, `4` trick dead (`enum clr_type`). |

**Leitura:** leia `UnitId` e `Type`. Monstros mortos tocam a animação de morte em `Type = 1` (o cliente decide).

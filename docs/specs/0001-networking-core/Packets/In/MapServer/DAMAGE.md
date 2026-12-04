# DAMAGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_NOTIFY_ACT3` (struct `packet_damage`) |
| **ID do pacote** | `0x08C8` |
| **Tamanho declarado** | 34 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16); layout de `packets_struct.h` (`packet_damage`) e `clif_damage` (verificado em 2026-11-22, SPEC-0011 T0.1). Captura: sim, SPEC-0010 `world-prt_fild08.bin` (119: tipos 0 e 11) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_damage` para a área (ataques básicos e parte do dano de skills). Um pacote por golpe, no início dele; o Hercules aplica o dano `attackMT` depois (`delay_battle_damage`). `clif_calc_delay` transforma um golpe com `attackedMT` 0 e dano > 0 em tipo 4 (endure), e um multi-hit em 9. `is_sp_damaged` é sempre 0. O dano em si mesmo (veneno e outros) tem origem = alvo, ambos os tempos 0 e muitas vezes `count` 0; `@heal` envia dano negativo do mesmo modo; um golpe absorvido é -1 (SPEC-0011 H11).

**Descrição:** Uma unidade ataca ou sofre dano (também dano de skill, exibição de cura, animação de sentar/levantar via `action`).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| GID | `uint` | 4 bytes | ID da unidade de origem. |
| targetGID | `uint` | 4 bytes | ID da unidade alvo. |
| startTime | `uint` | 4 bytes | Tick do servidor da ação. |
| attackMT | `int` | 4 bytes | Tempo de movimento do atacante em ms (`amotion`, sem limite). |
| attackedMT | `int` | 4 bytes | Tempo de movimento do alvo em ms (`dmotion`, enviado cru: `WALKDELAY_SYNC` não está definido). |
| damage | `int` | 4 bytes | Quantidade de dano. |
| is_sp_damaged | `byte` | 1 byte | `1` se o dano é em SP. |
| count | `short` | 2 bytes | Número de golpes. |
| action | `byte` | 1 byte | Tipo de dano (`enum battle_dmg_type`): `0` normal, `4` endure, `5` splash, `6` skill, `8` multi-hit, `9` multi-hit com endure, `10` crítico, `11` lucky dodge. Um miss é o tipo 0 com dano 0. |
| leftDamage | `int` | 4 bytes | Dano da segunda mão. |

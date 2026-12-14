# PARAMETER_CHANGE

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_PAR_CHANGE` |
| **ID do pacote** | `0x00B0` |
| **Tamanho declarado** | 8 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | verified |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `packets_struct.h` `PACKET_ZC_PAR_CHANGE`, `src/map/clif.cpp` `clif_updatestatus` (verificado em 2026-11-22, SPEC-0010 T0.2). Captura: sim (`Map-20261117-124252.bin`) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_updatestatus` quando um valor de estado do próprio personagem muda.

**Descrição:** Um valor de estado do próprio personagem. A SPEC-0010 lê `VarId` 0 (velocidade de caminhada); a SPEC-0011 acrescenta 5, 6, 7, 8, 11 e 55; a SPEC-0019 acrescenta 12 (pontos de skill); a SPEC-0026 acrescenta 24 e 25 (peso). Enquanto o personagem está morto, `5` (HP) traz o HP que ele terá após um restart (`display_fake_hp_when_dead`), não 0: a morte nunca é deduzida dele.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00B0`. |
| VarId | `ushort` | 2 bytes | Qual valor (`enum status_point_types`): `0` velocidade de caminhada (ms por célula), `5` HP, `6` HP máximo, `7` SP, `8` SP máximo, `11` nível base, `24` peso atual e `25` peso máximo (em décimos da unidade mostrada, lidos pela SPEC-0026 em `OwnStatus.Weight` e `MaxWeight`), `12` pontos de skill (`SKILL_POINT`, lidos pela SPEC-0019 em `OwnStatus.SkillPoints`; o servidor reenvia a cada mudança, o cliente nunca calcula), `55` nível de job. Os demais são ignorados. EXP e zeny usam `LONG_PARAMETER_CHANGE` (`0x0ACB`). |
| Value | `int` | 4 bytes | Novo valor. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`.

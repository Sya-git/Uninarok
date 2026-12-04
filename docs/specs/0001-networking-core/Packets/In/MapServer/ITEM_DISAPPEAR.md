# ITEM_DISAPPEAR

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ITEM_DISAPPEAR` |
| **ID do pacote** | `0x00A1` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_clearflooritem`.

**Descrição:** Remove um item largado do chão (pego ou expirado).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00A1`. |
| ItemObjectId | `uint` | 4 bytes | ID do objeto do item largado no chão (o mesmo que `ItemObjectId` em `ITEM_FALL_ENTRY`). |

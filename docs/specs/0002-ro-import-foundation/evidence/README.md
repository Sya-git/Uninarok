# Evidências: SPEC-0002

Verificações manuais das TASKS-0002, registradas conforme as tarefas pedem.

## T7.1 Janela de importação (2026-11-17)

- `T7.1-import-window.png`: `Tools/Ragnarok/Import Window`, origem `Assets/Editor/GRF Resources~/data`, tipo Texture, caminho `texture/`, Convert.
  Resultado: Created 383, Updated 0, Skipped 0, Failed 1. A falha é a regra de colisão planejada (plan 4.5): `texture/izlude/iz_rookie_06.bmp` e `iz_rookie_06.tga` mapeiam ambos para `Art/Imported/texture/izlude/iz_rookie_06.png`; o primeiro na ordem de caminho (o `.bmp`) é mantido e o `.tga` é listado uma vez.
- Verificação por script com a janela fechada, pelo Unity MCP: `RoImport.Texture("data\texture\BACKSIDE.BMP")` retornou `Skipped` com `Assets/Art/Imported/texture/backside.png`, o mesmo GUID (`d59e0cf50a0ec0b4ca3bd5a1f776f939`) da saída da janela, e o arquivo intocado.

## FR-15: conjunto completo de dados na pasta de origem (2026-11-18)

Observado ao fechar a T9.5, depois que o responsável copiou os dados completos do jogo para `Assets/Editor/GRF Resources~/data` com o editor aberto: 277.460 arquivos (18 GB, 62.642 deles em `texture/`), **nenhum arquivo `.meta`** na pasta, nenhuma menção à pasta no `Logs/Editor.log` atual (as únicas menções estão em `Editor-prev.log`, de antes de a T0.2 renomeá-lo), e nenhuma atualização do asset pipeline maior que 8,1 s. A metade de development build de FR-14/FR-15 é a verificação do responsável.

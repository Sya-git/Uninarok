# SPEC-0027: Janela de equipamento e atributos

| | |
|---|---|
| **Status** | Implemented |
| **Created** | 2026-12-12 |
| **Owner** | Jhonnatan |
| **Depends on** | [SPEC-0026](../0026-inventory-window/spec.md) (inventário, tooltip, descrição), [SPEC-0018](../0018-ui-windows/spec.md) (janelas, arrasto, input), [SPEC-0009](../0009-unit-display/spec.md) (visual do personagem), [SPEC-0001](../0001-networking-core/spec.md) (pacotes) |
| **Reference** | [Packets](../0001-networking-core/Packets/INDEX.md) |
| **Plan** | plan.md |
| **Tasks** | tasks.md |

## 1. Contexto

São duas janelas separadas, cada uma com barra de título, minimizar e moldura próprias, como no cliente original. A janela `Equipamentos` mostra o que o personagem veste, slot a slot, em volta do próprio personagem. A janela `Atributos` mostra os seis atributos, os pontos para distribuir e os valores de combate, com uma seção `Talentos` opcional, que expande e recolhe. A seção só existe quando os atributos de 4ª classe estão habilitados por uma opção de configuração do projeto, desligada por padrão, pois o projeto pode usar um servidor anterior à 4ª classe. Por elas o jogador equipa, desequipa e evolui o personagem. Um botão da janela `Equipamentos` abre a janela `Bônus de Equip`. Nesta spec ela é só o layout (moldura, abas e área de lista vazia): o cálculo dos bônus espera uma pesquisa sobre o que fazem as funções Lua dos arquivos de propriedades do cliente.

## 2. Objetivos

1. O jogador vê e troca o que está vestido.
2. O jogador distribui seus pontos de atributo e vê o efeito.
3. O jogador abre a janela `Bônus de Equip`, com o layout do cliente original, pronta para receber a lista.

## 3. Fora de escopo

- Ver o equipamento de outros jogadores.
- Aba `Título` (SPEC-0041) e aba `Dano` (escolhe o visual e a direção dos números de dano).
- Botão `Troca de equipamento` (alterna entre dois conjuntos) e botão que desequipa tudo de uma vez, ambos no rodapé.
- Opção de avisar no chat o que mudou nos bônus ao equipar.
- Valores reais da seção `Talentos` (atributos de 4ª classe e seus derivados): os rótulos, o botão de expandir e a lembrança do estado entram (FR-20), mas os valores ficam em `0` e não há botões de aumentar.
- Carrinho, falcão e montaria (botão de retirar).
- Cálculo e lista dos bônus de equipamento (soma, textos, condições, atualização, itens desconhecidos): depende de pesquisa pendente (ver §6). A lista fica sempre vazia.

## 4. Requisitos

**M** = deve, **S** = deveria. Status: Pendente, Implementando, Implementado, Concluído (só o responsável marca Concluído).

| ID | Pri | Requisito | Aceitação (observável) | Status |
|---|---|---|---|---|
| FR-1 | M | `Alt+Q` abre e fecha a janela `Equipamentos`. `Alt+A` abre e fecha a janela `Atributos`. Cada janela segue a SPEC-0018, tem barra de título, minimizar e moldura próprias, e usa as imagens do cliente original (`Equipamentos`: `equipwin_bg2`, só com as abas `Equip` e `Especial`; `Atributos`: `w_statwin_bg` e `statwin0_bg`). | `Alt+A` abre só os atributos; `Equipamentos` mostra só duas abas; `Alt+Q` abre só o equipamento; minimizar uma não afeta a outra. | Implementado |
| FR-2 | M | A aba `Equip` tem os slots: topo, meio e baixo da cabeça, armadura, mão direita, mão esquerda, capa, sapatos, dois acessórios e munição. Cada um mostra ícone e nome, com refino e encaixes. | Uma faca `+7 [3]` aparece na mão direita com esse nome. | Implementado |
| FR-3 | M | A aba `Especial` tem os slots de visual e de equipamento sombrio. | Um chapéu de visual aparece só nessa aba. | Implementado |
| FR-4 | M | Item que ocupa mais de um slot aparece em todos eles. | Um arco aparece nas duas mãos. | Implementado |
| FR-5 | M | No centro aparece o personagem, de frente e parado, com o visual atual. | Trocar de chapéu muda o personagem na janela. | Implementado |
| FR-6 | M | Duplo clique num slot desequipa. Botão direito abre a descrição. Arrastar um equipamento do inventário para a janela o equipa, destacando os slots onde cabe. | Desequipar leva o item de volta ao inventário. | Implementado |
| FR-7 | M | A janela reflete na hora o que o servidor confirma. Recusa não muda nada. | Equipar um item acima do nível do personagem não muda o slot. | Implementado |
| FR-8 | M | Na janela `Atributos`, os atributos são `Str`, `Agi`, `Vit`, `Int`, `Dex` e `Luk`, cada um com valor, bônus, custo do próximo ponto e botão de aumentar. O botão só fica ativo com pontos suficientes. O custo vem do servidor. | Com 3 pontos e custo 2, um clique gasta 2 e o botão desativa. | Implementado |
| FR-9 | M | Na janela `Atributos`, são mostrados `Atk`, `Matk`, `Hit`, `Critical`, `Def`, `Mdef`, `Flee`, `Aspd`, pontos disponíveis e guild, nos formatos do original (`12 + 45`). A guild é a do próprio personagem, pelo nome que o cliente já conhece; não pede pacote novo. | Os valores são iguais aos do cliente original no mesmo personagem; a guild mostra o nome da guild do personagem. | Implementado |
| FR-10 | S | Na janela `Equipamentos`, a caixa `Exibir Equip` (`Show Equip`) permite ou nega que outros vejam o equipamento. É guardada no servidor. Começa desmarcada até o servidor informar o estado. | Ao entrar, antes da resposta do servidor, está desmarcada. Após reentrar com ela marcada, continua marcada. | Implementado |
| FR-11 | M | Cada janela lembra o próprio estado neste computador: `Equipamentos` guarda a aba e se está minimizada; `Atributos` guarda se está minimizada e, com `Talentos` habilitado (FR-20), se está expandido. | Reabrir o jogo mantém aba, os dois minimizados e, com `Talentos` habilitado, o estado dele como estava. | Implementado |
| FR-12 | M | O rodapé da janela `Equipamentos` tem o botão `Bônus de Equip`, com esse tooltip. Ele abre e fecha a janela de mesmo nome. | Um clique abre a janela; outro a fecha. | Implementado |
| FR-13 | M | A janela `Bônus de Equip` segue a SPEC-0018, tem a moldura e as imagens do cliente original, uma área de lista rolável (sempre vazia) e é redimensionável pelo canto. Posição e tamanho são lembrados neste computador. | Reabrir o jogo mantém a janela onde e como estava. | Implementado |
| FR-14 | M | Oito abas verticais (`Tud`, `Atb`, `Bon`, `Bat`, `Efe`, `Raç`, `Hab` e `Etc`), com as imagens ligada e desligada do original. Aparecem e alternam, sem conteúdo. | Clicar numa aba a marca e desmarca a anterior; a lista segue vazia. | Implementado |
| FR-15 | M | ~~removed~~ | Cálculo e lista dos bônus saíram do escopo (ver §3). | Removido |
| FR-16 | M | ~~removed~~ | Idem FR-15. | Removido |
| FR-17 | M | ~~removed~~ | Idem FR-15. | Removido |
| FR-18 | M | ~~removed~~ | Idem FR-15. | Removido |
| FR-19 | S | ~~removed~~ | Idem FR-15. | Removido |
| FR-20 | M | A seção `Talentos` da janela `Atributos` é opcional e só existe com os atributos de 4ª classe habilitados por uma opção de configuração do projeto, desligada por padrão. Habilitada: o rótulo `Talentos` e um botão expandem e recolhem a seção; expandida, usa o fundo `w_ex_statwin_bg` e mostra os rótulos `POD`, `STA`, `SAB`, `FEI`, `CON`, `CRV` e os derivados do cliente original (`P.ATQ`, `S.ATQ`, `C.MAIS`, `T.CRÍT`, `TEN`, `TENM`), todos com `0` e sem botões de aumentar. Não habilitada: o rótulo `Talentos` e o botão ficam escondidos e a janela aparece como recolhida (`w_statwin_bg` e `statwin0_bg`), sem como expandir. Os valores reais não funcionam (ver §3). | Com a opção ligada, rótulo e botão aparecem, o clique expande e recolhe, o fundo troca e os doze rótulos aparecem com `0`. Com a opção desligada (padrão), rótulo e botão `Talentos` estão ausentes e o fundo é o da janela recolhida. | Implementado |

## 5. Critérios de sucesso

- Num Hercules local, em build de release: o jogador desequipa e equipa uma arma e uma armadura, gasta pontos e os valores batem com o servidor.
- O responsável confirma o visual comparando com o cliente original.
- Os testes rodam sem servidor.
- Janela aberta e parada não gera lixo de memória por frame.

## 6. Premissas e restrições

- Cliente Unity, `PACKETVER` 20220406, servidor Hercules ou rAthena (ver [RATHENA.md](../RATHENA.md)). Interface em UI Toolkit.
- Quem pode equipar o quê, custos e valores derivados são do servidor.
- O layout segue a captura do cliente oficial (janela `Equipamentos` com abas `Equip`, `Especial`, `Título` e `Dano`; janela `Atributos` separada, com `Talentos`). As abas `Título` e `Dano` ficam fora (§3).
- `Bônus de Equip` não tem pacote no Hercules nem no rAthena; nesta spec é só layout e não depende do `PACKETVER`. As imagens vêm do cliente original (`equipmentpropertieswnd`: fundo, `tab_total`, `tab_category1` a `7`, ligada e desligada).
- Pesquisa pendente: os arquivos de propriedades do cliente (`equipmentproperties` e afins) misturam dados e funções Lua (o dado diz qual função chamar, como `AddDamage_Property`), e o significado dessas funções é desconhecido. Antes de calcular a lista, é preciso descobrir o que elas fazem, consultando clientes de referência como o roBrowser e outros. Só depois o cálculo pode ser especificado.
- Não confirmado: se o cliente de 2022 já tinha o botão (o iRO anunciou a janela em abril de 2026) e se ela tem tecla de atalho.

## 7. Perguntas em aberto

Nenhuma em aberto.

## 8. Revisões
<!-- Only after the first approval. One row per revision; FR ids are never renumbered. -->
| Date | Change | FRs affected |
|---|---|---|

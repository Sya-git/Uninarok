# Ferramentas de editor

Os menus do Unity Editor do projeto: o que cada um faz. Nenhum entra em um build. Comandos digitados no jogo e teclas de debug ficam em [devtools-commands.md](devtools-commands.md).

Um menu novo ganha sua linha aqui no mesmo commit do código. Sem marca, o menu existe; `(planejado)` = em spec, ainda não codificado.

As conversões leem os dados de jogo de trabalho (`Uninarok-client/Assets/Editor/GRF Resources~/data/`) e só rodam quando pedidas.

## Importação geral (`Tools > Ragnarok`)

| Menu | O que faz |
|---|---|
| `Import Window` | Janela de importação: escolher o que converter. |
| `Convert All Textures` | Converte todas as texturas de `texture/`. |
| `Convert All Models` | Converte todos os modelos `.rsm` e `.rsm2`. |
| `Convert All Grounds` | Converte todos os terrenos `.gnd`. |
| `Convert All Map Data` | Converte todos os `.gat`; opcionalmente gera imagens deles. |
| `Convert All Maps` | Converte todos os mapas `.rsw`, com terreno, dados e modelos que faltarem. |
| `Convert Sprite Folder…` | Converte os sprites (`.act` e `.spr`) de uma pasta; opcionalmente com paletas. |
| `Convert All Palettes` | Converte todas as paletas de `palette/`. |
| `Register Map Scenes` | Registra no Addressables as cenas de mapa convertidas, para o jogo carregá-las. |

## Relatórios (`Tools > Ragnarok > Reports`)

| Menu | O que faz |
|---|---|
| `Map Water Survey…` | Lê um `.grf` pela biblioteca GRF e grava `docs/specs/0006-rsw-map-scene/evidence/water-survey.md`: versão do RSW e do GND, valores de água, zonas de água do GND e cubos sob o nível, por mapa. |
| `Map Life Survey…` | Lê um `.grf` pela biblioteca GRF e grava `docs/specs/0006-rsw-map-scene/evidence/life-survey-lamps.md`: lâmpadas (luzes pontuais do RSW), zonas de água e divisão da água por mapa, e os mapas com mais lâmpadas. |

## Catálogo de sprites (`Tools > Ragnarok`)

| Menu | O que faz |
|---|---|
| `Import Catalog…` | Janela para importar o catálogo por categoria, com a tabela de resultados. |
| `Catalog/All` e `Catalog/<categoria>` | Importa todas as categorias ou uma só (monstros, NPCs, corpos, cabeças, armas etc.). |
| `Catalog Lookup…` | Mostra qual sprite o catálogo resolve para os ids informados, e por qual caminho. |

## Efeitos (`Tools > Ragnarok`)

| Menu | O que faz |
|---|---|
| `Effects/Convert Effect Folder` | Converte os efeitos STR e as texturas dos efeitos autorados. |
| `Effects/Convert Effect Sprites` | Cria as entradas de efeito para os sprites de efeito. |
| `Effects/Rebuild Effect Index` | Refaz o índice de efeitos que o jogo consulta. |
| `Effects/Check Effect Data` | Imprime no console o que falta ou está errado nos dados de efeito. Só lê. |
| `Effect Preview` | Janela para procurar e tocar um efeito sem abrir cena. |

## Skills (`Tools > Ragnarok > Skills`)

| Menu | O que faz |
|---|---|
| `Import Skill Data` | Gera os dados de skills, grava o que mudou e imprime a listagem. |
| `Print Skill Data Listing` | Imprime a listagem sem gravar nada. |
| `Skill Data Viewer` | Janela somente leitura, uma aba por tabela, com filtro; mostra de onde veio cada valor. |
| `Update Rustnarok Path Inventory` | Regrava [rustnarok-paths.md](specs/0014-skill-data/rustnarok-paths.md) quando o conteúdo muda. Precisa da cópia local do rustnarok. |
| `Update Visual Check List` | Regrava [visual-check.md](specs/0014-skill-data/visual-check.md), mantendo o que foi preenchido à mão. |

## Áudio (`Tools > Ragnarok > Audio`)

| Menu | O que faz |
|---|---|
| `Sync Sounds` | Cria as cues dos wavs novos e registra-as no Addressables. |
| `Report` | Faz o sync e imprime o relatório de importação de som. |
| `Convert Music` | Lê `mp3nametable.txt`, importa os mp3 de `Assets/Audio/BGM` em Streaming, registra-os no grupo `audio-bgm` e grava o `MusicTable`. Mantém o volume ajustado por faixa; rodar de novo sem mudanças não altera nada. |
| `Import Weapon Hit Sounds` | Lê a tabela de sons de acerto de `weapontable.lub` e grava `Settings/Audio/WeaponHitSounds.asset` (tipos 0 a 30 e o soco de mão vazia, `attack_fist.wav`); cria `HitFist.asset` (mão nua, os quatro `_hit_fist`) se faltar e liga a tabela ao `SoundSettings` se o campo estiver vazio. Linha editada à mão é mantida; wav ausente vira aviso; rodar de novo sem mudanças não altera nada. |

## Interface (`Tools > Ragnarok > UI`)

| Menu | O que faz |
|---|---|
| `Import UI Skin` | Converte as imagens de janela de `texture/유저인터페이스/basic_interface/` (título `skill_upbar_*`, rodapé `skill_botbar_*`, ícone do título `sys_base_*`, fechar, minimizar, slot, botão) e grava `Assets/Data/UI/UiSkin.asset`. Peça ausente fica vazia. |
| `Import Chat Skin` | Converte as imagens do chat de `texture/유저인터페이스/basic_interface/` (moldura `chatwin1_*`, fundo de sala `chatwin0_bg`, abas `chat_tab_0/1`, barra de entrada `dialog_*` e ícones `chatmode_on/off`) e grava `Assets/Data/UI/ChatSkin.asset`. Peça ausente fica nula, com um aviso, e o chat usa o estilo do `Chat.uss`. |
| `Import Chat Emotes` | Lê `emotion/emotionlist.lub` e o `msgstringtable_ml.csv` e grava `Assets/Data/UI/ChatEmotes.asset`: um emote por entrada (tipo, comando e apelidos declarados no cliente; `/help` fica com o chat), na ordem de `EMOTION_ORDERLIST` e depois os que têm comando e ficam fora dela (dado, yut). Sem um dos arquivos, o asset é mantido. |
| `Import Party Skin` | Converte as imagens da janela de grupo e amigos de `texture/유저인터페이스/` (de `renewalparty/`: ícones de classe `icon_jobs_<id>` e `_die`, coroa, selos `icon_party_*`, `img_friend1`/`img_friend2` e o fundo da mini-janela; de `basic_interface/`: o título azul `titlebar_left/mid/right`, o fundo da barra de botões `btnbar_left/mid/right`, o `BarFill` (coluna de 1 x 20 do fundo de `mesbtn_01`, sub-sprite do próprio asset), botões `mesbtn_01` a `07`, `09`, `010`, `011` e `partymaster_01`, com `_a`, `_b` e `_disable` quando existe) e grava `Assets/Data/UI/PartySkin.asset`. Peça ausente fica nula, com um aviso, e a janela usa o estilo do `Party.uss`. |

## Importação do cliente (`Uninarok > RO Import`)

| Menu | O que faz |
|---|---|
| `Skill window skin` | Converte as imagens da janela de skills (`no_skill`, setas, `skill_up_*`, botões `btn_*` e a barra de rolagem `scroll0*` da raiz de `texture/유저인터페이스/`) e grava `Assets/Data/UI/SkillWindowSkin.asset`. Peça ausente fica nula, com um aviso. |
| `Hotbar skin` | Converte as imagens da barra de atalhos (molduras e setas de `texture/유저인터페이스/shortcut/`, botão de versão `shortcut_1_bts`/`shortcut_2_bts` da raiz e `basic_interface/quickslot`) e grava `Assets/Data/UI/HotbarSkin.asset`. Peça ausente fica nula, com um aviso. |
| `Inventory skin` | Converte as imagens da janela de inventário (abas `tab_pri_*`, slot `itemwin_mid`, `new_item` e alça `btn_comparison_resize` de `texture/유저인터페이스/basic_interface/`; trava `item_drop_lock_*`, `icon_weight` e `icon_num` de `inventory/`; encaixes `empty_card_slot` e `disable_card_slot` da raiz) e grava `Assets/Data/UI/InventorySkin.asset`. Peça ausente fica nula, com um aviso. |
| `Equipment skin` | Converte os fundos da janela de equipamentos (`equipwin_bg2`, aba Equip, e `equipwin_special`, aba Especial, de `texture/유저인터페이스/basic_interface/`) e grava `Assets/Data/UI/EquipmentSkin.asset`. Peça ausente fica nula, com um aviso. |
| `Status skin` | Converte as imagens da janela Atributos (fundos `w_statwin_bg` e `w_ex_statwin_bg`, este com `Talentos` expandido, de `texture/유저인터페이스/statuswnd/`; `statwin0_bg` de `basic_interface/`; botão `btn_plus_*` de `shortcut/`) e grava `Assets/Data/UI/StatusSkin.asset`. Peça ausente fica nula, com um aviso. |
| `Equipment bonus skin` | Converte as imagens da janela Bônus de Equip (fundo `bg` e abas `tab_total_*` e `tab_category1_*` a `tab_category7_*`, ligadas e desligadas, de `texture/유저인터페이스/equipmentpropertieswnd/`; alça `btn_comparison_resize` de `basic_interface/`) e grava `Assets/Data/UI/EquipBonusSkin.asset`. Peça ausente fica nula, com um aviso. |
| `Basic info skin` | Converte as imagens da janela de informações básicas e do menu (fundos `basewin_bg2` e `basewin_mini` e barras `gzeblue_*`, `gzered_*` e `gze_bg_*` de `texture/유저인터페이스/basic_interface/`; fundo `bg_menu.tga`, seta `bt_menu_*` e `bt_menu_close_*`, os 21 botões do menu, normais e pressionados, e os `_new` de status, inventário e skills, de `menu_icon/`) e grava `Assets/Data/UI/BasicInfoSkin.asset`. Peça ausente fica nula, com um aviso. |
| `NPC dialog skin` | Converte as imagens dos botões da conversa com NPCs (`btn_next`, `btn_close`, `btn_ok` e `btn_cancel` da raiz de `texture/유저인터페이스/`, cada um com `_a`, hover, e `_b`, pressionado) e grava `Assets/Data/UI/NpcSkin.asset`. Peça ausente fica nula, com um aviso. |
| `Shop skin` | Converte as imagens da loja de NPC (`btn_buy`, `btn_sell`, `btn_ok` e `btn_cancel` da raiz de `texture/유저인터페이스/`, cada um com `_a`, hover, e `_b`, pressionado; alça `btn_comparison_resize` de `basic_interface/`) e grava `Assets/Data/UI/ShopSkin.asset`. Peça ausente fica nula, com um aviso. |
| `NPC illustrations` | Converte as ilustrações dos NPCs (`.bmp` e `.png` de `texture/유저인터페이스/illust/`; o resto é ignorado) e as registra no grupo Addressables `NpcIllustrations` (um bundle por imagem), no endereço `npc-illust/<nome em minúsculas, sem extensão>`. Nome nas duas extensões gera só a entrada do `.bmp`. Imagem sem conversão fica fora do grupo, com um aviso. A primeira execução é demorada (barra de progresso, pode ser cancelada e retomada). Rodar de novo sem mudanças não altera nada. |
| `Front skin` | Converte as imagens das telas de entrada (fundo em mosaico `t_배경{1-3}-{1-4}` da raiz de `texture/유저인터페이스/` e, de `login_interface/`, as janelas de login e de servidores, a caixa "Salvar ID" e os botões; de `select_character_ver3/` e `select_character/`, as molduras dos slots, o painel do personagem, as setas de página e os botões de iniciar e excluir; de `make_character_ver2/`, a janela de criação e os controles de raça, sexo, estilo, cor e giro) e grava `Assets/Data/UI/FrontSkin.asset`. Peça ausente fica nula, com um aviso. Converte também as imagens de carregamento (`loading??.jpg`), registra cada uma no grupo Addressables `front-loading` (um bundle por imagem) e grava as referências no mesmo asset. |
| `Client messages` | Lê `msgstringtable_ml.csv` e grava `Assets/Data/Client/ClientMessages.asset`: o texto de cada id de mensagem do servidor (pt; en quando o pt está vazio). Garante o grupo Addressables `client-data`. Rodar de novo sem mudanças não altera nada. |
| `Client titles` | Lê `datainfo/titletable_ptbr.lub` e grava `Assets/Data/Client/ClientTitles.asset`: o texto de cada id de título de jogador. Garante o grupo Addressables `client-data`. Sem o arquivo, o asset é mantido como está. Rodar de novo sem mudanças não altera nada. |
| `Item data` | Lê `System/iteminfo_new.lub` (no idioma da configuração de importação; português por padrão) e grava `Assets/Data/Client/ItemTable.asset`: nome, nome não identificado, número de slots, descrição (identificada e não identificada, com as cores `^RRGGBB` já em rich text), ícones e ilustrações de cada item. Os ícones (`texture/유저인터페이스/item/<recurso>.bmp`) viram sprites em `Assets/Art/Imported/texture/유저인터페이스/item`, entrada de pasta do grupo Addressables `client-item-icons`; as ilustrações (`texture/유저인터페이스/collection/<recurso>.bmp`) seguem o mesmo caminho, na pasta `collection` e no grupo `client-item-illustrations`. As imagens ausentes são listadas num aviso e o item fica sem elas. A primeira execução é demorada (barra de progresso, pode ser cancelada e retomada). Rodar de novo sem mudanças não altera nada. |

## Pré-visualização

| Menu | O que faz |
|---|---|
| `Tools > Ragnarok > Sprite Preview` | Toca uma animação de sprite, com direção, velocidade e âncoras. |
| `Tools > Ragnarok > Unit Composer` | Monta uma unidade pelos ids, como o jogo faz, e a mostra de qualquer lado. |
| `Tools > Ragnarok > Open Map` | Abre a cena de um mapa convertido, com a cena aditiva feita à mão se houver. |

## Rede (`Uninarok > Networking`)

| Menu | O que faz |
|---|---|
| `Dev Login Credentials...` | Guarda o login de dev nas preferências do editor, fora do repositório. |
| `Regenerate Hercules Packet Table` | Regera a tabela de tamanhos de pacote a partir do JSON. |

## Cenas de entrada e builds

Duas cenas de entrada, ambas instâncias do prefab `Entry` (`Assets/Prefabs/Entry/Entry.prefab`):

| Cena | Para quê |
|---|---|
| `Assets/Scenes/Login.unity` | Como o jogador vê: só o `Entry`. Abra esta para testar o fluxo de release. |
| `Assets/Scenes/Bootstrap.unity` | Desenvolvimento: o `Entry` mais o objeto `Dev Auto Login` (auto-login e ferramentas de dev). |

Perfis de build (`Assets/Settings/Build Profiles/`), pela janela Build Profiles do Unity:

| Perfil | Development Build | Cenas da build |
|---|---|---|
| `Windows Release` | desligado | a lista global: só `Login` |
| `Windows Dev` | ligado | própria: `Bootstrap`, depois `Login` |

Regra: a lista global de cenas (`ProjectSettings/EditorBuildSettings.asset`) tem só `Login`, primeira e habilitada. Assim, toda build sem perfil de dev é de release. A `Bootstrap` entra só no perfil `Windows Dev`. Nenhum menu novo.

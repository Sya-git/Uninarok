using System;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Uninarok.Front
{
    // SPEC-0023 FR-1; PLAN-0023 4.7. Peças de imagem das telas de entrada, vindas do cliente original.
    // Gerado por RoFrontSkinImporter (Data/UI/FrontSkin.asset), nunca editado à mão. Peça nula: a tela continua
    // utilizável com o estilo padrão do UiSkin.
    public sealed class FrontSkin : ScriptableObject
    {
        public const int BackgroundRows = 3;
        public const int BackgroundColumns = 4;
        public const int HumanHairStyles = 23;   // por sexo
        public const int DoramHairStyles = 6;    // por sexo
        public const int HairColors = 9;
        public const int PinKeys = 10;

        // Mosaico do fundo, linha por linha a partir do canto superior esquerdo (t_배경{linha}-{coluna}, 256x256 cada).
        public Sprite[] Background = new Sprite[BackgroundRows * BackgroundColumns];

        // Janela de login, com os rótulos de usuário e senha desenhados na própria imagem.
        public Sprite LoginWindow;

        // "Salvar ID" desmarcado e marcado.
        public Sprite SaveIdOff;
        public Sprite SaveIdOn;

        public Sprite ConnectNormal;
        public Sprite ConnectHover;
        public Sprite ConnectPressed;

        public Sprite ExitNormal;
        public Sprite ExitHover;
        public Sprite ExitPressed;

        // Janela da lista de servidores e os botões dela (o cliente original só tem o estado normal nesta pasta).
        public Sprite ServerWindow;
        public Sprite ServerOk;
        public Sprite ServerCancel;

        // Janela do PIN (FR-7): o fundo, as teclas por dígito (0 a 9) e o "Resetar", nos três estados.
        public Sprite PinWindow;
        public Sprite[] PinDigits = new Sprite[PinKeys];
        public Sprite[] PinDigitsHover = new Sprite[PinKeys];
        public Sprite[] PinDigitsPressed = new Sprite[PinKeys];
        public Sprite PinReset;
        public Sprite PinResetHover;
        public Sprite PinResetPressed;

        // Seleção (FR-9). Imagens sem texto: rótulos e textos de botão são desenhados pela tela, salvo onde indicado.
        // Véu preto translúcido sobre o fundo (997x626).
        public Sprite SelectionDim;

        // Slot ocupado (moldura com a faixa do nome embaixo).
        public Sprite SlotNormal;
        public Sprite SlotHover;
        public Sprite SlotPressed;
        public Sprite SlotSelected;

        // Slot vazio (moldura com "+").
        public Sprite EmptySlotNormal;
        public Sprite EmptySlotHover;
        public Sprite EmptySlotPressed;
        public Sprite EmptySlotSelected;

        public Sprite LockedSlot;

        // Painel do selecionado, com o logotipo, 12 linhas sem rótulo e, embaixo, a caixa das setas de página.
        public Sprite InfoPanel;

        public Sprite PageLeftNormal;
        public Sprite PageLeftHover;
        public Sprite PageLeftPressed;
        public Sprite PageLeftDisabled;

        public Sprite PageRightNormal;
        public Sprite PageRightHover;
        public Sprite PageRightPressed;
        public Sprite PageRightDisabled;

        // Iniciar (o Poring, sem texto).
        public Sprite StartNormal;
        public Sprite StartHover;
        public Sprite StartPressed;
        public Sprite StartDisabled;

        // Botão em branco do painel.
        public Sprite PanelButtonNormal;
        public Sprite PanelButtonHover;
        public Sprite PanelButtonPressed;

        // Fechar (X) da seleção.
        public Sprite SelectionCloseNormal;
        public Sprite SelectionCloseHover;
        public Sprite SelectionClosePressed;

        // Exclusão (FR-15, FR-16): o texto em coreano já vem desenhado na imagem.
        // Agendar ("삭제예약").
        public Sprite DeleteReserveNormal;
        public Sprite DeleteReserveHover;
        public Sprite DeleteReservePressed;

        // Cancelar o agendamento ("예약취소").
        public Sprite DeleteCancelNormal;
        public Sprite DeleteCancelHover;
        public Sprite DeleteCancelPressed;

        // Excluir de vez ("삭제").
        public Sprite DeleteNormal;
        public Sprite DeleteHover;
        public Sprite DeletePressed;
        public Sprite DeleteDisabled;

        // Criação (FR-13). Fundo: a seleção desfocada (997x626), atrás da janela.
        public Sprite CreationBackdrop;
        public Sprite CreationWindow;

        public Sprite CreationCloseNormal;
        public Sprite CreationCloseHover;
        public Sprite CreationClosePressed;

        // Criar (botão em branco).
        public Sprite MakeNormal;
        public Sprite MakeHover;
        public Sprite MakePressed;

        // Cartões de raça: "JOB" e ícones de classe desenhados; a faixa do nome da raça vem em branco.
        public Sprite HumanOff;
        public Sprite HumanOn;
        public Sprite DoramOff;
        public Sprite DoramOn;

        // Sexo, com o símbolo desenhado. Off: não escolhido; On: escolhido.
        public Sprite MaleOff;
        public Sprite MaleOn;
        public Sprite MaleHover;
        public Sprite MalePressed;

        public Sprite FemaleOff;
        public Sprite FemaleOn;
        public Sprite FemaleHover;
        public Sprite FemalePressed;

        public Sprite RotateLeftNormal;
        public Sprite RotateLeftHover;
        public Sprite RotateLeftPressed;

        public Sprite RotateRightNormal;
        public Sprite RotateRightHover;
        public Sprite RotateRightPressed;

        // Moldura da célula de um estilo de cabelo, sob a miniatura.
        public Sprite HairStyleCellNormal;
        public Sprite HairStyleCellHover;
        public Sprite HairStyleCellPressed;
        public Sprite HairStyleCellSelected;

        // Miniaturas dos estilos: índice = id do estilo - 1 (número do arquivo).
        public Sprite[] MaleHairStyles = new Sprite[HumanHairStyles];
        public Sprite[] FemaleHairStyles = new Sprite[HumanHairStyles];
        public Sprite[] DoramMaleHairStyles = new Sprite[DoramHairStyles];
        public Sprite[] DoramFemaleHairStyles = new Sprite[DoramHairStyles];

        // Cores de cabelo: índice = número do arquivo - 1 (cor 0 = o quadrado com X, sem tintura).
        public Sprite[] HairColorOff = new Sprite[HairColors];
        public Sprite[] HairColorOn = new Sprite[HairColors];
        public Sprite[] HairColorHover = new Sprite[HairColors];
        public Sprite[] HairColorPressed = new Sprite[HairColors];

        // Imagens da tela de carregamento (FR-17), na ordem dos arquivos loading??.jpg. São grandes: só a referência
        // Addressables fica aqui, a textura é carregada uma por vez e liberada ao esconder.
        public AssetReferenceT<Texture2D>[] LoadingImages = Array.Empty<AssetReferenceT<Texture2D>>();
    }
}

using UnityEngine;

namespace Uninarok.Front
{
    // SPEC-0023 FR-1; PLAN-0023 4.7. Peças de imagem das telas de entrada, vindas do cliente original.
    // Gerado por RoFrontSkinImporter (Data/UI/FrontSkin.asset), nunca editado à mão. Peça nula: a tela continua
    // utilizável com o estilo padrão do UiSkin.
    public sealed class FrontSkin : ScriptableObject
    {
        public const int BackgroundRows = 3;
        public const int BackgroundColumns = 4;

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
    }
}

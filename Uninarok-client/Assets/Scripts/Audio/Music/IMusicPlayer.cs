namespace Uninarok.Audio
{
    // SPEC-0016 FR-2, FR-3, FR-4, FR-6, plano 4.3. A música do jogo. Só na thread principal.
    public interface IMusicPlayer
    {
        string CurrentTrack { get; }            // null = nada na fonte
        float Volume { get; set; }              // 0..1: volume da categoria música, no mixer
        bool MuteWhenUnfocused { get; set; }    // inicia de SoundSettings
        bool Enabled { get; set; }              // SPEC-0022 FR-19: desligada não toca; o pedido atual volta ao ligar
        bool PlayTrack(string nameOrNumber);    // dentro ou fora de mapa; false se desconhecida
        void Play();                            // faixa do mapa atual, do início
        void Stop();
        void EnterMap(string mapName);
        void LeaveMap();                        // começa o carregamento
        void CloseSession();                    // desconexão
    }
}

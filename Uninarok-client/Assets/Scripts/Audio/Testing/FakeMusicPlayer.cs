using System.Collections.Generic;

namespace Uninarok.Audio.Testing
{
    // SPEC-0016 plano 3, 6. Só registra as chamadas, para os testes de quem usa a música.
    public sealed class FakeMusicPlayer : IMusicPlayer
    {
        public readonly List<string> Calls = new List<string>();
        public bool Knows = true;   // resposta de PlayTrack

        public string CurrentTrack { get; set; }
        public float Volume { get; set; } = 1f;
        public bool MuteWhenUnfocused { get; set; }
        public bool Enabled { get; set; } = true;

        public bool PlayTrack(string nameOrNumber)
        {
            Calls.Add("PlayTrack " + nameOrNumber);
            return Knows;
        }

        public void Play() => Calls.Add("Play");
        public void Stop() => Calls.Add("Stop");
        public void EnterMap(string mapName) => Calls.Add("EnterMap " + mapName);
        public void LeaveMap() => Calls.Add("LeaveMap");
        public void CloseSession() => Calls.Add("CloseSession");
    }
}

using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Uninarok.Audio
{
    // SPEC-0016 FR-1, plano 4.2.
    [Serializable]
    public struct MusicTrack
    {
        public string File;                       // "210.mp3", só para busca e log
        public AssetReferenceT<AudioClip> Clip;   // carregado sob demanda
        [Range(0f, 1f)] public float Volume;      // volume do asset; 1 na criação, preservado pelo conversor
    }

    // Gerado por Tools/Ragnarok/Audio/Convert Music; não editar à mão (só o Volume de cada faixa).
    public sealed class MusicTable : ScriptableObject
    {
        const string Extension = ".mp3";

        public MusicTrack[] Tracks;               // todos os mp3 de Audio/BGM
        public string[] Maps; public int[] MapTracks;   // paralelos: "prontera" -> índice em Tracks

        // Faixa do mapa (FR-1). Falso se o mapa não está na tabela.
        public bool TryForMap(string map, out int track)
        {
            track = -1;
            if (string.IsNullOrEmpty(map) || Maps == null || MapTracks == null || Tracks == null)
                return false;

            int count = Math.Min(Maps.Length, MapTracks.Length);
            for (int i = 0; i < count; i++)
            {
                if (!string.Equals(Maps[i], map, StringComparison.OrdinalIgnoreCase))
                    continue;

                int index = MapTracks[i];
                if (index < 0 || index >= Tracks.Length)
                    return false;

                track = index;
                return true;
            }
            return false;
        }

        // Faixa por nome ou número (FR-9): "210", "210.mp3", "1" -> "01.mp3". Sem diferenciar maiúsculas.
        public bool TryResolve(string nameOrNumber, out int track)
        {
            track = -1;
            if (string.IsNullOrEmpty(nameOrNumber) || Tracks == null)
                return false;

            ReadOnlySpan<char> wanted = WithoutExtension(nameOrNumber);
            bool isNumber = TryNumber(wanted, out int number);
            for (int i = 0; i < Tracks.Length; i++)
            {
                if (Tracks[i].File == null)
                    continue;

                ReadOnlySpan<char> name = WithoutExtension(Tracks[i].File);
                if (name.Equals(wanted, StringComparison.OrdinalIgnoreCase)
                    || (isNumber && TryNumber(name, out int other) && other == number))
                {
                    track = i;
                    return true;
                }
            }
            return false;
        }

        static ReadOnlySpan<char> WithoutExtension(string file)
        {
            ReadOnlySpan<char> name = file;
            return name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)
                ? name.Slice(0, name.Length - Extension.Length)
                : name;
        }

        // Só dígitos: sinais e espaços não contam como número de faixa.
        static bool TryNumber(ReadOnlySpan<char> text, out int number)
        {
            return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
        }
    }
}

using UnityEngine;

namespace Uninarok.World.UI
{
    // SPEC-0024 FR-11, FR-13, plano §4.5: a resolução e a tela cheia escolhidas, lembradas neste computador.
    public sealed class PlayerPrefsVideoPrefs : IVideoPrefs
    {
        public const string WidthKey = "Uninarok.Video.Width";
        public const string HeightKey = "Uninarok.Video.Height";
        public const string FullscreenKey = "Uninarok.Video.Fullscreen";

        public bool HasValue => PlayerPrefs.HasKey(WidthKey) && PlayerPrefs.HasKey(HeightKey);

        public Vector2Int Size
        {
            get => new Vector2Int(PlayerPrefs.GetInt(WidthKey, Screen.width), PlayerPrefs.GetInt(HeightKey, Screen.height));
            set
            {
                PlayerPrefs.SetInt(WidthKey, value.x);
                PlayerPrefs.SetInt(HeightKey, value.y);
                PlayerPrefs.Save();
            }
        }

        public bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0;
            set
            {
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}

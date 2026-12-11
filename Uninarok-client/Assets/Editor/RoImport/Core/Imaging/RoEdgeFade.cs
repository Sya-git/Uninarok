using System;

namespace Uninarok.RoImport.Core.Imaging
{
    /// <summary>
    /// Esmaece a borda de uma textura de efeito (PLAN-0012 4.3, D69): RGB e alfa multiplicados por uma rampa suave que vale 0 no
    /// texel da borda e 1 a <c>band × lado menor</c> texels para dentro. Tira o degrau que um brilho aditivo desenha na borda do
    /// quad quando o gradiente da textura chega aceso à borda (a "borda quadrada"); o miolo fica como está.
    /// </summary>
    public static class RoEdgeFade
    {
        /// <summary>A maior faixa aceita, em fração do lado menor.</summary>
        public const float MaxBand = 0.5f;

        public static void Apply(RoImage image, float band)
        {
            if (image == null) throw new ArgumentNullException(nameof(image));
            if (!(band > 0f) || band > MaxBand) throw new ArgumentOutOfRangeException(nameof(band), band, "0 < band <= " + MaxBand);
            int w = image.Width, h = image.Height;
            float texels = Math.Max(1f, band * Math.Min(w, h));
            byte[] p = image.Rgba32;
            for (int y = 0; y < h; y++)
            {
                int dy = Math.Min(y, h - 1 - y);
                for (int x = 0; x < w; x++)
                {
                    int d = Math.Min(dy, Math.Min(x, w - 1 - x));
                    if (d >= texels) continue;
                    float t = d / texels;
                    float f = t * t * (3f - 2f * t);
                    int i = (y * w + x) * 4;
                    for (int c = 0; c < 4; c++) p[i + c] = (byte)(p[i + c] * f + 0.5f);
                }
            }
        }
    }
}

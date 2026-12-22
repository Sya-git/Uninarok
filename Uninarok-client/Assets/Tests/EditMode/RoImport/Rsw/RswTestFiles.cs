using System;
using Uninarok.RoImport.Core.Gnd;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Uninarok.RoImport.Core.Rsw;
using EncodingService = Utilities.Services.EncodingService;

namespace Uninarok.RoImport.Tests.Rsw
{
    /// <summary>
    /// Writes synthetic <c>.rsw</c> files (version 2.1 por padrão, ou a do RoRsw) for the converter tests (TASKS-0006 T2.1), following the layout of
    /// the community format document: header, water, light, ground box, objects, then the quad tree (absent before 2.1).
    /// Test code only: production code never writes or parses these bytes (PLAN-0002 §1).
    /// </summary>
    public static class RswTestFiles
    {
        const int QuadTreeNodes = 1365;   // a full tree of depth 5: 1 + 4 + 16 + 64 + 256 + 1024

        public static byte[] Rsw(RoRsw rsw)
        {
            var b = new List<byte>();
            void I(int v) => b.AddRange(BitConverter.GetBytes(v));
            void F(float v) => b.AddRange(BitConverter.GetBytes(v));
            void V(Vector3 v) { F(v.x); F(v.y); F(v.z); }
            void S(string s, int length)
            {
                var bytes = EncodingService.Korean.GetBytes(s ?? string.Empty);
                var field = new byte[length];
                Array.Copy(bytes, field, Math.Min(bytes.Length, length - 1));
                b.AddRange(field);
            }

            b.AddRange(Encoding.ASCII.GetBytes("GRSW"));
            // A versão pedida é a do RoRsw (padrão 2.1 se não definida). A partir da 2.5 o cabeçalho ganha o número de
            // build (int) e um byte; a partir da 2.6 não há bloco de água (ele vive no GND).
            int major = rsw.VersionMajor == 0 ? 2 : rsw.VersionMajor;
            int minor = rsw.VersionMajor == 0 ? 1 : rsw.VersionMinor;
            bool v25 = major > 2 || (major == 2 && minor >= 5);
            bool hasWater = !(major > 2 || (major == 2 && minor >= 6));
            b.Add((byte)major);
            b.Add((byte)minor);
            if (v25)
            {
                I(rsw.Build);
                b.Add(0);
            }
            S("", 40);
            S(rsw.GndFile, 40);
            S(rsw.GatFile, 40);
            S("", 40);

            if (hasWater)
            {
                F(rsw.Water.Level);
                I(rsw.Water.Type);
                F(rsw.Water.WaveHeight);
                F(rsw.Water.WaveSpeed);
                F(rsw.Water.WavePitch);
                I(3);   // texture cycling
            }

            I(rsw.Light.Longitude);
            I(rsw.Light.Latitude);
            F(rsw.Light.Diffuse.r); F(rsw.Light.Diffuse.g); F(rsw.Light.Diffuse.b);
            F(rsw.Light.Ambient.r); F(rsw.Light.Ambient.g); F(rsw.Light.Ambient.b);
            F(rsw.Light.ShadowOpacity);

            I(0); I(0); I(0); I(0);   // ground box (unused)

            I(rsw.Models.Count + rsw.Lights.Count + rsw.Sounds.Count + rsw.Effects.Count);
            foreach (var m in rsw.Models)
            {
                I(1);
                S(m.Name, 40);
                I(m.AnimType);
                F(m.AnimSpeed);
                I(m.Collision);
                S(m.File, 80);
                S(m.Node, 80);
                V(m.Position);
                V(m.Rotation);
                V(m.Scale);
            }
            foreach (var l in rsw.Lights)
            {
                I(2);
                S(l.Name, 80);
                V(l.Position);
                F(l.Color.r); F(l.Color.g); F(l.Color.b);
                F(l.Range);
            }
            foreach (var s in rsw.Sounds)
            {
                I(3);
                S(s.Name, 80);
                S(s.File, 80);
                V(s.Position);
                F(s.Volume);
                I(s.Width);
                I(s.Height);
                F(s.Range);
                F(s.Interval);
            }
            foreach (var e in rsw.Effects)
            {
                I(4);
                S(e.Name, 80);
                V(e.Position);
                I(e.Preset);
                F(e.Delay);
                F(e.A); F(e.B); F(e.C); F(e.D);
            }

            for (int i = 0; i < QuadTreeNodes * 12; i++) F(0f);
            return b.ToArray();
        }

        /// <summary>
        /// A flat GND 1.7 of <paramref name="width"/> x <paramref name="height"/> cubes at height 0, every top surface tile 0
        /// textured with <c>a.bmp</c>, one empty lightmap: the smallest ground the ground converter turns into a prefab.
        /// </summary>
        public static byte[] Gnd(int width, int height, float zoom = 10f)
        {
            var b = new List<byte>();
            void I(int v) => b.AddRange(BitConverter.GetBytes(v));
            void F(float v) => b.AddRange(BitConverter.GetBytes(v));
            b.AddRange(Encoding.ASCII.GetBytes("GRGN"));
            b.Add(1);
            b.Add(7);
            I(width);
            I(height);
            F(zoom);
            I(1);
            I(80);
            var texture = new byte[80];
            Encoding.ASCII.GetBytes("a.bmp").CopyTo(texture, 0);
            b.AddRange(texture);
            I(1); I(8); I(8); I(1);              // one 8 x 8 lightmap, one cell per grid
            b.AddRange(new byte[8 * 8 * 4]);
            I(1);                                // one tile: u, v of the four corners, texture 0, lightmap 0, white
            F(0); F(1); F(0); F(1);
            F(0); F(0); F(1); F(1);
            b.AddRange(new byte[] { 0, 0, 0, 0, 255, 255, 255, 255 });
            for (int i = 0; i < width * height; i++)
            {
                F(0); F(0); F(0); F(0);
                I(0); I(-1); I(-1);
            }
            return b.ToArray();
        }

        /// <summary>
        /// Um GND 1.9 como <see cref="Gnd"/>, mais o bloco de água por zonas (grade <paramref name="splitWidth"/> por
        /// <paramref name="splitHeight"/>, zonas na ordem do arquivo; níveis e alturas em unidades Ragnarok). O layout foi
        /// conferido lendo o resultado de volta pelo <c>RoGndReader</c> (GRF): uma zona legada, a divisão (largura, altura) e as zonas
        /// (nível, tipo, altura da onda, velocidade, pitch, período).
        /// </summary>
        public static byte[] GndWithWater(int width, int height, int splitWidth, int splitHeight, RoGndWaterZone[] zones, float zoom = 10f)
        {
            var b = new List<byte>(Gnd(width, height, zoom));
            b[5] = 9;
            void I(int v) => b.AddRange(BitConverter.GetBytes(v));
            void F(float v) => b.AddRange(BitConverter.GetBytes(v));
            void Zone(float level, int type, float h, float speed, float pitch, int cycling)
            {
                F(level); I(type); F(h); F(speed); F(pitch); I(cycling);
            }
            Zone(0f, 0, 1f, 2f, 50f, 3);   // a zona legada do GND 1.8, que o GRF lê e o importador ignora
            I(splitWidth);
            I(splitHeight);
            foreach (var z in zones) Zone(z.Level, z.Type, z.WaveHeight, z.WaveSpeed, z.WavePitch, z.TextureCycling);
            return b.ToArray();
        }

        /// <summary>Writes <c>&lt;name&gt;.rsw</c> into the data folder.</summary>
        public static void Write(string dataFolder, string name, RoRsw rsw)
        {
            Directory.CreateDirectory(dataFolder);
            File.WriteAllBytes(Path.Combine(dataFolder, name + ".rsw"), Rsw(rsw));
        }
    }
}

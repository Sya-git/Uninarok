using System.Collections.Generic;
using Uninarok.RoImport.Core.Catalog.Lua;

namespace Uninarok.RoImport.Tests.MapLife
{
    /// <summary>Texto Lua de amostra no formato real do <c>effecttool</c> e do <c>mapskydata</c> (resultado T15.1, PLAN-0006 4.15) e a leitura dele.</summary>
    static class RoLuaSamples
    {
        // Dois emissores de prontera (valores reais) e um sem 'zenable' nem 'texture' (campo faltando).
        public const string EffectTool = @"
_effect_version = { 2 }
_prontera_emitterInfo = {
  [0] = {
    dir1 = { 0, 0, 0 }, dir2 = { 0, 0, 0 }, gravity = { 0, 0, 0 }, pos = { 12, -7, 31.5 }, radius = { 1, 1, 1 },
    color = { 5, 15, 20, 50 }, rate = { 3, 5 }, size = { 20, 40 }, life = { 2000, 3000 },
    speed = { 4 }, texture = ""effect\\smoke1.bmp"", srcmode = { 5 }, destmode = { 2 }, maxcount = { 30 }, zenable = { 1 },
    billboard_off = { 0 }, rotate_angle = { 0, 0, 0 }, scale = { 1, 1 }, eternity = { 1 }
  },
  [1] = {
    dir1 = { 0, 0, 0 }, dir2 = { 0, 0, 0 }, gravity = { 0, 0, 0 }, pos = { -0.6, -3, 53.9 }, radius = { 1, 1, 1 },
    color = { 5, 15, 20, 50 }, rate = { 3, 5 }, size = { 20, 40 }, life = { 2000, 3000 },
    speed = { 4 }, srcmode = { 5 }, destmode = { 2 }, maxcount = { 30 }
  }
}";

        // Duas entradas: uma com tudo (BG_Color, estrelas, neblina, duas nuvens) e uma só com BG_Color.
        public const string SkyData = @"
MapSkyData = {
  [""mapa_a.rsw""] = {
    BG_Color = { 10, 20, 30 }, Star_Effect = true, BG_Fog = true,
    Cloud_Effect = {
      [1] = { Num = 3, CullDist = 500, Size = 100, Size_Extra = 20, Expand_Rate = 1.5, Alpha_Inc_Time = 4, Alpha_Inc_Time_Extra = 1,
              Alpha_Inc_Speed = 2, Alpha_Dec_Time = 5, Alpha_Dec_Time_Extra = 2, Alpha_Dec_Speed = 3, Height = 200, Height_Extra = 50,
              Color = { 255, 200, 100 } },
      [2] = { Num = 1, CullDist = 400, Size = 80, Size_Extra = 10, Expand_Rate = 1, Alpha_Inc_Time = 3, Alpha_Inc_Time_Extra = 1,
              Alpha_Inc_Speed = 1, Alpha_Dec_Time = 3, Alpha_Dec_Time_Extra = 1, Alpha_Dec_Speed = 1, Height = 100, Height_Extra = 10,
              Color = { 1, 2, 3 } }
    }
  },
  [""mapa_b.rsw""] = {
    BG_Color = { 0, 0, 255 }, Old_Cloud_Effect = { 2 }
  }
}";

        public static RoLuaChunk Read(string lua)
        {
            Assert(RoLuaReader.TryRead(lua, null, new Dictionary<string, RoLuaValue>(), out var chunk, out string reason), reason);
            return chunk;
        }

        static void Assert(bool ok, string reason)
        {
            if (!ok) NUnit.Framework.Assert.Fail($"sample Lua refused: {reason}");
        }
    }
}

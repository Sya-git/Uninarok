using System;
using System.Collections.Generic;
using System.Linq;
using Uninarok.RoImport.Core.Catalog.Lua;
using Uninarok.RoImport.Core.MapLife;
using Uninarok.RoImport.Core.Paths;
using GrfHolder = GRF.Core.GrfHolder;
using GrfEntry = GRF.Core.FileEntry;
using GrfRsw = GRF.FileFormats.RswFormat.Rsw;
using GrfGnd = GRF.FileFormats.GndFormat.Gnd;
using EncodingService = Utilities.Services.EncodingService;

namespace Uninarok.RoImport.Core.Formats
{
    /// <summary>Uma linha do levantamento de água (um mapa), em tipos simples, sem tipos do GRF.</summary>
    public sealed class RoMapSurveyRow
    {
        public string Source, Map, GndFile;
        public string RswVersion, GndVersion;
        public float Level, WaveHeight, WaveSpeed, WavePitch;
        public int Type, Cycle;
        public int GndZones, GndSplitW, GndSplitH;
        public int Cubes = -1, CubesUnder = -1, GndMissing;
        /// <summary>Luzes pontuais do RSW (objetos de luz); -1 se o mapa não foi lido.</summary>
        public int Lamps = -1;
        /// <summary>Emissores do <c>effecttool/&lt;mapa&gt;.lub</c> (FR-29); 0 se o mapa não tem arquivo.</summary>
        public int Emitters;
        /// <summary>Entrada de <c>mapskydata</c> do mapa (FR-30): estrelas, neblina de fundo e camadas de nuvens (zero sem entrada).</summary>
        public bool Stars, BackgroundFog;
        public int CloudLayers;
        public string Error;
    }

    /// <summary>Totais do cliente lidos junto da pesquisa: arquivos <c>.lub</c> de effecttool e entradas de mapskydata.</summary>
    public sealed class RoMapSurveyTotals
    {
        public int EffectToolLubs, SkyEntries;
        /// <summary>Totais de mapskydata no cliente inteiro (inclui entradas de mapas sem .rsw nos GRFs).</summary>
        public int SkyStarMaps, SkyFogMaps, SkyCloudLayers, SkyCloudMaps;
    }

    /// <summary>
    /// Adaptador sobre o GRF para o levantamento de água dos mapas (SPEC-0006 FR-14, PLAN-0006 §4.10): abre os GRFs, lê
    /// cada `.rsw` e o seu `.gnd` pela biblioteca e devolve linhas simples. Sem lógica de menu nem de relatório.
    /// Roda em qualquer thread (não usa a API do Unity).
    /// </summary>
    public static class RoGrfMapSurveyReader
    {
        /// <summary>Lê todos os mapas dos GRFs (a ordem dada é a prioridade). `log` recebe mensagens de progresso.</summary>
        public static List<RoMapSurveyRow> Read(string[] grfPaths, List<string> sources, Action<string> log, RoMapSurveyTotals totals = null)
        {
            var rows = new List<RoMapSurveyRow>();
            var previous = EncodingService.DisplayEncoding;
            EncodingService.DisplayEncoding = EncodingService.Korean;
            var holders = new List<(string name, GrfHolder grf)>();
            try
            {
                foreach (var p in grfPaths)
                {
                    var h = new GrfHolder();
                    h.Open(p);
                    string name = System.IO.Path.GetFileName(p);
                    holders.Add((name, h));
                    sources.Add($"{name} ({h.FileTable.Entries.Count} entradas)");
                }

                // Índice por caminho relativo em minúsculas, o primeiro GRF vence.
                var index = new Dictionary<string, (string src, GrfEntry entry)>();
                foreach (var (name, grf) in holders)
                    foreach (var e in grf.FileTable.Entries)
                    {
                        var key = e.RelativePath.Replace('/', '\\').ToLowerInvariant();
                        if (!index.ContainsKey(key)) index[key] = (name, e);
                    }

                // Emissores (effecttool) e céu (mapskydata): lidos pela biblioteca de Lua, uma vez por arquivo (FR-29, FR-30).
                const string EffectFolder = "data\\luafiles514\\lua files\\effecttool\\";
                const string SkyFile = "data\\luafiles514\\lua files\\mapskydata\\mapskydata.lub";
                if (totals != null)
                    totals.EffectToolLubs = index.Keys.Count(k => k.StartsWith(EffectFolder, StringComparison.Ordinal) && k.EndsWith(".lub", StringComparison.Ordinal));
                RoLuaChunk skyChunk = null;
                if (index.TryGetValue(SkyFile, out var skyEntry))
                {
                    skyChunk = ReadChunk(SkyFile, skyEntry.entry.GetDecompressedData(), out string skyReason);
                    if (skyChunk == null) throw new InvalidOperationException($"mapskydata.lub ilegível: {skyReason}");
                    if (totals != null && skyChunk.TryGetTable("MapSkyData", out var skyAll))
                    {
                        totals.SkyEntries = skyAll.Fields.Count;
                        foreach (var key in skyAll.Fields.Keys)
                            if (RoSkyTable.TryParse(skyChunk, key.Replace(".rsw", ""), out var all, out _) && all != null)
                            {
                                if (all.StarEffect) totals.SkyStarMaps++;
                                if (all.BackgroundFog) totals.SkyFogMaps++;
                                totals.SkyCloudLayers += all.Clouds.Length;
                                if (all.Clouds.Length > 0) totals.SkyCloudMaps++;
                            }
                    }
                }

                var rsws = index.Where(kv => kv.Key.EndsWith(".rsw")).OrderBy(kv => kv.Key, StringComparer.Ordinal).ToList();
                log?.Invoke($"[WaterSurvey] {rsws.Count} arquivos .rsw em {string.Join(", ", sources)}");
                int done = 0;
                foreach (var kv in rsws)
                {
                    var row = new RoMapSurveyRow { Source = kv.Value.src, Map = System.IO.Path.GetFileNameWithoutExtension(kv.Key) };
                    rows.Add(row);
                    try
                    {
                        var rsw = new GrfRsw((GRF.MultiType)kv.Value.entry.GetDecompressedData());
                        row.RswVersion = $"{rsw.Header.MajorVersion}.{rsw.Header.MinorVersion}";
                        row.Lamps = rsw.Objects?.OfType<GRF.FileFormats.RswFormat.RswObjects.Light>().Count() ?? 0;
                        var w = rsw.Water;
                        row.Level = w.Level; row.Type = w.Type; row.WaveHeight = w.WaveHeight;
                        row.WaveSpeed = w.WaveSpeed; row.WavePitch = w.WavePitch; row.Cycle = w.TextureCycling;
                        row.GndFile = rsw.Header.GroundFile;
                        var gndKey = ("data\\" + (row.GndFile ?? "").Replace('/', '\\')).ToLowerInvariant();
                        if (index.TryGetValue(gndKey, out var ge))
                        {
                            var gnd = new GrfGnd((GRF.MultiType)ge.entry.GetDecompressedData());
                            row.GndVersion = $"{gnd.Header.MajorVersion}.{gnd.Header.MinorVersion}";
                            var wd = gnd.Water;
                            row.GndSplitW = wd?.WaterSplitWidth ?? 0;
                            row.GndSplitH = wd?.WaterSplitHeight ?? 0;
                            row.GndZones = wd?.Zones?.Count ?? 0;
                            row.Cubes = gnd.Cubes.Count;
                            row.CubesUnder = 0;
                            float limit = w.Level - w.WaveHeight;
                            foreach (var c in gnd.Cubes)
                                if (c.TileUp >= 0 && (c.BottomLeft > limit || c.BottomRight > limit || c.TopLeft > limit || c.TopRight > limit))
                                    row.CubesUnder++;
                        }
                        else row.GndMissing = 1;

                        string effectKey = EffectFolder + row.Map + ".lub";
                        if (index.TryGetValue(effectKey, out var fx))
                        {
                            var chunk = ReadChunk(effectKey, fx.entry.GetDecompressedData(), out string fxReason);
                            if (chunk == null) throw new InvalidOperationException($"{row.Map}.lub ilegível: {fxReason}");
                            if (RoEffectToolTable.TryParse(chunk, row.Map, out var emitters, out _)) row.Emitters = emitters.Length;
                        }
                        if (skyChunk != null && RoSkyTable.TryParse(skyChunk, row.Map, out var sky, out _) && sky != null)
                        {
                            row.Stars = sky.StarEffect; row.BackgroundFog = sky.BackgroundFog; row.CloudLayers = sky.Clouds.Length;
                        }
                    }
                    catch (Exception ex) { row.Error = ex.GetType().Name + ": " + ex.Message; }
                    if (++done % 100 == 0) log?.Invoke($"[WaterSurvey] {done}/{rsws.Count}");
                }
            }
            finally
            {
                foreach (var (_, grf) in holders) grf.Close();
                EncodingService.DisplayEncoding = previous;
            }
            return rows;
        }

        // Decifra o .lub (CP949) e lê o Lua; devolve nulo com o motivo se algum passo falhar.
        static RoLuaChunk ReadChunk(string path, byte[] bytes, out string reason)
        {
            if (!RoLubReader.TryRead(RoPath.Parse(path), bytes, RoLubEncoding.Cp949, out string lua, out reason)) return null;
            return RoLuaReader.TryRead(lua, null, new Dictionary<string, RoLuaValue>(), out var chunk, out reason) ? chunk : null;
        }
    }
}

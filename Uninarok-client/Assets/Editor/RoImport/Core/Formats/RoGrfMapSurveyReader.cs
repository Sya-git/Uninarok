using System;
using System.Collections.Generic;
using System.Linq;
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
        public string Error;
    }

    /// <summary>
    /// Adaptador sobre o GRF para o levantamento de água dos mapas (SPEC-0006 FR-14, PLAN-0006 §4.10): abre os GRFs, lê
    /// cada `.rsw` e o seu `.gnd` pela biblioteca e devolve linhas simples. Sem lógica de menu nem de relatório.
    /// Roda em qualquer thread (não usa a API do Unity).
    /// </summary>
    public static class RoGrfMapSurveyReader
    {
        /// <summary>Lê todos os mapas dos GRFs (a ordem dada é a prioridade). `log` recebe mensagens de progresso.</summary>
        public static List<RoMapSurveyRow> Read(string[] grfPaths, List<string> sources, Action<string> log)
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
    }
}

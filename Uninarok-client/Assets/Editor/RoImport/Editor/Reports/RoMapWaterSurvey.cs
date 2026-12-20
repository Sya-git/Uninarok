using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Formats;
using Row = Uninarok.RoImport.Core.Formats.RoMapSurveyRow;

namespace Uninarok.RoImport.Editor.Reports
{
    /// <summary>
    /// Levantamento de água dos mapas de um ou mais arquivos GRF (SPEC-0006 FR-14, PLAN-0006 §4.10): para cada `.rsw`,
    /// versão, valores de água, versão do GND, zonas de água do GND e quantos cubos ficam sob o nível. Lê tudo pelo
    /// adaptador `RoGrfMapSurveyReader` (Core/Formats; esta ferramenta não usa tipos do GRF) e grava um relatório em Markdown. Só editor.
    /// </summary>
    public static class RoMapWaterSurvey
    {
        const string GrfPrefKey = "Uninarok.RoImport.WaterSurvey.Grf";
        const string ReportPath = "docs/specs/0006-rsw-map-scene/evidence/water-survey.md";

        [MenuItem("Tools/Ragnarok/Reports/Map Water Survey…")]
        static void Menu()
        {
            var last = EditorPrefs.GetString(GrfPrefKey, "");
            var picked = EditorUtility.OpenFilePanel("GRF (data.grf)", string.IsNullOrEmpty(last) ? "" : Path.GetDirectoryName(last), "grf");
            if (string.IsNullOrEmpty(picked)) return;
            EditorPrefs.SetString(GrfPrefKey, picked);
            Run(new[] { picked }, null);
        }

        /// <summary>Começa o levantamento em segundo plano; devolve a tarefa (o relatório vai para `outPath` ou o padrão).</summary>
        public static Task Run(string[] grfPaths, string outPath)
        {
            outPath = string.IsNullOrEmpty(outPath)
                ? Path.GetFullPath(Path.Combine(Application.dataPath, "../../", ReportPath))
                : outPath;
            return Task.Run(() => Survey(grfPaths, outPath));
        }

        static void Survey(string[] grfPaths, string outPath)
        {
            var sources = new List<string>();
            List<Row> rows;
            try { rows = RoGrfMapSurveyReader.Read(grfPaths, sources, Debug.Log); }
            catch (Exception ex) { Debug.LogError("[WaterSurvey] " + ex); return; }

            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllText(outPath, Render(rows, sources), new UTF8Encoding(false));
            Debug.Log($"[WaterSurvey] relatório: {outPath}");
        }

        static string Render(List<Row> rows, List<string> sources)
        {
            var c = System.Globalization.CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("# Levantamento de água dos mapas (RSW e GND)");
            sb.AppendLine();
            sb.AppendLine("Gerado por `Tools/Ragnarok/Reports/Map Water Survey…` (`RoMapWaterSurvey`), lendo pela biblioteca GRF. Regra de cubo com água: topo texturizado e algum canto com altura `> nível − altura da onda` (PLAN-0006 §4.10).");
            sb.AppendLine();
            sb.AppendLine("Fontes: " + string.Join("; ", sources) + ".");
            sb.AppendLine();
            var ok = rows.Where(r => r.Error == null).ToList();
            sb.AppendLine($"Mapas (.rsw): {rows.Count}; lidos: {ok.Count}; com erro: {rows.Count - ok.Count}; sem o GND: {ok.Count(r => r.GndMissing == 1)}.");
            sb.AppendLine();
            sb.AppendLine("## Por versão do RSW");
            sb.AppendLine();
            sb.AppendLine("| RSW | Mapas | Com cubo sob o nível | Nível 0 | Tipos de água vistos | GND (versões) |");
            sb.AppendLine("|---|---|---|---|---|---|");
            foreach (var g in ok.GroupBy(r => r.RswVersion).OrderBy(g => Version.TryParse(g.Key, out var v) ? v : new Version(0, 0)))
                sb.AppendLine($"| {g.Key} | {g.Count()} | {g.Count(r => r.CubesUnder > 0)} | {g.Count(r => r.Level == 0)} | {string.Join(", ", g.Select(r => r.Type).Distinct().OrderBy(t => t))} | {string.Join(", ", g.Where(r => r.GndVersion != null).Select(r => r.GndVersion).Distinct().OrderBy(x => x, StringComparer.Ordinal))} |");
            sb.AppendLine();
            sb.AppendLine("## Por versão do GND");
            sb.AppendLine();
            sb.AppendLine("| GND | Mapas | Com zonas de água | Divisão da água (largura×altura) |");
            sb.AppendLine("|---|---|---|---|");
            foreach (var g in ok.Where(r => r.GndVersion != null).GroupBy(r => r.GndVersion).OrderBy(g => g.Key, StringComparer.Ordinal))
                sb.AppendLine($"| {g.Key} | {g.Count()} | {g.Count(r => r.GndZones > 0)} | {string.Join(", ", g.Select(r => r.GndSplitW + "×" + r.GndSplitH).Distinct())} |");
            sb.AppendLine();
            sb.AppendLine("## Mapas que merecem atenção");
            sb.AppendLine();
            void List(string title, IEnumerable<Row> q)
            {
                var l = q.ToList();
                sb.AppendLine($"- **{title}** ({l.Count}): " + (l.Count == 0 ? "nenhum" : string.Join(", ", l.Take(60).Select(r => r.Map + (r.RswVersion != null ? " " + r.RswVersion : ""))) + (l.Count > 60 ? ", …" : "")));
            }
            var min = ok.Select(r => Version.TryParse(r.RswVersion, out var v) ? v : null).Where(v => v != null).DefaultIfEmpty().Min();
            List("RSW anterior à 2.1", ok.Where(r => Version.TryParse(r.RswVersion, out var v) && v < new Version(2, 1)));
            List("RSW a partir da 2.6", ok.Where(r => Version.TryParse(r.RswVersion, out var v) && v >= new Version(2, 6)));
            List("GND com zonas de água", ok.Where(r => r.GndZones > 0));
            List("Nível 0 com cubos sob o nível (água fantasma se o nível for padrão)", ok.Where(r => r.Level == 0 && r.CubesUnder > 0));
            List("Água com mais de 20.000 cubos", ok.Where(r => r.CubesUnder > 20000));
            List("Tipos 4 ou 6 (opacos)", ok.Where(r => r.Type == 4 || r.Type == 6));
            List("Erros de leitura", rows.Where(r => r.Error != null));
            sb.AppendLine($"- Menor versão de RSW vista: {(min == null ? "-" : min.ToString())}.");
            sb.AppendLine();
            sb.AppendLine("## Tabela");
            sb.AppendLine();
            sb.AppendLine("| Mapa | Fonte | RSW | GND | Nível | Tipo | Altura | Velocidade | Pitch | Período | Zonas GND | Cubos | Cubos com água |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var r in rows.OrderBy(r => r.Map, StringComparer.Ordinal))
            {
                if (r.Error != null) { sb.AppendLine($"| {r.Map} | {r.Source} | erro: {r.Error.Replace('|', '/')} |||||||||||"); continue; }
                sb.AppendLine(string.Join(" | ", new[] { "", r.Map, r.Source, r.RswVersion, r.GndVersion ?? "-", r.Level.ToString("0.##", c), r.Type.ToString(), r.WaveHeight.ToString("0.##", c), r.WaveSpeed.ToString("0.##", c), r.WavePitch.ToString("0.##", c), r.Cycle.ToString(), r.GndZones.ToString(), r.Cubes >= 0 ? r.Cubes.ToString() : "-", r.CubesUnder >= 0 ? r.CubesUnder.ToString() : "-" }).TrimStart() + " |");
            }
            return sb.ToString();
        }
    }
}

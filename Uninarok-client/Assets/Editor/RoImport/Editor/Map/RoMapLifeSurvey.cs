using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Formats;

namespace Uninarok.RoImport.Editor.Map
{
    /// <summary>
    /// Relatório de vida do mapa (SPEC-0006 FR-25, FR-28, FR-33; PLAN-0006 §4.11): lâmpadas (luzes pontuais do RSW) e zonas de
    /// água por mapa dos GRFs, lidas pelo adaptador `RoGrfMapSurveyReader` (Core/Formats). Só editor.
    /// </summary>
    public static class RoMapLifeSurvey
    {
        const string GrfPrefKey = "Uninarok.RoImport.LifeSurvey.Grf";
        const string ReportPath = "docs/specs/0006-rsw-map-scene/evidence/life-survey-lamps.md";

        [MenuItem("Tools/Ragnarok/Reports/Map Life Survey…")]
        static void Menu()
        {
            var last = EditorPrefs.GetString(GrfPrefKey, "");
            var picked = EditorUtility.OpenFilePanel("GRF (data.grf)", string.IsNullOrEmpty(last) ? "" : Path.GetDirectoryName(last), "grf");
            if (string.IsNullOrEmpty(picked)) return;
            EditorPrefs.SetString(GrfPrefKey, picked);
            Run(new[] { picked }, null);
        }

        /// <summary>Gera o relatório e o grava em `outPath` (ou no caminho padrão do repositório). Devolve o caminho gravado.</summary>
        public static string Run(string[] grfPaths, string outPath)
        {
            outPath = string.IsNullOrEmpty(outPath)
                ? Path.GetFullPath(Path.Combine(Application.dataPath, "../../", ReportPath))
                : outPath;
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllText(outPath, Generate(grfPaths), new UTF8Encoding(false));
            Debug.Log($"[LifeSurvey] relatório: {outPath}");
            return outPath;
        }

        /// <summary>
        /// Lê os GRFs (a ordem é a prioridade) e devolve o relatório em Markdown. A tabela por mapa, ordenada por nome (ordinal),
        /// tem as colunas `| Mapa | Fonte | Lâmpadas | Zonas de água | Divisão da água | Emissores | Estrelas | Neblina de fundo | Camadas de nuvens |`,
        /// com a divisão como `LxA` (por exemplo `3×9`), estrelas e neblina como `sim` ou `-` (FR-29, FR-30).
        /// O texto não depende da data nem da execução: duas execuções dão o mesmo texto.
        /// </summary>
        public static string Generate(string[] grfPaths)
        {
            var sources = new List<string>();
            var totals = new RoMapSurveyTotals();
            var rows = RoGrfMapSurveyReader.Read(grfPaths, sources, null, totals);
            var c = System.Globalization.CultureInfo.InvariantCulture;
            var ok = rows.Where(r => r.Error == null).OrderBy(r => r.Map, StringComparer.Ordinal).ToList();
            var sb = new StringBuilder();
            sb.AppendLine("# Levantamento de vida dos mapas (lâmpadas e zonas de água)");
            sb.AppendLine();
            sb.AppendLine("Gerado por `Tools/Ragnarok/Reports/Map Life Survey…` (`RoMapLifeSurvey`), lendo pela biblioteca GRF. Lâmpada = objeto de luz pontual do RSW (FR-25).");
            sb.AppendLine();
            sb.AppendLine("Fontes: " + string.Join("; ", sources) + ".");
            sb.AppendLine();
            sb.AppendLine($"Mapas (.rsw): {rows.Count}; lidos: {ok.Count}; com erro: {rows.Count - ok.Count}; com lâmpadas: {ok.Count(r => r.Lamps > 0)}; total de lâmpadas: {ok.Sum(r => r.Lamps)}.");
            sb.AppendLine();
            sb.AppendLine($"Emissores (effecttool, FR-29): {totals.EffectToolLubs} arquivos .lub; mapas com emissores: {ok.Count(r => r.Emitters > 0)}; total de emissores: {ok.Sum(r => r.Emitters)}.");
            sb.AppendLine();
            sb.AppendLine($"Céu (mapskydata, FR-30), cliente inteiro: {totals.SkyEntries} entradas; mapas com estrelas: {totals.SkyStarMaps}; mapas com neblina de fundo: {totals.SkyFogMaps}; camadas de nuvens: {totals.SkyCloudLayers} em {totals.SkyCloudMaps} mapas.");
            sb.AppendLine();
            sb.AppendLine($"Céu nos mapas com .rsw nos GRFs: mapas com estrelas: {ok.Count(r => r.Stars)}; mapas com neblina de fundo: {ok.Count(r => r.BackgroundFog)}; camadas de nuvens: {ok.Sum(r => r.CloudLayers)} em {ok.Count(r => r.CloudLayers > 0)} mapas (as outras entradas são de mapas sem .rsw nos GRFs).");
            sb.AppendLine();
            sb.AppendLine("## Mapas com mais lâmpadas (insumo do orçamento do FR-28)");
            sb.AppendLine();
            sb.AppendLine("| Mapa | Lâmpadas |");
            sb.AppendLine("|---|---|");
            foreach (var r in ok.OrderByDescending(r => r.Lamps).ThenBy(r => r.Map, StringComparer.Ordinal).Take(20))
                sb.AppendLine($"| {r.Map} | {r.Lamps.ToString(c)} |");
            sb.AppendLine();
            sb.AppendLine("## Mapas com mais emissores");
            sb.AppendLine();
            sb.AppendLine("| Mapa | Emissores |");
            sb.AppendLine("|---|---|");
            foreach (var r in ok.OrderByDescending(r => r.Emitters).ThenBy(r => r.Map, StringComparer.Ordinal).Take(20))
                sb.AppendLine($"| {r.Map} | {r.Emitters.ToString(c)} |");
            sb.AppendLine();
            sb.AppendLine("## Erros de leitura");
            sb.AppendLine();
            var bad = rows.Where(r => r.Error != null).OrderBy(r => r.Map, StringComparer.Ordinal).ToList();
            sb.AppendLine(bad.Count == 0 ? "Nenhum." : string.Join(", ", bad.Select(r => r.Map)) + ".");
            sb.AppendLine();
            sb.AppendLine("## Tabela");
            sb.AppendLine();
            sb.AppendLine("| Mapa | Fonte | Lâmpadas | Zonas de água | Divisão da água | Emissores | Estrelas | Neblina de fundo | Camadas de nuvens |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|");
            foreach (var r in ok)
            {
                string split = r.GndSplitW > 0 && r.GndSplitH > 0 ? $"{r.GndSplitW}×{r.GndSplitH}" : "-";
                sb.AppendLine($"| {r.Map} | {r.Source} | {r.Lamps.ToString(c)} | {r.GndZones.ToString(c)} | {split} | {r.Emitters.ToString(c)} | {(r.Stars ? "sim" : "-")} | {(r.BackgroundFog ? "sim" : "-")} | {r.CloudLayers.ToString(c)} |");
            }
            return sb.ToString();
        }
    }
}

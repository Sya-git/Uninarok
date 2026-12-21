using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Uninarok.Map;
using Uninarok.RoImport.Core.Catalog.Lua;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.Gat;
using Uninarok.RoImport.Core.Gnd;
using Uninarok.RoImport.Core.MapLife;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Rsw;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Core.Water;
using Uninarok.RoImport.Editor.Ledger;
using Uninarok.RoImport.Editor.Pipeline;
using Object = UnityEngine.Object;

namespace Uninarok.RoImport.Editor.Gat
{
    /// <summary>
    /// GAT to the map data asset (PLAN-0005 4.5; SPEC-0005 FR-1, FR-3, FR-6, FR-8). The GAT is read through GRF, the GND
    /// beside it only for its size, zoom and version (the map space and the diagonal), and the RSW beside it, when there is
    /// one, for the map-wide settings (PLAN-0006 4.5, SPEC-0006 FR-7). Everything is built in memory first; the asset is
    /// written in place (one per map, its GUID kept), then the optional cell image, then the ledger (category
    /// <see cref="Category"/>: outputs the asset and the image, dependencies the GND and the RSW).
    /// </summary>
    public sealed class RoMapDataConverter : IRoConverter
    {
        public const string Category = "mapdata";

        /// <summary>
        /// Converter rules; the cell table has its own <see cref="RoGatRules.RulesVersion"/>, folded in below. 2: the
        /// settings from the RSW (PLAN-0006 4.5). 3: water by RSW version and its animation period (D22). 4: the water
        /// planes and the split grid from the GND zones (D26). 5: emissores do effecttool, céu do
        /// mapskydata e <c>BG_Color</c> (PLAN-0006 4.15; FR-29, FR-30, FR-34).
        /// </summary>
        public const int RulesVersion = 5;

        const string LuaFolder = "luafiles514/lua files/";
        const string SkyFile = LuaFolder + "mapskydata/mapskydata.lub";

        /// <summary>The version recorded in the ledger: a change of the converter or of the cell table converts again.</summary>
        static int LedgerRules => RulesVersion * 1000 + RoGatRules.RulesVersion;

        public RoJobKind Kind => RoJobKind.MapData;

        /// <summary><c>.gat</c> files.</summary>
        public bool Handles(RoPath path) => path.Extension == ".gat";

        public RoResult<Object> Convert(RoImportContext ctx, RoPath path)
        {
            var result = ConvertMapData(ctx, path);
            return new RoResult<Object>(result.Status, result.Value, result.Failure);
        }

        static RoResult<MapData> ConvertMapData(RoImportContext ctx, RoPath path)
        {
            var paths = RoMapDataOutputPaths.For(ctx.Roots, path);
            if (!ctx.Source.TryGetFile(path, out var gatFile))
                return Fail(ctx, path, RoIssueCode.SourceMissing, "no such file in the source folder");
            var gndPath = path.WithExtension(".gnd");
            if (!ctx.Source.TryGetFile(gndPath, out var gndFile))
                return Fail(ctx, path, RoIssueCode.SourceMissing, $"no ground '{gndPath.Canonical}' beside it (the map space comes from it)");

            string hash = gatFile.ContentHash();
            var ledger = ctx.Ledger(Category);
            if (!ctx.Force && ledger.IsCurrent(path, hash, LedgerRules, ctx.Source, ctx.Writer)
                           && (!ctx.GatImage || ledger.Find(path).Outputs.Contains(paths.Image)))
            {
                var current = ctx.Writer.Load<MapData>(paths.Asset);
                if (current != null) return RoResult<MapData>.Skipped(current);
            }

            // 1. Read: the GAT through GRF, the GND for its map space and rules.
            if (!RoGatReader.TryRead(path, gatFile.ReadAllBytes(), out var gat, out string reason))
                return Fail(ctx, path, RoIssueCode.GatBadHeader, reason);
            if (!RoGndReader.TryRead(gndPath, gndFile.ReadAllBytes(), null, out var gnd, out reason))
                return Fail(ctx, path, RoIssueCode.CorruptFile, $"the ground '{gndPath.Canonical}' cannot be read: {reason}");
            if (!RoGndRules.TryGet(gnd.VersionMajor, gnd.VersionMinor, out var rules))
                return Fail(ctx, path, RoIssueCode.UnsupportedGndVersion,
                    $"GND version {gnd.VersionMajor}.{gnd.VersionMinor} has no verified ground rules; the map data is not converted");

            // 2. Build: pure and in memory (4.3); a grid that is not twice the ground is reported by the builder (D7).
            var space = new RoMapSpace(gnd.Width, gnd.Height, gnd.Zoom);
            var arrays = RoGatBuilder.Build(path.Canonical, gat, space, rules, ctx.Report);
            if (arrays == null)
                return RoResult<MapData>.Failed(new RoIssue(RoIssueCode.GatGndMismatch, path.Canonical, null,
                    $"the GAT has {gat.Width} x {gat.Height} cells, the GND {gnd.Width} x {gnd.Height} cubes"));
            var image = ctx.GatImage ? RoGatImage.Build(arrays.CellsX, arrays.CellsZ, arrays.Types) : null;

            // The map-wide settings from the RSW beside the GAT, when there is one (PLAN-0006 4.5). An unreadable RSW is
            // reported and the map data is converted without settings; the RSW stays a dependency either way.
            var rswPath = path.WithExtension(".rsw");
            MapSettings settings = null;
            string rswHash = null;
            if (ctx.Source.TryGetFile(rswPath, out var rswFile))
            {
                rswHash = rswFile.ContentHash();
                if (RoRswReader.TryRead(rswPath, rswFile.ReadAllBytes(), out var rsw, out reason))
                {
                    // A fonte da água (PLAN-0006 4.11, D26): RSW < 2.6 fica nos campos escalares; a partir da 2.6 os planos
                    // são as zonas do GND e a divisão vai para o settings.
                    var waterPlan = RoWaterRules.Resolve(rsw, gnd, out var waterIssue);
                    if (waterIssue.HasValue)
                        ctx.Report.Warn(waterIssue.Value, rswPath.Canonical, path.Canonical,
                            $"RSW {rsw.VersionMajor}.{rsw.VersionMinor} keeps its water in the GND zones and the ground has none; the map converts without water");
                    settings = RoMapSettingsBuilder.Build(rsw, gnd.Width, gnd.Height, gnd.Zoom,
                        $"{gnd.VersionMajor}.{gnd.VersionMinor}", $"{gat.VersionMajor}.{gat.VersionMinor}");
                    if (RoWaterRules.UsesGndZones(rsw))
                        settings.AssignWaterZones(waterPlan.SplitWidth, waterPlan.SplitHeight, waterPlan.Zones);
                }
                else
                    ctx.Report.Warn(RoIssueCode.CorruptFile, rswPath.Canonical, path.Canonical,
                        $"the map file cannot be read, the map data has no settings: {reason}");
            }

            // Emissores e céu (FR-29, FR-30, FR-34): ausência não é erro; ilegível avisa e o mapa converte sem o dado.
            var (emitters, emitterHash) = ReadEmitters(ctx, path, space);
            var skyPath = RoPath.Parse(SkyFile);
            var (sky, skyHash) = ReadSky(ctx, path, skyPath);
            if (settings != null && sky != null && sky.HasBackgroundColor) settings.AssignBackground(RoMapLifeBuilder.Background(sky));

            // 3. Write: the asset in place, then the image, then the ledger (4.5).
            try
            {
                string name = path.FileNameWithoutExtension;
                var fresh = ScriptableObject.CreateInstance<MapData>();
                fresh.name = name;
                fresh.Assign(name, arrays.CellsX, arrays.CellsZ, arrays.CellSize, arrays.Origin, arrays.RowSign, arrays.DiagonalFlip,
                    arrays.Heights, arrays.Types, arrays.Flags, arrays.RawTypes);
                fresh.AssignSettings(settings);
                fresh.AssignLife(emitters, RoMapLifeBuilder.Sky(sky));
                var status = ctx.Writer.UpsertObject(paths.Asset, fresh);
                var asset = ctx.Writer.Load<MapData>(paths.Asset);
                var outputs = new List<string> { paths.Asset };

                var previous = ledger.Find(path);
                if (image != null)
                {
                    status = Combine(status, RoGatImageWriter.Write(ctx, paths.Image, image));
                    outputs.Add(paths.Image);
                }
                else if (previous != null && previous.Outputs.Contains(paths.Image) && ctx.Writer.Exists(paths.Image))
                {
                    outputs.Add(paths.Image);   // an image made by an earlier request stays owned, not deleted
                }

                ledger.Record(new RoLedgerEntry
                {
                    Source = path.Canonical,
                    SourceHash = hash,
                    Rules = LedgerRules,
                    Outputs = outputs.ToArray(),
                    Dependencies = Dependencies(gndPath, gndFile.ContentHash(), rswPath, rswHash, EffectToolPath(path), emitterHash, skyPath, skyHash)
                }, ctx.Report);
                return new RoResult<MapData>(status, asset);
            }
            catch (Exception e)
            {
                ledger.Forget(path);
                return Fail(ctx, path, RoIssueCode.Unexpected, $"writing the map data failed: {e.GetType().Name}: {e.Message}");
            }
        }

        static RoPath EffectToolPath(RoPath gat) => RoPath.Parse(LuaFolder + "effecttool/" + gat.FileNameWithoutExtension + ".lub");

        static RoLedgerDependency[] Dependencies(RoPath gnd, string gndHash, RoPath rsw, string rswHash, RoPath tool, string toolHash,
                                                 RoPath sky, string skyHash)
        {
            var list = new List<RoLedgerDependency> { new RoLedgerDependency(gnd.Canonical, gndHash) };
            if (rswHash != null) list.Add(new RoLedgerDependency(rsw.Canonical, rswHash));
            // Os .lub entram só quando existem (ausência não é erro nem dependência).
            if (toolHash != null) list.Add(new RoLedgerDependency(tool.Canonical, toolHash));
            if (skyHash != null) list.Add(new RoLedgerDependency(sky.Canonical, skyHash));
            return list.ToArray();
        }

        /// <summary>Lê e interpreta um .lub pelo RoLubReader (CP949) e pelo RoLuaReader; falso com o motivo se ilegível.</summary>
        static bool TryReadLua(RoPath path, RoSourceFile file, out RoLuaChunk chunk, out string reason)
        {
            chunk = null;
            if (!RoLubReader.TryRead(path, file.ReadAllBytes(), RoLubEncoding.Cp949, out string lua, out reason)) return false;
            return RoLuaReader.TryRead(lua, null, new Dictionary<string, RoLuaValue>(), out chunk, out reason);
        }

        static (MapEmitter[] emitters, string hash) ReadEmitters(RoImportContext ctx, RoPath gat, RoMapSpace space)
        {
            var toolPath = EffectToolPath(gat);
            if (!ctx.Source.TryGetFile(toolPath, out var file)) return (null, null);
            string hash = file.ContentHash();
            if (!TryReadLua(toolPath, file, out var chunk, out string reason))
            {
                ctx.Report.Warn(RoIssueCode.CorruptFile, toolPath.Canonical, gat.Canonical, $"o effecttool não pode ser lido, o mapa fica sem emissores: {reason}");
                return (null, hash);
            }
            // Mapa sem a tabela _<mapa>_emitterInfo (utilitários, 24 arquivos) é ausência, não erro.
            if (!RoEffectToolTable.TryParse(chunk, gat.FileNameWithoutExtension, out var infos, out _)) return (null, hash);
            return (RoMapLifeBuilder.Emitters(infos, space), hash);
        }

        static (RoSkyEntry entry, string hash) ReadSky(RoImportContext ctx, RoPath gat, RoPath skyPath)
        {
            if (!ctx.Source.TryGetFile(skyPath, out var file)) return (null, null);
            string hash = file.ContentHash();
            if (!TryReadLua(skyPath, file, out var chunk, out string reason)
                || !RoSkyTable.TryParse(chunk, gat.FileNameWithoutExtension, out var entry, out reason))
            {
                ctx.Report.Warn(RoIssueCode.CorruptFile, skyPath.Canonical, gat.Canonical, $"o mapskydata não pode ser lido, o mapa fica sem céu: {reason}");
                return (null, hash);
            }
            return (entry, hash);
        }

        /// <summary>Created if the asset was, otherwise Updated if anything changed, otherwise Skipped.</summary>
        static RoStatus Combine(RoStatus asset, RoStatus image)
        {
            if (asset == RoStatus.Created) return RoStatus.Created;
            if (asset == RoStatus.Updated || image == RoStatus.Updated || image == RoStatus.Created) return RoStatus.Updated;
            return asset;
        }

        static RoResult<MapData> Fail(RoImportContext ctx, RoPath path, RoIssueCode code, string message)
        {
            ctx.Report.Warn(code, path.Canonical, null, message);
            return RoResult<MapData>.Failed(new RoIssue(code, path.Canonical, null, message));
        }
    }
}

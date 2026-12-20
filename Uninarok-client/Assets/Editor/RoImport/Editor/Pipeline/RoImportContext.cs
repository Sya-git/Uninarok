using System;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using Uninarok.RoImport.Core.Effects;
using Uninarok.RoImport.Core.Imaging;
using Uninarok.RoImport.Core.Materials;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Editor.Materials;
using Uninarok.RoImport.Core.Output;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Ledger;
using Uninarok.RoImport.Editor.Writing;

namespace Uninarok.RoImport.Editor.Pipeline
{
    /// <summary>
    /// Everything one conversion run shares (plan 4.10; SPEC-0002 FR-2, FR-6): the source, the writer, the report, the
    /// output roots, the PNG codec, the ledgers by category, a per-run memo (repeat requests are free) and the set of items
    /// in progress (a dependency cycle is caught instead of looping). Converters receive it; nothing in it needs a UI.
    /// The members that convert on demand (<c>Texture</c>, <c>Material</c>) are added by T6.2 and T5.3.
    /// </summary>
    public sealed class RoImportContext
    {
        readonly string _ledgerFolder;
        readonly Dictionary<string, RoLedger> _ledgers = new Dictionary<string, RoLedger>(StringComparer.Ordinal);
        readonly Dictionary<string, object> _memo = new Dictionary<string, object>(StringComparer.Ordinal);
        readonly HashSet<string> _inProgress = new HashSet<string>(StringComparer.Ordinal);

        /// <param name="ledgerFolder">Where the ledgers live; the committed <see cref="RoLedger.DefaultFolder"/> unless a test says otherwise.</param>
        public RoImportContext(IRoSource source, RoOutputRoots roots, string ledgerFolder = RoLedger.DefaultFolder, RoReport report = null)
        {
            Source = source ?? throw new ArgumentNullException(nameof(source));
            Roots = roots ?? throw new ArgumentNullException(nameof(roots));
            _ledgerFolder = ledgerFolder ?? throw new ArgumentNullException(nameof(ledgerFolder));
            Report = report ?? new RoReport();
            Writer = new RoAssetWriter(roots);
            Png = new RoPngCodec();
        }

        public IRoSource Source { get; }

        /// <summary>The catalog run of this batch (PLAN-0008 4.7); null outside a catalog import.</summary>
        internal Uninarok.RoImport.Editor.Catalog.RoCatalogRun CatalogPlan { get; set; }
        public RoAssetWriter Writer { get; }
        public RoReport Report { get; }
        public RoOutputRoots Roots { get; }
        public IRoPngCodec Png { get; set; }

        /// <summary>Convert even when the ledger says an item is current.</summary>
        public bool Force { get; set; }

        /// <summary>Also write the optional cell type image of each map data (PLAN-0005 4.5, FR-8).</summary>
        public bool GatImage { get; set; }

        /// <summary>Give converted sprites their index texture, so palettes can recolour them (PLAN-0007 4.4, FR-7).</summary>
        public bool SpritePalettes { get; set; }

        /// <summary>A map scene was converted in this run, or is current.</summary>
        internal bool MapsConverted { get; set; }

        /// <summary>An effect asset was written in this run, so the effect folder exists and needs its Addressables entry (PLAN-0012 4.10).</summary>
        internal bool EffectsConverted { get; set; }

        /// <summary>O <c>effects.txt</c> desta execução, de cuja cópia saem as licenças do aviso (PLAN-0014 4.8); null: a configuração do projeto.</summary>
        internal string EffectsTxtPath { get; set; }

        /// <summary>Where the ledgers (and the sprite sheet index, PLAN-0007 4.2) live.</summary>
        public string LedgerFolder => _ledgerFolder;

        /// <summary>The ledger of a category (<c>texture</c>, <c>material</c>, ...), loaded once per run.</summary>
        public RoLedger Ledger(string category)
        {
            if (!_ledgers.TryGetValue(category, out var ledger))
            {
                ledger = RoLedger.Load(category, _ledgerFolder);
                _ledgers.Add(category, ledger);
            }
            return ledger;
        }

        /// <summary>Saves every ledger this run loaded (each writes only when its text changed).</summary>
        public void SaveLedgers()
        {
            foreach (var ledger in _ledgers.Values) ledger.Save();
            foreach (var save in _savers) save();
        }

        readonly List<Action> _savers = new List<Action>();

        /// <summary>Adds something saved with the ledgers (the sprite sheet index, PLAN-0007 D14).</summary>
        internal void SaveWithLedgers(Action save) => _savers.Add(save);

        sealed class TextureMemo
        {
            public RoResult<Texture2D> Result;
            public string Hash;
        }

        readonly Stack<List<RoLedgerDependency>> _dependencyFrames = new Stack<List<RoLedgerDependency>>();

        /// <summary>
        /// The texture of a Ragnarok path, converted on demand when missing or stale (plan 4.10, FR-6). Repeat requests in a
        /// run are free. A missing, unsupported or corrupt texture is <see cref="RoStatus.Failed"/> with the placeholder as
        /// its value and one warning naming the referrer. While a dependency frame is open, the texture is recorded in it.
        /// </summary>
        public RoResult<Texture2D> Texture(RoPath path, string referrer = null)
        {
            string key = "texture:" + path.Canonical;
            if (!TryGetMemo(key, out TextureMemo memo))
            {
                var result = RoTextureConverter.ConvertTexture(this, path, referrer, out string hash);
                memo = new TextureMemo { Result = result, Hash = hash };
                Memo(key, memo);
                AddDependency(path, hash);
                return result;
            }

            AddDependency(path, memo.Hash);
            return memo.Result.Status == RoStatus.Failed ? memo.Result : RoResult<Texture2D>.Skipped(memo.Result.Value);
        }

        /// <summary>
        /// The ground's Clamp copy of a texture (PLAN-0004 D17), converted on demand like <see cref="Texture"/>, with the
        /// same placeholder and warning rules. The source is recorded as a dependency, as for <see cref="Texture"/>.
        /// </summary>
        public RoResult<Texture2D> GroundTexture(RoPath path, string referrer = null)
        {
            string key = "groundtexture:" + path.Canonical;
            if (!TryGetMemo(key, out TextureMemo memo))
            {
                var result = RoTextureConverter.ConvertTexture(this, path, referrer, out string hash, ground: true);
                memo = new TextureMemo { Result = result, Hash = hash };
                Memo(key, memo);
                AddDependency(path, hash);
                return result;
            }

            AddDependency(path, memo.Hash);
            return memo.Result.Status == RoStatus.Failed ? memo.Result : RoResult<Texture2D>.Skipped(memo.Result.Value);
        }

        /// <summary>The path of the effect texture colour key rules (PLAN-0012 4.3, D6).</summary>
        public const string EffectKeyRulesPath = "Assets/Editor/RoImport/Rules/effect-textures.json";

        RoEffectKeyRules _effectKeyRules;

        /// <summary>
        /// The colour key rules of the effect textures: <see cref="EffectKeyRulesPath"/> unless a test sets its own; keys nothing
        /// when that file is missing.
        /// </summary>
        public RoEffectKeyRules EffectKeyRules
        {
            get => _effectKeyRules ?? (_effectKeyRules = File.Exists(EffectKeyRulesPath)
                ? RoEffectKeyRules.FromJson(File.ReadAllText(EffectKeyRulesPath))
                : new RoEffectKeyRules());
            set => _effectKeyRules = value;
        }

        /// <summary>
        /// The texture of an effect texture path (<c>texture/effect/pok1.tga</c>), converted on demand when missing, stale or
        /// keyed differently from the rules (PLAN-0012 4.3, FR-2). Repeat requests in a run are free; the same failure rules as
        /// <see cref="Texture"/>.
        /// </summary>
        public RoResult<Texture2D> EffectTexture(RoPath path, string referrer = null)
        {
            string key = "effecttexture:" + path.Canonical;
            if (!TryGetMemo(key, out TextureMemo memo))
            {
                var result = Effects.RoEffectTextureConverter.ConvertTexture(this, path, referrer, out string hash);
                memo = new TextureMemo { Result = result, Hash = hash };
                Memo(key, memo);
                AddDependency(path, hash);
                return result;
            }

            AddDependency(path, memo.Hash);
            return memo.Result.Status == RoStatus.Failed ? memo.Result : RoResult<Texture2D>.Skipped(memo.Result.Value);
        }

        /// <summary>
        /// O <c>Texture2DArray</c> de 32 quadros de um tipo de água (PLAN-0006 4.10, FR-32), convertido uma vez por lote. Um quadro
        /// ausente é <see cref="RoStatus.Failed"/> com valor nulo e um aviso <c>WaterTextureMissing</c> (uma vez por tipo); o
        /// chamador converte o mapa sem água. Os 32 arquivos entram no quadro de dependências aberto.
        /// </summary>
        public RoResult<Texture2DArray> WaterTexture(int type, string referrer = null)
        {
            string key = "watertexture:" + type;
            RoResult<Texture2DArray> result;
            if (!TryGetMemo(key, out result))
            {
                result = Water.RoWaterTextureConverter.ConvertType(this, type, referrer);
                Memo(key, result);
            }
            else if (result.Status != RoStatus.Failed)
            {
                result = RoResult<Texture2DArray>.Skipped(result.Value);
            }

            foreach (var frame in Water.RoWaterTextureConverter.Frames(type))
                AddDependency(frame, Source.TryGetFile(frame, out var file) ? file.ContentHash() : string.Empty);
            return result;
        }

        /// <summary>Starts collecting the inputs a converter asks for (its ledger dependencies, plan 4.8). Frames nest.</summary>
        public void BeginDependencies() => _dependencyFrames.Push(new List<RoLedgerDependency>());

        /// <summary>Ends the innermost frame and returns its dependencies (each source once).</summary>
        public RoLedgerDependency[] EndDependencies()
        {
            if (_dependencyFrames.Count == 0) throw new InvalidOperationException("EndDependencies without BeginDependencies.");
            return _dependencyFrames.Pop().ToArray();
        }

        void AddDependency(RoPath path, string hash)
        {
            if (_dependencyFrames.Count == 0) return;
            var frame = _dependencyFrames.Peek();
            foreach (var d in frame)
                if (d.Source == path.Canonical) return;
            frame.Add(new RoLedgerDependency(path.Canonical, hash));
        }

        /// <summary>The shared material of a key, created or updated on demand (plan 4.6, FR-6, FR-9).</summary>
        public RoResult<Material> Material(RoMaterialKey key, string referrer = null) =>
            RoMaterialFactory.GetOrCreate(this, key, referrer);

        /// <summary>
        /// The ground prefab of a <c>.gnd</c> path, converted on demand when missing or stale (PLAN-0004 4.6; SPEC-0002
        /// FR-6), so the map converter of PLAN-0006 asks for it. Repeat requests in a run are free.
        /// </summary>
        public RoResult<GameObject> Ground(RoPath path)
        {
            string key = "ground:" + path.Canonical;
            if (TryGetMemo(key, out RoResult<GameObject> known))
                return known.Status == RoStatus.Failed ? known : RoResult<GameObject>.Skipped(known.Value);

            var result = RoConverterRegistry.For(RoJobKind.Ground).Convert(this, path);
            var typed = new RoResult<GameObject>(result.Status, result.Value as GameObject, result.Failure);
            Memo(key, typed);
            return typed;
        }

        /// <summary>
        /// The map data asset of a <c>.gat</c> path, converted on demand when missing or stale (PLAN-0005 4.5), so the map
        /// converter of PLAN-0006 asks for it. Repeat requests in a run are free.
        /// </summary>
        public RoResult<Uninarok.Map.MapData> MapData(RoPath path)
        {
            string key = "mapdata:" + path.Canonical;
            if (TryGetMemo(key, out RoResult<Uninarok.Map.MapData> known))
                return known.Status == RoStatus.Failed ? known : RoResult<Uninarok.Map.MapData>.Skipped(known.Value);

            var result = RoConverterRegistry.For(RoJobKind.MapData).Convert(this, path);
            var typed = new RoResult<Uninarok.Map.MapData>(result.Status, result.Value as Uninarok.Map.MapData, result.Failure);
            Memo(key, typed);
            return typed;
        }

        /// <summary>
        /// The prefab of a model (<c>model/…/x.rsm</c>), converted on demand when missing or stale (PLAN-0006 4.2, SPEC-0002
        /// FR-6). Repeat requests in a run are free. The model's source is recorded in the open dependency frame, with an
        /// empty hash when it is missing, so a model that appears later converts its maps again.
        /// </summary>
        public RoResult<GameObject> Model(RoPath path)
        {
            string key = "model:" + path.Canonical;
            if (!TryGetMemo(key, out RoResult<GameObject> known))
            {
                var result = RoConverterRegistry.For(RoJobKind.Model).Convert(this, path);
                known = new RoResult<GameObject>(result.Status, result.Value as GameObject, result.Failure);
                Memo(key, known);
            }
            else if (known.Status != RoStatus.Failed)
            {
                known = RoResult<GameObject>.Skipped(known.Value);
            }

            AddDependency(path, Source.TryGetFile(path, out var file) ? file.ContentHash() : string.Empty);
            return known;
        }

        /// <summary>
        /// A sprite of an ACT with a given SPR (PLAN-0007 4.4): its animation, or for a static ACT its sprite, converted on
        /// demand when missing or stale. Repeat requests in a run are free. A later spec passes its own pairs here.
        /// </summary>
        public RoResult<UnityEngine.Object> Sprite(RoPath act, RoPath spr, Sprites.RoSpriteOptions options = null) =>
            Sprites.RoSpriteConverter.Convert(this, act, spr, options);

        /// <summary>A result already produced in this run, by key (e.g. <c>texture:texture/a.bmp</c>).</summary>
        internal bool TryGetMemo<T>(string key, out T value)
        {
            if (_memo.TryGetValue(key, out object stored) && stored is T typed)
            {
                value = typed;
                return true;
            }
            value = default;
            return false;
        }

        internal void Memo<T>(string key, T value) => _memo[key] = value;

        /// <summary>Marks an item as being converted; false if it already is (a dependency cycle).</summary>
        internal bool TryEnter(string key) => _inProgress.Add(key);

        internal void Exit(string key) => _inProgress.Remove(key);
    }
}

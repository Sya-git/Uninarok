using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using Uninarok.Catalog;
using Uninarok.Effects;
using Uninarok.World.View;

namespace Uninarok.World.Dev
{
    /// <summary>What the dev command plays through (the game's <see cref="EffectSystem"/> in the game, a fake in tests).</summary>
    internal interface IEffectBackend
    {
        bool IsReady { get; }
        bool IsLoading { get; }
        /// <summary>Starts loading what plays need (once); <paramref name="done"/> gets null on success, else the reason.</summary>
        void BeginLoad(Action<string> done);
        bool HasCharacter { get; }
        /// <summary>Id de servidor do próprio personagem (só vale com <see cref="HasCharacter"/>).</summary>
        uint OwnId { get; }
        /// <summary>True quando a unidade de id <paramref name="id"/> está à vista.</summary>
        bool InSight(uint id);
        bool HasMap { get; }
        bool InMap(int x, int y);
        /// <summary>A ponta numa célula do mapa atual.</summary>
        EffectEnd CellEnd(int x, int y);
        /// <summary>True when the catalog knows the path; <paramref name="key"/> is the name to show.</summary>
        bool Resolve(string path, out string key);
        /// <summary>Acrescenta a <paramref name="keys"/> o caminho de cada entrada do catálogo sob a pasta.</summary>
        void CollectFolder(string folder, List<string> keys);
        EffectHandle Play(string path, in EffectContext context, bool loop);
        void Stop(EffectHandle handle);
        void StopAll();
    }

    /// <summary>
    /// <c>/effect</c> (SPEC-0012 FR-8, FR-13, PLAN-0012 4.8, D31): plays an effect (or every effect of a folder) with the anchor,
    /// the other end and the hits asked for, and stops what it started. Loads the catalog on first use. Dev only (assembly-level
    /// guard).
    /// </summary>
    internal sealed class EffectDevCommands
    {
        readonly IEffectBackend _backend;
        readonly Action<string> _show;
        readonly List<EffectHandle> _handles = new List<EffectHandle>(16);
        string _pending;

        internal EffectDevCommands(IEffectBackend backend, Action<string> show)
        {
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _show = show ?? (_ => { });
        }

        /// <summary>The handles started and not yet stopped (tests).</summary>
        internal int Started => _handles.Count;

        /// <summary>Adds <c>/effect</c> to the command line of a world and stops its effects on a map change.</summary>
        internal static EffectDevCommands Register(DevCommandLine line, WorldBootstrap world)
        {
            var backend = new WorldEffectBackend(world);
            var commands = new EffectDevCommands(backend, line.Show);
            line.AddWithArguments("/effect", commands.Run);
            world.MapChanged += _ => commands.OnMapChanged();
            return commands;
        }

        internal void OnMapChanged()
        {
            _backend.StopAll();
            _handles.Clear();
        }

        /// <summary>Runs the arguments of <c>/effect</c>; returns the message to show.</summary>
        internal string Run(string args)
        {
            if (!EffectCommand.TryParse(args, out var cmd, out var error)) return error;
            if (cmd.Kind == EffectCommandKind.Stop) return Stop();

            if (!_backend.IsReady)
            {
                _pending = args;
                if (_backend.IsLoading) return "loading effects, try again in a moment";
                _backend.BeginLoad(OnLoaded);
                return "loading effects...";
            }
            return Play(cmd);
        }

        void OnLoaded(string failure)
        {
            var args = _pending;
            _pending = null;
            if (failure != null)
            {
                _show("effects could not be loaded: " + failure);
                return;
            }
            if (args != null) _show(Run(args));
        }

        string Stop()
        {
            int n = 0;
            for (int i = 0; i < _handles.Count; i++)
            {
                _backend.Stop(_handles[i]);
                n++;
            }
            _handles.Clear();
            return "stopped " + n;
        }

        const string NothingPlayed = "nothing was played (see the log)";

        string Play(EffectCommand cmd)
        {
            if (!TryEnd(cmd.Anchor, out var anchor, out var error)) return error;
            if (!TryEnd(cmd.Other, out var other, out error)) return error;
            var context = new EffectContext(anchor, other, cmd.Hits);

            char last = cmd.Path[cmd.Path.Length - 1];
            if (last == '/' || last == '\\') return PlayFolder(cmd.Path, context, cmd.Loop);

            bool known = _backend.Resolve(cmd.Path, out string key);
            if (!Start(cmd.Path, context, cmd.Loop)) return NothingPlayed;
            return known ? "playing " + key : "unknown effect path: " + cmd.Path + " (placeholder playing)";
        }

        // Toca todo asset da pasta com o mesmo contexto; a mensagem traz quantos começaram.
        string PlayFolder(string folder, in EffectContext context, bool loop)
        {
            var keys = new List<string>();
            _backend.CollectFolder(folder, keys);
            if (keys.Count == 0) return "no effects in folder " + folder;
            int n = 0;
            for (int i = 0; i < keys.Count; i++)
                if (Start(keys[i], context, loop)) n++;
            return n > 0 ? $"playing {n} effects in {folder}" : NothingPlayed;
        }

        bool Start(string path, in EffectContext context, bool loop)
        {
            var handle = _backend.Play(path, context, loop);
            if (!handle.IsValid) return false;
            _handles.Add(handle);
            return true;
        }

        // Converte uma ponta escrita no comando; false com a mensagem quando o mundo não a tem.
        bool TryEnd(in EffectCommandEnd written, out EffectEnd end, out string error)
        {
            end = default;
            error = null;
            switch (written.Kind)
            {
                case EffectCommandEndKind.Self:
                    if (!_backend.HasCharacter) error = "no character";
                    else end = EffectEnd.Entity(_backend.OwnId);
                    break;
                case EffectCommandEndKind.Unit:
                    if (!_backend.InSight(written.UnitId)) error = $"unit {written.UnitId} not in sight";
                    else end = EffectEnd.Entity(written.UnitId);
                    break;
                case EffectCommandEndKind.Cell:
                    if (!_backend.HasMap) error = "no map";
                    else if (!_backend.InMap(written.CellX, written.CellY)) error = $"cell {written.CellX} {written.CellY} is outside the map";
                    else end = _backend.CellEnd(written.CellX, written.CellY);
                    break;
            }
            return error == null;
        }
    }

    /// <summary>The backend on the game's <see cref="EffectSystem"/> and a world; the catalog, the settings and the effect sprite catalog load through Addressables (D31).</summary>
    sealed class WorldEffectBackend : IEffectBackend
    {
        const string SettingsKey = "Assets/Settings/Effects/EffectSettings.asset";

        readonly WorldBootstrap _world;
        AsyncOperationHandle<EffectCatalog> _catalog;
        AsyncOperationHandle<EffectSettings> _settings;
        AsyncOperationHandle<SpriteCatalog> _sprites;
        Action<string> _done;
        int _waiting;
        string _failure;

        internal WorldEffectBackend(WorldBootstrap world) => _world = world;

        public bool IsReady => EffectSystem.Catalog != null && EffectSystem.Settings != null;
        public bool IsLoading { get; private set; }

        public void BeginLoad(Action<string> done)
        {
            IsLoading = true;
            _done = done;
            _failure = null;
            _waiting = 3;
            _catalog = EffectCatalog.LoadAsync();
            _settings = Addressables.LoadAssetAsync<EffectSettings>(SettingsKey);
            _sprites = SpriteCatalog.LoadAsync(SpriteCatalogCategory.Effects);
            _catalog.Completed += _ => OneDone();
            _settings.Completed += _ => OneDone();
            _sprites.Completed += _ => OneDone();
        }

        void OneDone()
        {
            if (--_waiting > 0) return;
            IsLoading = false;
            var done = _done;
            _done = null;
            if (_catalog.Status != AsyncOperationStatus.Succeeded) _failure = "catalog: " + _catalog.OperationException?.Message;
            else if (_settings.Status != AsyncOperationStatus.Succeeded) _failure = "settings: " + _settings.OperationException?.Message;
            if (_failure != null)
            {
                if (_catalog.IsValid()) Addressables.Release(_catalog);
                if (_settings.IsValid()) Addressables.Release(_settings);
                done?.Invoke(_failure);
                return;
            }
            // A sprite catalog that failed leaves sprite entries undrawn; the rest plays.
            if (_sprites.Status == AsyncOperationStatus.Succeeded) EffectSystem.SpriteCatalog = _sprites.Result;
            else Debug.LogWarning("[Effects] no effect sprite catalog; sprite entries cannot draw");
            EffectSystem.SpriteMaterial = _world.UnitMaterial;
            EffectSystem.Settings = _settings.Result;
            EffectSystem.Catalog = _catalog.Result;
            done?.Invoke(null);
        }

        public bool HasCharacter => _world.Session?.Model != null && InSight(OwnId);
        public uint OwnId => _world.Session?.Model?.OwnId ?? 0;

        // À vista = a mesma regra de PresenterEffectEntities, que dá a posição da ponta.
        public bool InSight(uint id)
        {
            var view = _world.Presenter?.ViewOf(id);
            return view != null;
        }

        public bool HasMap => _world.Map != null;
        public bool InMap(int x, int y) => _world.Map != null && _world.Map.InBounds(x, y);
        public EffectEnd CellEnd(int x, int y) => EffectEnd.Cell(_world.Map, x, y);

        public bool Resolve(string path, out string key)
        {
            key = path;
            if (!EffectSystem.Catalog.TryResolve(path, out _)) return false;
            if (EffectPath.TryNormalize(path, out var normal)) key = normal;
            return true;
        }

        public void CollectFolder(string folder, List<string> keys)
        {
            var catalog = EffectSystem.Catalog;
            var entries = new List<EffectRef>();
            catalog.CollectFolder(folder, entries);
            for (int i = 0; i < entries.Count; i++) keys.Add(catalog.KeyOf(entries[i]));
        }

        public EffectHandle Play(string path, in EffectContext context, bool loop) => EffectSystem.Play(path, context, loop);
        public void Stop(EffectHandle handle) => EffectSystem.Stop(handle);
        public void StopAll() => EffectSystem.StopAll();
    }
}

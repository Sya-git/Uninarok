using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Uninarok.ClientData
{
    // SPEC-0021 FR-9, FR-13, plano §4.2. Só na thread principal.
    public sealed class ItemDatabase
    {
        readonly ItemTableAsset _table;
        // Ids desconhecidos já avisados.
        readonly HashSet<uint> _unknown = new HashSet<uint>();

        // Handle da tabela; default (inválido) quando o banco vem direto do construtor.
        AsyncOperationHandle<ItemTableAsset> _load;

        internal ItemDatabase(ItemTableAsset table) => _table = table;

        // O handle devolvido completa com o banco; se a tabela não carregar, ele falha (Result nulo).
        // Release() no resultado solta o handle da tabela. O handle devolvido retém a sua própria
        // referência a ela, então quem chama também o libera com Addressables.Release.
        public static AsyncOperationHandle<ItemDatabase> LoadAsync()
        {
            var load = Addressables.LoadAssetAsync<ItemTableAsset>(ClientDataKeys.ItemTable);
            return Addressables.ResourceManager.CreateChainOperation<ItemDatabase, ItemTableAsset>(load, done =>
            {
                if (done.Status != AsyncOperationStatus.Succeeded)
                {
                    Addressables.Release(done);
                    return Addressables.ResourceManager.CreateCompletedOperation<ItemDatabase>(null, "ItemDatabase: loading the item table failed.");
                }

                var database = new ItemDatabase(done.Result) { _load = done };
                return Addressables.ResourceManager.CreateCompletedOperation(database, null);
            });
        }

        public void Release()
        {
            if (_load.IsValid()) Addressables.Release(_load);
            _load = default;
        }

        public string Name(uint id, bool identified)
        {
            if (!TryFind(id, out var record)) return UnknownName(id);
            return identified ? record.Name : record.UnidentifiedName;
        }

        // Exemplo: "+7 Faca [3]".
        public string FullName(uint id, bool identified, int refine)
        {
            if (!TryFind(id, out var record)) return UnknownName(id);
            if (!identified) return record.UnidentifiedName;

            var name = record.Name;
            if (refine > 0) name = $"+{refine} {name}";
            if (record.Slots > 0) name = $"{name} [{record.Slots}]";
            return name;
        }

        // Null: sem ícone.
        public AssetReferenceSprite Icon(uint id, bool identified)
        {
            if (!TryFind(id, out var record)) return null;
            var index = identified ? record.Icon : record.UnidentifiedIcon;
            return index < 0 ? null : _table.Icons[index];
        }

        // SPEC-0026 FR-9, plano §4.9. Linhas em rich text; vazia para item sem descrição ou desconhecido.
        public IReadOnlyList<string> Description(uint id, bool identified)
        {
            if (!TryFind(id, out var record)) return Array.Empty<string>();
            return (identified ? record.Description : record.UnidentifiedDescription) ?? Array.Empty<string>();
        }

        // Null: sem ilustração.
        public AssetReferenceSprite Illustration(uint id, bool identified)
        {
            if (!TryFind(id, out var record)) return null;
            var index = identified ? record.Illustration : record.UnidentifiedIllustration;
            return index < 0 ? null : _table.Illustrations[index];
        }

        // Número de encaixes de carta; 0 para item desconhecido.
        public int SlotCount(uint id) => TryFind(id, out var record) ? record.Slots : 0;

        static string UnknownName(uint id) => $"#{id}";

        // Busca binária: os registros são ordenados por Id. Avisa uma vez por id ausente.
        bool TryFind(uint id, out ItemTableAsset.Record record)
        {
            var records = _table.Records;
            int low = 0, high = records.Length - 1;
            while (low <= high)
            {
                var middle = (low + high) / 2;
                var candidate = records[middle].Id;
                if (candidate == id)
                {
                    record = records[middle];
                    return true;
                }

                if (candidate < id) low = middle + 1;
                else high = middle - 1;
            }

            if (_unknown.Add(id)) Debug.LogWarning($"[ClientData] unknown item id {id}");
            record = default;
            return false;
        }
    }
}

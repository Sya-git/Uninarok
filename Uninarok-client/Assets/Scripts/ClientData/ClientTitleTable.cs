using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Uninarok.ClientData
{
    // SPEC-0021 FR-7, plano §4.2. Asset gerado pelo importador a partir da titletable_ptbr.lub do cliente.
    public sealed class ClientTitleTable : ScriptableObject
    {
        public int[] Ids;       // crescentes, para a busca binária
        public string[] Titles; // paralelo a Ids

        // Quem chama libera o handle com Addressables.Release, inclusive quando a carga falha.
        public static AsyncOperationHandle<ClientTitleTable> LoadAsync() =>
            Addressables.LoadAssetAsync<ClientTitleTable>(ClientDataKeys.ClientTitles);

        public bool TryGet(int titleId, out string title)
        {
            int i = Array.BinarySearch(Ids, titleId);
            title = i >= 0 ? Titles[i] : null;
            return i >= 0;
        }
    }
}

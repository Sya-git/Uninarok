using System;
using UnityEngine;

namespace Uninarok.ClientData
{
    // SPEC-0021 FR-9, FR-13, FR-14, plano §4.1. Asset gerado pelo importador; os dois arrays são indexados
    // pelo id de mensagem do servidor.
    public sealed class ClientMessageTable : ScriptableObject
    {
        public string[] Keys;
        public string[] Texts;

        public bool TryGet(int id, out string text) => throw new NotImplementedException();

        public bool TryGetByKey(string key, out string text) => throw new NotImplementedException();
    }
}

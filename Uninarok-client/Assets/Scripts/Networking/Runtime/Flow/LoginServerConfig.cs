using System;
using UnityEngine;

namespace Uninarok.Networking.Flow
{
    /// <summary>Endereço do servidor de login lido de <c>server.json</c> (SPEC-0023 FR-5, plan 4.1).</summary>
    public static class LoginServerConfig
    {
        [Serializable]
        private sealed class Data
        {
            public string host;
            public int port;                                    // int: um valor fora de faixa não pode ser truncado para ushort
        }

        /// <summary>
        /// Lê <c>{"host":"127.0.0.1","port":6900}</c>. Devolve <c>false</c>, sem lançar exceção, se o conteúdo estiver
        /// vazio ou não for JSON, se faltar o host ou se a porta não estiver entre 1 e 65535.
        /// </summary>
        public static bool TryParse(string json, out string host, out ushort port)
        {
            host = null;
            port = 0;
            if (string.IsNullOrWhiteSpace(json)) return false;

            Data data;
            try { data = JsonUtility.FromJson<Data>(json); }
            catch (ArgumentException) { return false; }         // JSON malformado

            if (data == null || string.IsNullOrWhiteSpace(data.host)) return false;
            if (data.port < 1 || data.port > ushort.MaxValue) return false;

            host = data.host;
            port = (ushort)data.port;
            return true;
        }
    }
}

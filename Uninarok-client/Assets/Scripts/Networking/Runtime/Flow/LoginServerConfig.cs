namespace Uninarok.Networking.Flow
{
    /// <summary>Endereço do servidor de login lido de <c>server.json</c> (SPEC-0023 FR-5, plan 4.1).</summary>
    public static class LoginServerConfig
    {
        /// <summary>Lê <c>{"host":"127.0.0.1","port":6900}</c>. Ainda sem lógica: implementado em T1.2.</summary>
        public static bool TryParse(string json, out string host, out ushort port)
        {
            host = null;
            port = 0;
            return false;
        }
    }
}

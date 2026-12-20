using System;
using System.IO;
using NUnit.Framework;
using GrfHolder = GRF.Core.GrfHolder;

namespace Uninarok.RoImport.Tests.Gnd
{
    /// <summary>
    /// Acesso aos arquivos de mapa do cliente completo (<c>data.grf</c> e <c>event.grf</c>) pela biblioteca GRF, para os testes
    /// <c>NeedsData</c> de mapas que não estão na pasta de dados de trabalho (PLAN-0006 §6). Sem o GRF ou sem o arquivo o teste é
    /// ignorado com mensagem, nunca falha.
    /// </summary>
    public static class GrfTestData
    {
        public const string Category = "NeedsData";
        static readonly string[] GrfPaths = { @"D:\Games\Ragnarok\data.grf", @"D:\Games\Ragnarok\event.grf" };

        /// <summary>Os bytes decodificados de <c>data\&lt;map&gt;&lt;extension&gt;</c> (por exemplo ".gnd"), ou um teste ignorado.</summary>
        public static byte[] MapFile(string map, string extension)
        {
            string wanted = $"data\\{map}{extension}".ToLowerInvariant();
            bool anyGrf = false;
            foreach (var path in GrfPaths)
            {
                if (!File.Exists(path)) continue;
                anyGrf = true;
                var grf = new GrfHolder();
                try
                {
                    grf.Open(path);
                    foreach (var entry in grf.FileTable.Entries)
                        if (entry.RelativePath.Replace('/', '\\').ToLowerInvariant() == wanted)
                            return entry.GetDecompressedData();
                }
                finally { grf.Close(); }
            }
            Assert.Ignore(anyGrf ? $"{wanted} not found in the GRFs" : $"GRF not found: {GrfPaths[0]}");
            return Array.Empty<byte>();
        }
    }
}

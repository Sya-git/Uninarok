using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using Uninarok.ClientData;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Tests.Catalog;

namespace Uninarok.RoImport.Tests
{
    /// <summary>
    /// SPEC-0021 FR-9 e FR-13, plano §4.2. Precisa dos arquivos do cliente (<c>NeedsData</c>): sem o <c>iteminfo_new.lub</c>
    /// o teste é ignorado, nunca falha. Confere a poção vermelha (id 501) na tabela do cliente lida por <see cref="RoItemTable"/>
    /// e no asset gerado pelo importador de itens. Não roda o importador: ele leva minutos e regrava os assets.
    /// </summary>
    public class ItemDataImportTests
    {
        // Poção vermelha (FR-9).
        const int RedPotionId = 501;

        // SPEC-0026 FR-9 (plano §4.9): o asset regenerado. A faca (1201) é uma arma com encaixe.
        [Test, Category(CatalogTestFiles.Category)]
        public void ItemDataImport_Knife_SlotsDescriptionAndIllustration()
        {
            const int knifeId = 1201;
            var table = AssetDatabase.LoadAssetAtPath<ItemTableAsset>(ClientDataKeys.ItemTable);
            Assert.That(table, Is.Not.Null, "asset ausente; rode o menu Uninarok/RO Import/Item data");

            var colorCode = new Regex(@"\^[0-9A-Fa-f]{6}");
            ItemTableAsset.Record? knife = null;
            foreach (var record in table.Records)
            {
                if (record.Id == knifeId) knife = record;
                foreach (string line in record.Description)
                    if (colorCode.IsMatch(line)) Assert.Fail($"item {record.Id}: {line}");
                foreach (string line in record.UnidentifiedDescription)
                    if (colorCode.IsMatch(line)) Assert.Fail($"item {record.Id}: {line}");
            }

            Assert.That(knife.HasValue, Is.True, "registro 1201 ausente no asset");
            Assert.That(knife.Value.Slots, Is.GreaterThan(0));
            Assert.That(knife.Value.Description, Is.Not.Empty);
            Assert.That(knife.Value.Illustration, Is.GreaterThanOrEqualTo(0), "ilustração da faca ausente");
            string path = AssetDatabase.GUIDToAssetPath(table.Illustrations[knife.Value.Illustration].AssetGUID);
            Assert.That(path, Does.Contain("/collection/"));
            Assert.That(AssetDatabase.LoadMainAssetAtPath(path), Is.Not.Null, "asset da ilustração não existe: " + path);
        }

        [Test, Category(CatalogTestFiles.Category)]
        public void ItemDataImport_RedPotion_NameAndIcon()
        {
            // A tabela do cliente sai do leitor do RoImport; sem os arquivos o CatalogTestFiles ignora o teste.
            string lua = CatalogTestFiles.SystemLua(RoItemTable.FileName(RoItemTableLanguage.Portuguese), RoLubEncoding.Utf8);
            Assert.That(RoItemTable.TryRead(lua, "iteminfo_new.lub", out var client, out string reason), Is.True, reason);
            Assert.That(client.TryGet(RedPotionId, out var clientPotion), Is.True, "poção vermelha ausente na tabela do cliente");
            Assert.That(clientPotion.IdentifiedName, Is.Not.Null.And.Not.Empty, "nome mostrado da poção no cliente");
            Assert.That(clientPotion.IdentifiedResource, Is.Not.Null.And.Not.Empty, "recurso do ícone da poção no cliente");

            // O asset gerado por RoItemDataImporter (menu Uninarok/RO Import/Item data) é o que o jogo carrega.
            var table = AssetDatabase.LoadAssetAtPath<ItemTableAsset>(ClientDataKeys.ItemTable);
            Assert.That(table, Is.Not.Null, "asset ausente; rode o menu Uninarok/RO Import/Item data");

            ItemTableAsset.Record? potion = null;
            foreach (var record in table.Records)
            {
                if (record.Id == RedPotionId)
                {
                    potion = record;
                    break;
                }
            }
            Assert.That(potion.HasValue, Is.True, "registro 501 ausente no asset");
            var record501 = potion.Value;

            // O nome vem do identifiedDisplayName do cliente (FR-9).
            Assert.That(record501.Name, Is.Not.Null.And.Not.Empty, "nome da poção no asset");
            Assert.That(record501.Name, Is.EqualTo(clientPotion.IdentifiedName));

            // O ícone é um índice em Icons; -1 significa sem ícone (FR-13).
            Assert.That(record501.Icon, Is.GreaterThanOrEqualTo(0), "referência de ícone da poção ausente");
            Assert.That(record501.Icon, Is.LessThan(table.Icons.Length));
            var icon = table.Icons[record501.Icon];
            Assert.That(icon, Is.Not.Null);
            Assert.That(icon.AssetGUID, Is.Not.Null.And.Not.Empty, "GUID do ícone da poção vazio");

            // O GUID tem de resolver para um asset existente no projeto.
            string path = AssetDatabase.GUIDToAssetPath(icon.AssetGUID);
            Assert.That(path, Is.Not.Null.And.Not.Empty, "GUID do ícone não resolve para um asset");
            Assert.That(AssetDatabase.LoadMainAssetAtPath(path), Is.Not.Null, "asset do ícone não existe: " + path);
        }
    }
}

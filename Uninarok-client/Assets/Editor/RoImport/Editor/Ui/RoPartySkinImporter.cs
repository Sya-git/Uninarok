using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Formats;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Core.Source;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.World.UI.Social;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;   // o nome da classe é igual ao do namespace raiz

namespace Uninarok.RoImport.Editor.Ui
{
    // SPEC-0031 FR-1, FR-18, FR-19, FR-21, FR-22; PLAN-0031 4.8. Gera o PartySkin com a mesma conversão e a mesma regra de
    // peça nula do RoChatSkinImporter: uma peça cuja conversão falha fica nula (um aviso por peça), nunca com a textura
    // magenta.
    [NoAutoStaticsCleanup] // tabelas somente leitura, nada a reiniciar
    public static class RoPartySkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/PartySkin.asset";
        public const string BasicFolder = "texture/유저인터페이스/basic_interface/";
        public const string RenewalFolder = "texture/유저인터페이스/renewalparty/";

        const string JobIconPrefix = "icon_jobs_";

        // icon_jobs_<id> e _die; o cliente tem nomes sem o segundo "_" (icon_jobs23_die).
        static readonly Regex JobIconName = new Regex(@"^icon_jobs_?(\d+)(_die)?$", RegexOptions.CultureInvariant);

        // Imagens avulsas: arquivo de origem (relativo a texture/ da raiz do cliente) e destino no skin.
        static readonly (string File, Action<PartySkin, Sprite> Set)[] Images =
        {
            (RenewalFolder + "ico_partycrown.bmp", (skin, sprite) => skin.Crown = sprite),
            (RenewalFolder + "icon_party_me.bmp", (skin, sprite) => skin.BadgeMe = sprite),
            (RenewalFolder + "icon_party_on.bmp", (skin, sprite) => skin.BadgeOn = sprite),
            (RenewalFolder + "icon_party_off.bmp", (skin, sprite) => skin.BadgeOff = sprite),
            (RenewalFolder + "img_friend1.bmp", (skin, sprite) => skin.FriendArtTop = sprite),
            (RenewalFolder + "img_friend2.bmp", (skin, sprite) => skin.FriendArtBottom = sprite),
            (RenewalFolder + "img_partymini_bg.tga", (skin, sprite) => skin.MiniBackground = sprite),
            (BasicFolder + "titlebar_left.bmp", (skin, sprite) => skin.TitleLeft = sprite),
            (BasicFolder + "titlebar_mid.bmp", (skin, sprite) => skin.TitleMid = sprite),
            (BasicFolder + "titlebar_right.bmp", (skin, sprite) => skin.TitleRight = sprite),
            (BasicFolder + "btnbar_left.bmp", (skin, sprite) => skin.BarLeft = sprite),
            (BasicFolder + "btnbar_mid.bmp", (skin, sprite) => skin.BarMid = sprite),
            (BasicFolder + "btnbar_right.bmp", (skin, sprite) => skin.BarRight = sprite),
        };

        // Botões: nome base (sem estado nem extensão) e destino no skin.
        static readonly (string File, Action<PartySkin, PartyButtonArt> Set)[] Buttons =
        {
            (BasicFolder + "mesbtn_partymaster_01", (skin, art) => skin.Agency = art),
            (BasicFolder + "mesbtn_01", (skin, art) => skin.Leaf = art),
            (BasicFolder + "mesbtn_02", (skin, art) => skin.PrivateChat = art),
            (BasicFolder + "mesbtn_03", (skin, art) => skin.Help = art),
            (BasicFolder + "mesbtn_04", (skin, art) => skin.Config = art),
            (BasicFolder + "mesbtn_05", (skin, art) => skin.Delete = art),
            (BasicFolder + "mesbtn_06", (skin, art) => skin.LockClosed = art),
            (BasicFolder + "mesbtn_07", (skin, art) => skin.LockOpen = art),
            (BasicFolder + "mesbtn_09", (skin, art) => skin.Leave = art),
            (BasicFolder + "mesbtn_010", (skin, art) => skin.Invite = art),
            (BasicFolder + "mesbtn_011", (skin, art) => skin.Sort = art),
        };

        [MenuItem("Tools/Ragnarok/UI/Import Party Skin", priority = 63)]
        static void ImportPartySkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, com um aviso, nunca com a textura magenta.
        public static PartySkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
        {
            var images = new Sprite[Images.Length];
            var buttons = new PartyButtonArt[Buttons.Length];
            var jobs = new List<PartyJobArt>();
            var report = new RoReport();
            using (var session = new RoImportApi.Session(options, report))
            {
                for (int i = 0; i < Images.Length; i++) images[i] = Convert(session, RoPath.Parse(Images[i].File));
                for (int i = 0; i < Buttons.Length; i++) buttons[i] = ConvertButton(session, Buttons[i].File);
                ConvertJobs(session, jobs);
            }

            var skin = AssetDatabase.LoadAssetAtPath<PartySkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<PartySkin>();
                AssetDatabase.CreateAsset(skin, assetPath);
            }

            string before = EditorJsonUtility.ToJson(skin);
            for (int i = 0; i < Images.Length; i++) Images[i].Set(skin, images[i]);
            for (int i = 0; i < Buttons.Length; i++) Buttons[i].Set(skin, buttons[i]);
            skin.Jobs = jobs.ToArray();
            skin.BarFill = EnsureBarFill(skin);

            if (EditorJsonUtility.ToJson(skin) != before) EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssetIfDirty(skin);

            Debug.Log($"[PartySkin] Ícones de {jobs.Count} classes e as demais peças gravados em {assetPath}.");
            return skin;
        }

        // Coluna escolhida: x 24 de mesbtn_01 (26 x 20). Nas colunas 20 a 25 o fundo é o mesmo degradê cinza-claro sem ícone;
        // a 0 e a 25 são a divisória/borda do botão, e 24 fica longe dos ícones (colunas 6 a 19).
        const int BarFillColumn = 24;
        const string BarFillName = "BarFill";

        // Sub-sprite de 1 x 20 do mesbtn_01 já convertido, gravado dentro do PartySkin. Reaproveita o existente se textura e
        // retângulo não mudaram (segunda execução idêntica). Sem o mesbtn_01 convertido, fica nulo, com aviso (cor lisa do USS).
        static Sprite EnsureBarFill(PartySkin skin)
        {
            Sprite source = skin.Leaf.Normal;
            string skinPath = AssetDatabase.GetAssetPath(skin);
            Sprite existing = null;
            foreach (UnityEngine.Object sub in AssetDatabase.LoadAllAssetsAtPath(skinPath))
                if (sub is Sprite s && s.name == BarFillName) existing = s;

            if (source == null)
            {
                Debug.LogWarning("[PartySkin] mesbtn_01 sem conversão: sem BarFill; vale a cor lisa do Party.uss.");
                if (existing != null) AssetDatabase.RemoveObjectFromAsset(existing);
                return null;
            }

            var rect = new Rect(source.rect.x + BarFillColumn, source.rect.y, 1f, source.rect.height);
            if (existing != null && existing.texture == source.texture && existing.rect == rect) return existing;

            if (existing != null) AssetDatabase.RemoveObjectFromAsset(existing);
            Sprite fill = Sprite.Create(source.texture, rect, new Vector2(0.5f, 0.5f), source.pixelsPerUnit);
            fill.name = BarFillName;
            AssetDatabase.AddObjectToAsset(fill, skin);
            return fill;
        }

        static Sprite Convert(RoImportApi.Session session, RoPath path)
        {
            Sprite sprite = null;
            RoResult<Texture2D> result = session.Context.Texture(path);
            if (result.Status != RoStatus.Failed)
                sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(result.Value));
            if (sprite == null)
                Debug.LogWarning($"[PartySkin] Peça ausente ou sem conversão: {path.Canonical}; vale o Party.uss.");
            return sprite;
        }

        static PartyButtonArt ConvertButton(RoImportApi.Session session, string file)
        {
            // Poucos botões têm _disable no cliente: a falta é normal, sem aviso.
            RoPath disable = RoPath.Parse(file + "_disable.bmp");
            return new PartyButtonArt
            {
                Normal = Convert(session, RoPath.Parse(file + ".bmp")),
                Over = Convert(session, RoPath.Parse(file + "_a.bmp")),
                Pressed = Convert(session, RoPath.Parse(file + "_b.bmp")),
                Disabled = session.Context.Source.TryGetFile(disable, out _) ? Convert(session, disable) : null,
            };
        }

        // Só entram as classes que têm ao menos um ícone convertido, em ordem de id.
        static void ConvertJobs(RoImportApi.Session session, List<PartyJobArt> jobs)
        {
            SortedDictionary<int, (RoPath Alive, RoPath Dead)> files = JobFiles(session.Context.Source);
            if (files.Count == 0)
                Debug.LogWarning($"[PartySkin] Nenhum ícone de classe em {RenewalFolder}; vale o Party.uss.");

            foreach (var pair in files)
            {
                // Sem um dos dois arquivos, a conversão do nome padrão falha e dá o aviso.
                (RoPath alive, RoPath dead) = pair.Value;
                if (alive.IsEmpty) alive = RoPath.Parse($"{RenewalFolder}{JobIconPrefix}{pair.Key}.bmp");
                if (dead.IsEmpty) dead = RoPath.Parse($"{RenewalFolder}{JobIconPrefix}{pair.Key}_die.bmp");

                var art = new PartyJobArt { Id = pair.Key, Alive = Convert(session, alive), Dead = Convert(session, dead) };
                if (art.Alive != null || art.Dead != null) jobs.Add(art);
            }
        }

        // Os arquivos de ícone de cada classe na pasta; o nome padrão vence o fora do padrão.
        static SortedDictionary<int, (RoPath Alive, RoPath Dead)> JobFiles(IRoSource source)
        {
            var jobs = new SortedDictionary<int, (RoPath Alive, RoPath Dead)>();
            foreach (RoPath path in source.Enumerate(RenewalFolder.TrimEnd('/')))
            {
                if (path.Extension != RoImageReader.Bmp) continue;
                if (path.Canonical.IndexOf('/', RenewalFolder.Length) >= 0) continue;   // subpasta

                string name = path.FileNameWithoutExtension;
                Match match = JobIconName.Match(name);
                if (!match.Success || !int.TryParse(match.Groups[1].Value, out int id)) continue;

                bool standard = name.StartsWith(JobIconPrefix, StringComparison.Ordinal);
                jobs.TryGetValue(id, out var files);
                if (match.Groups[2].Success)
                {
                    if (standard || files.Dead.IsEmpty) files.Dead = path;
                }
                else if (standard || files.Alive.IsEmpty) files.Alive = path;

                jobs[id] = files;
            }

            return jobs;
        }
    }
}

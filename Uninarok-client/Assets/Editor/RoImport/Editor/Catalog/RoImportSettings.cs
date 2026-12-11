using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Catalog.Tables;
using Uninarok.RoImport.Editor.Pipeline;

namespace Uninarok.RoImport.Editor.Catalog
{
    /// <summary>
    /// The project's Ragnarok import settings (SPEC-0008 FR-12; PLAN-0008 4.8, D8), kept in
    /// <c>ProjectSettings/UninarokRoImport.asset</c> and committed, so a fresh clone uses the same item table as the team.
    /// A project without the file uses <see cref="DefaultLanguage"/>. <see cref="RoImportOptions.ItemTableLanguage"/>
    /// overrides the setting for one run.
    /// </summary>
    [FilePath("ProjectSettings/UninarokRoImport.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class RoImportSettings : ScriptableSingleton<RoImportSettings>
    {
        public const RoItemTableLanguage DefaultLanguage = RoItemTableLanguage.Portuguese;

        [SerializeField] RoItemTableLanguage itemTableLanguage = DefaultLanguage;

        /// <summary>The server's item database, relative to the Unity project folder (D21).</summary>
        public const string DefaultItemDbPath = "../Hercules-2026.09/db/re/item_db.conf";

        [SerializeField] string itemDbPath = DefaultItemDbPath;

        /// <summary>The server's item_db.conf for the equipment kind of each item (PLAN-0008 D21), relative to the project folder or absolute.</summary>
        public string ItemDbPath
        {
            get => string.IsNullOrWhiteSpace(itemDbPath) ? DefaultItemDbPath : itemDbPath;
            set
            {
                if (itemDbPath == value) return;
                itemDbPath = value;
                Save(true);
            }
        }

        /// <summary>The server's skill database, relative to the Unity project folder (PLAN-0014 D9).</summary>
        public const string DefaultSkillDbPath = "../Hercules-2026.09/db/re/skill_db.conf";

        [SerializeField] string skillDbPath = DefaultSkillDbPath;

        /// <summary>The server's skill_db.conf for the skill data of each skill, relative to the project folder or absolute.</summary>
        public string SkillDbPath
        {
            get => string.IsNullOrWhiteSpace(skillDbPath) ? DefaultSkillDbPath : skillDbPath;
            set
            {
                if (skillDbPath == value) return;
                skillDbPath = value;
                Save(true);
            }
        }

        /// <summary>O <c>skill_tree.conf</c> do servidor, relativo ao projeto Unity (SPEC-0019 FR-6, PLAN-0019 4.1).</summary>
        public const string DefaultSkillTreePath = "../Hercules-2026.09/db/re/skill_tree.conf";

        [SerializeField] string skillTreePath = DefaultSkillTreePath;

        /// <summary>O skill_tree.conf do servidor, só para a listagem de conferência de pré-requisitos; relativo ao projeto ou absoluto.</summary>
        public string SkillTreePath
        {
            get => string.IsNullOrWhiteSpace(skillTreePath) ? DefaultSkillTreePath : skillTreePath;
            set
            {
                if (skillTreePath == value) return;
                skillTreePath = value;
                Save(true);
            }
        }

        /// <summary>O <c>effects.txt</c> da cópia local do rustnarok-client, fora do git (SPEC-0014 FR-11, PLAN-0014 §1 e §3), relativo ao projeto Unity.</summary>
        public const string DefaultEffectsTxtPath = "../Tools/refs/rustnarok-client/src/fx/effects.txt";

        [SerializeField] string effectsTxtPath = DefaultEffectsTxtPath;

        /// <summary>O <c>effects.txt</c> do rustnarok-client, relativo ao projeto Unity ou absoluto.</summary>
        public string EffectsTxtPath
        {
            get => string.IsNullOrWhiteSpace(effectsTxtPath) ? DefaultEffectsTxtPath : effectsTxtPath;
            set
            {
                if (effectsTxtPath == value) return;
                effectsTxtPath = value;
                Save(true);
            }
        }

        /// <summary>The item database of one run as a full path: the override when given, else the setting.</summary>
        public static string ItemDbPathFor(RoImportOptions options)
        {
            string path = !string.IsNullOrWhiteSpace(options?.ItemDbPath) ? options.ItemDbPath : instance.ItemDbPath;
            return System.IO.Path.GetFullPath(System.IO.Path.IsPathRooted(path) ? path : System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), path));
        }

        public RoItemTableLanguage ItemTableLanguage
        {
            get => itemTableLanguage;
            set
            {
                if (itemTableLanguage == value) return;
                itemTableLanguage = value;
                Save(true);
            }
        }

        /// <summary>The item table file under <c>System/</c> for a language (<c>iteminfo_new.lub</c>, <c>english/…</c>, <c>spanish/…</c>).</summary>
        public static string ItemTableFile(RoItemTableLanguage language) => RoItemTable.FileName(language);

        /// <summary>The language of one run: the override when given, else the setting.</summary>
        public static RoItemTableLanguage LanguageFor(RoImportOptions options) => Effective(options?.ItemTableLanguage, instance.ItemTableLanguage);

        /// <summary>The override beats the setting (FR-12).</summary>
        public static RoItemTableLanguage Effective(RoItemTableLanguage? overrideLanguage, RoItemTableLanguage setting) => overrideLanguage ?? setting;
    }

    /// <summary>The settings page <c>Project/Uninarok/Ragnarok Import</c> (PLAN-0008 4.8): the item table language.</summary>
    sealed class RoImportSettingsProvider : SettingsProvider
    {
        public const string PagePath = "Project/Uninarok/Ragnarok Import";

        static readonly GUIContent LanguageLabel = new GUIContent("Item table language",
            "Which System/…/iteminfo_new.lub the sprite catalog reads (ground items and equipment). Changing it re-imports the records that depend on it.");

        static readonly GUIContent ItemDbLabel = new GUIContent("Server item_db.conf",
            "Hercules db/re/item_db.conf, relative to the Unity project or absolute: the equipment kind of each item (PLAN-0008 D21).");

        RoImportSettingsProvider() : base(PagePath, SettingsScope.Project, new[] { "Ragnarok", "item table", "language", "catalog" }) { }

        [SettingsProvider]
        static SettingsProvider Create() => new RoImportSettingsProvider();

        public override void OnGUI(string searchContext)
        {
            var settings = RoImportSettings.instance;
            EditorGUILayout.Space();
            var language = (RoItemTableLanguage)EditorGUILayout.EnumPopup(LanguageLabel, settings.ItemTableLanguage);
            if (language != settings.ItemTableLanguage) settings.ItemTableLanguage = language;
            EditorGUILayout.LabelField("File", "System/" + RoImportSettings.ItemTableFile(language), EditorStyles.miniLabel);
            EditorGUILayout.Space();
            string db = EditorGUILayout.DelayedTextField(ItemDbLabel, settings.ItemDbPath);
            if (db != settings.ItemDbPath) settings.ItemDbPath = db;
            if (!System.IO.File.Exists(RoImportSettings.ItemDbPathFor(null)))
                EditorGUILayout.HelpBox("The item database was not found: every item's equipment kind will be none.", MessageType.Warning);
        }
    }
}

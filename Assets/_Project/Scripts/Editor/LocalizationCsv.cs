#nullable enable

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.Localization.Plugins.CSV;
using UnityEditor.Localization.Plugins.CSV.Columns;
using UnityEngine;

namespace Aurora.Editor
{
    /// <summary>
    /// The texts as one CSV per table in Localization/ at the project root, for outside review
    /// (F2-04 spec item 7): Key, pt-PT, en. Importing adds new keys and new tables but never
    /// deletes any; texts with {0} become Smart Strings by themselves.
    /// </summary>
    public static class LocalizationCsv
    {
        public const string Folder = "Localization";
        private const string TablesFolder = "Assets/_Project/Localization";

        [MenuItem("Aurora/Localization/Export CSV")]
        public static void ExportAll()
        {
            Directory.CreateDirectory(Folder);
            var collections = LocalizationEditorSettings.GetStringTableCollections();
            foreach (var collection in collections)
            {
                // With a BOM, or Excel reads the accents wrong.
                using var writer = new StreamWriter(Path.Combine(Folder, collection.TableCollectionName + ".csv"), false, new UTF8Encoding(true));
                Csv.Export(writer, collection, Columns());
            }

            Debug.Log($"[Localization] {collections.Count} tabela(s) exportada(s) para {Folder}/.");
        }

        [MenuItem("Aurora/Localization/Import CSV")]
        public static void ImportAll()
        {
            var files = Directory.GetFiles(Folder, "*.csv");
            foreach (var file in files)
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var collection = LocalizationEditorSettings.GetStringTableCollection(name)
                                 ?? LocalizationEditorSettings.CreateStringTableCollection(name, TablesFolder);
                using (var reader = new StreamReader(file, Encoding.UTF8))
                    Csv.ImportInto(reader, collection, Columns());

                foreach (var table in collection.StringTables)
                {
                    foreach (var entry in table.Values)
                        entry.IsSmart = entry.Value != null && entry.Value.Contains("{0}");
                    EditorUtility.SetDirty(table);
                }

                EditorUtility.SetDirty(collection.SharedData);
                LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null, collection);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Localization] {files.Length} ficheiro(s) importado(s) de {Folder}/.");
        }

        private static List<CsvColumns> Columns()
        {
            var columns = new List<CsvColumns> { new KeyIdColumns { IncludeId = false, IncludeSharedComments = false } };
            columns.AddRange(LocalizationEditorSettings.GetLocales()
                .OrderBy(l => l.Identifier.Code != Aurora.UI.LocalizationService.SourceLocale)
                .Select(l => new LocaleColumns { LocaleIdentifier = l.Identifier, FieldName = l.Identifier.Code }));
            return columns;
        }
    }
}

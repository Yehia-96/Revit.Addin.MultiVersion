using System.Linq;
using MH.RevitTools.Database.Families;

namespace MH.RevitTools.Database.Tests.Families;

/// <summary>Lists as the test share's would be read, without folders on disk.</summary>
internal static class FamilyLists
{
    public const string Root = @"C:\Test share\PLDB\01.Datenbank\01.Daten\01.Produkt";

    public static FamilyFolder Folder(FamilyFolderKind kind, string name, FamilyFolder[] folders, params string[] families) =>
        new(kind, name, Root + @"\" + name, folders, families.Select(family => new ProductFamily(Root + @"\" + name + @"\" + family + ".rfa")));

    public static FamilyFolder Product(string name, params string[] families) =>
        Folder(FamilyFolderKind.Product, name, new FamilyFolder[0], families);

    /// <summary>
    /// ACO_P: ERD-01443-002 (Hohlkörperdecke), WAS-00001-001 (Personeninhalte …), WAS-09999-8888 (Unidirektionale Anzeige …, and
    /// in Einbauteile Massivwand - Heber); KNAUF: TRO-00001-001 (Trockenbauwand).
    /// </summary>
    public static ProductFamilyList TestShare(int unreadableFolders = 0) => ProductFamilyList.Read(Root, new[]
    {
        Folder(FamilyFolderKind.Company, "ACO_P", new[]
        {
            Product("ACO_P-ERD-01443-002", "Hohlkörperdecke"),
            Product("ACO_P-WAS-00001-001", "Personeninhalte bei der Routen-Analyse"),
            Folder(FamilyFolderKind.Product, "ACO_P-WAS-09999-8888",
                new[] { Folder(FamilyFolderKind.Folder, "Einbauteile", new FamilyFolder[0], "Massivwand - Heber") },
                "Unidirektionale Anzeige bei der Routen-Analyse"),
        }),
        Folder(FamilyFolderKind.Company, "KNAUF", new[] { Product("KNAUF-TRO-00001-001", "Trockenbauwand") }),
    }, unreadableFolders);
}

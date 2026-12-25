namespace Librarian.Mechanics;

// Exact revised floating-book performance bank and independently restored native resource identities.
internal sealed record LibrarianSpineAssetPins(string AssetRoot, string ReceiptSha256,
    string SkeletonSha256, string AtlasSha256, string BankSha256, string ContractSha256)
{
    internal const string SceneRoot = "res://Librarian/scenes/character/ribbons-20261017";
    internal string ReceiptPath => AssetRoot + "/runtime-receipt.json";
    internal string SkeletonPath => AssetRoot + "/skeleton-file.spskel";
    internal string AtlasPath => AssetRoot + "/atlas.spatlas";
    internal string BankPath => AssetRoot + "/bank.res";
    internal static string CombatScene => SceneRoot + "/combat.tscn";
    internal static string MerchantScene => SceneRoot + "/shop.tscn";
    internal static string RestScene => SceneRoot + "/rest.tscn";
    internal static LibrarianSpineAssetPins Prepared() => new(
        "res://Librarian/spine/v1.3.12-ribbons",
        "f2298438055ee1a9a20050dae62f060af94237e3026db618ce4e4a3d3972ba70", "7fb91548c86f86c2dd8205ab50c98dfd42d11810bb9a3a0234584ee498f3ca74", "0ff42c5118b56d0a0d15f3a9c595f9ebb656223c609ef45bcd9828c3c83291c9",
        "5f1852b217cb2f003aa77464729e0a56435faca04842f352ddd42947fe6f9d0c", "215d736e14c48a4a49429d291759fb49c80354ea32d4ac02cdfbea08e744f9f4");
}

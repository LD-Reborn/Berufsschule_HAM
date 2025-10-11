
using Berufsschule_HAM.Models;

public class AssetListResponseModel(bool successful, IEnumerable<AssetModel>? assetsModels = null, string exception = "None")
{
    public bool Success { get; set; } = successful;

    public IEnumerable<AssetModel>? AssetsModels { get; set; } = assetsModels;

    public string? Exception { get; set; } = exception;
}
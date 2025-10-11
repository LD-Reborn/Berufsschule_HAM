using Berufsschule_HAM.Models;

public class AssetsResponseModel(bool successful, IEnumerable<AssetsModel>? assetsModels = null, string exception = "None")
{
    public bool Success { get; set; } = successful;

    public IEnumerable<AssetsModel>? AssetsModels { get; set; } = assetsModels;

    public string? Exception { get; set; } = exception;
}

public class AssetsGetResponseModel(bool successful, AssetModel? assetModel = null, string exception = "None")
{
    public bool Success { get; set; } = successful;

    public AssetModel? AssetsModel { get; set; } = assetModel;

    public string? Exception { get; set; } = exception;
}


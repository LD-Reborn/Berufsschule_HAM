using Berufsschule_HAM.Models;

public class AssetResponseModel(bool successful, AssetModel? assetModel = null, string exception = "None")
{
    public bool Success { get; set; } = successful;

    public AssetModel? AssetsModel { get; set; } = assetModel;

    public string? Exception { get; set; } = exception;
}


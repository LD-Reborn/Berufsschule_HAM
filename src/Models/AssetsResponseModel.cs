using Berufsschule_HAM.Models;

public class AssetsResponseModel(bool successful, IEnumerable<AssetModel>? assetsModel = null,  string exception = "None")
{
    public bool Success { get; set; } = successful;

    public IEnumerable<AssetModel>? AssetsModel { get; set; } = assetsModel;

    public string? Exception { get; set; } = exception;
}


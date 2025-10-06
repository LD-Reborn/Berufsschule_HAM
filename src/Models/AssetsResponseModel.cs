public class AssetsResponseModel(bool successful, string exception = "none")
{
    public bool Success { get; set; } = successful;

    public string? Exception { get; set; } = exception;
}


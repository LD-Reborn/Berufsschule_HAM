public class GeneralResponseModel(bool successful, string exception = "None")
{
    public bool Success { get; set; } = successful;

    public string? Exception { get; set; } = exception;
}

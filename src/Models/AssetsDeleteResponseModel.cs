public class AssetsDeleteResponseModel(bool successful, AssetsDeleteErrorEnum errorReason, string exception = "none")
{
    public bool Success { get; set; } = successful;
    public AssetsDeleteErrorEnum Reason { get; set; } = errorReason;

    public string? Exception { get; set; } = exception;
}

public enum AssetsDeleteErrorEnum
{
    None,
    CnIsNull,
    UnableToDeleteAsset
}
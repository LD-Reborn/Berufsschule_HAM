namespace Berufsschule_HAM.Models;

public class UsersModifyRequestModel
{
    public required string uid { get; set; }
    public string? NewUid { get; set; } = null;
    public string? Cn { get; set; } = null;
    public string? Sn { get; set; } = null;
    public string? Title { get; set; } = null;
    public string? Description { get; set; } = null;
    public string? JpegPhoto { get; set; } = null;
    public string? UserPassword { get; set; } = null;
}

public class UsersDeleteRequestModel(bool successful, string exception = "None")
{
    public bool Success { get; set; } = successful;

    public string? Exception { get; set; } = exception;
}
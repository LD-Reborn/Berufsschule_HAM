namespace Berufsschule_HAM.Models;

public class GroupsCreateResponseModel(bool successful, string exception = "None")
{
    public bool Success { get; set; } = successful;
    public string? Exception { get; set; } = exception;
}

public class GroupsDeleteResponseModel(bool successful, string exception = "None")
{
    public bool Success { get; set; } = successful;
    public string? Exception { get; set; } = exception;
}
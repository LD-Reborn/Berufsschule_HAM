namespace Berufsschule_HAM.Models;

public class LocationsCreateRequestModel
{
    public required LocationsDescription LocationsDescription { get; set; }
}

public class LocationsModifyRequestModel
{
    public required string Location { get; set; }
    public required LocationsDescription Description { get; set; }
}

public class LocationsDeleteRequestModel(bool successful, string exception = "None")
{
    public bool Success { get; set; } = successful;

    public string? Exception { get; set; } = exception;
}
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
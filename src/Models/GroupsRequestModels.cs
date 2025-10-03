namespace Berufsschule_HAM.Models;

public class GroupsIndexRequestModel
{
    public string? Cn { get; set; }
    public bool GidNumber { get; set; } = true;
    public bool Permissions { get; set; } = true;
}

public class GroupsModifyRequestModel
{
    public required string Cn { get; set; }
    public string? NewCn { get; set; } = null;
    public string? GidNumber { get; set; } = null;
    public GroupPermissions? Permissions { get; set; } = null;
}
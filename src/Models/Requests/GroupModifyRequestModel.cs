namespace Berufsschule_HAM.Models;

public class GroupModifyRequestModel
{
    public required string Cn { get; set; }
    public string? NewCn { get; set; } = null;
    public string? GidNumber { get; set; } = null;
    public GroupPermissions? Permissions { get; set; } = null;
}
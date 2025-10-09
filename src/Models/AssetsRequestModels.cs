using Microsoft.AspNetCore.Mvc;

namespace Berufsschule_HAM.Models;

public class AssetsModifyRequestModel
{
    public required string Cn { get; set; }
    public string? NewCn { get; set; } = null;
    [FromBody]
    public AssetDescription? Description { get; set; } = null;
    public string? Location { get; set; } = null;
    public string? Name { get; set; } = null;
    public string? Owner { get; set; } = null;
    public string? SerialNumber { get; set; } = null;
}
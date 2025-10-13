using System.Text.Json.Serialization;

namespace Berufsschule_HAM.Models;

public class GroupModifyRequestModel
{
    [JsonPropertyName("Cn")]
    public required string Cn { get; set; }
    [JsonPropertyName("NewCn")]
    public string? NewCn { get; set; } = null;
    [JsonPropertyName("GidNumber")]
    public string? GidNumber { get; set; } = null;
    [JsonPropertyName("Description")]
    public GroupDescription? Description { get; set; } = null;
}
using System.Text.Json.Serialization;

namespace Berufsschule_HAM.Models;

public class AdminUpdateRequestModel
{
    [JsonPropertyName("AdminSettingsModel")]
    public required AdminSettingsModel AdminSettingsModel { get; set; }
}


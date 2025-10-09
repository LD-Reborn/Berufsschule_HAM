using Microsoft.AspNetCore.Mvc;

namespace Berufsschule_HAM.Models;

public class AssetsModifyRequestModel : AssetsModel
{
    public AssetsModifyRequestModel(Dictionary<string, string> ldapData) : base(ldapData)
    {
    }

    public string? NewCn { get; set; } = null;
}
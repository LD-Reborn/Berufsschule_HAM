using Berufsschule_HAM.Services;
using Microsoft.AspNetCore.Mvc;
using Novell.Directory.Ldap;
using Berufsschule_HAM.Models;
using Berufsschule_HAM.Helpers;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using System.Text.Json;
using System.Buffers.Text;

[Authorize]
[Route("[controller]")]
public class SettingsController : Controller
{
    private readonly LdapService _ldap;
    private readonly ILogger<UsersController> _logger;

    public SettingsController(LdapService ldap, ILogger<UsersController> logger)
    {
        _ldap = ldap;
        _logger = logger;
    }

    [HttpGet("User")]
    public new IActionResult User()
    {
        return View();
    }

    [Authorize(Roles = "CanManageSettings")]
    [HttpGet("Admin")]
    public async Task<IActionResult> AdminAsync()
    {
        AdminSettingsModel adminSettingsModel = await _ldap.GetAdminSettingsModelAsync();
        return View(adminSettingsModel);
    }

    [Authorize]
    [HttpGet("Presets")]
    public async Task<Dictionary<string, Preset>> PresetsAsync()
    {
        AdminSettingsModel adminSettingsModel = await _ldap.GetAdminSettingsModelAsync();
        return adminSettingsModel.Presets;
    }

    [Authorize(Roles = "CanManageSettings")]
    [HttpPut("Admin")]
    public async Task<AdminUpdateResponseModel> UpdateAdminAsync([FromBody]AdminUpdateRequestModel adminSettingsRequestModel)
    {
        if (adminSettingsRequestModel is null)
        {
            _logger.LogWarning("adminUpdateRequestModel is null");
            return new() {
                Success = false,
                ErrorMessage = "adminUpdateRequestModel is null"
            };
        }
        AdminSettingsModel currentSettingsModel = await _ldap.GetAdminSettingsModelAsync();
        await _ldap.SetAdminSettingsModelAsync(adminSettingsRequestModel.AdminSettingsModel);
        if (adminSettingsRequestModel.AdminSettingsModel.UserImagePreloadType != UserImagePreloadType.None)
        {
            IEnumerable<UserModel> users = await _ldap.ListUsersAsync();
            Task _ = ImageHelper.PreloadUsers(users, adminSettingsRequestModel.AdminSettingsModel.UserImagePreloadType);
        }
        return new() {
            Success = true
        };
    }

    [Authorize(Roles = "CanManageSettings")]
    [HttpPost("ClearUserImageCache")]
    public bool ClearUserImageCache()
    {
        ImageHelper.ImageCache = [];
        return true;
    }
    [Authorize(Roles = "CanManageSettings")]
    [HttpPost("UserImageCacheSize")]
    public string UserImageCacheSize()
    {
        return ImageHelper.ToHumanReadableSize(ImageHelper.GetImageCacheSize());
    }
}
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
    public new IActionResult User(UsersIndexRequestModel requestModel)
    {
        return View();
    }
    
    [HttpGet("Admin")]
    public IActionResult Admin(UsersIndexRequestModel requestModel)
    {
        return View();
    }
}
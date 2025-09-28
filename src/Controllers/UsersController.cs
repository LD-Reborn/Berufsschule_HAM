// Controllers/UsersController.cs
using Berufsschule_HAM.Services;
using Microsoft.AspNetCore.Mvc;
using Novell.Directory.Ldap;
using System.Threading.Tasks;

[Route("[controller]")]
public class UsersController : Controller
{
    private readonly LdapService _ldap;
    private readonly ILogger<UsersController> _logger;

    public UsersController(LdapService ldap, ILogger<UsersController> logger)
    {
        _ldap = ldap;
        _logger = logger;
    }

    [HttpGet("Index")]
    public async Task<IEnumerable<Dictionary<string, string>>> Index()
    {
        var users = await _ldap.ListUsersAsync();
        return users;
    }

    [HttpGet("Delete")]
    public async Task<bool> Delete(string dn)
    {
        return await Task.Run(() =>
        {
            try
            {
                _ldap.DeleteObjectByDn(dn);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        });
    }

    [HttpGet("Create")]
    public bool Create(string cn, string sn, string? title, string? uid, string userPassword, string? description, string jpegPhoto)
    {        
        try
        {
            jpegPhoto ??= System.IO.File.ReadAllText("wwwroot/user_default.jpeg"); // TODO: cleanup - make this a config setting
            uid ??= sn.ToLower() + cn.ToLower();
            title ??= "";
            description ??= "{}";
            LdapAttributeSet attributeSet = new LdapAttributeSet
            {
                new LdapAttribute("objectClass", "inetOrgPerson"),
                new LdapAttribute("objectClass", "person"),
                new LdapAttribute("objectClass", "top"),
                new LdapAttribute("cn", cn),
                new LdapAttribute("sn", sn),
                new LdapAttribute("title", title),
                new LdapAttribute("uid", uid),
                new LdapAttribute("jpegPhoto", jpegPhoto),
                new LdapAttribute("description", description),
                new LdapAttribute("userPassword", userPassword)
            };
            _ldap.CreateUser(uid, attributeSet);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError("Unable to create user: {ex.Message} - {ex.StackTrace}", [ex.Message, ex.StackTrace]);
            return false;
        }
    }

}

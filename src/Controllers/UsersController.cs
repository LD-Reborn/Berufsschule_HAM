// Controllers/UsersController.cs
using Berufsschule_HAM.Services;
using Microsoft.AspNetCore.Mvc;
using Novell.Directory.Ldap;
using Berufsschule_HAM.Models;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

[Authorize]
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
    
    [HttpGet("Get")]
    public async Task<UserResponseModel> GetAsync([BindRequired] string uid)
    {
        UserResponseModel result;
        try
        {
            var user = await _ldap.GetUserByUidAsync(uid, _ldap.UsersAttributes);
            result = new UserResponseModel(successful: true, userModel: user);
        }
        catch (Exception e)
        {
            _logger.LogError("Konnte den angegebenen User nicht finden: {Exception} {Stack}", e.Message, e.StackTrace);
            result = new UserResponseModel(successful: false, exception: e.Message);
        }

        return result;
    }

    [HttpGet("GetAll")]
    public async Task<UserListResponseModel> GetAllAsync()
    {
        UserListResponseModel result;
        try
        {
            var users = await _ldap.ListUsersAsync(_ldap.UsersAttributes);
            result = new UserListResponseModel(successful: true, userModels: users);

        }
        catch (Exception e)
        {
            _logger.LogError("Konnte nicht alle User laden: {Exception} {Stack}", e.Message, e.StackTrace);
            result = new UserListResponseModel(successful: false, exception: e.Message);
        }

        return result;
    }
    
    
    [HttpPost("Create")]
    public async Task<GeneralResponseModel> CreateAsync(UserModel user)
    {
        // string cn, string sn, string? title, string? uid, string userPassword, string? description, string jpegPhoto
        GeneralResponseModel result;
        try
        {
            user.JpegPhoto ??= Convert.ToBase64String(System.IO.File.ReadAllBytes("wwwroot/user_default.jpeg")); // TODO: cleanup - make this a config setting
            user.Uid ??= user.Sn!.ToLower() + user.Cn!.ToLower();
            user.Title ??= "";
            user.Description ??= new UserDescription()
            {
                Address = new UserAddress(),
                BirthDate = "",
                Workplace = ""
            };

            if (!user.UserPassword!.StartsWith('{'))
            {
                byte[] passwordBytes = Encoding.UTF8.GetBytes(user.UserPassword);
                byte[] hashedPassword = SHA256.HashData(passwordBytes);
                user.UserPassword = "{SHA256}" + Convert.ToBase64String(hashedPassword);
            }

            LdapAttributeSet attributeSet =
            [
                new LdapAttribute("objectClass", "inetOrgPerson"),
                new LdapAttribute("cn", user.Cn),
                new LdapAttribute("sn", user.Sn),
                new LdapAttribute("title", user.Title),
                new LdapAttribute("uid", user.Uid),
                new LdapAttribute("jpegPhoto", user.JpegPhoto),
                new LdapAttribute("description", user.Description.ToString()),
                new LdapAttribute("userPassword", user.UserPassword),
            ];

            await _ldap.CreateUser(user.Uid, attributeSet);
            result = new GeneralResponseModel(true);
        }
        catch (Exception e)
        {
            result = new GeneralResponseModel(false, e.Message);
        }

        return result;
    }
    
    [HttpDelete("Delete")]
    public async Task<GeneralResponseModel> DeleteAsync(string uid)
    {
        try
        {
            await _ldap.DeleteUserAsync(uid);
            return new GeneralResponseModel(true);
        }
        catch (Exception ex)
        {
            return new GeneralResponseModel(false, ex.Message);
        }
    }

    [HttpPatch("Update")]
    public async Task<bool> UpdateAsync([FromBody]UsersModifyRequestModel requestModel)
    {
        if (requestModel is null)
        {
            _logger.LogError("Unable to update a user because the UsersModifyRequestModel is null");
            return false;
        }
        string uid = requestModel.uid;
        UserModel? user = null;
        if (requestModel.Cn is not null)
        {
            await _ldap.UpdateUser(uid, "cn", requestModel.Cn);
            user ??= await _ldap.GetUserByUidAsync(uid);
            string newUid = user.Sn?.ToLower() + requestModel.Cn.ToLower();
            await _ldap.UpdateUser(uid, "uid", newUid);
            uid = newUid;
        }
        if (requestModel.Sn is not null)
        {
            await _ldap.UpdateUser(uid, "sn", requestModel.Sn);
            user ??= await _ldap.GetUserByUidAsync(uid);
            string newUid = requestModel.Sn.ToLower() + user.Cn?.ToLower();
            await _ldap.UpdateUser(uid, "uid", newUid);
            uid = newUid;
        }
        if (requestModel.NewUid is not null)
        {
            await _ldap.UpdateUser(uid, "uid", requestModel.NewUid);
            uid = requestModel.NewUid;
        }
        if (requestModel.Title is not null)
        {
            await _ldap.UpdateUser(uid, "title", requestModel.Title);
        }
        if (requestModel.Description is not null)
        {
            await _ldap.UpdateUser(uid, "description", requestModel.Description);
        }
        if (requestModel.JpegPhoto is not null)
        {
            await _ldap.UpdateUser(uid, "jpegPhoto", requestModel.JpegPhoto);
        }
        if (requestModel.UserPassword is not null)
        {
            await _ldap.UpdateUser(uid, "userPassword", requestModel.UserPassword);
        }
        return true;
    }
}

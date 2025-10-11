using Berufsschule_HAM.Services;
using Microsoft.AspNetCore.Mvc;
using Novell.Directory.Ldap;
using Berufsschule_HAM.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

[Authorize]
[Route("[controller]")]
public class GroupsController : Controller
{
    private readonly LdapService _ldap;
    private readonly ILogger<UsersController> _logger;

    public GroupsController(LdapService ldap, ILogger<UsersController> logger)
    {
        _ldap = ldap;
        _logger = logger;
    }


    [HttpPost("Create")]
    public async Task<GeneralResponseModel> Create([FromBody] GroupModel groupModel)
    {
        GeneralResponseModel result;

        try
        {
            var description = JsonSerializer.Serialize(new GroupPermissions() { Permissions = [] });

            LdapAttributeSet attributeSet =
            [
                new LdapAttribute("objectClass", "posixGroup"),
                new LdapAttribute("objectClass", "top"),
            ];

            if (groupModel.Cn != null)
            {
                attributeSet.Add(new LdapAttribute("cn", groupModel.Cn));
            }
            if (groupModel.GidNumber != null)
            {
                attributeSet.Add(new LdapAttribute("gidNumber", groupModel.GidNumber));
            }
            if (groupModel.Permissions != null)
            {
                attributeSet.Add(new LdapAttribute(
                    "description",
                    JsonSerializer.Serialize(
                        new GroupPermissions()
                        {
                            Permissions = [.. groupModel.Permissions]
                        }
                    )
                ));
            }

            await _ldap.CreateGroup(groupModel.Cn!, attributeSet);

            result = new GeneralResponseModel(true);
        }
        catch (Exception e)
        {
            result = new GeneralResponseModel(false, e.Message);
        }
        
        return result;
    }
    
    [HttpGet("Index")]
    public async Task<IEnumerable<GroupModel>> Index([FromBody] GroupsIndexRequestModel requestModel)
    {
        string? cn = requestModel.Cn;
        List<string> attributes = [.. _ldap.GroupsAttributes];
        if (!requestModel.GidNumber) attributes.Remove("gidNumber");
        if (!requestModel.Permissions) attributes.Remove("description");
        IEnumerable<GroupModel> groups;
        if (cn is null)
        {
            groups = await _ldap.ListGroupsAsync([.. attributes]);
        }
        else
        {
            try
            {
                groups = [await _ldap.GetGroupByCnAsync(cn, [.. attributes])];
            }
            catch (InvalidOperationException)
            {
                groups = [];
            }
        }
        return groups;
    }

    [HttpDelete("Delete")]
    public async Task<GeneralResponseModel> Delete([BindRequired] string uid)
    {
        GeneralResponseModel response;
        try
        {
            await _ldap.DeleteGroupAsync(uid);
            response = new GeneralResponseModel(true);
        }
        catch (Exception e)
        {
            response = new GeneralResponseModel(false, e.Message);
        }

        return response;
    }

    [HttpPatch("Update")]
    public async Task<GeneralResponseModel> Update([FromBody] GroupsModifyRequestModel requestModel)
    {
        GeneralResponseModel result;
        if (requestModel is null)
        {
            result = new GeneralResponseModel(false, "Unable to update a group because the GroupsModifyRequestModel is null");
            return result;
        }

        var cn = requestModel.Cn;

        try
        {
            if (requestModel.NewCn is not null)
            {
                await _ldap.UpdateGroupAsync(cn, "cn", requestModel.NewCn);
                cn = requestModel.NewCn;
            }
            if (requestModel.GidNumber is not null)
            {
                await _ldap.UpdateGroupAsync(cn, "gidNumber", requestModel.GidNumber);
            }
            if (requestModel.Permissions is not null)
            {
                await _ldap.UpdateGroupAsync(cn, "description", JsonSerializer.Serialize(requestModel.Permissions));
            }
            result = new GeneralResponseModel(true);
        }
        catch (Exception e)
        {
            result = new GeneralResponseModel(false, e.Message);
        }

        return result;
    }
}
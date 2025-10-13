using Berufsschule_HAM.Services;
using Microsoft.AspNetCore.Mvc;
using Novell.Directory.Ldap;
using Berufsschule_HAM.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Collections;
using System.ComponentModel;

[Authorize]
[Route("[controller]")]
public class GroupsController : Controller
{
    private readonly LdapService _ldap;

    public GroupsController(LdapService ldap)
    {
        _ldap = ldap ?? throw new ArgumentNullException(nameof(ldap));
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

    [HttpGet("Get")]
    public async Task<GroupResponseModel> GetByCn([BindRequired] string cn)
    {
        return await Task.Run(async () =>
        {
            try
            {
                await _ldap.DeleteGroupAsync(uid);
                return new GroupsDeleteResponseModel(true);
            }
            catch (Exception)
            {
                return new GroupsDeleteResponseModel(false);
            }
        });
        GroupResponseModel result;
        try
        {
            var groupModel = await _ldap.GetGroupByCnAsync(cn, _ldap.GroupsAttributes);
            result = new GroupResponseModel(successful: true, group: groupModel);
        }
        catch (Exception e)
        {
            result = new GroupResponseModel(successful: false, exception: e.Message);
        }

        return result;
    }

    [HttpPost("Create")]
    public async Task<GroupsCreateResponseModel> Create([FromBody]GroupsCreateRequestModel model)
    { 
        if (model is null)
        {
            return new GroupsCreateResponseModel(
                successful: false,
                exception: "Unable to create a group because the GroupsCreateRequestModel is null.");
        }
    [HttpGet("GetAll")]
    public async Task<GroupListResponseModel> GetAll()
    {
        GroupListResponseModel result;
        try
        {
            var groups = await _ldap.ListGroupsAsync(_ldap.AssetsAttributes);
            result = new GroupListResponseModel(successful: true, groups: groups);
        }

        catch (Exception e)
        {
            result = new GroupListResponseModel(successful: false, exception: e.Message);
        }

        return result;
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
    public async Task<GeneralResponseModel> Update([FromBody] GroupModifyRequestModel requestModel)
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
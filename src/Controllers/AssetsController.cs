using Microsoft.AspNetCore.Mvc;
using Berufsschule_HAM.Models;
using Berufsschule_HAM.Services;
using Berufsschule_HAM.Helpers;
using System.Text.Json;
using Novell.Directory.Ldap;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

[Authorize]
[Route("[controller]")]
public class AssetsController : Controller
{
    private readonly LdapService _ldap;

    public AssetsController(LdapService ldap, ILogger<AssetsController> logger)
    {
        _ldap = ldap ?? throw new ArgumentNullException(nameof(ldap));
        _logger = logger;
    }

    [HttpGet("Get")]
    public async Task<AssetsGetResponseModel> GetAllAssetModelAsync(string Cn)
    {
        AssetsGetResponseModel result;
        try
        {
            var assetList = await _ldap.ListDeviceAsync(Cn);
            result = new AssetsGetResponseModel(successful: true, assetModel: assetList);
        }
        catch (Exception e)
        {
            result = new AssetsGetResponseModel(successful: false, exception: e.Message);
        }
        
        return result;
    }

    [HttpGet("GetAll")]
    public async Task<AssetsGetAllResponseModel> GetAllAssetModelAsync()
    {
        AssetsGetAllResponseModel result;
        try
        {
            var assetList = await _ldap.ListDeviceAsync();
            result = new AssetsGetAllResponseModel(successful: true, assetsModel: assetList);
        }
        catch (Exception e)
        {
            result = new AssetsGetAllResponseModel(successful: false, exception: e.Message);
        }
        
        return result;
    }

    [HttpPost("Create")]
    public async Task<GeneralResponseModel> Create([FromBody] AssetsModel assetModel)
    {
        GeneralResponseModel result;
        try
        {
            LdapAttributeSet attributeSet =
            [
                new LdapAttribute("objectClass", new[] {"top", "device", "extensibleObject"}),
            ];

            if (assetModel.Cn != null)
            {
                attributeSet.Add(new LdapAttribute("cn", assetModel.Cn));
            }
            if (assetModel.SerialNumber != null)
            {
                attributeSet.Add(new LdapAttribute("serialNumber", assetModel.SerialNumber));
            }
            if (assetModel.Location != null)
            {
                attributeSet.Add(new LdapAttribute("l", assetModel.Location));
            }
            if (assetModel.Owner != null)
            {
                var ownerDn = $"uid={assetModel.Owner}";
                attributeSet.Add(new LdapAttribute("owner", ownerDn));
            }
            if (assetModel.Name != null)
            {
                attributeSet.Add(new LdapAttribute("name", assetModel.Name));
            }
            if (assetModel.Description != null)
            {
                attributeSet.Add(new LdapAttribute("description", JsonSerializer.Serialize(assetModel.Description)));
            }

            await _ldap.CreateAsset(attributeSet);
            result = new GeneralResponseModel(successful: true);
        }
        catch (Exception e)
        {
            result = new GeneralResponseModel(successful: false, exception: e.Message);
        }

        return result;
    }

    [HttpDelete("Delete")]
    public async Task<GeneralResponseModel> Delete([BindRequired] string cn)
    {        
        GeneralResponseModel response;
        try
        {
            await _ldap.DeleteAssetAsync(cn);
            response = new GeneralResponseModel(true);
        }
        catch (Exception e)
        {
            response = new GeneralResponseModel(successful: false, exception: e.Message);
        }

        return response;
    }

        [HttpGet("GetAll")]
    public async Task<AssetsResponseModel> GetAllAssetModelAsync()
    {
        AssetsResponseModel result;
        try
        {
            var assetList = await _ldap.ListDeviceAsync();
            result = new AssetsResponseModel(successful: true, assetsModels: assetList);
        }
        catch (Exception e)
        {
            result = new AssetsResponseModel(successful: false, exception: e.Message);
        }
        
        return result;
    }

    [HttpPatch("Update")]
    public async Task<GeneralResponseModel> Update([FromBody] AssetsModifyRequestModel requestModel)
    {
        GeneralResponseModel result;
        if (requestModel is null)
        {
            result = new GeneralResponseModel(
                successful: false,
                exception: "Unable to update an asset because the AssetsModifyRequestModel is null");

            return result;
        }

        try
        {
            var cn = requestModel.Cn;
            if (requestModel.NewCn is not null)
            {
                await _ldap.UpdateAsset(cn, "cn", requestModel.NewCn);
                cn = requestModel.NewCn;
            }
            if (requestModel.Location is not null)
            {
                await _ldap.UpdateAsset(cn, "l", requestModel.Location);
            }
            if (requestModel.Name is not null)
            {
                await _ldap.UpdateAsset(cn, "name", requestModel.Name);
            }
            if (requestModel.Owner is not null)
            {
                await _ldap.UpdateAsset(cn, "owner", requestModel.Owner);
            }
            if (requestModel.SerialNumber is not null)
            {
                await _ldap.UpdateAsset(cn, "serialNumber", requestModel.SerialNumber);
            }
            if (requestModel.Description is not null)
            {
                AssetsModel? asset = null;
                asset = await _ldap.GetAssetByCnAsync(cn);
                AttributesHelper.UpdateNonNullProperties(requestModel.Description, asset.Description!);
                await _ldap.UpdateAsset(cn, "description", JsonSerializer.Serialize(requestModel.Description));
            }

            result = new GeneralResponseModel(successful: true);
        }
        catch (Exception e)
        {
            result = new GeneralResponseModel(successful: false, exception: e.Message);
        }
        
        return result;
    }
}
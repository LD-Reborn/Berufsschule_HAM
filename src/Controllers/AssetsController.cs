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

    public AssetsController(LdapService ldap)
    {
        _ldap = ldap ?? throw new ArgumentNullException(nameof(ldap));
    }

    [HttpPost("Create")]
    public async Task<GeneralResponseModel> Create([FromBody] AssetModel assetModel)
    {
        GeneralResponseModel result;
        try
        {
            LdapAttributeSet attributeSet =
            [
                new LdapAttribute("objectClass", ["top", "device", "extensibleObject"]),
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
    
    [HttpGet("Get")]
    public async Task<AssetResponseModel> GetAssetModelAsync([BindRequired] string Cn)
    {
        AssetResponseModel result;
        try
        {
            var assetList = await _ldap.ListDeviceAsync(Cn);
            result = new AssetResponseModel(successful: true, assetModel: assetList);
        }
        catch (Exception e)
        {
            result = new AssetResponseModel(successful: false, exception: e.Message);
        }
        
        return result;
    }


    [HttpGet("GetAll")]
    public async Task<AssetListResponseModel> GetAllAssetModelsAsync()
    {
        AssetListResponseModel result;
        try
        {
            var assetList = await _ldap.ListDeviceAsync();
            result = new AssetListResponseModel(successful: true, assetsModels: assetList);
        }
        catch (Exception e)
        {
            result = new AssetListResponseModel(successful: false, exception: e.Message);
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
                await _ldap.UpdateAsset(cn, "owner", $"uid={requestModel.Owner}");
            }
            if (requestModel.SerialNumber is not null)
            {
                await _ldap.UpdateAsset(cn, "serialNumber", requestModel.SerialNumber);
            }
            AssetModel asset = await _ldap.ListDeviceAsync(requestModel.Cn);
            asset.Description ??= new();
            if (requestModel.Description is not null)
            {
                AssetModel? asset = null;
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
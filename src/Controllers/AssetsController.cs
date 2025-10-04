using Microsoft.AspNetCore.Mvc;
using Berufsschule_HAM.Models;
using Berufsschule_HAM.Services;
using System.Text.Json;
using Novell.Directory.Ldap;

[Route("[controller]")]
public class AssetsController : Controller
{
    private readonly LdapService _ldap;
    private readonly ILogger<AssetsController> _logger;

    public AssetsController(LdapService ldap, ILogger<AssetsController> logger)
    {
        _ldap = ldap ?? throw new ArgumentNullException(nameof(ldap));
        _logger = logger;
    }

    [HttpGet("Index")]
    public async Task<IEnumerable<Dictionary<string, string>>> Index()
    {
        var list = await _ldap.ListDeviceAsync();
        return list;
    }

    [HttpPost("Create")]
    public async Task<bool> Create(AssetsCreateRequestModel assetModel)
    {
        if (assetModel is null)
        {
            _logger.LogError("Unable to create an asset because the AssetModel is null.");
            return false;
        }

        try
        {
            var ownerDn = $"uid={assetModel.Owner},ou=people,dc=example,dc=com";

            var attributeSet = new LdapAttributeSet();
            attributeSet.Add(new LdapAttribute("objectClass", new[] {
                "top",
                "device",
                "extensibleObject"
            }));
            attributeSet.Add(new LdapAttribute("cn", assetModel.Cn));
            attributeSet.Add(new LdapAttribute("serialNumber", assetModel.SerialNumber));
            attributeSet.Add(new LdapAttribute("l", assetModel.Location));
            attributeSet.Add(new LdapAttribute("owner", ownerDn));
            attributeSet.Add(new LdapAttribute("name", assetModel.Name));
            attributeSet.Add(new LdapAttribute(
                "description",
                JsonSerializer.Serialize(new AssetDescription()
                {
                    Type = assetModel.Description.Type,
                    Purchase = new AssetPurchase
                    {
                        PurchasedAt = assetModel.Description.Purchase.PurchasedAt,
                        PurchaseDate = assetModel.Description.Purchase.PurchaseDate,
                        PurchaseValue = assetModel.Description.Purchase.PurchaseValue
                    }
                })
            ));

            await _ldap.CreateAsset(attributeSet);
            
            return true;
        }
        catch (Exception e)
        {
            _logger.LogError("Unable to create an asset because the Exception: " + e.Message);
            return false;  
        }       
    }

    [HttpGet("Delete")]
    public async Task<bool> Delete(string cn)
    {
        if (cn is null) { return false; }
        return await Task.Run(() =>
        {
            try
            {
                _ldap.DeleteAsset(cn);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        });
    }

    [HttpPost("Update")]
    public async Task<bool> Update(AssetsModifyRequestModel requestModel)
    {
        if (requestModel is null)
        {
            _logger.LogError("Unable to update an asset because the AssetsModifyRequestModel is null");
            return false;
        }
        string cn = requestModel.Cn;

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
            AssetModel? asset = null;
            if (requestModel.Description.Type is null)
            {
                asset ??= await _ldap.GetAssetByCnAsync(cn);
                requestModel.Description.Type = asset.Description?.Type;
            }
            if (requestModel.Description.Purchase is not null)
            {
                asset ??= await _ldap.GetAssetByCnAsync(cn);
                requestModel.Description.Purchase.PurchasedAt ??= asset.Description?.Purchase?.PurchasedAt;
                requestModel.Description.Purchase.PurchaseDate ??= asset.Description?.Purchase?.PurchaseDate;
                requestModel.Description.Purchase.PurchasedBy ??= asset.Description?.Purchase?.PurchasedBy;
                requestModel.Description.Purchase.PurchaseValue ??= asset.Description?.Purchase?.PurchaseValue;
            }

            if (requestModel.Description.Purchase is null)
            {
                asset ??= await _ldap.GetAssetByCnAsync(cn);
                requestModel.Description.Purchase = asset.Description?.Purchase;
            }
            await _ldap.UpdateAsset(cn, "description", JsonSerializer.Serialize(requestModel.Description));
        }
        return true;
    }
}
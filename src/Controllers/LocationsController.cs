using Berufsschule_HAM.Services;
using Berufsschule_HAM.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;

[Authorize]
[Route("[controller]")]
public class LocationsController : Controller
{
    private readonly LdapService _ldap;
    private readonly ILogger<LocationsController> _logger;

    public LocationsController(LdapService ldap, ILogger<LocationsController> logger)
    {
        _ldap = ldap;
        _logger = logger;
    }

    [HttpGet("Index")]
    public async Task<IEnumerable<Dictionary<string, string>>> Index()
    {
        IEnumerable<Dictionary<string, string>> list = await _ldap.ListLocationsAsync();
        return list;
    }

    [HttpGet("Delete")]
    public async Task<bool> Delete(string cn)
    {
        if (cn is null) { return false; }
        return await Task.Run(async () =>
        {
            try
            {
                await _ldap.DeleteLocationAsync(cn);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        });
    }
    [HttpPost("Update")]
    public async Task<bool> Update(LocationsModifyRequestModel requestModel)
    {
        if (requestModel is null)
        {
            _logger.LogError("Unable to update a location because the LocationsModifyRequestModel is null");
            return false;
        }
        string cn = requestModel.Cn;

        if (requestModel.NewCn is not null)
        {
            await _ldap.UpdateLocation(cn, "cn", requestModel.NewCn);
            cn = requestModel.NewCn;
        }
        if (requestModel.Location is not null)
        {
            await _ldap.UpdateLocation(cn, "location", requestModel.Location);
        }
        if (requestModel.Street is not null)
        {
            await _ldap.UpdateLocation(cn, "street", requestModel.Street);
        }
        if (requestModel.Description is not null)
        {
            LocationsDescription description = requestModel.Description;
            LocationModel? location = null;
            if (description.Seat is null)
            {
                location ??= await _ldap.GetLocationByCnAsync(cn);
                description.Seat = location.Description?.Seat;
            }
            else if (description.RoomNumber is null)
            {
                location ??= await _ldap.GetLocationByCnAsync(cn);
                description.RoomNumber = location.Description?.RoomNumber;                
            }
            await _ldap.UpdateLocation(cn, "description", JsonSerializer.Serialize(requestModel.Description));
        }
        return true;
    }
}

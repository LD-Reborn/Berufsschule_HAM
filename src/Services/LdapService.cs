using Novell.Directory.Ldap;
using Microsoft.Extensions.Options;
using Berufsschule_HAM.Models;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace Berufsschule_HAM.Services;
public partial class LdapService : IDisposable
{
    private readonly LdapConfig _opts;
    private readonly LdapConnection _conn;
    private readonly SemaphoreSlim _connLock = new(1, 1);
    private AdminSettingsModel? adminSettingsModel;
    private ILogger _logger;

    public LdapService(IOptions<LdapConfig> options, ILogger<LdapService> logger)
    {
        _opts = options.Value;
        _conn = new LdapConnection { SecureSocketLayer = _opts.UseSsl };
        _logger = logger;
        ConnectAndBind().Wait();
    }

    private async Task ConnectAndBind()
    {
        int retries = 0;
        while (retries++ < _opts.ConnectionRetryCount)
        {
            try
            {
                await _connLock.WaitAsync();
                try
                {
                    if (!_conn.Connected)
                    {
                        try
                        {
                            await _conn.ConnectAsync(_opts.Host, _opts.Port);
                        }
                        catch (SystemException ex)
                        {
                            _logger.LogWarning("Unable to connect to LDAP: {ex.Message}\n{ex.StackTrace}", [ex.Message, ex.StackTrace]);
                            throw;
                        }
                    }
                    await _conn.BindAsync(_opts.BindDn, _opts.BindPassword);
                }
                finally
                {
                    _connLock.Release();
                }
                return;
            }
            catch (Exception ex)
            {
                if (retries == _opts.ConnectionRetryCount)
                {
                    _logger.LogError("Unable to connect to LDAP: {ex.Message}\n{ex.StackTrace}", [ex.Message, ex.StackTrace]);
                    throw;
                }
                else
                {
                    _logger.LogWarning("Unable to connect to LDAP: {ex.Message}\n{ex.StackTrace}", [ex.Message, ex.StackTrace]);
                }
            }
        }
    }

    public string AssetsBaseDn => string.IsNullOrEmpty(_opts.AssetsOu) ? _opts.BaseDn : $"{_opts.AssetsOu},{_opts.BaseDn}";
    public string LocationsBaseDn => string.IsNullOrEmpty(_opts.LocationsOu) ? _opts.BaseDn : $"{_opts.LocationsOu},{_opts.BaseDn}";
    public string UsersBaseDn => string.IsNullOrEmpty(_opts.UsersOu) ? _opts.BaseDn : $"{_opts.UsersOu},{_opts.BaseDn}";
    public string GroupsBaseDn => string.IsNullOrEmpty(_opts.GroupsOu) ? _opts.BaseDn : $"{_opts.GroupsOu},{_opts.BaseDn}";
    public string MigrationsBaseDn => string.IsNullOrEmpty(_opts.MigrationsOu) ? _opts.BaseDn : $"{_opts.MigrationsOu},{_opts.BaseDn}";
    public string SettingsBaseDn => string.IsNullOrEmpty(_opts.SettingsOu) ? _opts.BaseDn : $"{_opts.SettingsOu},{_opts.BaseDn}";
    public string[] UsersAttributes => ["cn", "sn", "title", "uid", "jpegPhoto", "userPassword", "description"];
    public string[] AssetsAttributes => ["CN", "description", "l", "owner", "serialNumber", "name"];
    public string[] LocationsAttributes => ["l", "description"];
    public string[] GroupsAttributes => ["cn", "gidNumber", "description"];
    public Dictionary<string, HashAlgorithm> HashAlgorithms => new() { ["MD5"] = MD5.Create(), ["SHA1"] = SHA1.Create(), ["SHA256"] = SHA256.Create(), ["SHA384"] = SHA384.Create(), ["SHA512"] = SHA512.Create(), ["SSHA"] = SHA1.Create(), ["SSHA256"] = SHA256.Create(), ["SSHA384"] = SHA384.Create(), ["SSHA512"] = SHA512.Create()};
    public async Task<IEnumerable<LocationModel>> ListLocationsAsync()
    {
        IEnumerable<Dictionary<string, string>> locations = await ListObjectBy(LocationsBaseDn, "", LocationsAttributes);
        List<LocationModel> models = [];
        locations.ToList().ForEach(x => models.Add(new LocationModel(x) {Location = x[LocationsAttributes[0]]}));        
        return models;
    }

    public async Task<IEnumerable<UserModel>> ListUsersAsync()
    {
        return await ListUsersAsync(UsersAttributes);
    }

    public async Task<MigrationModel> GetMigrationVersionAsync()
    {
        Dictionary<string, string> objects;
        try
        {
            objects = (await ListObjectBy(_opts.BaseDn, _opts.MigrationsOu, ["description"])).First();
        }
        catch (Exception)
        {
            objects = [];
        }
        return new MigrationModel(objects);
    }

    public async Task<bool> UpdateMigrationVersionAsync(MigrationModel migrationModel)
    {
        await ConnectAndBind();
        try
        {
            string dn = MigrationsBaseDn; //PrependRDN($"", MigrationsBaseDn);
            string targetText = JsonSerializer.Serialize(migrationModel);
            _logger.LogInformation("Setting the LDAP migration description to {targetText} for {dn}", [targetText, dn]);
            var modification = new LdapModification(
                LdapModification.Replace,
                new LdapAttribute("description", targetText)
            );
            await ModifyAsync(dn, modification);
        }
        catch (Exception)
        {
            return false;
        }
        return true;
    }

    public async Task<AdminSettingsModel> GetAdminSettingsModelAsync()
    {
        if (adminSettingsModel is not null) return adminSettingsModel;

        Dictionary<string, string> objects;
        try
        {
            objects = (await ListObjectBy(_opts.BaseDn, _opts.SettingsOu, ["description"])).First();
            adminSettingsModel = JsonSerializer.Deserialize<AdminSettingsModel>(objects["description"]) ?? throw new Exception();
            adminSettingsModel.hashAlgorithm = initHashAlgorithm(adminSettingsModel);
            return adminSettingsModel;
        }
        catch (Exception)
        {
            _logger.LogError("Unable to retrieve Admin settings");
            throw new Exception("Unable to retrieve Admin settings");
        }
    }

    public async Task<bool> SetAdminSettingsModelAsync(AdminSettingsModel adminSettingsModel)
    {
        adminSettingsModel.hashAlgorithm = initHashAlgorithm(adminSettingsModel);
        this.adminSettingsModel = adminSettingsModel;

        await ConnectAndBind();
        try
        {
            string dn = SettingsBaseDn;
            string targetText = JsonSerializer.Serialize(adminSettingsModel);
            var modification = new LdapModification(
                LdapModification.Replace,
                new LdapAttribute("description", targetText)
            );
            await ModifyAsync(dn, modification);
        }
        catch (Exception)
        {
            return false;
        }
        return true;
    }
    
    private HashAlgorithm initHashAlgorithm(AdminSettingsModel adminSettingsModel)
    {
        return HashAlgorithms[adminSettingsModel.DefaultHashAlgorithm];
    }

    public async Task<string> GetAssetCounterAndIncrementAsync()
    {
        AssetsMetadataModel assetModel = await GetAssetCounterAsync();
        string returnValue = assetModel.CnCounter.ToString();
        assetModel.CnCounter++;
        await UpdateAssetCounterAsync(assetModel);
        return returnValue;
    }
    
    public async Task<AssetsMetadataModel> GetAssetCounterAsync()
    {
        Dictionary<string, string> entry = (await ListObjectBy(_opts.BaseDn, _opts.AssetsOu, ["description"])).First();
        try
        {
            string description = entry["description"];
            return JsonSerializer.Deserialize<AssetsMetadataModel>(description) ?? throw new Exception($"Unable to deserialize description: {description}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to retrieve asset counter due to exception: {ex.Message} - {ex.StackTrace}", [ex.Message, ex.StackTrace]);
            throw;
        }
    }
    
    public async Task<bool> UpdateAssetCounterAsync(AssetsMetadataModel assetMetadataModel)
    {
        await ConnectAndBind();
        try
        {
            string dn = AssetsBaseDn; //PrependRDN($"", MigrationsBaseDn);
            string targetText = JsonSerializer.Serialize(assetMetadataModel);
            _logger.LogInformation("Setting the LDAP asset counter to {targetText} for {dn}", [targetText, dn]);
            var modification = new LdapModification(
                LdapModification.Replace,
                new LdapAttribute("description", targetText)
            );
            await ModifyAsync(dn, modification);
        }
        catch (Exception)
        {
            return false;
        }
        return true;
    }

    public async Task<IEnumerable<UserModel>> ListUsersAsync(string[] attributes)
    {
        List<UserModel> returnValue = [];
        (await ListObjectBy(UsersBaseDn, "", attributes))
            .ToList()
            .ForEach(x =>
                returnValue.Add(
                    new UserModel(x)
                    {
                        Uid = x["uid"]
                    }
                )
            );
        return returnValue;
    }

    public async Task<IEnumerable<GroupModel>> ListGroupsAsync()
    {
        return await ListGroupsAsync(GroupsAttributes);
    }

    public async Task<IEnumerable<GroupModel>> ListGroupsAsync(string[] attributes)
    {
        List<GroupModel> returnValue = [];
        (await ListObjectBy(GroupsBaseDn, "", attributes))
            .ToList()
            .ForEach(x =>
                returnValue.Add(
                    new GroupModel(x)
                    {
                        Cn = x["cn"]
                    }
                )
            );
        return returnValue;
    }
    public async Task<UserModel> GetUserByUidAsync(string uid)
    {
        return new UserModel((await ListObjectBy(UsersBaseDn, $"uid={uid}", ["cn", "sn", "title", "uid", "jpegPhoto", "userPassword", "description"])).First()) { Uid = uid };
    }

    public async Task<UserModel> GetUserByUidAsync(string uid, string[] attributes)
    {
        return new UserModel((await ListObjectBy(UsersBaseDn, $"uid={uid}", attributes)).First()) { Uid = uid };
    }

    public async Task<GroupModel> GetGroupByCnAsync(string cn, string[] attributes)
    {
        return new GroupModel((await ListObjectBy(GroupsBaseDn, $"cn={cn}", attributes)).First()) { Cn = cn };
    }

    public async Task<LocationModel> GetLocationByCnAsync(string cn)
    {
        return await GetLocationByCnAsync(cn, LocationsAttributes);
    }
    public async Task<LocationModel> GetLocationByCnAsync(string location, string[] attributes)
    {
        return new LocationModel((await ListObjectBy(LocationsBaseDn, $"l={location}", attributes)).First()) { Location = location };
    }

    public async Task<AssetModel> GetAssetByCnAsync(string cn)
    {
        return await GetAssetByCnAsync(cn, AssetsAttributes);
    }
    public async Task<AssetModel> GetAssetByCnAsync(string cn, string[] attributes)
    {
        return new AssetModel((await ListObjectBy(AssetsBaseDn, $"cn={cn}", attributes)).First()) { Cn = cn };
    }

    public async Task<IEnumerable<AssetModel>> ListDeviceAsync()
    {
        IEnumerable<Dictionary<string, string>> devices = await ListObjectBy(AssetsBaseDn, "(objectClass=device)", AssetsAttributes);
        List<AssetModel> models = [];
        devices.ToList().ForEach(x => models.Add(new AssetModel(x) { Cn = x["cn"] }));
        return models;
    }
    
    public async Task<AssetModel> ListDeviceAsync(string Cn)
    {
        IEnumerable<Dictionary<string, string>> devices = await ListObjectBy(AssetsBaseDn, $"(objectClass=device)", AssetsAttributes);
        Dictionary<string, string> entry = devices.ToList().First(x => x.GetValueOrDefault("cn") != null && x["cn"] == Cn);
        AssetModel model = new(entry) { Cn = entry["cn"] };
        
        return model;
    }

    public async Task CreateUser(string uid, LdapAttributeSet attributeSet)
    {
        string dn = PrependRDN($"uid={uid}", UsersBaseDn);
        await CreateObject(dn, attributeSet);
    }

    public async Task CreateGroup(string cn, LdapAttributeSet attributeSet)
    {
        string dn = PrependRDN($"cn={cn}", GroupsBaseDn);
        await CreateObject(dn, attributeSet);
    }

public async Task CreateAsset(LdapAttributeSet attributeSet)
{
    string? cn = attributeSet.GetAttribute("cn")?.StringValue;

    if (string.IsNullOrEmpty(cn))
        throw new ArgumentException("AttributeSet must contain a cn attribute.");

    string dn = PrependRDN($"cn={cn}", AssetsBaseDn);
    await CreateObject(dn, attributeSet);
}

    public async Task CreateLocation(LdapAttributeSet attributeSet)
    {
        string? cn = attributeSet.GetAttribute("l")?.StringValue;

        if (string.IsNullOrEmpty(cn))
            throw new ArgumentException("AttributeSet must contain an l attribute.");

        string dn = PrependRDN($"l={cn}", LocationsBaseDn);
        await CreateObject(dn, attributeSet);
    }

    public async Task<UserAuthenticationResult> AuthenticateUser(string username, string password)
    {
        await ConnectAndBind();
        try
        {
            try
            {
                UserModel user = await GetUserByUidAsync(username);
                if (user.UserPassword is null)
                {
                    return new() { Success = false, AuthenticationState = UserNotAuthenticatedReason.InvalidCredentials };
                }
                if (CompareStringToHashed(password, user.UserPassword))
                {
                    return new() { Success = true, UserModel = user };
                }
                return new() { Success = false, AuthenticationState = UserNotAuthenticatedReason.InvalidCredentials };
            }
            catch (InvalidOperationException)
            {
                return new() { Success = false, AuthenticationState = UserNotAuthenticatedReason.InvalidCredentials };
            }
        }
        catch (LdapException)
        {
            return new() { Success = false, AuthenticationState = UserNotAuthenticatedReason.InvalidCredentials };
        }
    }

    public bool CompareStringToHashed(string sourcePassword, string targetPasswordHashed)
    {
        string algorithmName = CurlyBracesExtractor().Match(targetPasswordHashed).Groups[1].Value;
        HashAlgorithm hashAlgorithm = HashAlgorithms[algorithmName.ToUpperInvariant()];
        byte[] sourcePasswordBytes = Encoding.UTF8.GetBytes(sourcePassword);
        byte[] targetPasswordHashedBytes = Convert.FromBase64String(CurlyBracesRemover().Replace(targetPasswordHashed, ""));
        int hashSize = hashAlgorithm.HashSize / 8;
        if (targetPasswordHashedBytes.Length > hashSize) // Has salt
        {
            int saltLength = targetPasswordHashedBytes.Length - hashSize;
            byte[] salt = new byte[saltLength];
            Array.Copy(targetPasswordHashedBytes, hashSize, salt, 0, saltLength);
            Array.Resize(ref targetPasswordHashedBytes, hashSize);
            byte[] newSourcePasswordBytes = new byte[sourcePasswordBytes.Length + salt.Length];
            Array.Copy(sourcePasswordBytes, 0, newSourcePasswordBytes, 0, sourcePasswordBytes.Length);
            Array.Copy(salt, 0, newSourcePasswordBytes, sourcePasswordBytes.Length, salt.Length);
            sourcePasswordBytes = newSourcePasswordBytes;
        }
        sourcePasswordBytes = hashAlgorithm.ComputeHash(sourcePasswordBytes);
        return CryptographicOperations.FixedTimeEquals(sourcePasswordBytes, targetPasswordHashedBytes);
    }

    private string PrependRDN(string rdn, string dn)
    {
        return rdn + "," + dn;
    }

    public async Task<IEnumerable<Dictionary<string, string>>> ListObjectBy(string baseDn, string filter, string[] attributes)
    {
        await ConnectAndBind();
        await _connLock.WaitAsync();
        try
        {
            var search = await _conn.SearchAsync(
                baseDn,
                LdapConnection.ScopeSub,
                $"{filter}",
                attributes,
                false).ConfigureAwait(false);
            var list = new List<Dictionary<string, string>>();
            while (await search.HasMoreAsync())
            {
                try
                {
                    var e = await search.NextAsync();
                    var attributeSet = e.GetAttributeSet();
                    if (attributeSet.Count == 0) { continue; }
                    Dictionary<string, string> attributeMap = [];
                    foreach (LdapAttribute attribute in attributeSet)
                    {
                        attributeMap[attribute.Name] = attribute.StringValue;
                    }
                    list.Add(attributeMap);
                }
                catch (LdapException) { }
            }
            return list;
        }
        finally
        {
            _connLock.Release();
        }
    }

    public async Task DeleteUserAsync(string uid)
    {
        string dn = PrependRDN($"uid={uid}", UsersBaseDn);
        await DeleteObjectByDnAsync(dn);
    }

    public async Task DeleteGroupAsync(string cn)
    {
        string dn = PrependRDN($"cn={cn}", GroupsBaseDn);
        await DeleteObjectByDnAsync(dn);
    }

    public async Task DeleteLocationAsync(string location)
    {
        string dn = PrependRDN($"l={location}", LocationsBaseDn);
        await DeleteObjectByDnAsync(dn);
    }

    public async Task DeleteAssetAsync(string cn)
    {
        string dn = PrependRDN($"cn={cn}", AssetsBaseDn);
        await DeleteObjectByDnAsync(dn);
    }

    public async Task UpdateUser(string uid, string attributeName, string attributeValue)
    {
        await UpdateObject(UsersBaseDn, "uid", uid, attributeName, attributeValue);
    }

    public async Task UpdateGroup(string cn, string attributeName, string attributeValue)
    {
        await UpdateObject(GroupsBaseDn, "cn", cn, attributeName, attributeValue);
    }

    public async Task UpdateLocation(string location, string attributeName, string attributeValue)
    {
        await UpdateObject(LocationsBaseDn, "l", location, attributeName, attributeValue);
    }

    public async Task UpdateAsset(string cn, string attributeName, string attributeValue)
    {
        await UpdateObject(AssetsBaseDn, "cn", cn, attributeName, attributeValue);
    }

    public async Task UpdateObject(string baseDn, string rdnKey, string rdnValue, string attributeName, string attributeValue)
    {
        await ConnectAndBind();
        string dn = PrependRDN($"{rdnKey}={rdnValue}", baseDn);
        if (attributeName == rdnKey)
        {
            await _connLock.WaitAsync();
            try
            {
                await _conn.RenameAsync(dn, $"{rdnKey}={attributeValue}", true);
            }
            finally
            {
                _connLock.Release();
            }
        }
        else
        {
            var modification = new LdapModification(
                LdapModification.Replace,
                new LdapAttribute(attributeName, attributeValue)
            );
            await ModifyAsync(dn, modification);
        }
    }

    public async Task DeleteAttribute(string baseDn, string rdnKey, string rdnValue, string attributeName)
    {
        await ConnectAndBind();
        string dn = PrependRDN($"{rdnKey}={rdnValue}", baseDn);

        var modification = new LdapModification(
            LdapModification.Delete,
            new LdapAttribute(attributeName)
        );

        await ModifyAsync(dn, modification);
    }

    public async Task DeleteObjectByDnAsync(string dn)
    {
        await _connLock.WaitAsync();
        try
        {
            await _conn.DeleteAsync(dn);
        }
        finally
        {
            _connLock.Release();
        }
    }

    public async Task CreateObject(string dn, LdapAttributeSet attributeSet)
    {
        await ConnectAndBind();
        LdapEntry ldapEntry = new(dn, attributeSet);
        await _connLock.WaitAsync();
        try
        {
            await _conn.AddAsync(ldapEntry);
        }
        finally
        {
            _connLock.Release();
        }
    }

    public async Task ModifyAsync(string dn, LdapModification mod, CancellationToken ct = default)
    {
        await _connLock.WaitAsync(ct);
        try
        {
            await _conn.ModifyAsync(dn, mod, ct);
        }
        finally
        {
            _connLock.Release();
        }
    }

    public void Dispose()
    {
        if (_conn != null && _conn.Connected)
        {
            _conn.Disconnect();
        }
    }

    [GeneratedRegex(@"\{.*?\}")]
    private static partial Regex CurlyBracesRemover();
    [GeneratedRegex(@"\{([^}]*)\}")]
    private static partial Regex CurlyBracesExtractor();
}
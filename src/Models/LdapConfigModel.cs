namespace Berufsschule_HAM.Models;

public class LdapConfig
{
    public required string Host { get; set; }
    public int Port { get; set; } = 389;
    public bool UseSsl { get; set; } = false;
    public required string BindDn { get; set; }
    public required string BindPassword { get; set; }
    public required string BaseDn { get; set; }
    public string AssetsOu { get; set; } = "ou=assets";
    public string LocationsOu { get; set; } = "ou=locations";
    public string UsersOu { get; set; } = "ou=users";
    public string GroupsOu { get; set; } = "ou=groups";
    public string MigrationsOu { get; set; } = "ou=migrations";
    public string SettingsOu { get; set; } = "ou=settings";
    public int ConnectionRetryCount { get; set; } = 10;
}
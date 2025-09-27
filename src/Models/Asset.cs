namespace Berufsschule_HAM.Models;
public class Asset
{
    public required string Dn { get; set; }            // Full LDAP DN (readonly in many cases)
    public required string CommonName { get; set; }    // cn (display name)
    public required string SerialNumber { get; set; }  // serialNumber
    public required string Description { get; set; }   // description (notes)
    public required string Location { get; set; }      // l (location)
    public required string Owner { get; set; }         // owner (uid of owner)
}
namespace Berufsschule_HAM.Models;

public class UsersIndexRequestModel
{
    public string? Uid { get; set; } = null;
    public bool Cn { get; set; } = true;
    public bool Sn { get; set; } = true;
    public bool Title { get; set; } = true;
    public bool Description { get; set; } = true;
    public bool JpegPhoto { get; set; } = true;
    public bool UserPassword { get; set; } = true;
}

public class UsersModifyRequestModel
{
    public required string uid { get; set; }
    public string? NewUid { get; set; } = null;
    public string? Cn { get; set; } = null;
    public string? Sn { get; set; } = null;
    public string? Title { get; set; } = null;
    public string? Description { get; set; } = null;
    public string? JpegPhoto { get; set; } = null;
    public string? UserPassword { get; set; } = null;
}

public class UsersDeleteRequestModel(bool successful, string exception = "None")
{
    public bool Success { get; set; } = successful;

    public string? Exception { get; set; } = exception;
}

public class UsersAddGroupRequestModel
{
    public required string Uid { get; set; }
    public required string GroupUid { get; set; }
}

public class UsersRemoveGroupRequestModel
{
    public required string Uid { get; set; }
    public required string GroupUid { get; set; }
}
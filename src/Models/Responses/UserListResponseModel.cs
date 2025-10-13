
using Berufsschule_HAM.Models;

public class UserListResponseModel(bool successful, IEnumerable<UserModel>? userModels = null, string exception = "None")
{
    public bool Success { get; set; } = successful;

    public IEnumerable<UserModel>? UserModels { get; set; } = userModels;

    public string? Exception { get; set; } = exception;
}
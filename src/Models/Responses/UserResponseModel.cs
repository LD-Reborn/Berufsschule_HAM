
using Berufsschule_HAM.Models;

public class UserResponseModel(bool successful, UserModel? userModel = null, string exception = "None")
{
    public bool Success { get; set; } = successful;

    public UserModel? UserModel { get; set; } = userModel;

    public string? Exception { get; set; } = exception;
}
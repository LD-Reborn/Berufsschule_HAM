namespace Berufsschule_HAM.Models;

public class UsersIndexViewModel
{
    public required IEnumerable<UserTableViewModel> UserTableViewModels { get; set; }
    public int CurrentPage { get; set; } = 1;
    public int PageSize { get; set; } = 50;
    public int TotalUsers { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalUsers / PageSize);
}
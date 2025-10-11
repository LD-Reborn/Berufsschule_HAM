using Berufsschule_HAM.Models;

public class GroupListResponseModel(bool successful, IEnumerable<GroupModel>? groups = null, string exception = "None")
 : GeneralResponseModel(successful, exception)
{   
    public IEnumerable<GroupModel>? Groups { get; set; } = groups;
}
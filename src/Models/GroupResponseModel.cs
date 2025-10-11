using Berufsschule_HAM.Models;

public class GroupResponseModel(bool successful, GroupModel? group = null, string exception = "None")
 : GeneralResponseModel(successful, exception)
{   
    public GroupModel? Group { get; set; } = group;
}

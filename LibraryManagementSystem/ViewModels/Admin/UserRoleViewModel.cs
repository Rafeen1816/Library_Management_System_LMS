namespace LibraryManagementSystem.ViewModels.Admin
{
    public class UserRoleViewModel
    {
        public string UserId { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
        public List<string> UserRoles { get; set; } 
    }
}

using LibraryManagementSystem.Models;

namespace LibraryManagementSystem.ViewModels.Admin
{
    public class AdminDashboardViewModel
    {
        public int TitleCount { get; set; }
        public int AvailableCopyCount { get; set; }
        public int CategoryCount { get; set; }
        public int UserCount { get; set; }
        public int PendingBorrowCount { get; set; }
        public int PendingReturnCount { get; set; }
        public List<BookLoan> RecentRequests { get; set; } = new();
    }
}

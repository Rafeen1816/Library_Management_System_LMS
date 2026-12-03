using AdminXLoginRegistration.Data;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using LibraryManagementSystem.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace LibraryManagementSystem.Areas.AdminArea.Controllers
{
    [Area("AdminArea")]
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        public readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _user;
        private readonly RoleManager<IdentityRole> _role;
        private readonly IEmailService _emailService;
        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> user,
            RoleManager<IdentityRole> role, IEmailService emailService)
        {
            _user = user;
            _role = role;
            _context = context;
            _emailService = emailService;
        }
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var model = new AdminDashboardViewModel
            {
                TitleCount = await _context.Product.CountAsync(),
                AvailableCopyCount = await _context.Product.SumAsync(product => (int?)product.ProductQuantity) ?? 0,
                CategoryCount = await _context.Category.CountAsync(),
                UserCount = await _user.Users.CountAsync(),
                PendingBorrowCount = await _context.BookLoan.CountAsync(loan => loan.Status == LoanStatus.Pending),
                PendingReturnCount = await _context.BookLoan.CountAsync(loan => loan.Status == LoanStatus.ReturnPending),
                RecentRequests = await _context.BookLoan
                    .Where(loan => loan.Status == LoanStatus.Pending)
                    .Include(loan => loan.Product)
                    .Include(loan => loan.User)
                    .OrderByDescending(loan => loan.BookLoanId)
                    .Take(5)
                    .ToListAsync()
            };

            return View("DashboardOverview", model);
        }

        [HttpGet]
        public async Task<IActionResult> BorrowRequests()
        {
            var requests = await _context.BookLoan
                .Where(loan => loan.Status == LoanStatus.Pending)
                .Include(loan => loan.Product)
                .Include(loan => loan.User)
                .OrderBy(loan => loan.BookLoanId)
                .ToListAsync();

            return View(requests);
        }

        [HttpGet]
        public IActionResult Index()
        { 
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> GetUser()
        {
            var getUser = _user.Users.ToList();

            var userWithRole = new List<UserRoleViewModel>();
            foreach(var i in getUser)
            {
                var roles = await _user.GetRolesAsync(i);
                userWithRole.Add(new UserRoleViewModel
                {
                    UserId = i.Id,
                    Email = i.Email,
                    PhoneNumber = i.PhoneNumber,
                    UserRoles = roles.ToList()
                });
            }
            return new JsonResult(userWithRole);
        }

        [HttpGet]
        public async Task<IActionResult> GetRole(string id)
        {
            var user = await _user.FindByIdAsync(id);
            if (user == null) return NotFound();

            var allRoles = _role.Roles.Select(r => r.Name).ToList();
            var userRoles = await _user.GetRolesAsync(user);

            return new JsonResult(new
            {
                userId = user.Id,
                email = user.Email,
                allRoles,
                userRoles
            });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditRole([FromForm] string userId, [FromForm] List<string> selectedRoles)
        {
            var user = await _user.FindByIdAsync(userId);
            if (user == null)
                return NotFound(new { message = "User not found." });

            var currentRoles = await _user.GetRolesAsync(user);

            var removeResult = await _user.RemoveFromRolesAsync(user, currentRoles);
            if (!removeResult.Succeeded)
            {
                return BadRequest(new { message = "Failed to remove existing roles." });
            }

            var addResult = await _user.AddToRolesAsync(user, selectedRoles ?? new List<string>());
            if (!addResult.Succeeded)
            {
                return BadRequest(new { message = "Failed to add new roles." });
            }

            return Ok(new { message = "Role updated successfully." });
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult>  ApproveRequest(int id)
        {
            var request = _context.BookLoan
                .Include(bl => bl.Product)
                .FirstOrDefault(bl => bl.BookLoanId == id);

            if (request == null || request.Status != LoanStatus.Pending)
            {
                return NotFound();
            }
            if (request.Product.ProductQuantity <= 0)
            {
                TempData["Warning"] = "This book is out of stock. The request remains pending.";
                return RedirectToAction("Dashboard", "Admin", new { area = "AdminArea" });
            }

            request.Status = LoanStatus.Approved;
            if (request.Product.ProductQuantity > 0)
            {
                request.Product.ProductQuantity -= 1;
            }

            _context.SaveChanges();
            var user = await _user.FindByIdAsync(request.UserId);

            await _emailService.SendEmailAsync(user.Email,
                "Borrow Request Approved",
                $"Your request to borrow <strong>{request.Product.ProductName}</strong> has been approved. You may now access it.");
            TempData["Success"] = "Request approved.";
            return RedirectToAction("Dashboard", "Admin", new { area = "AdminArea" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RejectRequest(int id)
        {
            var request = _context.BookLoan.FirstOrDefault(bl => bl.BookLoanId == id);

            if (request == null || request.Status != LoanStatus.Pending)
            {
                return NotFound();
            }

            request.Status = LoanStatus.Rejected;

            _context.SaveChanges();
            TempData["Warning"] = "Request rejected.";
            return RedirectToAction("Dashboard", "Admin", new { area = "AdminArea" });
        }

        [HttpGet]
        public IActionResult ReturnRequest()
        {
            var request = _context.BookLoan.Where(u => u.Status == LoanStatus.ReturnPending)
                .Include(u => u.Product).Include(u => u.User).
                Select(u => new ReturnRequestViewModel
                {
                    BookLoanId = u.BookLoanId,
                    ProductName = u.Product.ProductName,
                    UserName = u.User.UserName,
                    BorrowDate = u.BorrowDate,
                    DueDate = u.DueDate
                }).ToList();

            return View(request);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ApproveReturn(int? id)
        {
            var loan = _context.BookLoan.FirstOrDefault(u => u.BookLoanId == id && u.Status == LoanStatus.ReturnPending);
            if(loan == null)
            {
                return NotFound();
            }
            loan.Status = LoanStatus.Returned;
            loan.ReturnDate = DateTime.Now;
            var product = _context.Product.FirstOrDefault(u => u.ProductId == loan.ProductId);
            product.ProductQuantity += 1;
            _context.SaveChanges();
            TempData["Success"] = "Book return approved.";
            return RedirectToAction("ReturnRequest");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RejectReturn(int? id)
        {
            var loan = _context.BookLoan.FirstOrDefault(item => item.BookLoanId == id && item.Status == LoanStatus.ReturnPending);
            if (loan == null)
            {
                return NotFound();
            }

            loan.Status = LoanStatus.Approved;
            _context.SaveChanges();
            TempData["Warning"] = "Return request declined. The loan remains active.";
            return RedirectToAction("ReturnRequest");
        }

    }
}

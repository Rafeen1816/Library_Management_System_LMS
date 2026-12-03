using AdminXLoginRegistration.Data;
using LibraryManagementSystem.Models;
using LibraryManagementSystem.Services;
using LibraryManagementSystem.ViewModels.Customer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Areas.CustomerArea.Controllers
{
    [Area("CustomerArea")]
    [Authorize(Roles = "Customer")]
    public class CustomerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _user;
        private readonly IEmailService _emailService;
        public CustomerController(ApplicationDbContext context, UserManager<ApplicationUser> user, IEmailService emailService)
        {
            _context = context;
            _user = user;
            _emailService = emailService;
        }
        public IActionResult Index()
        {
            var userId = _user.GetUserId(User);

            var viewModelList = _context.Product
                .Include(p => p.Category)
                .Select(p => new BookLoanViewModel
                {
                    Product = p,
                    BookLoan = _context.BookLoan
                    .Where(bl => bl.ProductId == p.ProductId && bl.UserId == userId &&
                     (bl.Status == LoanStatus.Pending || 
                     bl.Status == LoanStatus.Approved ||
                     bl.Status == LoanStatus.Rejected ||
                     bl.Status == LoanStatus.ReturnPending))
                        .OrderByDescending(bl => bl.BookLoanId)
                        .FirstOrDefault(),
                    NextAvailableDate = p.ProductQuantity == 0
                ? _context.BookLoan
                    .Where(bl => bl.ProductId == p.ProductId &&
                                 bl.ReturnDate == null &&
                                 (bl.Status == LoanStatus.Approved || bl.Status == LoanStatus.ReturnPending))
                    .OrderBy(bl => bl.DueDate)
                    .Select(bl => bl.DueDate)
                    .FirstOrDefault()
                : null
                })
                .ToList();

            return View(viewModelList);
        }
        public async Task<IActionResult> History()
        {
            var userId = _user.GetUserId(User);
            var loans = await _context.BookLoan
                .Where(loan => loan.UserId == userId)
                .Include(loan => loan.Product)
                .OrderByDescending(loan => loan.BorrowDate)
                .ToListAsync();

            return View(loans);
        }

        public IActionResult Details(int id)
        {
            var product = _context.Product
                .Include(p => p.Category)
                .FirstOrDefault(p => p.ProductId == id);

            if (product == null)
            {
                return NotFound();
            }

            var userId = _user.GetUserId(User);

            var existingLoan = _context.BookLoan
                .FirstOrDefault(bl => bl.ProductId == id && bl.UserId == userId && bl.ReturnDate == null);

            var nextAvailableDate = _context.BookLoan
        .Where(bl => bl.ProductId == id &&
                     bl.ReturnDate == null &&
                     (bl.Status == LoanStatus.Approved || bl.Status == LoanStatus.ReturnPending))
        .OrderBy(bl => bl.DueDate)
        .Select(bl => bl.DueDate)
        .FirstOrDefault();
            ViewBag.NextAvailableDate = nextAvailableDate;

            var viewModel = new BookLoanViewModel
            {
                Product = product,
                BookLoan = existingLoan 
            };

            return View(viewModel);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BorrowBook(BookLoanViewModel vm)
        {
            var userId = _user.GetUserId(User);
            if (string.IsNullOrEmpty(userId) || vm.BookLoan == null)
            {
                return Challenge();
            }

            ModelState.Remove("BookLoan.UserId");
            vm.BookLoan.UserId = userId;
            if (!ModelState.IsValid || vm.BookLoan.BorrowDate.Date < DateTime.Today || vm.BookLoan.DueDate.Date < vm.BookLoan.BorrowDate.Date)
            {
                TempData["Error"] = "Choose valid borrowing dates. The return date must be on or after the borrow date.";
                return RedirectToAction(nameof(Details), new { id = vm.BookLoan.ProductId });
            }

            var product = await _context.Product
                .Include(item => item.Category)
                .FirstOrDefaultAsync(item => item.ProductId == vm.BookLoan.ProductId);
            if (product == null)
            {
                return NotFound();
            }
            if (product.ProductQuantity <= 0)
            {
                TempData["Error"] = "This book is currently unavailable.";
                return RedirectToAction(nameof(Details), new { id = product.ProductId });
            }

            var hasActiveLoan = await _context.BookLoan.AnyAsync(loan =>
                loan.ProductId == product.ProductId &&
                loan.UserId == userId &&
                loan.ReturnDate == null &&
                (loan.Status == LoanStatus.Pending || loan.Status == LoanStatus.Approved || loan.Status == LoanStatus.ReturnPending));
            if (hasActiveLoan)
            {
                TempData["Error"] = "You already have an active borrow request for this book.";
                return RedirectToAction(nameof(Details), new { id = product.ProductId });
            }

            vm.BookLoan.Status = LoanStatus.Pending;
            _context.BookLoan.Add(vm.BookLoan);
            await _context.SaveChangesAsync();

            var user = await _user.FindByIdAsync(userId);
            var admins = await _user.GetUsersInRoleAsync("Admin");
            foreach (var admin in admins.Where(admin => !string.IsNullOrWhiteSpace(admin.Email)))
            {
                await _emailService.SendEmailAsync(admin.Email!,
                    "New Borrow Request",
                    $"<strong>{user?.UserName}</strong> has requested to borrow the book: <strong>{product.ProductName}</strong>.");
            }

            TempData["Success"] = "Your borrow request has been sent to the library.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ReturnBook(int? BookLoanId)
        {
            var loan = _context.BookLoan
                .FirstOrDefault(bl => bl.BookLoanId == BookLoanId &&
                                      bl.UserId == _user.GetUserId(User) &&
                                      bl.Status == LoanStatus.Approved &&
                                      bl.ReturnDate == null);

            if (loan == null)
            {
                return NotFound();
            }
            loan.Status = LoanStatus.ReturnPending;


            _context.SaveChanges();
            TempData["Success"] = "Your Return Request Has Been Sent Successfully!";
            return RedirectToAction("Index");
        }
    }
}

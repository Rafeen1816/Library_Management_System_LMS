using AdminXLoginRegistration.Data;
using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Services
{
    public static class DevelopmentDataSeeder
    {
        private const string DemoReaderEmail = "demo.reader@genzlibrary.local";
        private const string DemoReaderPassword = "ReaderDemo123!";

        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            var categories = new (string Name, string Description)[]
            {
                ("Fiction", "Novels and stories from classic and contemporary writers."),
                ("Personal Growth", "Practical ideas for learning, habits and everyday life."),
                ("Science Fiction", "Imaginative journeys through science, technology and the future."),
                ("History and Ideas", "Books exploring human history, society and big ideas.")
            };

            var categoryIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var categoryData in categories)
            {
                var category = await context.Category
                    .FirstOrDefaultAsync(item => item.CategoryName == categoryData.Name);
                if (category == null)
                {
                    category = new Category
                    {
                        CategoryName = categoryData.Name,
                        CategoryDescription = categoryData.Description
                    };
                    context.Category.Add(category);
                    await context.SaveChangesAsync();
                }

                categoryIds[categoryData.Name] = category.CategoryId;
            }

            var books = new (string Isbn, string Title, string Author, string Category, double Price, int Copies, string Description, string Image)[]
            {
                ("9780141439518", "Pride and Prejudice", "Jane Austen", "Fiction", 420, 4, "A witty classic about first impressions, family and finding common ground.", "/images/demo-books/fiction.jpg"),
                ("9780141321062", "The Secret Garden", "Frances Hodgson Burnett", "Fiction", 0, 3, "A young visitor discovers a hidden garden and helps bring new life to an old estate.", "/images/demo-books/garden.jpg"),
                ("9780061120084", "To Kill a Mockingbird", "Harper Lee", "Fiction", 560, 3, "A coming-of-age story exploring justice, empathy and community.", "/images/demo-books/classic.jpg"),
                ("9780451524935", "1984", "George Orwell", "Science Fiction", 390, 4, "A cautionary novel about surveillance, language and individual freedom.", "/images/demo-books/future.jpg"),
                ("9780441172719", "Dune", "Frank Herbert", "Science Fiction", 650, 4, "A young heir navigates power, survival and the future of a desert world.", "/images/demo-books/dune.jpg"),
                ("9780735211292", "Atomic Habits", "James Clear", "Personal Growth", 780, 3, "A practical guide to building small routines that support lasting change.", "/images/demo-books/habits.jpg"),
                ("9781501124020", "Ikigai", "Hector Garcia and Francesc Miralles", "Personal Growth", 520, 3, "An introduction to ideas about purpose, daily habits and a balanced life.", "/images/demo-books/ikigai.jpg"),
                ("9780062316097", "Sapiens", "Yuval Noah Harari", "History and Ideas", 720, 2, "A broad account of human history and the ideas that shaped societies.", "/images/demo-books/history.jpg")
            };

            var seededBooks = new Dictionary<string, Product>(StringComparer.Ordinal);
            foreach (var bookData in books)
            {
                var product = await context.Product
                    .FirstOrDefaultAsync(item => item.ProductISBN == bookData.Isbn);
                if (product == null)
                {
                    product = new Product
                    {
                        ProductISBN = bookData.Isbn,
                        ProductName = bookData.Title,
                        ProductAuthor = bookData.Author,
                        CategoryId = categoryIds[bookData.Category],
                        ProductPrice = bookData.Price,
                        ProductQuantity = bookData.Copies,
                        Description = bookData.Description
                    };
                    context.Product.Add(product);
                    await context.SaveChangesAsync();
                }

                if (string.IsNullOrWhiteSpace(product.ProductImage))
                {
                    product.ProductImage = bookData.Image;
                    await context.SaveChangesAsync();
                }

                seededBooks[bookData.Isbn] = product;
            }

            var demoReader = await userManager.FindByEmailAsync(DemoReaderEmail);
            if (demoReader == null)
            {
                demoReader = new ApplicationUser
                {
                    UserName = DemoReaderEmail,
                    Email = DemoReaderEmail,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(demoReader, DemoReaderPassword);
                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Demo reader could not be created: " +
                        string.Join(", ", createResult.Errors.Select(error => error.Description)));
                }
            }

            if (!await userManager.IsInRoleAsync(demoReader, "Customer"))
            {
                var roleResult = await userManager.AddToRoleAsync(demoReader, "Customer");
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Demo reader could not be assigned the Customer role: " +
                        string.Join(", ", roleResult.Errors.Select(error => error.Description)));
                }
            }

            var hasDemoHistory = await context.BookLoan.AnyAsync(loan => loan.UserId == demoReader.Id);
            if (hasDemoHistory)
            {
                return;
            }

            var today = DateTime.Today;
            var demoLoans = new[]
            {
                new BookLoan
                {
                    ProductId = seededBooks["9780141439518"].ProductId,
                    UserId = demoReader.Id,
                    BorrowDate = today.AddDays(-90),
                    DueDate = today.AddDays(-60),
                    ReturnDate = today.AddDays(-62),
                    Status = LoanStatus.Returned
                },
                new BookLoan
                {
                    ProductId = seededBooks["9780141321062"].ProductId,
                    UserId = demoReader.Id,
                    BorrowDate = today.AddDays(-45),
                    DueDate = today.AddDays(-15),
                    ReturnDate = today.AddDays(-17),
                    Status = LoanStatus.Returned
                },
                new BookLoan
                {
                    ProductId = seededBooks["9780451524935"].ProductId,
                    UserId = demoReader.Id,
                    BorrowDate = today,
                    DueDate = today.AddDays(14),
                    Status = LoanStatus.Pending
                },
                new BookLoan
                {
                    ProductId = seededBooks["9780441172719"].ProductId,
                    UserId = demoReader.Id,
                    BorrowDate = today.AddDays(-5),
                    DueDate = today.AddDays(9),
                    Status = LoanStatus.Approved
                },
                new BookLoan
                {
                    ProductId = seededBooks["9780735211292"].ProductId,
                    UserId = demoReader.Id,
                    BorrowDate = today.AddDays(-10),
                    DueDate = today.AddDays(4),
                    Status = LoanStatus.ReturnPending
                }
            };

            seededBooks["9780441172719"].ProductQuantity--;
            seededBooks["9780735211292"].ProductQuantity--;
            context.BookLoan.AddRange(demoLoans);
            await context.SaveChangesAsync();
        }
    }
}

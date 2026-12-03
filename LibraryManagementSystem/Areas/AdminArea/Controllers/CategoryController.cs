using AdminXLoginRegistration.Data;
using LibraryManagementSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagementSystem.Areas.AdminArea.Controllers
{
    [Area("AdminArea")]
    [Authorize(Roles = "Admin")]
    public class CategoryController : Controller
    {
        private readonly ApplicationDbContext _db;
        public CategoryController(ApplicationDbContext db)
        {
            _db = db;
        }
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
        public IActionResult GetCategory()
        {
            var category = _db.Category.ToList();
            return new JsonResult(category);
        }
        [HttpGet]
        public IActionResult UpsertCategory(int? id)
        {
            var model = new Category();
            if (id == null || id == 0)
            {
                return View(model);
            }
            else
            {
                Category? category = _db.Category.FirstOrDefault(u => u.CategoryId == id);
                if (category == null)
                    return NotFound();
                else return View(category);
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpsertCategory(Category category)
        {
            if (ModelState.IsValid)
            {
                var categoryId = category.CategoryId;
                if (categoryId != 0)
                {
                    _db.Category.Update(category);
                    _db.SaveChanges();
                    return RedirectToAction("Index");
                }
                else
                {
                    _db.Category.Add(category);
                    _db.SaveChanges();
                    return RedirectToAction("Index");
                }
            }
            return View("UpsertCategory", category);
        }
        [HttpGet]
        public IActionResult Delete(int id)
        {
            var obj = _db.Category.FirstOrDefault(u => u.CategoryId == id);
            if (obj == null)
            {
                return NotFound();
            }
            return View(obj);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteConfirmed(int id)
        {
            var category = _db.Category.FirstOrDefault(item => item.CategoryId == id);
            if (category == null)
            {
                return NotFound();
            }
            if (_db.Product.Any(product => product.CategoryId == id))
            {
                ModelState.AddModelError(string.Empty, "This category is assigned to books and cannot be deleted yet.");
                return View("Delete", category);
            }

            _db.Category.Remove(category);
            _db.SaveChanges();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("AdminArea/Category/DeleteIT/{id}")]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteIT(int id)
        {
            var obj = _db.Category.FirstOrDefault(u => u.CategoryId == id);
            if (obj == null)
            {
                return Json(new { success = false, message = "Category not found." });
            }
            if (_db.Product.Any(product => product.CategoryId == id))
            {
                return Json(new { success = false, message = "This category is assigned to books and cannot be deleted yet." });
            }
            _db.Category.Remove(obj);
            _db.SaveChanges();
            return Json(new { success = true, message = "Deleted successfully" });
        }

    }

}

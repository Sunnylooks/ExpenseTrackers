using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ExpenseTrackers.Data;
using ExpenseTrackers.Models;
using System.Security.Claims;

namespace ExpenseTrackers.Controllers
{
    [Authorize]
    public class TransactionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public TransactionController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // GET: /Transaction/Index
        public async Task<IActionResult> Index(int? month, int? year)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
            
            var query = _context.Transactions
                .Where(t => t.UserId == userId)
                .AsQueryable();

            // Filter by month/year if provided
            if (month.HasValue && year.HasValue)
            {
                query = query.Where(t => t.Date.Month == month.Value && t.Date.Year == year.Value);
            }

            var transactions = await query
                .OrderByDescending(t => t.Date)
                .ToListAsync();

            ViewBag.SelectedMonth = month ?? DateTime.Now.Month;
            ViewBag.SelectedYear = year ?? DateTime.Now.Year;

            return View(transactions);
        }

        // GET: /Transaction/Create
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Transaction/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string title, DateTime date, IFormFile? image)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            if (string.IsNullOrEmpty(title))
            {
                ViewBag.Error = "Title is required.";
                return View();
            }

            string? imagePath = null;

            // Handle image upload
            if (image != null && image.Length > 0)
            {
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(image.FileName);
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await image.CopyToAsync(fileStream);
                }

                imagePath = "/uploads/" + uniqueFileName;
            }

            var transaction = new Transactions
            {
                UserId = userId,
                Title = title,
                Date = date,
                ImagePath = imagePath,
                GrandTotal = 0
            };

            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();

            return RedirectToAction("Details", new { id = transaction.Id });
        }

        // GET: /Transaction/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            var transaction = await _context.Transactions
                .Include(t => t.TransactionDetails)
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (transaction == null)
            {
                return NotFound();
            }

            return View(transaction);
        }

        // POST: /Transaction/AddItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddItem(int transactionId, string itemName, decimal nominal, string category)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            var transaction = await _context.Transactions
                .FirstOrDefaultAsync(t => t.Id == transactionId && t.UserId == userId);

            if (transaction == null)
            {
                return NotFound();
            }

            var detail = new TransactionDetails
            {
                TransactionId = transactionId,
                ItemName = itemName,
                Nominal = nominal,
                Category = category
            };

            _context.TransactionDetails.Add(detail);
            
            // Update GrandTotal
            transaction.GrandTotal += nominal;
            
            await _context.SaveChangesAsync();

            return RedirectToAction("Details", new { id = transactionId });
        }

        // GET: /Transaction/EditItem
        [HttpGet]
        public async Task<IActionResult> EditItem(int itemId, int transactionId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            // Cek apakah transaksi milik user yang login
            var transaction = await _context.Transactions
                .FirstOrDefaultAsync(t => t.Id == transactionId && t.UserId == userId);

            if (transaction == null)
            {
                return NotFound();
            }

            // Ambil item yang akan diedit
            var item = await _context.TransactionDetails
                .FirstOrDefaultAsync(td => td.Id == itemId && td.TransactionId == transactionId);

            if (item == null)
            {
                return NotFound();
            }

            // Kirim TransactionId ke view untuk redirect nanti
            ViewBag.TransactionId = transactionId;
            return View(item);
        }

        // POST: /Transaction/EditItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditItem(int id, int transactionId, string itemName, decimal nominal, string category)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            // Cek transaksi milik user
            var transaction = await _context.Transactions
                .FirstOrDefaultAsync(t => t.Id == transactionId && t.UserId == userId);

            if (transaction == null)
            {
                return NotFound();
            }

            // Ambil item yang akan diupdate
            var item = await _context.TransactionDetails
                .FirstOrDefaultAsync(td => td.Id == id && td.TransactionId == transactionId);

            if (item == null)
            {
                return NotFound();
            }

            // Simpan nominal lama untuk update GrandTotal
            var oldNominal = item.Nominal;

            // Update item
            item.ItemName = itemName;
            item.Nominal = nominal;
            item.Category = category;

            // Update GrandTotal (kurangi nominal lama, tambah nominal baru)
            transaction.GrandTotal = transaction.GrandTotal - oldNominal + nominal;

            await _context.SaveChangesAsync();

            return RedirectToAction("Details", new { id = transactionId });
        }

        // POST: /Transaction/DeleteItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteItem(int itemId, int transactionId)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            var transaction = await _context.Transactions
                .FirstOrDefaultAsync(t => t.Id == transactionId && t.UserId == userId);

            if (transaction == null)
            {
                return NotFound();
            }

            var item = await _context.TransactionDetails.FindAsync(itemId);
            if (item != null && item.TransactionId == transactionId)
            {
                // Update GrandTotal
                transaction.GrandTotal -= item.Nominal;
                
                _context.TransactionDetails.Remove(item);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Details", new { id = transactionId });
        }

        // GET: /Transaction/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            var transaction = await _context.Transactions
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (transaction == null)
            {
                return NotFound();
            }

            return View(transaction);
        }

        // POST: /Transaction/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string title, DateTime date, IFormFile? image)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            var transaction = await _context.Transactions
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (transaction == null)
            {
                return NotFound();
            }

            transaction.Title = title;
            transaction.Date = date;

            // Handle new image upload
            if (image != null && image.Length > 0)
            {
                // Delete old image if exists
                if (!string.IsNullOrEmpty(transaction.ImagePath))
                {
                    var oldImagePath = Path.Combine(_environment.WebRootPath, transaction.ImagePath.TrimStart('/'));
                    if (System.IO.File.Exists(oldImagePath))
                    {
                        System.IO.File.Delete(oldImagePath);
                    }
                }

                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(image.FileName);
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await image.CopyToAsync(fileStream);
                }

                transaction.ImagePath = "/uploads/" + uniqueFileName;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Details", new { id = transaction.Id });
        }

        // POST: /Transaction/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

            var transaction = await _context.Transactions
                .Include(t => t.TransactionDetails)
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (transaction == null)
            {
                return NotFound();
            }

            // Delete image if exists
            if (!string.IsNullOrEmpty(transaction.ImagePath))
            {
                var imagePath = Path.Combine(_environment.WebRootPath, transaction.ImagePath.TrimStart('/'));
                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }

            _context.Transactions.Remove(transaction);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }
    }
}

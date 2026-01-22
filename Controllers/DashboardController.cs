using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ExpenseTrackers.Data;
using System.Security.Claims;

namespace ExpenseTrackers.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Dashboard/Index
        public async Task<IActionResult> Index()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out var userId))
            {
                return RedirectToAction("Login", "Auth");
            }

            // Total Pengeluaran Bulan Ini
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;
            
            var monthlyExpenses = await _context.Transactions
                .Where(t => t.UserId == userId && t.Date.Month == currentMonth && t.Date.Year == currentYear)
                .SumAsync(t => t.GrandTotal);

            // Total Semua Pengeluaran
            var totalExpenses = await _context.Transactions
                .Where(t => t.UserId == userId)
                .SumAsync(t => t.GrandTotal);

            // Jumlah Transaksi Bulan Ini
            var transactionCount = await _context.Transactions
                .Where(t => t.UserId == userId && t.Date.Month == currentMonth && t.Date.Year == currentYear)
                .CountAsync();

            // Data untuk Grafik - Pengeluaran per Kategori Bulan Ini
            var categoryExpenses = await _context.TransactionDetails
                .Include(td => td.Transaction)
                .Where(td => td.Transaction!.UserId == userId && 
                            td.Transaction.Date.Month == currentMonth && 
                            td.Transaction.Date.Year == currentYear)
                .GroupBy(td => td.Category)
                .Select(g => new { Category = g.Key, Total = g.Sum(td => td.Nominal) })
                .ToListAsync();

            // Recent Transactions (5 terbaru)
            var recentTransactions = await _context.Transactions
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.Date)
                .Take(5)
                .ToListAsync();

            ViewBag.MonthlyExpenses = monthlyExpenses;
            ViewBag.TotalExpenses = totalExpenses;
            ViewBag.TransactionCount = transactionCount;
            ViewBag.CategoryExpenses = categoryExpenses;
            ViewBag.RecentTransactions = recentTransactions;
            ViewBag.UserName = User.FindFirstValue(ClaimTypes.Name);

            return View();
        }
    }
}

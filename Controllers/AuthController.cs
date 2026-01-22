using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ExpenseTrackers.Data;
using ExpenseTrackers.Models;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace ExpenseTrackers.Controllers
{
    public class AuthController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AuthController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Auth/Login
        // Tampilkan halaman login
        [HttpGet]
        public IActionResult Login()
        {
            // Jika sudah login, redirect ke dashboard
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Dashboard");
            }
            return View();
        }

        // POST: /Auth/Login
        // Proses login user
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            // Validasi input tidak boleh kosong
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Email and Password are required.";
                return View();
            }

            // Cari user berdasarkan email di database
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            
            // Cek apakah user ditemukan dan password cocok
            if (user == null || !VerifyPassword(password, user.Password))
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            // Simpan info user ke Claims (seperti session)
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true, // Cookie tidak hilang saat tutup browser
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7) // Cookie expired 7 hari
            };

            // Simpan session login ke Cookie browser
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);

            return RedirectToAction("Index", "Dashboard");
        }

        // GET: /Auth/Register
        // Tampilkan halaman register
        [HttpGet]
        public IActionResult Register()
        {
            // Jika sudah login, redirect ke dashboard
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Dashboard");
            }
            return View();
        }

        // POST: /Auth/Register
        // Proses registrasi user baru
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string fullName, string email, string password, string confirmPassword)
        {
            // Validasi semua field harus diisi
            if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "All fields are required.";
                return View();
            }

            // Cek password harus sama
            if (password != confirmPassword)
            {
                ViewBag.Error = "Passwords do not match.";
                return View();
            }

            // Validasi panjang password minimal 6 karakter
            if (password.Length < 6)
            {
                ViewBag.Error = "Password must be at least 6 characters long.";
                return View();
            }

            // Cek apakah email sudah terdaftar
            var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (existingUser != null)
            {
                ViewBag.Error = "Email already registered.";
                return View();
            }

            // Buat user baru dengan password terenkripsi
            var newUser = new Users
            {
                FullName = fullName,
                Email = email,
                Password = HashPassword(password) // Hash password sebelum disimpan
            };

            // Simpan user baru ke database
            _context.Users.Add(newUser);
            await _context.SaveChangesAsync();

            ViewBag.Success = "Registration successful! Please login.";
            return View("Login");
        }

        // GET: /Auth/Logout
        // Proses logout (hapus session)
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        // GET: /Auth/AccessDenied
        // Halaman jika user tidak punya akses
        public IActionResult AccessDenied()
        {
            return View();
        }

        // Helper: Enkripsi password menggunakan SHA256
        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(password);
                var hash = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }

        // Helper: Verifikasi password dengan membandingkan hash
        private bool VerifyPassword(string password, string hashedPassword)
        {
            var hashOfInput = HashPassword(password);
            return hashOfInput == hashedPassword;
        }
    }
}

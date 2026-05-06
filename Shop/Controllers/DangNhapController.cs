using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shop.Models;
using System.Security.Claims;
using System.Globalization;
using System.Text;

namespace Shop.Controllers
{
    [AllowAnonymous]
    public class DangNhapController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DangNhapController(ApplicationDbContext context)
        {
            _context = context;
        }

        // ================= LOGIN =================
        [HttpGet]
        public IActionResult Index(string? returnUrl = null, bool requireLogin = false)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (requireLogin)
            {
                ViewBag.Error = "Vui lòng đăng nhập để xem giỏ hàng.";
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(string email, string password, bool rememberMe, string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Vui lòng nhập mật khẩu.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "Vui lòng nhập email.";
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            var user = _context.Nguoidungs
                .FirstOrDefault(u => u.Email == email && u.MatKhau == password);

            if (user == null)
            {
                ViewBag.Error = "Email hoặc mật khẩu không chính xác.";
                return View();
            }

            var isAdmin = LaVaiTroAdmin(user.VaiTro);
            var normalizedRole = isAdmin ? "Admin" : (user.VaiTro ?? "");

            // ===== SESSION =====
            HttpContext.Session.SetString("UserId", user.MaNguoiDung);
            HttpContext.Session.SetString("UserName", user.HoTen ?? "");
            HttpContext.Session.SetString("VaiTro", normalizedRole);

            // ===== COOKIE AUTH =====
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.MaNguoiDung),
                new Claim(ClaimTypes.Name, user.HoTen ?? ""),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim(ClaimTypes.Role, normalizedRole)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = rememberMe,
                ExpiresUtc = rememberMe
                    ? DateTimeOffset.UtcNow.AddDays(7)
                    : DateTimeOffset.UtcNow.AddHours(8)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity),
                authProperties
            );

            // ===== REDIRECT =====
            if (isAdmin)
            {
                return RedirectToAction("Index", "BangDieuKhien", new { area = "Admin" });
            }

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        private static bool LaVaiTroAdmin(string? vaiTro)
        {
            if (string.IsNullOrWhiteSpace(vaiTro))
            {
                return false;
            }

            var normalized = BoDauTiengViet(vaiTro)
                .Trim()
                .ToLowerInvariant()
                .Replace(" ", string.Empty)
                .Replace("_", string.Empty);

            return normalized.Contains("admin") ||
                   normalized.Contains("quantri") ||
                   normalized.Contains("administrator");
        }

        private static string BoDauTiengViet(string text)
        {
            var normalized = text.Normalize(NormalizationForm.FormD);
            var stringBuilder = new StringBuilder();

            foreach (var ch in normalized)
            {
                var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (unicodeCategory != UnicodeCategory.NonSpacingMark)
                {
                    stringBuilder.Append(ch);
                }
            }

            return stringBuilder.ToString().Normalize(NormalizationForm.FormC);
        }

        // ================= LOGOUT (CHUẨN) =================
        [HttpGet]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DangXuat()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear();

            return RedirectToAction("Index", "DangNhap");
        }
    }
}
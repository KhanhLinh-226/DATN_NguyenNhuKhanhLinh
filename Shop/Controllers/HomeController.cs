using Microsoft.AspNetCore.Mvc;
using Shop.Models;
using System.Diagnostics;
using System.Linq;
using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Shop.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public IActionResult Index()
        {
            const int numberOfProducts = 4;

            try
            {
                var randomProducts = _context.Sanphams
                    .Include(sp => sp.Anhsanphams)
                    .Include(sp => sp.Bienthesanphams)
                    .OrderBy(sp => Guid.NewGuid())
                    .Take(numberOfProducts)
                    .ToList();

                ViewData["FeaturedProducts"] = randomProducts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi lấy sản phẩm ngẫu nhiên từ cơ sở dữ liệu.");
                ViewData["FeaturedProducts"] = new List<Sanpham>();
            }

            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
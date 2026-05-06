using Microsoft.AspNetCore.Mvc;
using Shop.Services; // Đảm bảo namespace này khớp với file VNPayService của bạn

namespace Shop.Controllers
{
    public class PaymentController : Controller
    {
        private readonly VNPayService _vnPayService;

        public PaymentController(VNPayService vnPayService)
        {
            _vnPayService = vnPayService;
        }

        // Hàm này sẽ nhận dữ liệu từ nút "Thanh Toán" ở trang Giỏ hàng
        [HttpPost]
        public IActionResult CreatePayment(decimal totalAmount)
        {
            // 1. Tạo mã đơn hàng (TxnRef). Trong thực tế bạn nên lấy ID đơn hàng từ Database
            string maDonHang = DateTime.Now.Ticks.ToString();

            // 2. Nội dung thanh toán
            string moTa = "Thanh toan don hang tai WatchStore";

            // 3. Gọi Service để lấy URL thanh toán của VNPay
            var url = _vnPayService.TaoUrlThanhToan(maDonHang, totalAmount, moTa);

            // 4. Chuyển hướng người dùng sang cổng VNPay
            return Redirect(url);
        }

        // Hàm này tiếp nhận kết quả trả về từ VNPay (ReturnUrl)
        [HttpGet]
        public IActionResult VNPayReturn()
        {
            var query = Request.Query;
            bool checkSignature = _vnPayService.XacThucKetQua(query);

            if (checkSignature)
            {
                string responseCode = query["vnp_ResponseCode"];
                if (responseCode == "00")
                {
                    // Thanh toán thành công
                    TempData["Message"] = "Thanh toán thành công!";
                    return RedirectToAction("Index", "Home"); // Hoặc trang thông báo thành công
                }
                else
                {
                    // Thanh toán thất bại (người dùng hủy hoặc lỗi thẻ)
                    TempData["Message"] = "Lỗi thanh toán: " + responseCode;
                    return RedirectToAction("Index", "GioHang");
                }
            }

            TempData["Message"] = "Chữ ký không hợp lệ!";
            return RedirectToAction("Index", "Home");
        }
    }
}
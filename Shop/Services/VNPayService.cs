using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Shop.Services
{
    public class VNPayService
    {
        private readonly IConfiguration _config;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public VNPayService(IConfiguration config, IHttpContextAccessor httpContextAccessor)
        {
            _config = config;
            _httpContextAccessor = httpContextAccessor;
        }

        public string TaoUrlThanhToan(string maDonHang, decimal tongTien, string moTa)
        {
            var vnpUrl = (_config["VNPay:BaseUrl"] ?? string.Empty).Trim();
            var tmnCode = (_config["VNPay:TmnCode"] ?? string.Empty).Trim();
            var hashSecret = (_config["VNPay:HashSecret"] ?? string.Empty).Trim();
            var returnUrl = (_config["VNPay:ReturnUrl"] ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(vnpUrl) ||
                string.IsNullOrEmpty(tmnCode) ||
                string.IsNullOrEmpty(hashSecret) ||
                string.IsNullOrEmpty(returnUrl))
            {
                throw new InvalidOperationException("Thiếu cấu hình VNPay trong appsettings.");
            }

            var remoteIp = _httpContextAccessor.HttpContext?.Connection?.RemoteIpAddress;
            var ipAddr = remoteIp?.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6
                ? "127.0.0.1"
                : (remoteIp?.ToString() ?? "127.0.0.1");

            var vnTime = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "SE Asia Standard Time");
            var vnpParams = new SortedDictionary<string, string>
            {
                ["vnp_Version"] = "2.1.0",
                ["vnp_Command"] = "pay",
                ["vnp_TmnCode"] = tmnCode,
                ["vnp_Amount"] = ((long)(tongTien * 100)).ToString(),
                ["vnp_CurrCode"] = "VND",
                ["vnp_TxnRef"] = maDonHang,
                ["vnp_OrderInfo"] = moTa,
                ["vnp_OrderType"] = "other",
                ["vnp_Locale"] = "vn",
                ["vnp_ReturnUrl"] = returnUrl,
                ["vnp_IpAddr"] = ipAddr,
                ["vnp_CreateDate"] = vnTime.ToString("yyyyMMddHHmmss"),
            };
            var rawData = BuildQueryData(vnpParams);
            var vnpSecureHash = TaoHmacSha512(hashSecret, rawData);
            var paymentUrl = $"{vnpUrl}?{rawData}&vnp_SecureHash={vnpSecureHash}";
            return paymentUrl;
        }

        public bool XacThucKetQua(IQueryCollection query)
        {
            var hashSecret = (_config["VNPay:HashSecret"] ?? string.Empty).Trim();
            var vnpSecureHash = query["vnp_SecureHash"].ToString();
            if (string.IsNullOrEmpty(hashSecret) || string.IsNullOrEmpty(vnpSecureHash))
            {
                return false;
            }

            var vnpParams = new SortedDictionary<string, string>();
            foreach (var (key, value) in query)
            {
                if (!string.IsNullOrEmpty(key) &&
                    key.StartsWith("vnp_") &&
                    key != "vnp_SecureHash" &&
                    key != "vnp_SecureHashType")
                {
                    vnpParams[key] = value.ToString();
                }
            }

            var rawData = BuildQueryData(vnpParams);
            var checkHash = TaoHmacSha512(hashSecret, rawData);

            return checkHash.Equals(vnpSecureHash, StringComparison.OrdinalIgnoreCase);
        }

        private static string TaoHmacSha512(string key, string data)
        {
            var keyBytes = Encoding.UTF8.GetBytes(key);
            var dataBytes = Encoding.UTF8.GetBytes(data);
            using var hmac = new HMACSHA512(keyBytes);
            var hash = hmac.ComputeHash(dataBytes);
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }

        private static string BuildQueryData(SortedDictionary<string, string> vnpParams)
        {
            StringBuilder data = new StringBuilder();
            foreach (KeyValuePair<string, string> kv in vnpParams)
            {
                if (!string.IsNullOrEmpty(kv.Value))
                {
                    data.Append($"{WebUtility.UrlEncode(kv.Key)}={WebUtility.UrlEncode(kv.Value)}&");
                }
            }

            return data.ToString().TrimEnd('&');
        }
    }
}
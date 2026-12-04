# ShopGiay — Website cửa hàng bán giày

Giai đoạn 02: chuyển đổi từ bài mẫu đồng hồ AUREL sang website bán giày. Frontend HTML/CSS/JavaScript thuần, dữ liệu minh họa lưu trong trình duyệt tạm thời. Backend C# ASP.NET Core Web API và MySQL/MariaDB qua XAMPP là kiến trúc đã chọn cho giai đoạn tiếp theo, **chưa triển khai trong commit này**.

## Khởi chạy
- Windows: chạy `run.bat` tại thư mục hiện tại hoặc thư mục gốc.
- Hoặc `npm start` tại thư mục này (Node.js). Truy cập http://127.0.0.1:5517/home.html (khách), http://127.0.0.1:5517/index.html (quản trị).
- macOS: chạy `bash run.command` tại thư mục này.

## Phạm vi
- Cửa hàng: trang chủ, tìm kiếm, danh mục Sneaker / Giày công sở / Giày thể thao, chi tiết, giỏ hàng, đặt hàng mô phỏng, tài khoản và yêu thích.
- Quản trị: dashboard, sản phẩm, danh mục, kho, nhà cung cấp, phiếu nhập, đơn, khách hàng, thanh toán, giao hàng, bảo hành, đổi trả, tài khoản và báo cáo.
- Dữ liệu thử nghiệm có 7 sản phẩm gốc và 18 sản phẩm mở rộng, tên và giá minh họa. Namespace lưu trữ mới tách dữ liệu AUREL cũ.
- Bốn hình SVG giày minh họa tự tạo; không phải ảnh chụp hàng hóa hoặc ảnh chính hãng.
- Chưa có quản lý biến thể theo size/màu, API thực tế, CSDL hoặc JWT. Không dùng dữ liệu thật; xác thực frontend chỉ là mô phỏng.

## Kiểm thử
Các test kế thừa từ AUREL chỉ là nền tảng cần rà soát; báo cáo và minh chứng cũ đã được dọn khỏi repository. Chưa xác nhận kết quả kiểm thử trên ShopGiay. Có thể chạy `npm run check`, `npm test`, `npm ci` rồi `npm run test:e2e` tại thư mục ShopGiay. Katalon, JMeter API và JMeter hiệu năng nghiệp vụ sẽ xây dựng lại sau khi tích hợp C# và MySQL. JMeter hiện chỉ đo tài nguyên HTTP tĩnh.

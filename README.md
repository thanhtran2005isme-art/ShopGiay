# ShopGiay — Website cửa hàng bán giày
Frontend HTML/CSS/JavaScript, Backend C# ASP.NET Core .NET 10, MySQL/MariaDB XAMPP. JWT theo phiên trình duyệt; dữ liệu nghiệp vụ trong shoeshop_db.
## Chạy trên Windows
1. Start MySQL trong XAMPP (3306). Cần .NET SDK 10, Node.js và quyền local root của MySQL để khởi tạo/migrate.
2. Chạy `run.bat` ở thư mục gốc: init/migrate database khi cần khởi động BE, build C#, chạy FE + BE và kiểm tra health. Nếu cả hai đang chạy đúng dịch vụ, không khởi động trùng. Ctrl+C dừng các tiến trình do launcher tạo.
3. Khách: http://127.0.0.1:5517/home.html; Admin: http://127.0.0.1:5517/index.html; API: http://127.0.0.1:5000/openapi/v1.json.
4. Chạy riêng: `run-backend.bat` (sau init-database.ps1), `ShopGiay/run.bat` (Frontend).
Tài khoản local demo admin / Admin@123, staff / Staff@123. Không dùng production. Không commit appsettings.Local.json.
## Kiểm thử
Katalon UI, JMeter API và hiệu năng độc lập, chưa nghiệm thu chính thức. Sau khi chạy FE/BE: tại ShopGiay chạy `npm run test:integration`. Node unit tests mô phỏng legacy, không phải bằng chứng API. Xem Backend/README.md.

## Môi trường kiểm thử độc lập (09D)
- `run.bat`: dữ liệu cửa hàng `shoeshop_db`.
- `run-test.bat`: dữ liệu riêng `shoeshop_test`, user MySQL và khóa JWT riêng. Dừng launcher cũ trước khi chuyển môi trường; vẫn dùng port 5000/5517. API health trả environment=local hoặc test. Không tái sử dụng Backend đang chạy khác môi trường. Đăng nhập lại sau chuyển.
- Dữ liệu mẫu được tạo idempotent; không reset hay xóa dữ liệu cũ. Chỉ chạy test ghi dữ liệu trên môi trường test. Các bộ QA tạo bản ghi riêng, có thể vẫn giữ lịch sử trong shoeshop_test.

09G: album ảnh và khuyến mãi trong trang sản phẩm Admin; sổ địa chỉ tại tài khoản khách, mã giảm giá và COD/chuyển khoản tại checkout. Migration 09g-retail.sql tự chạy khi khởi động lại run.bat/run-test.bat. Dừng phiên cũ trước khi khởi động lại. Kiểm thử riêng: scripts/smoke-retail-09g.cjs (yêu cầu health environment=test), ShopGiay/tests/e2e/retail-09g.spec.js.

09G.7–10: theo dõi vận chuyển tại chi tiết đơn; đánh giá đã mua tại trang sản phẩm và quản trị Sản phẩm; thông báo tại tài khoản/biểu tượng chuông; trao đổi hỗ trợ tại Liên hệ khách. Migration 09g-aftersales.sql chạy khi khởi động lại. Xem Backend/AFTERSALES-09G.md.

09G.11–12: Admin → Tổng quan → Cấu hình cửa hàng; chỉnh banner, thông báo, thông tin hỗ trợ. Admin → Báo cáo → lọc ngày, chi phí vận hành, xuất CSV tổng hợp. Giá vốn là giá nhập tham chiếu tại xác nhận, dữ liệu thiếu không tự suy diễn. Chi tiết: Backend/MANAGEMENT-09G.md. Khởi động lại để áp dụng migration 09g-management.sql.

# ShopGiay — Website cửa hàng bán giày
Frontend HTML/CSS/JS thuần. Backend ASP.NET Core Web API .NET 10 + MySQL/MariaDB XAMPP đang triển khai theo giai đoạn; giai đoạn 04 xem [Backend/README.md](Backend/README.md). Frontend đã gọi API C# và lưu nghiệp vụ trong MariaDB; phiên JWT lưu theo tab.
## Khởi chạy
- Frontend: run.bat, khách http://127.0.0.1:5517/home.html, quản trị http://127.0.0.1:5517/index.html.
- Backend: Start MySQL XAMPP, chạy powershell -ExecutionPolicy Bypass -File scripts/init-database.ps1, sau đó run-backend.bat. API http://127.0.0.1:5000.
- Tài khoản local demo admin / Admin@123, staff / Staff@123. Không dùng cho production.
## Kiểm thử
Katalon UI, JMeter API và hiệu năng độc lập; Node/Playwright phục vụ hồi quy. Không có trang QA tích hợp.

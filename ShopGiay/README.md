# ShopGiay — Website cửa hàng bán giày

Frontend HTML/CSS/JavaScript thuần. Phiên bản hiện tại mô phỏng nghiệp vụ bằng localStorage; Backend C# ASP.NET Core Web API và MySQL/MariaDB qua XAMPP chưa triển khai.

## Khởi chạy
Windows: chạy `run.bat` ở thư mục này hoặc thư mục gốc. macOS: `bash run.command`. Hoặc `npm start` (Node.js).

- Khách hàng: http://127.0.0.1:5517/home.html
- Quản trị: http://127.0.0.1:5517/index.html
- Tài khoản local mẫu: admin / Admin@123, staff / Staff@123. Không dùng dữ liệu thật.

## Kiểm thử độc lập
Katalon Studio cho UI; Apache JMeter cho chức năng API và hiệu năng sau khi có backend. Không có trang QA hoặc công cụ chạy test tích hợp vào website. Các plan và ma trận cũ của bài mẫu đã loại khỏi nhánh hiện tại. Bộ Node/Playwright trong tests chỉ phục vụ hồi quy phát triển, không thay thế kết quả Katalon/JMeter. Xem docs/TEST-PLAN.md.

## Giai đoạn 04
Frontend cần Backend C# chạy port 5000 và database MariaDB. Không sử dụng localStorage làm nguồn nghiệp vụ. Chạy init-database.ps1 từ repo gốc trước lần đầu hoặc sau migration.

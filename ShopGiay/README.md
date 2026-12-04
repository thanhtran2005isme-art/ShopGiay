# ShopGiay Frontend
HTML/CSS/JavaScript thuần; dùng API C# (port 5000), MariaDB (3306), dữ liệu trong RAM và JWT sessionStorage. Không tự chuyển dữ liệu localStorage cũ. Chạy `../run.bat` để mở FE/BE (Start MySQL XAMPP trước); `run.bat` tại thư mục này chỉ chạy FE.
Khách http://127.0.0.1:5517/home.html, quản trị http://127.0.0.1:5517/index.html. Không có trang QA tích hợp.
`npm run test:integration` chạy Playwright trên API và database thật đang hoạt động. `npm test` là unit test mô phỏng kế thừa, các E2E cũ cần chuyển đổi sang API.

09: chạy run-test.bat ở root trước npm run test:integration (hoặc npm run test:e2e). Test runner kiểm tra health environment=test. E2E legacy localStorage còn lưu trong repository để tham khảo, không thuộc bộ nghiệm thu tích hợp.

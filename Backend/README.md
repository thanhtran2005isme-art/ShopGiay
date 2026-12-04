# Backend ShopGiay — nền tảng 03A
.NET 10 ASP.NET Core Minimal Web API + MySqlConnector (SQL tham số hóa), MariaDB 10.4 XAMPP. Mật khẩu băm bằng ASP.NET Identity PasswordHasher, JWT ký HS256, role admin/staff/customer và token version thu hồi khi logout/khóa. Không đưa appsettings.Local.json vào Git.

## Chạy
1. Start MySQL trong XAMPP (3306), local root phải có quyền tạo schema/user.
2. Từ repo: `powershell -ExecutionPolicy Bypass -File scripts/init-database.ps1`.
3. `run-backend.bat` (5000). OpenAPI: http://127.0.0.1:5000/openapi/v1.json; health: /api/health.
4. Frontend chạy 5517, đã gọi API từ giai đoạn 04. Không tự nhập dữ liệu localStorage vào DB.

## Phạm vi
| API | Quyền | Nghiệp vụ |
|---|---|---|
| GET /api/health, /api/products, /api/products/{id}, /api/brands, /api/categories | Public | DB health, catalog, phân trang |
| POST /api/auth/login, /register | Public | JWT, đăng ký khách |
| GET /api/auth/me; POST /api/auth/logout | Authenticated | phiên, thu hồi toàn bộ JWT tài khoản |
| GET /api/admin/products; POST/PUT/DELETE /api/admin/products | Staff read, admin write | quản trị; DELETE ngừng bán, PUT giữ tồn |
| POST/PUT/DELETE /api/admin/brands, /categories | Admin | danh mục, thương hiệu |
| GET/POST/PUT /api/admin/customers | Staff | hồ sơ |
| GET/POST /api/admin/orders, GET /{id}, PATCH /{id}/status | Staff | nháp, xác nhận, hủy |
| GET /api/admin/inventory, /inventory/movements; POST /inventory/import | Staff read, admin import | tồn, nhập, nhật ký |
| GET /api/admin/dashboard, /reports/sales | Staff | doanh thu xác nhận |
| GET/POST /api/admin/users; PATCH /users/{id}/active | Admin | nhân viên |
| GET /api/customer/profile, GET/POST /api/orders, GET /api/orders/{id} | Customer | hồ sơ và đơn của mình |

JSON camelCase, ID kiểu số, tiền VND nguyên. HTTP 200/201/204, 400 dữ liệu sai, 401 chưa xác thực, 403 sai quyền, 404 không tồn tại/không thuộc khách, 409 xung đột, 429 giới hạn login/register. Lỗi nghiệp vụ ProblemDetails. Tạo đơn nháp chưa trừ kho; xác nhận/hủy dùng transaction InnoDB và khóa sản phẩm theo thứ tự ID; giá lấy từ DB. Khách phải đăng nhập để đặt hàng ở giai đoạn này. Đơn hàng chưa hỗ trợ chỉnh nháp; các phân hệ mở rộng và idempotency xem 03B/04 dưới đây. Chưa có Swagger UI, OpenAPI JSON có sẵn.

Tài khoản admin/staff demo chỉ dành cho local; không public Backend. CSDL mới độc lập, không xóa CSDL khác.

## 03B — Nghiệp vụ mở rộng
- Migration Database/03b-operations.sql, chạy lại init-database.ps1 (không xóa dữ liệu).
- GET/POST /api/admin/{suppliers|receipts|payments|deliveries|warranties|returns}; GET /{id}; PATCH /{id}/status. Staff đọc, admin ghi. PUT /api/admin/suppliers/{id}. Các trạng thái kế thừa operations.js; chỉ đơn đã xác nhận có hồ sơ thanh toán/giao/bảo hành/đổi trả. Hủy đơn bị chặn nếu có hồ sơ đang liên quan. Đổi trả chỉ theo dõi, không tự hoàn tiền/hoàn kho; thanh toán ghi nhận thủ công.
- GET /api/products/{id}/variants; GET/POST /api/admin/products/{id}/variants; PATCH /{variantId}/active. SKU duy nhất, size/màu duy nhất trong sản phẩm; stock khi tạo phân bổ từ tồn tổng chưa phân bổ, không cộng thêm. Nhập kho có variantId; đơn hỗ trợ nhiều SKU cùng sản phẩm và lưu snapshot. Giá chung theo sản phẩm. Các hồ sơ bảo hành/đổi trả hiện theo sản phẩm, chưa chi tiết SKU. Sản phẩm có SKU phải chọn SKU khi đặt mới; đơn cũ không SKU vẫn sử dụng tồn chưa phân bổ.
- GET/PUT /api/customer/cart, DELETE /cart/{id} hoặc /cart; GET /wishlist, PUT/DELETE /wishlist/{productId}. Customer riêng theo JWT, không giữ tồn; đặt đơn gửi items, từ 04 hỗ trợ clearCart. PUT /profile sửa họ tên/điện thoại/địa chỉ, email đăng nhập giữ nguyên. POST /api/auth/change-password thu hồi phiên. PUT /api/admin/users/{id} sửa nhân viên và thu hồi phiên.
- Chưa có chỉnh đơn nháp, guest checkout, cổng thanh toán thật, tự động hoàn hàng/tiền hoặc Swagger UI. Các giới hạn 03A được cập nhật theo danh sách này.

- PATCH /api/admin/products/{id}/variants/{variantId}/allocate: chuyển tồn chưa phân bổ vào SKU hoặc ngược lại (quantity có dấu). Không đổi tổng tồn. Kiểm thử: node scripts/smoke-operations.cjs, dữ liệu QA tạo riêng theo timestamp, giữ lịch sử và ngừng bán sản phẩm thử sau chạy.

## 04 — Kết nối HTML với API
Frontend dùng api-client.js và admin-api.js, dữ liệu hiển thị trong RAM; JWT trong sessionStorage tách admin/customer. Cần chạy FE 5517 và BE 5000. Tài khoản khách phải đăng nhập trước giỏ hàng/yêu thích/đặt hàng/liên hệ; không hỗ trợ guest checkout. Đơn POST hỗ trợ idempotencyKey (mã theo người tạo, payload khác trả 409) và clearCart để xóa dòng giỏ khớp trong cùng transaction. Migration 04-integration.sql thêm contact_messages. GET/POST /api/customer/contacts theo JWT, GET /api/admin/contacts Staff. Các thao tác nhập đè JSON, xóa user, sửa đơn nháp, tải ảnh file tạm thời không hiển thị; URL HTTPS được hỗ trợ. Không tự chuyển dữ liệu localStorage cũ. Node unit tests cũ mô phỏng độc lập; E2E cần cập nhật sang API.

- Chạy chung trên Windows: run.bat tại gốc, start MySQL trước. Bộ kiểm thử trình duyệt thật: npm run test:integration tại ShopGiay khi FE/BE đã chạy.

## 09A — Rà soát nghiệp vụ và hợp đồng API
- PUT /api/admin/orders/{id}: Staff, chỉ đơn nguồn admin còn draft; giá lấy hiện hành, thay dòng và snapshot SKU trong transaction, không giữ/trừ kho; 200 thành công, 409 khi nguồn storefront/đã xử lý. Đơn khách tự đặt không cho nhân viên sửa nội dung.
- POST /api/orders/{id}/cancel: Customer, chỉ đơn của mình còn draft; 200, 404 nếu không thuộc tài khoản, 409 nếu không còn draft. Không hoàn kho vì chưa trừ.
- DELETE /api/admin/users/{id}: Admin, chỉ staff chưa được tham chiếu bởi FK, 204/404/409; ưu tiên khóa để giữ lịch sử.
- GET /api/admin/contacts đã có trang tiếp nhận lienhekhach.html (chỉ đọc, chưa gửi phản hồi email).
- Phiếu nhập kiểm tra lại trạng thái NCC khi xác nhận. Bảo hành chỉ vào xử lý khi chưa hết hạn, chỉ chuyển expired khi đã hết hạn. Hàng có SKU không cho đặt dòng thiếu SKU, kể cả mọi SKU đều bị tắt. API danh mục/giỏ hàng bổ sung hasVariants; FE hiển thị lý do dòng giỏ cũ cần chọn lại SKU.
- Sửa khách có tài khoản liên kết đồng bộ tên users/customers; không đổi email định danh. Không thay đổi dữ liệu cũ hay tự nhập lại hàng đổi trả. Thanh toán thủ công, nhập kho khi xác nhận, đổi trả theo dõi hồ sơ. Các giới hạn này vẫn là chủ đích của đồ án local.

## 09B–09D
- Migration 09-business.sql: variant_id bảo hành/đổi trả, restocked và refund_amount, product_images; thêm 2 NCC và một sản phẩm mẫu có 4 SKU (chỉ chèn mới). Không sửa lịch sử. Hồ sơ cũ thiếu SKU được tính bảo thủ vào giới hạn; không tự hoàn kho hồ sơ cũ nếu SKU chưa xác định.
- PATCH /api/admin/returns/{id}/status nhận {status:"completed",restock:true|false,refundAmount:0}. Chỉ admin, chỉ approved. Hoàn kho SKU một lần trong transaction nếu hàng còn bán được. Tiền hoàn là ghi nhận thủ công, không chuyển tiền; giới hạn theo giá trị hàng và tiền đã thu trừ khoản đã hoàn. Không cho hoàn toàn bộ payment nếu đã ghi nhận hoàn qua đổi trả. Không nhập kho hàng lỗi. Trường mới tùy chọn để tương thích các test cũ (mặc định không nhập kho, 0 tiền).
- POST/PUT products nhận imageData data URI PNG/JPEG/WebP tối đa 300 KB; lưu bytes trong cùng transaction; image URL /api/images/{id}, GET public; kiểm tra chữ ký định dạng, không nhận SVG upload. Ảnh cũ được giữ, không tự dọn blob. Swagger UI: http://127.0.0.1:5000/swagger/index.html, đăng nhập API rồi Authorize bằng JWT. Không lưu token Swagger vĩnh viễn.
- Không xóa QA hoặc reset DB; mẫu mới idempotent. Các bài kiểm tra cũ localStorage không dùng làm nghiệm thu API.

- Môi trường kiểm thử riêng: run-test.bat, schema shoeshop_test, user MySQL giới hạn riêng, JWT riêng. Health trả environment. Không dùng cổng song song; dừng launcher cũ rồi chuyển. Các giao dịch nghiệp vụ mở rộng dùng ReadCommitted kết hợp khóa đơn hàng/sản phẩm để tổng tiền hoàn và số lượng đổi trả đọc dữ liệu mới sau khi chờ khóa.

# 09 — Rà soát nghiệp vụ
## Hợp đồng và tiêu chí kiểm thử
| Nhóm | Điều kiện nghiệm thu |
|---|---|
| Đơn hàng | Đơn admin nháp sửa được, đơn khách không sửa; giá tính server; sửa không trừ kho; xác nhận/hủy atomic |
| Khách | Chỉ tự hủy draft thuộc mình, sai chủ 404, đã xác nhận 409 |
| SKU | Không bán khi SKU đã tắt, giỏ cũ thiếu SKU cần chọn lại |
| NCC/nhập kho | Kiểm tra lại NCC trước nhận phiếu, không cộng trùng |
| Bảo hành | Chặn xử lý quá hạn, chặn hết hạn sớm |
| Tài khoản | Xóa staff chưa có lịch sử; chặn xóa admin/customer hoặc có FK; cập nhật hồ sơ không đổi email định danh |
| Liên hệ | Staff/Admin xem nội dung khách gửi; khách không đọc yêu cầu người khác |
| Báo cáo | Giá trị đơn xác nhận (không đồng nghĩa tiền đã thu); không xóa dữ liệu QA hiện có |

## Giới hạn chưa giải quyết
Không tự động hoàn tiền hoặc nhập kho đổi trả, chưa quản lý đổi trả/bảo hành theo SKU, chưa tích hợp cổng thanh toán hoặc vận chuyển, upload ảnh file, guest checkout, Swagger UI, nhập/khôi phục JSON. Chưa nghiệm thu toàn bộ CRUD từng màn hình; các bài cũ localStorage không tương đương API. Giữ riêng Katalon và JMeter, không đưa công cụ QA vào website.

## 09B–09F
Đã cập nhật mã nguồn: đổi trả/bảo hành theo SKU; xác nhận tình trạng hàng để hoàn kho; ghi nhận hoàn tiền thủ công có kiểm soát; ảnh PNG/JPEG/WebP lưu MySQL; Swagger UI; thêm dữ liệu mẫu idempotent; bổ sung hồi quy API/UI. Kết quả thực thi phải được ghi riêng sau khi chạy. Không coi bài kiểm thử legacy là bằng chứng nghiệm thu; không xóa dữ liệu QA hiện hữu. Giới hạn còn lại: thanh toán/vận chuyển không tích hợp bên ngoài, không guest checkout, không nhập đè JSON, không dọn ảnh cũ tự động.

## Cách ly dữ liệu kiểm thử
run-test.bat dùng shoeshop_test; chạy lại không xóa lịch sử. run.bat dùng shoeshop_db. Mỗi môi trường có user database và JWT riêng. Kiểm tra /api/health trước khi chạy các bài kiểm thử ghi dữ liệu.

Bộ E2E hiện hành: api-integration, admin-routing, no-qa, ui-tokens, business-09. npm run test:e2e và test:integration trỏ cùng runner, yêu cầu môi trường test. Không chạy tự động bộ legacy localStorage.

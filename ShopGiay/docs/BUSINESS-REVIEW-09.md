# 09 — Rà soát và hoàn thiện nghiệp vụ ShopGiay

## Phiên bản nghiệm thu
- 04/12/2026, commit 7b1cca9c3e2bf29ff59f1f385d38049bcc75ba68.
- ASP.NET Core .NET 10, MySqlConnector, MariaDB/XAMPP; HTML/CSS/JS; Chrome qua Playwright.
- Môi trường kiểm thử: shoeshop_test (API health environment=test), độc lập với shoeshop_db.
- Mã nguồn cuối đã nghiệm thu, báo cáo này bổ sung sau khi chạy.

## Phạm vi và tiêu chí
| Phần | Nghiệp vụ và tiêu chí |
|---|---|
| 09A | Sửa đơn nháp nguồn admin, khách chỉ hủy draft thuộc mình; giá tính tại server, không trừ tồn khi sửa; giới hạn SKU; kiểm tra NCC khi nhập; hạn bảo hành; đồng bộ hồ sơ; xóa staff chưa có lịch sử; xem yêu cầu liên hệ |
| 09B | Bảo hành/đổi trả theo SKU đã mua, giới hạn số lượng; khi hoàn tất chọn nhập lại hàng còn bán được hoặc không nhập kho; ghi nhận khoản tiền đã hoàn thủ công; chặn hoàn kho và hoàn tiền trùng |
| 09C | Ảnh PNG/JPEG/WebP tối đa 300 KB lưu MySQL cùng transaction sản phẩm; kiểm tra chữ ký tệp và roundtrip bytes; Swagger UI + Bearer JWT |
| 09D | Seed idempotent, 2 NCC mẫu, 1 sản phẩm mới 4 SKU; 20 bảng mỗi database; môi trường test có schema/user/JWT riêng |
| 09E | Điều hướng 15 phân hệ, phân quyền Staff/Admin/Customer, giao dịch xuyên FE/BE; các form tĩnh khóa tương tác khi đang tải và gửi |
| 09F | Build, hồi quy API 03A/03B/09A/09BC, E2E tích hợp và kiểm tra dữ liệu |

## Kết quả thực thi thật
| Bộ kiểm tra | Kết quả |
|---|---:|
| Build .NET | 0 lỗi, 0 cảnh báo |
| npm run check | PASS |
| smoke-api.cjs | 50/50 |
| smoke-operations.cjs | 114/114 |
| smoke-business-09.cjs | 66/66 |
| smoke-business-09bc.cjs | 49/49 |
| Tổng điều kiện API | 279/279 |
| npm run test:integration | 11/11 kịch bản (57,4 giây ở lần chạy đạt cuối) |
| Sai lệch tổng tồn/SKU trong shoeshop_test | 0 |
| Refund ngoài giới hạn giá trị hồ sơ | 0 |
| SKU đổi trả không thuộc dòng đơn | 0 |
| Hồ sơ có nhiều biến động hoàn kho | 0 |
| NuGet audit (include-transitive) | Không phát hiện package có lỗ hổng đã biết theo nguồn hiện tại |

Hai lần lỗi trước retest: HTTP 429 do vượt giới hạn đăng nhập 20 request/phút; giữ limiter, chạy riêng theo cửa sổ thời gian. E2E có 1 lỗi liên hệ không ổn định do form chưa gắn handler trong lúc tải dữ liệu, đã thêm inert/aria-busy và khóa submit; lần chạy lại 11/11 PASS. Không dùng kết quả legacy localStorage làm bằng chứng.

## Cách tái hiện
1. Start MySQL trong XAMPP. Dừng run.bat trước khi chạy run-test.bat. Health phải trả environment=test.
2. Từ root chạy lần lượt node scripts/smoke-api.cjs, node scripts/smoke-operations.cjs, node scripts/smoke-business-09.cjs, node scripts/smoke-business-09bc.cjs. Chia nhóm theo cửa sổ rate limit; không tăng/tắt limiter để chạy cho qua.
3. Tại ShopGiay: npm run check; npm run test:integration (hoặc npm run test:e2e). Bộ hiện hành: api-integration, admin-routing, no-qa, ui-tokens, business-09.
4. Báo cáo Playwright và bằng chứng ở ShopGiay/playwright-report và ShopGiay/test-results (gitignored). Môi trường test được giữ lại, không tự xóa dữ liệu. Dừng test launcher rồi chạy run.bat để quay về shoeshop_db.

## Giới hạn phạm vi
- Thanh toán, hoàn tiền và giao hàng ghi nhận thủ công, không kết nối ngân hàng/vận chuyển thật. Đổi trả có nhập kho và ghi nhận hoàn tiền, chưa có luồng đổi sang SKU khác trong cùng phiếu; cần lập đơn mới nếu đổi hàng.
- Không hỗ trợ mua không đăng nhập, nhập đè JSON hoặc tự dọn ảnh cũ. Ảnh kiểm tra signature trên server và decode ở browser; chưa có bộ phân tích đầy đủ định dạng ảnh phía server.
- Không xóa dữ liệu QA trước đây trong shoeshop_db, số liệu lịch sử có thể chứa giao dịch kiểm thử; các lần chạy mới nên dùng shoeshop_test. Hồ sơ đổi trả/bảo hành cũ không có SKU được tính bảo thủ, không tự hoàn kho mơ hồ.
- 11 E2E kiểm tra các luồng trọng yếu và điều hướng đủ 15 phân hệ, không phải bao phủ toàn bộ CRUD, mọi dữ liệu biên hay tải đồng thời. Chưa có bài JMeter kiểm thử tải hoặc kiểm thử Katalon chính thức. Giai đoạn tiếp theo thiết kế các bộ test nghiệp vụ theo đặc tả này.

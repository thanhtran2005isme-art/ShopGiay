# Kiểm thử hồi quy phát triển

Tại ShopGiay chạy `npm ci`, `npm run check`, `npm test`, `npm run test:e2e`. Playwright dùng Chrome nếu cài sẵn hoặc `npx playwright install chromium`. Mặc định dừng server đang chạy cổng 5517 trước khi chạy E2E; có thể đặt SHOPGIAY_REUSE_SERVER=1 để kiểm thử trên server đã chạy. Các test Node và Playwright độc lập khỏi UI website, chỉ hỗ trợ phát hiện lỗi trong phát triển. Report ở playwright-report/ và test-results/ (gitignored). Không thay thế Katalon hay JMeter.

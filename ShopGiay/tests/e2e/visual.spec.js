const {test,expect}=require('@playwright/test');
test('VIS-01 Desktop: tiêu đề tiếng Việt và bố cục tổng quan',async({page},info)=>{
  await page.route('https://cdn-uicons.flaticon.com/**',r=>r.abort());await page.goto('/');
  await page.getByLabel('Tên đăng nhập',{exact:true}).fill('admin');await page.getByLabel('Mật khẩu',{exact:true}).fill('Admin@123');await page.getByRole('button',{name:'Đăng nhập',exact:true}).click();
  await expect(page.locator('.welcome h2')).toHaveText('Mỗi bước chân, một bước tiến.');
  const title=page.locator('.welcome h2');expect(await title.evaluate(el=>getComputedStyle(el).fontFamily)).toContain('Segoe UI');
  expect(await title.evaluate(el=>el.scrollWidth<=el.clientWidth)).toBe(true);
  await info.attach('desktop-dashboard',{body:await page.screenshot({fullPage:true}),contentType:'image/png'});
});
test('VIS-02 Mobile: tổng quan và trang khách có thể đọc được',async({page},info)=>{
  await page.route('https://cdn-uicons.flaticon.com/**',r=>r.abort());await page.setViewportSize({width:390,height:844});await page.goto('/');
  await page.getByLabel('Tên đăng nhập',{exact:true}).fill('admin');await page.getByLabel('Mật khẩu',{exact:true}).fill('Admin@123');await page.getByRole('button',{name:'Đăng nhập',exact:true}).click();
  await expect(page.locator('.welcome h2')).toBeVisible();expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);
  await info.attach('mobile-dashboard',{body:await page.screenshot({fullPage:true}),contentType:'image/png'});
  await page.goto('/home.html');await expect(page.locator('.product-grid')).toBeVisible();expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);
  await info.attach('mobile-storefront',{body:await page.screenshot({fullPage:true}),contentType:'image/png'});
});
test('VIS-03 Điều hướng giữa quản trị và cửa hàng',async({page})=>{
 await page.goto('/index.html');await page.locator('#login-form input[name=username]').fill('admin');await page.locator('#login-form input[name=password]').fill('Admin@123');await page.locator('#login-form button[type=submit]').click();await page.locator('.sidebar a[href="home.html"]').click();await expect(page).toHaveURL(/home\.html/);await page.getByTestId('admin-portal-link').click();await expect(page.locator('#content h1')).toBeVisible();
});

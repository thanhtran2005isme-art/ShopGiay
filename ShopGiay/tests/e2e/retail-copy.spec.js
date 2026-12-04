const {test,expect}=require('@playwright/test');
test('Storefront and staff sign-in contain retail copy, not project or test instructions',async({page})=>{
 const bad=/đồ án|mô phỏng|giả lập|dữ liệu mẫu|kiểm thử|thực hành|localStorage|MySQL|Backend C#|JWT tại Backend|Watch Store|Admin@123|Staff@123|Tài khoản thực hành|thử nghiệm|dữ liệu thử/i;
 for(const file of ['home','about','contact','login','register','cart','checkout','account','orders','wishlist','order-detail','order-success','index']){
  await page.goto('/'+file+'.html');
  if(file==='index')await expect(page.locator('#login-form')).toBeVisible();
  else await expect(page.locator('.site-header')).toBeVisible();
  await expect(page.locator('body'),file).not.toContainText(bad);
  for(const input of await page.locator('[placeholder]').all())expect(await input.getAttribute('placeholder'),file).not.toMatch(bad);
  if(file!=='index')await expect(page.locator('a[href="docs/ASSETS.md"],a[href="index.html"]')).toHaveCount(0);
 }
 await page.goto('/contact.html');
 await expect(page.getByRole('heading',{name:'Thông tin hỗ trợ'})).toBeVisible();
 await expect(page.getByText('Đổi trả và bảo hành',{exact:true})).toBeVisible();
});

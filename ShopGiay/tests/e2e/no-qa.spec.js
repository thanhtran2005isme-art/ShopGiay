const {test,expect}=require('@playwright/test');
test('NO-QA: internal testing pages are not served and customer/admin navigation is clean',async({page,request})=>{
 for(const url of ['/qa.html','/lab.html','/qa-portfolio.html','/qa-runner.js','/docs/TEST-PLAN.md','/skills/shopgiay-qa/SKILL.md'])expect((await request.get(url)).status(),url).toBe(404);
 for(const url of ['/home.html','/about.html','/contact.html','/cart.html','/login.html','/register.html','/wishlist.html','/orders.html','/account.html']){await page.goto(url);await expect(page.locator('a[href^="qa.html"],a[href^="lab.html"],a[href^="qa-portfolio.html"]')).toHaveCount(0);}
 await page.goto('/index.html');await expect(page.locator('a[href^="qa.html"]')).toHaveCount(0);await page.locator('#login-form input[name=username]').fill('admin');await page.locator('#login-form input[name=password]').fill('Admin@123');await page.locator('#login-form button[type=submit]').click();await expect(page.locator('.sidebar')).toBeVisible();await expect(page.locator('.sidebar a[href^="qa.html"],.sidebar a[href^="lab.html"]')).toHaveCount(0);await expect(page.locator('.sidebar nav button[data-view]')).toHaveCount(14);
});

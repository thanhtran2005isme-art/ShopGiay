const {test,expect}=require('@playwright/test');
test('UI-TOKENS: CSS shared is served and active on storefront and admin',async({page,request})=>{
  const css=await request.get('/design-system.css');expect(css.status()).toBe(200);expect(css.headers()['content-type']).toContain('text/css');
  for(const width of [375,768,1024,1440]){
    await page.setViewportSize({width,height:900});
    await page.goto('/home.html');await page.evaluate(()=>document.fonts.ready);
    await expect(page.locator('.hero')).toHaveCSS('background-color','rgb(24, 38, 56)');
    await expect(page.locator('.hero h1')).toHaveCSS('color','rgb(255, 255, 255)');
    expect(await page.locator('body').evaluate(el=>getComputedStyle(el).fontFamily)).toContain('Be Vietnam Pro');
    expect(await page.locator('.hero').evaluate(el=>el.getBoundingClientRect().width<innerWidth)).toBe(true);
    expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);
    for(const url of ['/about.html','/contact.html','/cart.html','/login.html']){
      await page.goto(url);await page.evaluate(()=>document.fonts.ready);
      expect(await page.evaluate(()=>getComputedStyle(document.documentElement).getPropertyValue('--sg-dark').trim())).toBe('#182638');
      expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),url+' at '+width).toBe(true);
    }
  }
  await page.setViewportSize({width:1440,height:900});await page.goto('/index.html');
  await page.getByLabel('Tên đăng nhập',{exact:true}).fill('admin');await page.getByLabel('Mật khẩu',{exact:true}).fill('Admin@123');await page.getByRole('button',{name:'Đăng nhập',exact:true}).click();
  await expect(page.locator('.sidebar')).toHaveCSS('background-color','rgb(24, 38, 56)');await expect(page.locator('.welcome h2')).toHaveCSS('color','rgb(255, 255, 255)');
  expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);
  await page.setViewportSize({width:375,height:900});expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth)).toBe(true);
});

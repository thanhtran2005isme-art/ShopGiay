const {test,expect}=require('@playwright/test');
const fs=require('node:fs/promises');
test('Store settings and finance report UI, CSV and operating expenses',async({page,request})=>{
 test.setTimeout(90000);
 const api=process.env.SHOPGIAY_API_URL||'http://127.0.0.1:5000';
 if(!/^http:\/\/127\.0\.0\.1:\d+$/.test(api))throw Error('Local only');
 expect((await (await request.get(api+'/api/health')).json()).environment).toBe('test');
 if(api!=='http://127.0.0.1:5000')await page.route('http://127.0.0.1:5000/**',r=>r.continue({url:r.request().url().replace('http://127.0.0.1:5000',api)}));
 const tag=Date.now().toString(36),settings='/api/admin/store/settings';
 const req=async(method,path,status,data,headers)=>{const res=await request.fetch(api+path,{method,data,headers});expect(res.status(),method+' '+path).toBe(status);return status===204?null:res.json();};
 const errors=[];page.on('pageerror',e=>errors.push(e.message));page.on('dialog',d=>d.accept());let ah,original,expense;
 try{
 const a=await req('POST','/api/auth/login',200,{username:'admin',password:process.env.SHOPGIAY_ADMIN_PASSWORD||'Admin@123'});ah={Authorization:'Bearer '+a.token};
 original=await req('GET',settings,200,undefined,ah);
 await page.goto('/index.html');await page.evaluate(t=>sessionStorage.setItem('shopgiay-api-admin-v1',t),a.token);await page.reload();
 await page.locator('[data-action=store-settings]').click();const form=page.locator('#edit-form');
 await form.locator('[name=storeName]').fill('QA SHOP '+tag);await form.locator('[name=announcement]').fill('Thông báo '+tag);await form.locator('[name=bannerTitle]').fill('Bộ sưu tập '+tag);await form.locator('[name=hotline]').fill('0900000088');await form.locator('[name=bannerEnabled]').selectOption('true');
 await form.locator('button[type=submit]').click();await expect(page.locator('#modal')).not.toBeVisible();
 await page.goto('/home.html');await expect(page.locator('.site-header .brand')).toContainText('QA SHOP '+tag);await expect(page.locator('#hero-title')).toHaveText('Bộ sưu tập '+tag);await expect(page.locator('.announcement-inner')).toContainText('Thông báo '+tag);
 await page.goto('/contact.html');await expect(page.locator('#store-contact-info')).toContainText('0900000088');
 await page.goto('/baocao.html');await expect(page.locator('[data-finance=sales]')).toBeVisible();
 await page.locator('[data-action=expense-list]').click();await page.locator('[data-action=expense-new]').click();
 await form.locator('[name=amount]').fill('4321');await form.locator('[name=description]').fill('QA expense '+tag);
 await form.locator('button[type=submit]').click();await expect(page.locator('#modal')).not.toBeVisible();
 await expect(page.locator('[data-finance=operatingExpenses]')).toBeVisible();
 const from=await page.locator('#report-from').inputValue(),to=await page.locator('#report-to').inputValue();
 const rows=await req('GET','/api/admin/expenses?from='+from+'&to='+to,200,undefined,ah);expense=rows.find(e=>e.description==='QA expense '+tag);expect(expense.amount).toBe(4321);
 const [download]=await Promise.all([page.waitForEvent('download'),page.locator('#finance-export').click()]);
 expect(download.suggestedFilename()).toMatch(/ShopGiay-BaoCao-.*\.csv$/);
 const csv=await fs.readFile(await download.path(),'utf8');expect(csv).toContain('Doanh số đã xác nhận');expect(csv).toContain('Chi phí vận hành');
 await page.locator('[data-action=expense-list]').click();await page.locator('[data-action=expense-void][data-id="'+expense.id+'"]').click();await expect(page.locator('#modal')).not.toBeVisible();expense=null;
 expect(errors).toEqual([]);
 }finally{if(ah&&expense)await request.patch(api+'/api/admin/expenses/'+expense.id+'/void',{headers:ah});if(ah&&original)await request.put(api+settings,{headers:ah,data:original});}
});

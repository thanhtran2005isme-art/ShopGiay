const {test,expect}=require('@playwright/test');
test('09G retail: album, promotion, saved address and checkout payment',async({page,request})=>{
 test.setTimeout(90000);
 const api=process.env.SHOPGIAY_API_URL||'http://127.0.0.1:5000';
 if(!/^http:\/\/127\.0\.0\.1:\d+$/.test(api))throw Error('Local only');
 expect((await (await request.get(api+'/api/health')).json()).environment).toBe('test');
 if(api!=='http://127.0.0.1:5000')await page.route('http://127.0.0.1:5000/**',r=>r.continue({url:r.request().url().replace('http://127.0.0.1:5000',api)}));
 const tag=Date.now().toString(36),email='qa-ui09g-'+tag+'@example.com',password='QaPass@123';
 const req=async(method,path,status,data,headers)=>{const res=await request.fetch(api+path,{method,data,headers});expect(res.status(),method+' '+path).toBe(status);return status===204?null:res.json();};
 const errors=[];page.on('pageerror',e=>errors.push(e.message));
 let p,promo,ah;
 const promoCode='UI09G-'+tag.toUpperCase();
 try{
 const admin=await req('POST','/api/auth/login',200,{username:'admin',password:process.env.SHOPGIAY_ADMIN_PASSWORD||'Admin@123'});ah={Authorization:'Bearer '+admin.token};
 const brands=await req('GET','/api/brands',200),cats=await req('GET','/api/categories',200);
 p=await req('POST','/api/admin/products',201,{code:promoCode,name:'QA UI retail '+tag,brandId:brands[0].id,categoryId:cats[0].id,price:200000,stock:5},ah);
 await page.goto('/sanpham.html');await page.evaluate(t=>sessionStorage.setItem('shopgiay-api-admin-v1',t),admin.token);await page.reload();
 await expect(page.locator('#content h1')).toHaveText('Sản phẩm');await page.locator('#search').fill(promoCode);
 await page.locator('[data-action=gallery-manage]').click();await expect(page.locator('#gallery-file')).toBeVisible();
 const png=Buffer.from('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=','base64');
 await page.locator('#gallery-file').setInputFiles({name:'photo.png',mimeType:'image/png',buffer:png});
 await page.locator('#edit-form button[type=submit]').click();await expect(page.locator('#modal')).not.toBeVisible();
 const gallery=await req('GET','/api/products/'+p.id+'/gallery',200);expect(gallery).toHaveLength(1);
 await page.locator('[data-action=promo-manage]').click();await page.locator('[data-action=promo-new]').click();const form=page.locator('#edit-form');
 await form.locator('[name=code]').fill(promoCode);await form.locator('[name=name]').fill('QA promotion');await form.locator('[name=value]').fill('10');
 await form.locator('button[type=submit]').click();await expect(page.locator('#modal')).not.toBeVisible();
 promo=(await req('GET','/api/admin/promotions',200,undefined,ah)).find(x=>x.code===promoCode);expect(promo).toBeTruthy();
 await page.goto('/product.html?id='+p.id);await expect(page.locator('#gallery-thumbs button')).toHaveCount(2);await page.locator('[data-photo="1"]').click();await expect(page.locator('#detail-img')).toHaveAttribute('src',new RegExp(gallery[0].image+'$'));
 await req('POST','/api/auth/register',201,{name:'QA UI',email,phone:'0900000088',password,address:'QA profile address'});
 const login=await req('POST','/api/auth/login',200,{username:email,password});const ch={Authorization:'Bearer '+login.token};
 await page.evaluate(t=>sessionStorage.setItem('shopgiay-api-customer-v1',t),login.token);
 await page.goto('/account.html');await expect(page.locator('#address-form')).toBeVisible();const af=page.locator('#address-form');
 await af.locator('[name=label]').fill('Nhà riêng');await af.locator('[name=address]').fill('QA delivery address 123');await af.locator('button[type=submit]').click();await expect(page.locator('.address-list')).toContainText('QA delivery address 123');
 await page.goto('/product.html?id='+p.id);await page.locator('#add-to-cart-btn').click();await expect(page.getByTestId('product-feedback')).toContainText('Đã thêm');
 await page.goto('/checkout.html');await expect(page.locator('#co-address')).toHaveValue('QA delivery address 123');await expect(page.locator('#co-address')).toHaveJSProperty('readOnly',true);
 await page.locator('#promo-code').fill(promoCode);await page.locator('#apply-promo').click();await expect(page.locator('#promo-feedback')).toContainText('Đã áp dụng');
 await expect(page.getByTestId('checkout-total')).toContainText('180.000');
 await page.locator('input[name=paymentMethod][value=transfer]').check();await page.locator('#place-order-btn').click();await expect(page).toHaveURL(/order-success\.html\?id=/);
 const id=new URL(page.url()).searchParams.get('id');const order=await req('GET','/api/orders/'+id,200,undefined,ch);
 expect(order.discount).toBe(20000);expect(order.total).toBe(180000);expect(order.paymentMethod).toBe('transfer');expect(order.address).toBe('QA delivery address 123');
 await expect(page.getByTestId('success-order-total')).toContainText('180.000');
 await req('POST','/api/orders/'+id+'/cancel',200,undefined,ch);
 expect(errors).toEqual([]);
 }finally{
 if(ah&&promo)await request.put(api+'/api/admin/promotions/'+promo.id,{headers:ah,data:{...promo,startsAt:new Date(Date.now()-60000).toISOString(),endsAt:new Date(Date.now()+86400000).toISOString(),active:false}});
 if(ah&&p)await request.delete(api+'/api/admin/products/'+p.id,{headers:ah});
 }
});

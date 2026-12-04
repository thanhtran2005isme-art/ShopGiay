const {test,expect}=require('@playwright/test');
test('API integrated store: catalog, admin, account, checkout and persistence',async({page,request})=>{
 const errors=[];page.on('pageerror',e=>errors.push(e.message));
 const api='http://127.0.0.1:5000';
 expect((await request.get(api+'/api/health')).status()).toBe(200);
 await page.goto('/home.html');await expect(page.locator('.product-card').first()).toBeVisible();
 const catalog=await (await request.get(api+'/api/products')).json();
 expect(await page.locator('.product-card').count()).toBe(Math.min(12,catalog.total));
 await page.goto('/index.html');
 await page.locator('#login-form input[name=username]').fill('admin');
 await page.locator('#login-form input[name=password]').fill(process.env.SHOPGIAY_ADMIN_PASSWORD||'Admin@123');
 await page.locator('#login-form button[type=submit]').click();
 await expect(page.locator('.sidebar')).toBeVisible();
 for(const file of ['sanpham','donhang','khachhang','khohang','danhmuc','baocao','nhacungcap','phieunhapkho','thanhtoan','giaohang','baohanh','doitra','lienhekhach','taikhoan']){
  await page.goto('/'+file+'.html');await expect(page.locator('#content h1')).toBeVisible();
 }
 await page.goto('/register.html');
 const email='qa-ui-'+Date.now()+'@example.com',password='QaPass@123';
 const f=page.locator('#register-form');
 for(const [k,v] of Object.entries({name:'QA UI',email,phone:'0900000088',password,confirmPassword:password}))await f.locator('[name='+k+']').fill(v);
 await f.locator('button[type=submit]').click();await expect(page).toHaveURL(/account\.html/);await expect(page.getByTestId('account-email')).toHaveText(email);
 await page.goto('/home.html');await page.locator('.product-link').first().click();
 await expect(page.locator('#add-to-cart-btn')).toBeEnabled();await page.locator('#add-to-cart-btn').click();
 await expect(page.getByTestId('product-feedback')).toContainText('Đã thêm');
 await page.locator('#wishlist-btn').click();await expect(page.locator('#wishlist-btn')).toHaveAttribute('aria-pressed','true');
 await page.goto('/cart.html');await expect(page.getByTestId('cart-total-count')).toContainText('1');
 await page.getByTestId('proceed-checkout-btn').click();await expect(page.locator('#checkout-form')).toBeVisible();
 await page.locator('#co-address').fill('QA test address 123');await page.locator('#place-order-btn').click();
 await expect(page).toHaveURL(/order-success\.html\?id=/);await expect(page.getByTestId('success-order-code')).toBeVisible();
 const id=new URL(page.url()).searchParams.get('id');
 const customerToken=await page.evaluate(()=>sessionStorage.getItem('shopgiay-api-customer-v1'));
 const customerHeaders={Authorization:'Bearer '+customerToken};
 const response=await request.get(api+'/api/orders/'+id,{headers:customerHeaders});expect(response.status()).toBe(200);
 const order=await response.json();expect(order.status).toBe('draft');expect(order.email).toBe(email);
 expect(await (await request.get(api+'/api/customer/cart',{headers:customerHeaders})).json()).toHaveLength(0);
 await page.goto('/orders.html');await expect(page.getByTestId('order-row-'+order.code)).toBeVisible();
 await page.goto('/donhang.html');await expect(page.locator('#content h1')).toBeVisible();
 const row=page.locator('tr').filter({hasText:order.code});await expect(row).toBeVisible();await row.locator('button[data-action=order-detail]').click();
 await page.locator('[data-action=order-confirm]').click();await expect(page.locator('#modal')).not.toBeVisible();
 const updated=await (await request.get(api+'/api/orders/'+id,{headers:customerHeaders})).json();expect(updated.status).toBe('confirmed');
 const adminToken=await page.evaluate(()=>sessionStorage.getItem('shopgiay-api-admin-v1'));
 expect((await request.patch(api+'/api/admin/orders/'+id+'/status',{headers:{Authorization:'Bearer '+adminToken},data:{status:'cancelled'}})).status()).toBe(200);
 await page.goto('/orders.html');await expect(page.getByTestId('order-status-'+order.code)).toContainText('Đã hủy');
 expect(await page.evaluate(()=>Object.keys(localStorage).filter(k=>['shoeqa-shop-v1','shoeqa-cart-v1','shoeqa-wishlist-v1','shoeqa-customer-accounts-v1'].includes(k)))).toEqual([]);
 expect(errors).toEqual([]);
});

test('API integration: admin writes, SKU cart, contacts and order idempotency',async({page,request})=>{
 test.setTimeout(90000);
 const api='http://127.0.0.1:5000',tag=Date.now().toString(36),code='QA-UI-'+tag.toUpperCase(),email='qa-integrate-'+tag+'@example.com',password='QaPass@123';
 const errors=[];page.on('pageerror',e=>errors.push(e.message));let p,order,supplier,adminHeaders;
 try{
 await page.goto('/sanpham.html');await page.locator('#login-form input[name=username]').fill('admin');await page.locator('#login-form input[name=password]').fill(process.env.SHOPGIAY_ADMIN_PASSWORD||'Admin@123');await page.locator('#login-form button[type=submit]').click();await expect(page.locator('#content h1')).toHaveText('Sản phẩm');
 adminHeaders={Authorization:'Bearer '+await page.evaluate(()=>sessionStorage.getItem('shopgiay-api-admin-v1'))};
 await page.locator('[data-action=product-new]').click();
 let form=page.locator('#edit-form');for(const [k,v] of Object.entries({code,name:'QA integration '+tag,price:'100000',stock:'4'}))await form.locator('[name='+k+']').fill(v);
 await form.locator('button[type=submit]').click();await expect(page.locator('#modal')).not.toBeVisible();
 const list=await (await request.get(api+'/api/admin/products?q='+code,{headers:adminHeaders})).json();p=list.items[0];expect(p.code).toBe(code);expect(p.stock).toBe(4);
 await page.locator('#search').fill(code);await page.locator('[data-action=sku-manage]').click();form=page.locator('#edit-form');
 for(const [k,v] of Object.entries({sku:code+'-40',size:'40',color:'Đen',stock:'4'}))await form.locator('[name='+k+']').fill(v);
 await form.locator('button[type=submit]').click();await expect(page.locator('#modal')).not.toBeVisible();
 const variants=await (await request.get(api+'/api/products/'+p.id+'/variants')).json();expect(variants).toHaveLength(1);const v=variants[0];expect(v.stock).toBe(4);
 await page.goto('/nhacungcap.html');await page.locator('[data-action=ops-new]').click();form=page.locator('#edit-form');
 await form.locator('[name=name]').fill('QA supplier '+tag);await form.locator('[name=phone]').fill('0900000088');await form.locator('button[type=submit]').click();await expect(page.locator('#modal')).not.toBeVisible();
 supplier=(await (await request.get(api+'/api/admin/suppliers',{headers:adminHeaders})).json()).find(x=>x.name==='QA supplier '+tag);expect(supplier).toBeTruthy();
 await page.goto('/phieunhapkho.html');await page.locator('[data-action=ops-new]').click();form=page.locator('#edit-form');
 await form.locator('[name=supplierId]').selectOption(String(supplier.id));await form.locator('[name=productId]').selectOption(p.id+':'+v.id);await form.locator('[name=quantity]').fill('1');await form.locator('[name=unitCost]').fill('50000');await form.locator('button[type=submit]').click();await expect(page.locator('#modal')).not.toBeVisible();
 const receipt=(await (await request.get(api+'/api/admin/receipts',{headers:adminHeaders})).json()).find(x=>x.productId===p.id);expect(receipt.variantId).toBe(v.id);
 expect((await request.patch(api+'/api/admin/receipts/'+receipt.id+'/status',{headers:adminHeaders,data:{status:'received'}})).status()).toBe(200);
 await page.goto('/register.html');form=page.locator('#register-form');for(const [k,v] of Object.entries({name:'QA UI SKU',email,phone:'0900000088',password,confirmPassword:password}))await form.locator('[name='+k+']').fill(v);await form.locator('button[type=submit]').click();await expect(page.getByTestId('account-email')).toHaveText(email);
 const ch={Authorization:'Bearer '+await page.evaluate(()=>sessionStorage.getItem('shopgiay-api-customer-v1'))};
 await page.goto('/product.html?id='+p.id);await page.locator('#variant-select').selectOption(String(v.id));await page.locator('#add-to-cart-btn').click();await expect(page.getByTestId('product-feedback')).toContainText('Đã thêm');
 await page.goto('/cart.html');await expect(page.locator('.cart-item')).toContainText('40 / Đen');
 const payload={name:'QA UI SKU',phone:'0900000088',email,address:'QA integration address',items:[{productId:p.id,variantId:v.id,quantity:1,expectedPrice:100000}],idempotencyKey:'qa-'+tag,clearCart:true};
 let res=await request.post(api+'/api/orders',{headers:ch,data:payload});expect(res.status()).toBe(201);order=await res.json();
 res=await request.post(api+'/api/orders',{headers:ch,data:payload});expect(res.status()).toBe(201);expect((await res.json()).id).toBe(order.id);
 expect((await request.post(api+'/api/orders',{headers:ch,data:{...payload,note:'different'}})).status()).toBe(409);
 expect(await (await request.get(api+'/api/customer/cart',{headers:ch})).json()).toHaveLength(0);
 await page.goto('/contact.html');await expect(page.locator('#contact-form')).toHaveAttribute('aria-busy','false');await expect(page.locator('#ct-email')).toHaveValue(email);await page.locator('#ct-subject').selectOption({index:1});await page.locator('#ct-message').fill('QA integration contact message '+tag);await page.getByTestId('contact-submit-btn').click();await expect(page.getByTestId('contact-success-notice')).toBeVisible();
 const contacts=await (await request.get(api+'/api/customer/contacts',{headers:ch})).json();expect(contacts.some(x=>x.message.includes(tag))).toBe(true);
 await page.goto('/account.html');form=page.locator('#password-form');for(const [k,v] of Object.entries({currentPassword:password,newPassword:'NewQaPass@123',confirmPassword:'NewQaPass@123'}))await form.locator('[name='+k+']').fill(v);await form.locator('button[type=submit]').click();await expect(page).toHaveURL(/login\.html/);
 expect((await request.get(api+'/api/auth/me',{headers:ch})).status()).toBe(401);
 expect(errors).toEqual([]);
 }finally{
 if(adminHeaders&&order)await request.patch(api+'/api/admin/orders/'+order.id+'/status',{headers:adminHeaders,data:{status:'cancelled'}});
 if(adminHeaders&&supplier)await request.patch(api+'/api/admin/suppliers/'+supplier.id+'/status',{headers:adminHeaders,data:{status:'inactive'}});
 if(adminHeaders&&p)await request.delete(api+'/api/admin/products/'+p.id,{headers:adminHeaders});
 }
});

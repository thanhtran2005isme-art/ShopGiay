const {test,expect}=require('@playwright/test');
test('Retail catalog filters, sorting, URL and mobile layout',async({page,request})=>{
 const products=(await (await request.get('http://127.0.0.1:5000/api/products?pageSize=100')).json()).items;
 expect(products.length).toBeGreaterThan(0);
 await page.goto('/home.html');await expect(page.locator('.product-card').first()).toBeVisible();
 const brand=products[0].brand;
 await page.locator('#filter-brand').selectOption(brand);
 let matches=products.filter(p=>p.brand===brand);
 await expect(page.locator('.product-card')).toHaveCount(Math.min(matches.length,12));
 await expect(page.locator('.product-card .product-tag')).toHaveText(matches.slice(0,12).map(p=>p.brand));
 await page.locator('#filter-sort').selectOption('price-asc');
 matches.sort((a,b)=>a.price-b.price);
 expect(await page.locator('.product-card').evaluateAll(els=>els.map(x=>x.dataset.productId))).toEqual(matches.slice(0,12).map(p=>String(p.id)));
 await page.reload();await expect(page.locator('#filter-brand')).toHaveValue(brand);await expect(page.locator('#filter-sort')).toHaveValue('price-asc');
 await page.locator('#clear-filters').click();await expect(page.locator('#filter-brand')).toHaveValue('');
 await page.locator('#filter-price').selectOption('under500');await expect(page.locator('.product-card')).toHaveCount(Math.min(12,products.filter(p=>p.price<500000).length));
 await page.locator('#clear-filters').click();
 await page.locator('#search-products').fill('zzzzzzzz-no-results');await expect(page.locator('.empty-products')).toContainText('Không tìm thấy');
 await page.locator('#clear-filters').click();
 const category=products[0].type;await page.locator('#category-list button').filter({hasText:category}).click();
 await expect(page.locator('.product-card')).toHaveCount(Math.min(12,products.filter(p=>p.type===category).length));
 await page.setViewportSize({width:390,height:844});await expect(page.locator('#filter-brand')).toBeVisible();
 expect(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth+1)).toBe(true);
});
test('Variant selection exposes sellable stock and prevents excess quantity',async({page,request})=>{
 const items=(await (await request.get('http://127.0.0.1:5000/api/products?pageSize=100')).json()).items;
 let p,v;
 for(const item of items.filter(x=>x.hasVariants)){const rows=await (await request.get('http://127.0.0.1:5000/api/products/'+item.id+'/variants')).json();const found=rows.find(x=>x.stock>0);if(found){p=item;v=found;break;}}
 test.skip(!p,'No active in-stock variant in catalog');
 await page.goto('/product.html?id='+p.id);await expect(page.locator('#variant-select')).toBeVisible();
 await expect(page.locator('#add-to-cart-btn')).toBeDisabled();
 await page.locator('#variant-select').selectOption(String(v.id));await expect(page.locator('#add-to-cart-btn')).toBeEnabled();
 await expect(page.locator('#qty-input')).toHaveAttribute('max',String(v.stock));
 await expect(page.getByTestId('product-stock')).toContainText('Còn '+v.stock+' đôi');
 await page.locator('#qty-input').fill(String(v.stock+1));await page.locator('#add-to-cart-btn').click();
 await expect(page.getByTestId('product-feedback')).toContainText('vượt số đôi còn hàng');
});

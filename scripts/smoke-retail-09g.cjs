// Isolated real API tests. Never write to local store.
const base=process.env.SHOPGIAY_API_URL||'http://127.0.0.1:5000';
if(!/^http:\/\/(127\.0\.0\.1|localhost):\d+$/.test(base))throw Error('Local API only');
const tag=Date.now().toString(36),password='QaPass@123',email='qa09g-'+tag+'@example.com',root='/api/admin/';let passed=0;
const check=(v,l)=>{if(!v)throw Error(l);passed++;console.log('PASS '+l)};
async function req(m,p,status,data,t){
 const r=await fetch(base+p,{method:m,headers:{...(data===undefined?{}:{'Content-Type':'application/json'}),...(t?{Authorization:'Bearer '+t}:{})},body:data===undefined?undefined:JSON.stringify(data)});
 const raw=await r.text();let b;try{b=JSON.parse(raw)}catch{b=raw}
 check(r.status===status,m+' '+p+' expected '+status+' got '+r.status+(r.status===status?'':' '+JSON.stringify(b)));return b;
}
(async()=>{
 const h=await req('GET','/api/health',200);check(h.environment==='test','Isolated test database');
 let a,p,promo,u,other,order,second;
 try{
 a=(await req('POST','/api/auth/login',200,{username:'admin',password:process.env.SHOPGIAY_ADMIN_PASSWORD||'Admin@123'})).token;
 const staff=(await req('POST','/api/auth/login',200,{username:'staff',password:process.env.SHOPGIAY_STAFF_PASSWORD||'Staff@123'})).token;
 const person={name:'QA retail',email,phone:'0900000088',address:'QA main address',password};
 await req('POST','/api/auth/register',201,person);u=(await req('POST','/api/auth/login',200,{username:email,password})).token;
 await req('POST','/api/auth/register',201,{...person,email:'qa09g-other-'+tag+'@example.com'});other=(await req('POST','/api/auth/login',200,{username:'qa09g-other-'+tag+'@example.com',password})).token;
 const brands=await req('GET','/api/brands',200),cats=await req('GET','/api/categories',200);
 p=await req('POST',root+'products',201,{code:'QA09G-'+tag.toUpperCase(),name:'QA retail '+tag,brandId:brands[0].id,categoryId:cats[0].id,price:100000,stock:10},a);
 const gp=root+'products/'+p.id+'/gallery',pub='/api/products/'+p.id+'/gallery';
 const png='data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=';
 await req('POST',gp,403,{imageData:png},staff);await req('POST',gp,400,{image:'javascript:alert(1)'},a);
 const pic=await req('POST',gp,201,{imageData:png,position:2},a);
 const pic2=await req('POST',gp,201,{image:'/assets/images/shopgiay-sport.svg',position:1},a);
 check((await req('GET',pub,200)).map(x=>x.id).join(',')===[pic2.id,pic.id].join(','),'Gallery sorted');
 check((await fetch(base+pic.image)).status===200,'Album uploaded image available');
 await req('DELETE',gp+'/'+pic.id,204,undefined,a);check((await req('GET',pub,200)).length===1,'Gallery remove');
 const addr='/api/customer/addresses',input={label:'Home',name:'QA recipient',phone:'0900000089',address:'QA saved address 123'};
 await req('GET',addr,401);
 await req('POST',addr,400,{...input,phone:'123'},u);
 const home=await req('POST',addr,201,input,u);check(!!home.isDefault,'First address default');
 const office=await req('POST',addr,201,{...input,label:'Office',isDefault:true},u);
 const all=await req('GET',addr,200,undefined,u);check(all.filter(x=>x.isDefault).length===1&&all[0].id===office.id,'Unique default address');
 await req('PUT',addr+'/'+home.id,404,input,other);await req('DELETE',addr+'/'+home.id,404,undefined,other);
 check((await req('GET',addr,200,undefined,other)).length===0,'Address ownership');
 await req('DELETE',addr+'/'+office.id,204,undefined,u);check(!!(await req('GET',addr,200,undefined,u))[0].isDefault,'Default reassigned');
 const code='QA09G-'+tag.toUpperCase(),promoInput={code,name:'QA discount',kind:'percent',value:10,minSubtotal:100000,maxDiscount:15000,startsAt:new Date(Date.now()-60000).toISOString(),endsAt:new Date(Date.now()+86400000).toISOString(),maxUses:1,perCustomer:1,active:true};
 await req('POST',root+'promotions',403,promoInput,staff);
 await req('POST',root+'promotions',400,{...promoInput,value:100},a);
 promo=await req('POST',root+'promotions',201,promoInput,a);
 await req('POST',root+'promotions',409,promoInput,a);
 await req('PUT','/api/customer/cart',204,{productId:p.id,quantity:2},u);
 await req('POST','/api/customer/promotions/preview',409,{code:'NOT-VALID'},u);
 let quote=await req('POST','/api/customer/promotions/preview',200,{code:code.toLowerCase()},u);
 check(quote.subtotal===200000&&quote.discount===15000&&quote.total===185000,'Percentage cap and server cart subtotal');
 const payload={items:[{productId:p.id,quantity:2,expectedPrice:100000}],addressId:home.id,promotionCode:code,expectedDiscount:15000,paymentMethod:'transfer',idempotencyKey:'qa-'+tag,clearCart:true};
 await req('POST','/api/orders',404,{...payload,idempotencyKey:null},other);
 await req('POST','/api/orders',400,{...payload,paymentMethod:'card'},u);
 await req('POST','/api/orders',409,{...payload,expectedDiscount:100},u);
 order=await req('POST','/api/orders',201,payload,u);
 check(order.total===185000&&order.discount===15000&&order.paymentMethod==='transfer','Net order total and payment choice');
 check((await req('POST','/api/orders',201,payload,u)).id===order.id,'Idempotent discounted order');
 let detail=await req('GET','/api/orders/'+order.id,200,undefined,u);check(detail.address===input.address&&detail.name===input.name&&detail.phone===input.phone,'Saved address snapshot');
 await req('PUT',addr+'/'+home.id,200,{...input,address:'QA changed address'},u);
 check((await req('GET','/api/orders/'+order.id,200,undefined,u)).address===input.address,'Order unaffected by address edit');
 await req('POST','/api/orders',409,{...payload,idempotencyKey:null},u);
 await req('POST','/api/orders/'+order.id+'/cancel',200,undefined,u);
 second=await req('POST','/api/orders',201,{...payload,idempotencyKey:null},u);
 await req('PATCH',root+'orders/'+second.id+'/status',200,{status:'confirmed'},a);
 await req('POST',root+'payments',409,{orderId:second.id,method:'cod'},a);
 const payment=await req('POST',root+'payments',201,{orderId:second.id,method:'transfer'},a);check(payment.amount===185000&&payment.status==='pending','Manual payment net amount, not automatically paid');
 await req('PATCH',root+'payments/'+payment.id+'/status',200,{status:'paid'},a);
 const ret=await req('POST',root+'returns',201,{orderId:second.id,productId:p.id,quantity:1,reason:'QA return'},a);check(ret.amount===92500,'Return value uses discounted unit price');
 await req('PUT',root+'promotions/'+promo.id,200,{...promoInput,active:false},a);
 await req('PUT','/api/customer/cart',204,{productId:p.id,quantity:1},u);await req('POST','/api/customer/promotions/preview',409,{code},u);
 }finally{if(a&&promo)await req('PUT',root+'promotions/'+promo.id,200,{code:promo.code,name:promo.name,kind:promo.kind,value:promo.value,minSubtotal:promo.minSubtotal,maxDiscount:promo.maxDiscount,startsAt:new Date(Date.now()-60000).toISOString(),endsAt:new Date(Date.now()+86400000).toISOString(),maxUses:promo.maxUses,perCustomer:promo.perCustomer,active:false},a);if(a&&p)await req('DELETE',root+'products/'+p.id,204,undefined,a);}
 console.log('SMOKE_09G_PASS='+passed);
})().catch(e=>{console.error(e.message);process.exitCode=1});

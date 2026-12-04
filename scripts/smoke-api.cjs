// Integration smoke against local API. Creates isolated QA records; cancels order and deactivates product afterward.
const base=process.env.SHOPGIAY_API_URL||'http://127.0.0.1:5000';
if(!/^http:\/\/(127\.0\.0\.1|localhost):\d+$/.test(base))throw Error('Local API only');
const tag=Date.now().toString(36),email='qa-'+tag+'@example.com';let passed=0;
const check=(v,label)=>{if(!v)throw Error(label);passed++;console.log('PASS '+label);};
async function req(method,path,expected,body,token){
 const r=await fetch(base+path,{method,headers:{...(body!==undefined?{'Content-Type':'application/json'}:{}),...(token?{Authorization:'Bearer '+token}:{})},body:body===undefined?undefined:JSON.stringify(body)});
 const raw=await r.text();let data;try{data=JSON.parse(raw)}catch{data=raw}
 check(r.status===expected,method+' '+path+' expected '+expected+' got '+r.status);return data;
}
(async()=>{
 let admin,staff,customer,product,order;
 try{
 const health=await req('GET','/api/health',200);check(health.database==='connected','MariaDB connected');
 const spec=await req('GET','/openapi/v1.json',200);check(!!spec.paths['/api/auth/login'],'OpenAPI contract');
 const publicProducts=await req('GET','/api/products?page=1&pageSize=20',200);check(publicProducts.items.length>=6&&publicProducts.items.every(p=>p.active),'Active catalog');
 await req('GET','/api/products?pageSize=0',400);
 await req('GET','/api/admin/products',401);
 await req('POST','/api/auth/login',401,{username:'admin',password:'Wrong@12345'});
 admin=(await req('POST','/api/auth/login',200,{username:'admin',password:process.env.SHOPGIAY_ADMIN_PASSWORD||'Admin@123'})).token;
 staff=(await req('POST','/api/auth/login',200,{username:'staff',password:process.env.SHOPGIAY_STAFF_PASSWORD||'Staff@123'})).token;
 await req('GET','/api/auth/me',200,undefined,admin);
 await req('GET','/api/admin/dashboard',200,undefined,admin);
 await req('GET','/api/admin/products',200,undefined,staff);
 await req('GET','/api/admin/users',403,undefined,staff);
 const brands=await req('GET','/api/brands',200),cats=await req('GET','/api/categories',200);
 const data={code:'QA-'+tag.toUpperCase(),name:'QA isolated product '+tag,brandId:brands[0].id,categoryId:cats[0].id,price:99000,stock:3,active:true};
 await req('POST','/api/admin/products',403,data,staff);
 await req('POST','/api/admin/products',400,{...data,price:-1},admin);
 product=await req('POST','/api/admin/products',201,data,admin);
 await req('POST','/api/admin/products',409,data,admin);
 const detail=await req('GET','/api/products/'+product.id,200);check(detail.stock===3&&detail.price===99000,'Product saved to DB');
 await req('POST','/api/auth/register',400,{name:'QA',email:'bad',phone:'0',password:'QaPass@123'});
 await req('POST','/api/auth/register',201,{name:'QA '+tag,email,phone:'0900000088',password:'QaPass@123',address:'QA test address'});
 await req('POST','/api/auth/register',409,{name:'QA '+tag,email,phone:'0900000088',password:'QaPass@123',address:'QA test address'});
 customer=(await req('POST','/api/auth/login',200,{username:email,password:'QaPass@123'})).token;
 await req('GET','/api/customer/profile',200,undefined,customer);
 await req('GET','/api/admin/orders',403,undefined,customer);
 await req('POST','/api/orders',409,{items:[{productId:product.id,quantity:4}]},customer);
 await req('POST','/api/orders',409,{items:[{productId:product.id,quantity:1,expectedPrice:1}]},customer);
 order=await req('POST','/api/orders',201,{items:[{productId:product.id,quantity:2,expectedPrice:99000}]},customer);
 check(order.total===198000&&order.status==='draft','Server-priced draft');
 const own=await req('GET','/api/orders/'+order.id,200,undefined,customer);check(own.items.length===1,'Own order detail');
 await req('GET','/api/orders/999999999',404,undefined,customer);
 await req('PATCH','/api/admin/orders/'+order.id+'/status',200,{status:'confirmed'},staff);
 check((await req('GET','/api/products/'+product.id,200)).stock===1,'Confirmation deducts stock');
 await req('PATCH','/api/admin/orders/'+order.id+'/status',409,{status:'confirmed'},staff);
 await req('PATCH','/api/admin/orders/'+order.id+'/status',200,{status:'cancelled'},staff);
 check((await req('GET','/api/products/'+product.id,200)).stock===3,'Cancellation restores stock exactly once');
 await req('PATCH','/api/admin/orders/'+order.id+'/status',409,{status:'cancelled'},staff);
 const moves=await req('GET','/api/admin/inventory/movements?productId='+product.id,200,undefined,admin);check(moves.length===2&&moves.reduce((n,m)=>n+m.quantity,0)===0,'Stock audit ledger');
 await req('POST','/api/auth/logout',204,undefined,customer);
 await req('GET','/api/auth/me',401,undefined,customer);
 }finally{
  if(admin&&order){const r=await fetch(base+'/api/admin/orders/'+order.id+'/status',{method:'PATCH',headers:{Authorization:'Bearer '+admin,'Content-Type':'application/json'},body:JSON.stringify({status:'cancelled'})});if(![200,409].includes(r.status))console.error('Cleanup order status '+r.status);}
  if(admin&&product){await req('DELETE','/api/admin/products/'+product.id,204,undefined,admin);await req('GET','/api/products/'+product.id,404);}
 }
 console.log('SMOKE_PASS='+passed);
})().catch(e=>{console.error(e.message);process.exitCode=1});

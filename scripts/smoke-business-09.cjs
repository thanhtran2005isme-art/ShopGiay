// 09A regression: local API only. Retain test history; cancel drafts and deactivate product.
const base=process.env.SHOPGIAY_API_URL||'http://127.0.0.1:5000';
if(!/^http:\/\/(127\.0\.0\.1|localhost):\d+$/.test(base))throw Error('Local only');
const tag=Date.now().toString(36),password='QaPass@123',email='qa09-'+tag+'@example.com';
let passed=0;const check=(v,l)=>{if(!v)throw Error(l);passed++;console.log('PASS '+l)};
async function req(m,p,status,data,t){
 const r=await fetch(base+p,{method:m,headers:{...(data===undefined?{}:{'Content-Type':'application/json'}),...(t?{Authorization:'Bearer '+t}:{})},body:data===undefined?undefined:JSON.stringify(data)});
 const raw=await r.text();let b;try{b=JSON.parse(raw)}catch{b=raw}check(r.status===status,m+' '+p+' -> '+r.status+' expected '+status);return b;
}
(async()=>{
 let a,s,u,v,p,staff,order,own,other,supplier,receipt;
 const root='/api/admin/';
 const patch=(k,id,status,t=a)=>req('PATCH',root+k+'/'+id+'/status',200,{status},t);
 try{
 a=(await req('POST','/api/auth/login',200,{username:'admin',password:process.env.SHOPGIAY_ADMIN_PASSWORD||'Admin@123'})).token;
 s=(await req('POST','/api/auth/login',200,{username:'staff',password:process.env.SHOPGIAY_STAFF_PASSWORD||'Staff@123'})).token;
 const person={name:'QA 09 '+tag,email,phone:'0900000088',password,address:'QA address'};
 await req('POST','/api/auth/register',201,person);
 u=(await req('POST','/api/auth/login',200,{username:email,password})).token;
 await req('POST','/api/auth/register',201,{...person,email:'qa09-other-'+tag+'@example.com'});
 other=(await req('POST','/api/auth/login',200,{username:'qa09-other-'+tag+'@example.com',password})).token;
 const customer=await req('GET','/api/customer/profile',200,undefined,u);
 await req('PUT',root+'customers/'+customer.id,409,{...customer,email:'different@example.com'},a);
 await req('PUT',root+'customers/'+customer.id,204,{...customer,name:'QA 09 Updated'},a);
 check((await req('GET','/api/auth/me',200,undefined,u)).name==='QA 09 Updated','Linked user name synced');
 const brands=await req('GET','/api/brands',200),cats=await req('GET','/api/categories',200);
 p=await req('POST',root+'products',201,{code:'QA09-'+tag.toUpperCase(),name:'QA 09 '+tag,brandId:brands[0].id,categoryId:cats[0].id,price:100000,stock:5},a);
 await req('PUT','/api/customer/cart',204,{productId:p.id,quantity:1},u);
 v=await req('POST',root+'products/'+p.id+'/variants',201,{sku:'QA09-'+tag.toUpperCase()+'-40',size:'40',color:'Đen',stock:5},a);
 check(!!(await req('GET','/api/products/'+p.id,200)).hasVariants,'Product has SKU flag');
 check(!!(await req('GET','/api/customer/cart',200,undefined,u))[0].hasVariants,'Legacy cart detects required SKU');
 await req('PATCH',root+'products/'+p.id+'/variants/'+v.id+'/active',204,{active:false},a);
 check((await req('GET','/api/products/'+p.id+'/variants',200)).length===0,'Inactive SKU hidden');
 await req('POST','/api/orders',400,{items:[{productId:p.id,quantity:1}]},u);
 await req('PATCH',root+'products/'+p.id+'/variants/'+v.id+'/active',204,{active:true},a);
 const line=quantity=>({productId:p.id,variantId:v.id,quantity});
 order=await req('POST',root+'orders',201,{customerId:customer.id,items:[line(1)]},s);
 const edited=await req('PUT',root+'orders/'+order.id,200,{customerId:customer.id,items:[line(2)]},s);
 check(edited.id===order.id&&edited.total===200000,'Draft edit preserves ID and recalculates total');
 check((await req('GET','/api/products/'+p.id,200)).stock===5,'Draft edit does not deduct stock');
 await req('PUT',root+'orders/'+order.id,409,{customerId:customer.id,items:[line(6)]},s);
 check((await req('GET',root+'orders/'+order.id,200,undefined,s)).items[0].quantity===2,'Invalid edit preserves original items');
 await patch('orders',order.id,'confirmed',s);
 await req('PUT',root+'orders/'+order.id,409,{customerId:customer.id,items:[line(1)]},s);
 await req('POST','/api/orders/'+order.id+'/cancel',409,undefined,u);
 const warranty=await req('POST',root+'warranties',201,{orderId:order.id,productId:p.id,serial:'QA09-'+tag,months:12},a);
 await req('PATCH',root+'warranties/'+warranty.id+'/status',409,{status:'expired'},a);
 await patch('warranties',warranty.id,'processing');await patch('warranties',warranty.id,'completed');
 own=await req('POST','/api/orders',201,{items:[line(1)]},u);
 await req('PUT',root+'orders/'+own.id,409,{customerId:customer.id,items:[line(2)]},s);
 await req('POST','/api/orders/'+own.id+'/cancel',404,undefined,other);
 await req('POST','/api/orders/'+own.id+'/cancel',200,undefined,u);
 await req('POST','/api/orders/'+own.id+'/cancel',409,undefined,u);
 check((await req('GET','/api/products/'+p.id,200)).stock===3,'Customer draft cancel does not add stock');
 supplier=await req('POST',root+'suppliers',201,{name:'QA 09 supplier '+tag,phone:'0900000088'},a);
 receipt=await req('POST',root+'receipts',201,{supplierId:supplier.id,productId:p.id,variantId:v.id,quantity:1,unitCost:50000},a);
 await patch('suppliers',supplier.id,'inactive');
 await req('PATCH',root+'receipts/'+receipt.id+'/status',409,{status:'received'},a);
 await patch('receipts',receipt.id,'cancelled');
 check((await req('GET','/api/products/'+p.id,200)).stock===3,'Blocked receipt leaves stock unchanged');
 staff=await req('POST',root+'users',201,{username:'qa09_'+tag,name:'QA staff',password},a);
 await req('DELETE',root+'users/'+staff.id,403,undefined,s);
 await req('DELETE',root+'users/'+staff.id,204,undefined,a);
 await req('DELETE',root+'users/'+staff.id,404,undefined,a);
 await req('DELETE',root+'users/1',404,undefined,a);
 const contact=await req('POST','/api/customer/contacts',201,{name:person.name,email,subject:'QA 09',message:'QA message '+tag},u);
 check((await req('GET',root+'contacts',200,undefined,s)).some(x=>x.id===contact.id),'Contact visible to staff');
 await req('GET',root+'contacts',403,undefined,u);
 check(!(await req('GET','/api/customer/contacts',200,undefined,other)).some(x=>x.id===contact.id),'Contact isolated');
 }finally{
 if(a&&p)await req('DELETE',root+'products/'+p.id,204,undefined,a);
 }
 console.log('SMOKE_09_PASS='+passed);
})().catch(e=>{console.error(e.message);process.exitCode=1});

// Phase 09B-C, local database only. Test artifacts retained, product deactivated after run.
const base=process.env.SHOPGIAY_API_URL||'http://127.0.0.1:5000';
if(!/^http:\/\/(127\.0\.0\.1|localhost):\d+$/.test(base))throw Error('Local only');
const tag=Date.now().toString(36),email='qa09bc-'+tag+'@example.com',password='QaPass@123',root='/api/admin/';
let passed=0;const check=(v,l)=>{if(!v)throw Error(l);passed++;console.log('PASS '+l)};
async function req(m,p,status,data,t){
 const r=await fetch(base+p,{method:m,headers:{...(data===undefined?{}:{'Content-Type':'application/json'}),...(t?{Authorization:'Bearer '+t}:{})},body:data===undefined?undefined:JSON.stringify(data)});
 const raw=await r.text();let b;try{b=JSON.parse(raw)}catch{b=raw}
 check(r.status===status,m+' '+p+' -> '+r.status+' expected '+status);return b;
}
(async()=>{
 let a,u,p;try{
 await req('GET','/api/health',200);
 const spec=await req('GET','/openapi/v1.json',200);check(spec.components.securitySchemes.Bearer.scheme==='bearer','Swagger Bearer scheme');
 const ui=await req('GET','/swagger/index.html',200);check(ui.includes('swagger-ui'),'Swagger UI page');
 a=(await req('POST','/api/auth/login',200,{username:'admin',password:process.env.SHOPGIAY_ADMIN_PASSWORD||'Admin@123'})).token;
 await req('POST','/api/auth/register',201,{name:'QA 09BC',email,phone:'0900000088',password,address:'QA address'});
 u=(await req('POST','/api/auth/login',200,{username:email,password})).token;
 const brands=await req('GET','/api/brands',200),cats=await req('GET','/api/categories',200);
 const input={code:'QA09BC-'+tag.toUpperCase(),name:'QA 09BC '+tag,brandId:brands[0].id,categoryId:cats[0].id,price:100000,stock:4};
 const imageData='data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jPioAAAAASUVORK5CYII=';
 await req('POST',root+'products',400,{...input,imageData:'data:image/svg+xml;base64,PHN2Zz4='},a);
 await req('POST',root+'products',403,{...input,imageData},u);
 p=await req('POST',root+'products',201,{...input,imageData},a);
 check(/^\/api\/images\/[a-f0-9]{32}$/.test(p.image),'Image persisted reference');
 const pic=await fetch(base+p.image);check(pic.status===200&&pic.headers.get('content-type')==='image/png'&&Buffer.from(await pic.arrayBuffer()).equals(Buffer.from(imageData.split(',')[1],'base64')),'Uploaded image bytes roundtrip');
 await req('PUT',root+'products/'+p.id,200,{...input,image:p.image},a);
 await req('GET','/api/images/not-an-image',404);
 const path=root+'products/'+p.id+'/variants';
 const v1=await req('POST',path,201,{sku:'QA09BC-'+tag+'-40',size:'40',color:'Đen',stock:2},a),v2=await req('POST',path,201,{sku:'QA09BC-'+tag+'-41',size:'41',color:'Đen',stock:2},a);
 const order=await req('POST','/api/orders',201,{items:[{productId:p.id,variantId:v1.id,quantity:1},{productId:p.id,variantId:v2.id,quantity:2}]},u);
 const change=(k,id,status,extra={},expected=200)=>req('PATCH',root+k+'/'+id+'/status',expected,{status,...extra},a);
 await change('orders',order.id,'confirmed');
 const pay=await req('POST',root+'payments',201,{orderId:order.id,method:'cash'},a);await change('payments',pay.id,'paid');
 const ret={orderId:order.id,productId:p.id,quantity:1,reason:'QA return'};
 await req('POST',root+'returns',400,ret,a);
 await req('POST',root+'returns',400,{...ret,variantId:999999999},a);
 const r1=await req('POST',root+'returns',201,{...ret,variantId:v1.id},a);check(r1.variantId===v1.id,'Return linked SKU');
 await req('POST',root+'returns',409,{...ret,variantId:v1.id},a);
 const r2=await req('POST',root+'returns',201,{...ret,variantId:v2.id},a);
 await change('returns',r1.id,'completed',{restock:true,refundAmount:100000},409);
 await change('returns',r1.id,'approved');
 await change('returns',r1.id,'completed',{restock:true,refundAmount:100001},400);
 let complete=await change('returns',r1.id,'completed',{restock:true,refundAmount:100000});
 check(!!complete.restocked&&complete.refundAmount===100000,'Restock and manual refund recorded');
 await change('returns',r1.id,'completed',{restock:true,refundAmount:100000},409);
 let vs=await req('GET','/api/products/'+p.id+'/variants',200);
 check(vs.find(x=>x.id===v1.id).stock===2&&vs.find(x=>x.id===v2.id).stock===0,'Restock correct SKU once');
 await change('returns',r2.id,'approved');complete=await change('returns',r2.id,'completed',{restock:false,refundAmount:100000});
 check(!complete.restocked&&complete.refundAmount===100000,'Damaged stock not restocked');
 check((await req('GET','/api/products/'+p.id,200)).stock===2,'Aggregate stock correct');
 await change('payments',pay.id,'refunded',{},409);
 const w={orderId:order.id,productId:p.id,variantId:v1.id,months:12,serial:'QA09BC-'+tag};
 const warranty=await req('POST',root+'warranties',201,w,a);check(warranty.variantId===v1.id,'Warranty SKU recorded');
 await req('POST',root+'warranties',409,{...w,serial:w.serial+'2'},a);
 const moves=await req('GET',root+'inventory/movements?productId='+p.id,200,undefined,a);
 check(moves.filter(x=>x.reason.startsWith('Đổi trả')).length===1,'Single return stock movement');
 }finally{if(a&&p)await req('DELETE',root+'products/'+p.id,204,undefined,a);}
 console.log('SMOKE_09BC_PASS='+passed);
})().catch(e=>{console.error(e.message);process.exitCode=1});

// Actual local API regression; write only to the isolated QA DB.
const base=process.env.SHOPGIAY_API_URL||'http://127.0.0.1:5000';
if(!/^http:\/\/(127\.0\.0\.1|localhost):\d+$/.test(base))throw Error('Local only');
const tag=Date.now().toString(36),email='qa-fin-'+tag+'@example.com',password='QaPass@123',root='/api/admin/';let passed=0;
const check=(v,l)=>{if(!v)throw Error(l);passed++;console.log('PASS '+l)};
async function req(m,p,status,data,t){
 const r=await fetch(base+p,{method:m,headers:{...(data===undefined?{}:{'Content-Type':'application/json'}),...(t?{Authorization:'Bearer '+t}:{})},body:data===undefined?undefined:JSON.stringify(data)});
 const raw=await r.text();let b;try{b=JSON.parse(raw)}catch{b=raw}check(r.status===status,m+' '+p+' expected '+status+' got '+r.status+(r.status===status?'':' '+raw));return b;
}
(async()=>{
 check((await req('GET','/api/health',200)).environment==='test','Isolated test database');
 let a,original,p,supplier,expense;
 const today=new Date(Date.now()+7*3600000).toISOString().slice(0,10),query='?from='+today+'&to='+today;
 const settings='/api/admin/store/settings',finance=root+'reports/finance'+query;
 try{
 a=(await req('POST','/api/auth/login',200,{username:'admin',password:process.env.SHOPGIAY_ADMIN_PASSWORD||'Admin@123'})).token;
 const staff=(await req('POST','/api/auth/login',200,{username:'staff',password:process.env.SHOPGIAY_STAFF_PASSWORD||'Staff@123'})).token;
 await req('POST','/api/auth/register',201,{name:'QA Finance',email,phone:'0900000088',address:'QA address',password});
 const u=(await req('POST','/api/auth/login',200,{username:email,password})).token;
 original=await req('GET',settings,200,undefined,a);
 await req('PUT',settings,403,original,staff);await req('GET',finance,403,undefined,staff);await req('GET',finance,403,undefined,u);await req('GET',finance,401);
 await req('PUT',settings,400,{...original,bannerLink:'javascript:alert(1)'},a);
 await req('PUT',settings,400,{...original,bannerImage:'javascript:alert(1)'},a);
 await req('PUT',settings,400,{...original,email:'invalid'},a);
 const png='data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=';
 const saved=await req('PUT',settings,200,{...original,storeName:'QA Store '+tag,announcement:'QA announcement',bannerTitle:'QA banner',bannerEnabled:false,imageData:png},a);
 const pub=await req('GET','/api/store/settings',200);
 check(pub.storeName===saved.storeName&&!pub.bannerEnabled&&pub.bannerTitle==='QA banner'&&!('updatedBy' in pub),'Public settings updated without internal actor');
 check(/^\/api\/images\/[a-f0-9]{32}$/.test(pub.bannerImage)&&(await fetch(base+pub.bannerImage)).status===200,'Banner image persisted');
 await req('PUT',settings,200,original,a);
 await req('GET',root+'reports/finance?from=bad&to='+today,400,undefined,a);
 await req('GET',root+'reports/finance?from=2020-01-01&to=2026-01-01',400,undefined,a);
 const empty=await req('GET',root+'reports/finance?from=2099-12-31&to=2099-12-31',200,undefined,a);check(empty.orders===0&&empty.grossProfit===0,'Empty future report');
 const baseline=await req('GET',finance,200,undefined,a);
 const brands=await req('GET','/api/brands',200),cats=await req('GET','/api/categories',200);
 p=await req('POST',root+'products',201,{code:'FIN-'+tag.toUpperCase(),name:'QA finance '+tag,brandId:brands[0].id,categoryId:cats[0].id,price:100000,stock:0},a);
 const vs=root+'products/'+p.id+'/variants';
 const v1=await req('POST',vs,201,{sku:'FIN-'+tag+'-40',size:'40',color:'Đen',stock:0},a);
 const v2=await req('POST',vs,201,{sku:'FIN-'+tag+'-41',size:'41',color:'Đen',stock:0},a);
 supplier=await req('POST',root+'suppliers',201,{name:'QA Finance NCC '+tag,phone:'0900000088'},a);
 const change=(k,id,status,extra={})=>req('PATCH',root+k+'/'+id+'/status',200,{status,...extra},a);
 for(const [v,cost] of [[v1,60000],[v2,70000]]){const receipt=await req('POST',root+'receipts',201,{supplierId:supplier.id,productId:p.id,variantId:v.id,quantity:5,unitCost:cost},a);await change('receipts',receipt.id,'received');}
 const order=await req('POST','/api/orders',201,{items:[{productId:p.id,variantId:v1.id,quantity:1},{productId:p.id,variantId:v2.id,quantity:1}],paymentMethod:'cod'},u);
 await change('orders',order.id,'confirmed');
 const pay=await req('POST',root+'payments',201,{orderId:order.id,method:'cod'},a);await change('payments',pay.id,'paid');
 let report=await req('GET',finance,200,undefined,a);
 check(report.sales-baseline.sales===200000&&report.netCollected-baseline.netCollected===200000,'Confirmed sales and paid amount');
 check(report.knownCost-baseline.knownCost===130000&&report.unknownCostUnits===baseline.unknownCostUnits,'Exact SKU cost snapshots');
 check(report.purchases-baseline.purchases===650000,'Purchase amount separate');
 check(report.customers.buyers-baseline.customers.buyers===1&&report.customers.firstTime-baseline.customers.firstTime===1,'New buyer count');
 check(report.ranking.find(x=>x.productId===p.id)?.quantity===2,'Product ranking aggregates variants');
 const ret=await req('POST',root+'returns',201,{orderId:order.id,productId:p.id,variantId:v1.id,quantity:1,reason:'QA return'},a);
 await change('returns',ret.id,'approved');await change('returns',ret.id,'completed',{restock:true,refundAmount:100000});
 const later=await req('POST',root+'receipts',201,{supplierId:supplier.id,productId:p.id,variantId:v2.id,quantity:1,unitCost:90000},a);await change('receipts',later.id,'received');
 await req('POST',root+'expenses',400,{expenseDate:today,category:'other',amount:-1,description:'Bad expense'},a);
 await req('POST',root+'expenses',403,{expenseDate:today,category:'other',amount:20000,description:'No access'},staff);
 expense=await req('POST',root+'expenses',201,{expenseDate:today,category:'marketing',amount:20000,description:'QA cost '+tag},a);
 report=await req('GET',finance,200,undefined,a);
 check(report.knownCost-baseline.knownCost===70000,'Restock reverses cost; later receipt does not change snapshot');
 check(report.refunds-baseline.refunds===100000&&report.netSales-baseline.netSales===100000&&report.netCollected-baseline.netCollected===100000,'Refund net sales and collection');
 check(report.operatingExpenses-baseline.operatingExpenses===20000,'Expense separate');
 check(report.unknownCostUnits?report.grossProfit===null&&report.estimatedProfit===null:report.estimatedProfit===report.netSales-report.knownCost-report.operatingExpenses,'Profit is null if costs incomplete');
 const entries=await req('GET',root+'expenses'+query,200,undefined,a);check(entries.some(x=>x.id===expense.id&&!x.voidedAt),'Expense listed');
 await req('PATCH',root+'expenses/'+expense.id+'/void',204,undefined,a);
 await req('PATCH',root+'expenses/'+expense.id+'/void',409,undefined,a);
 check((await req('GET',finance,200,undefined,a)).operatingExpenses===baseline.operatingExpenses,'Void removes expense from total');
 expense=null;
 }finally{
 if(a&&original)await req('PUT',settings,200,original,a);
 if(a&&expense)await req('PATCH',root+'expenses/'+expense.id+'/void',204,undefined,a);
 if(a&&p)await req('DELETE',root+'products/'+p.id,204,undefined,a);
 if(a&&supplier)await req('PATCH',root+'suppliers/'+supplier.id+'/status',200,{status:'inactive'},a);
 }
 console.log('SMOKE_MANAGEMENT_PASS='+passed);
})().catch(e=>{console.error(e.message);process.exitCode=1});

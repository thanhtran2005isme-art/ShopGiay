/* Admin view model from API; mutation helpers call C# endpoints, not localStorage. */
(function(root){
'use strict';
const A=root.ShopApi,call=(m,p,b)=>A.request(m,'/api/admin/'+p,b,'admin'),read=p=>call('GET',p),num=A.num;
const kinds=['suppliers','receipts','payments','deliveries','warranties','returns'];
async function load(){
 const user=A.ids(await A.request('GET','/api/auth/me',undefined,'admin'));
 if(!['admin','staff'].includes(user.role))throw Error('Không có quyền quản trị.');
 const [products,brands,categories,customers,orders,movements,users,contacts,...operations]=await Promise.all([A.products('admin'),A.request('GET','/api/brands'),A.request('GET','/api/categories'),read('customers'),A.orders('admin'),read('inventory/movements'),user.role==='admin'?read('users'):Promise.resolve([user]),read('contacts'),...kinds.map(read)]);
 const variants={};for(let i=0;i<products.length;i+=8){await Promise.all(products.slice(i,i+8).map(async p=>{variants[p.id]=await A.variants(p.id,'admin')}));}
 return {version:1,current:user,products,brands:brands.map(x=>x.name),types:categories.map(x=>x.name),brandRows:brands.map(A.ids),categoryRows:categories.map(A.ids),customers:customers.map(A.ids),orders,movements:movements.map(A.ids),users:users.map(A.ids),contacts:contacts.map(A.ids),variants,operations:Object.fromEntries(kinds.map((k,i)=>[k,operations[i].map(A.ids)]))};
}
function product(d,u,x,id){if(x.image?.startsWith('data:image/'))x={...x,image:'',imageData:x.image};return call(id?'PUT':'POST','products'+(id?'/'+id:''),{...x,brandId:num(d.brandRows.find(b=>b.name===x.brand)?.id),categoryId:num(d.categoryRows.find(b=>b.name===x.type)?.id),price:num(x.price),stock:num(x.stock??d.products.find(p=>p.id===id)?.stock??0)});}
function category(d,u,kind,name,remove){const path=kind==='brands'?'brands':'categories';if(remove){const row=(kind==='brands'?d.brandRows:d.categoryRows).find(x=>x.name===name);return call('DELETE',path+'/'+row.id);}return call('POST',path,{name});}
function renameCategory(d,u,kind,oldName,name){const path=kind==='brands'?'brands':'categories';const row=(kind==='brands'?d.brandRows:d.categoryRows).find(x=>x.name===oldName);return call('PUT',path+'/'+row.id,{name});}
function operation(k,x,id){const body={...x};for(const key of ['supplierId','productId','orderId','variantId','quantity','unitCost','months'])if(key in body)body[key]=num(body[key]);if(['receipts','warranties','returns'].includes(k)&&String(x.productId).includes(':')){const [p,v]=String(x.productId).split(':');body.productId=Number(p);body.variantId=Number(v);}if(k==='deliveries'&&!body.address)delete body.address;return call(id?'PUT':'POST',k+(id?'/'+id:''),body);}
function options(d,activeOnly=false){return d.products.filter(p=>!activeOnly||p.active).flatMap(p=>{const v=d.variants[p.id]||[];return v.length?v.filter(x=>!activeOnly||x.active).map(x=>[A.lineKey(p.id,x.id),p.code+' · '+p.name+' · '+x.size+' / '+x.color+' · Còn '+x.stock]):[[p.id,p.code+' · '+p.name+' · Còn '+p.stock]]});}
root.AdminApi={load,call,product,category,renameCategory,operation,options,
 customer:(d,u,x,id)=>call(id?'PUT':'POST','customers'+(id?'/'+id:''),x),
 order:(d,u,customerId,lines,id)=>call(id?'PUT':'POST','orders'+(id?'/'+id:''),{customerId:num(customerId),items:lines.map(i=>A.line(i.productId,i.quantity))}),
 transition:(d,u,id,status)=>call('PATCH','orders/'+id+'/status',{status}),
 stock:(d,u,key,quantity,reason)=>call('POST','inventory/import',{...A.line(key,quantity),reason}),
 account:(d,u,x)=>call('POST','users',x),editAccount:(d,u,id,x)=>call('PUT','users/'+id,x),toggleAccount:(d,u,id)=>call('PATCH','users/'+id+'/active',{active:!d.users.find(x=>x.id===id).active}),
 deleteAccount:(d,u,id)=>call('DELETE','users/'+id),
 change:(k,id,status,extra={})=>call('PATCH',k+'/'+id+'/status',{status,...extra})
};
})(window);

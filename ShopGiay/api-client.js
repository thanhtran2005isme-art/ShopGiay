/* HTTP only. Session tokens isolated by role and browser tab; no business data in localStorage. */
(function(root){
'use strict';
const keys={admin:'shopgiay-api-admin-v1',customer:'shopgiay-api-customer-v1'};
const get=role=>sessionStorage.getItem(keys[role]);
const set=(role,token)=>token?sessionStorage.setItem(keys[role],token):sessionStorage.removeItem(keys[role]);
async function request(method,path,data,role){
 const token=role&&get(role);
 if(role&&!token)throw Object.assign(new Error('Vui lòng đăng nhập.'),{status:401});
 let response;
 try{response=await fetch('http://'+location.hostname+':5000'+path,{method,cache:'no-store',headers:{...(data===undefined?{}:{'Content-Type':'application/json'}),...(token?{Authorization:'Bearer '+token}:{})},body:data===undefined?undefined:JSON.stringify(data),signal:AbortSignal.timeout(15000)});}catch(e){throw new Error('Không thể kết nối Backend C# (cổng 5000). Kiểm tra server rồi thử lại.');}
 const raw=await response.text();let body=null;try{body=raw?JSON.parse(raw):null}catch{body=null}
 if(!response.ok){if(response.status===401&&role)set(role,null);const e=new Error(body?.title||body?.detail||({401:'Phiên đăng nhập không hợp lệ.',403:'Không có quyền.',404:'Không tìm thấy dữ liệu.',409:'Dữ liệu xung đột.',429:'Quá nhiều yêu cầu. Thử lại sau.'}[response.status])||'HTTP '+response.status);e.status=response.status;e.fields=body?.errors;throw e;}
 return body;
}
const api={get,set,request};
api.login=async(role,username,password)=>{const data=await request('POST','/api/auth/login',{username,password});if(role==='admin'?!['admin','staff'].includes(data.user.role):data.user.role!=='customer')throw new Error('Tài khoản không thuộc khu vực đăng nhập này.');set(role,data.token);return ids(data.user);};
api.logout=async role=>{try{if(get(role))await request('POST','/api/auth/logout',undefined,role);}finally{set(role,null);}};
function ids(row){const r={...row};for(const k of Object.keys(r)){if((k==='id'||k.endsWith('Id'))&&r[k]!=null)r[k]=String(r[k]);}if('active'in r)r.active=!!r.active;return r;}
api.ids=ids;
api.products=async role=>{let rows=[],page=1;for(;;){const v=await request('GET',(role?'/api/admin/products':'/api/products')+'?page='+page+'&pageSize=100',undefined,role);rows.push(...v.items.map(ids));if(rows.length>=v.total||!v.items.length)return rows;page++;if(page>100)throw Error('Danh sách vượt giới hạn tải giao diện.');}};
api.order=o=>({...ids(o),shipping:{name:o.name,phone:o.phone,email:o.email,address:o.address},items:(o.items||[]).map(ids)});
api.orders=async role=>{const path=role==='admin'?'/api/admin/orders':'/api/orders';const list=await request('GET',path,undefined,role);let result=[];for(let i=0;i<list.length;i+=8)result.push(...await Promise.all(list.slice(i,i+8).map(async o=>api.order(await request('GET',path+'/'+o.id,undefined,role)))));return result;};
api.variants=async(productId,role)=> (await request('GET',(role?'/api/admin/products/':'/api/products/')+productId+'/variants',undefined,role)).map(ids);
api.num=v=>v===null||v===undefined||v===''?null:Number(v);
api.line=(key,quantity)=>{const [p,v]=String(key).split(':');return {productId:Number(p),variantId:v?Number(v):null,quantity:Number(quantity)};};
api.lineKey=(p,v)=>String(p)+(v?':'+v:'');
api.imageUrl=value=>typeof value==='string'&&/^\/api\/images\/[a-f0-9]{32}$/.test(value)?'http://'+location.hostname+':5000'+value:null;
root.ShopApi=api;
})(window);

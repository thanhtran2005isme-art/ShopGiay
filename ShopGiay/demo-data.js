/* Dữ liệu giả lập để trình diễn UI. Không tự thay dữ liệu đang sử dụng. */
(function(root){
  const S=typeof module!=='undefined'?require('./store.js'):root.ShoeStore;
  function create(){
    const db=S.seed();
    const extra=[
      ['ST003','Stride Trail Explorer','Stride','Sneaker',1560000,14],
      ['US002','UrbanStep Derby','UrbanStep','Sneaker',1120000,9],
      ['PR003','PeakRun City Walk','PeakRun','Giày công sở',450000,18],
      ['FM002','Forma Vintage Canvas','Forma','Sneaker',980000,11],
      ['CL002','Courtline Office','Courtline','Giày công sở',1090000,7],
      ['ST004','Stride Smart Casual','Stride','Giày công sở',520000,16],
      ['US003','UrbanStep Loafer','UrbanStep','Giày công sở',870000,6],
      ['PR004','PeakRun Pastel','PeakRun','Giày thể thao',280000,22],
      ['FM003','Forma Street Mid','Forma','Sneaker',720000,10],
      ['CL003','Courtline Signature','Courtline','Sneaker',1890000,4],
      ['PR005','PeakRun Basic','PeakRun','Giày thể thao',65000,0]
    ];
    extra.forEach(([code,name,brand,type,price,stock],i)=>db.products.push({id:'p'+(i+8),code,name,brand,type,price,stock,active:true,description:'Sản phẩm mẫu phục vụ kiểm thử và bảo vệ đồ án.'}));
    ['Chi','Dũng','Hà','Linh','Minh','Ngọc','Phúc','Trang'].forEach((name,i)=>db.customers.push({id:'c'+(i+3),name:'Khách hàng mẫu '+name,phone:'09000000'+String(i+3).padStart(2,'0'),email:'demo'+(i+3)+'@example.com',address:'Địa chỉ giả lập '+(i+3)}));
    const anchor=new Date();anchor.setUTCHours(3,0,0,0);
    for(let i=0;i<18;i++){
      const productId=['p1','p2','p6','p8','p9','p10'][i%6];
      const order=S.order(db,'u1','c'+(i%10+1),[{productId,quantity:i%3===0?2:1}]);
      const stamp=new Date(anchor.getTime()-(i%7)*86400000).toISOString();
      order.createdAt=stamp;
      if(i<14){
        S.transition(db,'u1',order.id,'confirmed');order.confirmedAt=stamp;
        if(i>=10)S.transition(db,'u1',order.id,'cancelled');
      }
      db.movements.filter(m=>m.reason.includes(order.code)).forEach(m=>m.createdAt=stamp);
    }
    const {users,...business}=db;
    return business;
  }
  const api={create};
  if(typeof module!=='undefined')module.exports=api;else root.ShoeDemo=api;
})(typeof window!=='undefined'?window:globalThis);

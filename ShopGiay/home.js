'use strict';
(async () => {
  const SF = window.ShoeStorefront;
  await SF.ready;
  const root = document.getElementById('products');
  const input = document.getElementById('search-products');
  const list = document.getElementById('category-list');
  const count = document.getElementById('product-count');
  const clear = document.getElementById('clear-filters');
  const escape = SF.esc;

  // Đồng bộ badge giỏ hàng, yêu thích, trạng thái đăng nhập khách và footer chuẩn.
  SF.initShell({ activeNav: 'collection', showSearch: true, customSearch: true });

  let products = [];
  let category = '';
  let page = 1;
  const pageSize = 12;
  const brand = document.getElementById('filter-brand');
  const price = document.getElementById('filter-price');
  const sort = document.getElementById('filter-sort');
  const pagination = document.getElementById('catalog-pagination');
  const fold = value => String(value ?? '').normalize('NFD').replace(/[\u0300-\u036f]/g,'').replace(/[đĐ]/g,'d').toLocaleLowerCase('vi');
  const bands = {under500:p=>p<500000,'500to1000':p=>p>=500000&&p<1000000,'1000to2000':p=>p>=1000000&&p<2000000,over2000:p=>p>=2000000};
  try {
    const db = SF.readStore(false);
    if (!Array.isArray(db.products)) throw Error();
    products = db.products.filter(p => p.active);
  } catch {
    root.innerHTML = '<p class="empty-products">Không thể tải sản phẩm. Hãy kiểm tra dữ liệu cửa hàng.</p>';
    return;
  }

  const initialQuery = SF.getParam('q');
  if (initialQuery) input.value = initialQuery;

  const types = [...new Set(products.map(p => p.type).filter(Boolean))];
  types.forEach(type => {
    const button = document.createElement('button');
    button.type = 'button';
    button.dataset.category = type;
    button.textContent = type;
    list.append(button);
  });

  [...new Set(products.map(p=>p.brand).filter(Boolean))].sort((a,b)=>a.localeCompare(b,'vi')).forEach(name=>brand.add(new Option(name,name)));
  if(types.includes(SF.getParam('category')))category=SF.getParam('category');
  for(const [el,key] of [[brand,'brand'],[price,'price'],[sort,'sort']]){
    const value=SF.getParam(key);if([...el.options].some(o=>o.value===value))el.value=value;
  }
  page=Math.max(1,Number.parseInt(SF.getParam('page'),10)||1);
  function render() {
    const query = fold(input.value.trim());
    const result = products.filter(p =>
      (!category || p.type === category) &&
      (!brand.value || p.brand === brand.value) &&
      (!price.value || bands[price.value]?.(Number(p.price))) &&
      [p.name, p.code, p.brand,p.type].some(v => fold(v).includes(query))
    );
    if(sort.value==='price-asc')result.sort((a,b)=>a.price-b.price);
    if(sort.value==='price-desc')result.sort((a,b)=>b.price-a.price);
    if(sort.value==='name-asc')result.sort((a,b)=>a.name.localeCompare(b.name,'vi'));
    if(sort.value==='newest')result.sort((a,b)=>Number(b.id)-Number(a.id));
    const pages=Math.max(1,Math.ceil(result.length/pageSize));
    page=Math.min(Math.max(1,page),pages);
    const visible=result.slice((page-1)*pageSize,page*pageSize);
    const params=new URLSearchParams(location.search);
    for(const [k,v] of Object.entries({q:input.value.trim(),category,brand:brand.value,price:price.value,sort:sort.value,page:page>1?String(page):''})){
      if(v)params.set(k,v);else params.delete(k);
    }
    const qs=params.toString();
    history.replaceState(null,'',location.pathname+(qs?'?'+qs:'')+location.hash);
    pagination.hidden=pages<=1;
    pagination.innerHTML=pages<=1?'':`<button type="button" data-page="${page-1}" ${page===1?'disabled':''}>← Trước</button><span aria-live="polite">Trang ${page} / ${pages}</span><button type="button" data-page="${page+1}" ${page===pages?'disabled':''}>Sau →</button>`;
    list.querySelectorAll('button').forEach(b => {
      const selected = b.dataset.category === category;
      b.classList.toggle('selected', selected);
      b.setAttribute('aria-pressed', String(selected));
    });
    count.textContent = `${result.length} sản phẩm${category ? ' · ' + category : ''}`;
    clear.hidden = !category && !query && !brand.value && !price.value && !sort.value;
    if (!result.length) {
      root.innerHTML = '<p class="empty-products">Không tìm thấy sản phẩm phù hợp. Hãy thay đổi từ khóa hoặc bộ lọc.</p>';
      return;
    }

    const wishlistSet = new Set(SF.readWishlist());
    root.innerHTML = visible.map(p => {
      const img = SF.resolveProductImage(p);
      const wished = wishlistSet.has(p.id);
      const detailUrl = `product.html?id=${encodeURIComponent(p.id)}`;
      return `
        <article class="product-card" data-product-id="${escape(p.id)}">
          <a class="product-link" href="${detailUrl}" aria-label="Xem chi tiết ${escape(p.name)}">
            <div class="product-image">
              <span class="product-tag">${escape(p.brand)}</span>
              <img src="${escape(img.src)}" data-fallback="${escape(img.fallback)}" alt="${escape(img.alt)}" width="640" height="640" loading="lazy" decoding="async">
            </div>
          </a>
          <div class="product-info">
            <small>${escape(p.type)}</small>
            <h3><a href="${detailUrl}">${escape(p.name)}</a></h3>
            <div class="product-bottom">
              <strong>${SF.money(p.price)}</strong>
              <span class="${p.stock > 0 ? 'in-stock' : 'sold-out'}">${p.stock <= 0 ? 'Hết hàng' : p.hasVariants ? 'Xem size / màu' : 'Còn hàng'}</span>
            </div>
            <div class="product-card-footer">
              <a class="product-detail-link" href="${detailUrl}" data-testid="product-detail-link-${escape(p.id)}">Xem chi tiết →</a>
              <button type="button" class="wish-icon-btn" data-wish-toggle="${escape(p.id)}" aria-pressed="${wished}" aria-label="${wished ? 'Bỏ yêu thích ' : 'Thêm yêu thích '}${escape(p.name)}">
                <svg viewBox="0 0 24 24" fill="none" aria-hidden="true"><path d="M12 20.5s-7.5-4.8-9.3-9.3C1.4 7.8 3.6 4.5 7 4.5c2 0 3.7 1.1 5 2.8 1.3-1.7 3-2.8 5-2.8 3.4 0 5.6 3.3 4.3 6.7-1.8 4.5-9.3 9.3-9.3 9.3z"/></svg>
              </button>
            </div>
          </div>
        </article>`;
    }).join('');
  }

  list.addEventListener('click', e => {
    const b = e.target.closest('button[data-category]');
    if (!b) return;
    category = b.dataset.category;page=1;
    render();
    document.getElementById('san-pham').scrollIntoView({ behavior: 'smooth' });
  });

  document.getElementById('search-form').addEventListener('submit', e => {
    e.preventDefault();page=1;
    render();
    document.getElementById('san-pham').scrollIntoView({ behavior: 'smooth' });
  });

  input.addEventListener('input',()=>{page=1;render();});
  [brand,price,sort].forEach(el=>el.addEventListener('change',()=>{page=1;render();}));
  pagination.addEventListener('click',e=>{const b=e.target.closest('[data-page]');if(!b||b.disabled)return;page=Number(b.dataset.page);render();document.getElementById('san-pham').scrollIntoView({behavior:'smooth'});});

  clear.addEventListener('click', () => {
    category = '';page=1;
    input.value = '';brand.value='';price.value='';sort.value='';
    render();
    input.focus();
  });

  root.addEventListener('click', async e => {
    const btn = e.target.closest('[data-wish-toggle]');
    if (!btn) return;
    const pid = btn.dataset.wishToggle;
    if(btn.disabled)return;btn.disabled=true;
    try{await SF.toggleWishlist(pid);render();}catch(err){alert(err.message);}finally{btn.disabled=false;}
  });

  window.addEventListener('storage', e => {
    if (e.key === SF.KEYS.store || e.key === SF.KEYS.wishlist) {
      try {
        const db = SF.readStore(false);
        if (Array.isArray(db.products)) products = db.products.filter(p => p.active);
        render();
      } catch { /* ignore */ }
    }
  });

  render();
})();

// FastFoodHub Client Application Core Service
let activeCategoryId = null;
let currentSearchQuery = '';
let currentMenuPage = 1;
const menuPageSize = 8;
let lastCartData = null; // Stored locally to render invoice details upon checkout

// Switch View Router
function showView(viewName) {
    // Hide all views
    const views = document.querySelectorAll('.app-view');
    views.forEach(v => v.classList.add('d-none'));

    // Remove active class from nav links
    const navLinks = document.querySelectorAll('.navbar-nav .nav-link');
    navLinks.forEach(l => l.classList.remove('active'));

    // Show selected view
    const targetView = document.getElementById(`view-${viewName}`);
    if (targetView) {
        targetView.classList.remove('d-none');
    }

    // Set active nav link
    const activeNav = document.getElementById(`nav-${viewName}`);
    if (activeNav) activeNav.classList.add('active');

    // Dynamic main container width adjustment (wider for admin)
    const mainEl = document.querySelector('main');
    if (mainEl) {
        if (viewName === 'admin') {
            mainEl.classList.remove('container');
            mainEl.classList.add('container-fluid', 'px-md-5');
        } else {
            mainEl.classList.remove('container-fluid', 'px-md-5');
            mainEl.classList.add('container');
        }
    }

    // Trigger data loading depending on view
    if (viewName === 'home') {
        // Home view is mostly static and testimonials are pre-rendered
    } else if (viewName === 'about') {
        // About view static content
    } else if (viewName === 'menu') {
        loadMenuCategories();
        loadMenuProducts();
    } else if (viewName === 'cart') {
        loadCart();
    } else if (viewName === 'profile') {
        if (!currentToken) {
            showToast('Vui lòng đăng nhập để xem trang cá nhân.', 'warning');
            showView('home');
            // Show auth modal automatically
            new bootstrap.Modal(document.getElementById('authModal')).show();
            return;
        }
        loadProfile();
        loadOrderHistory();
    } else if (viewName === 'admin') {
        if (!currentToken || !currentUser || currentUser.role !== 'Admin') {
            showToast('Không có quyền truy cập trang quản trị.', 'danger');
            showView('home');
            return;
        }
        showAdminTab('dashboard');
    }
}

// ----------------------------------------------------
// 1. MENU & PRODUCTS (CUSTOMER)
// ----------------------------------------------------
async function loadMenuCategories() {
    try {
        const response = await fetch(`${API_BASE_URL}/menu/categories`);
        if (response.ok) {
            const categories = await response.json();
            const container = document.getElementById('categoryFilterContainer');
            
            // Keep the "All" button
            container.innerHTML = `<button class="btn btn-outline-warning btn-sm rounded-pill px-3 ${activeCategoryId === null ? 'active' : ''}" onclick="filterCategory(null)">Tất cả</button>`;
            
            categories.forEach(cat => {
                if (cat.isActive) {
                    container.innerHTML += `
                        <button class="btn btn-outline-warning btn-sm rounded-pill px-3 ${activeCategoryId === cat.categoryId ? 'active' : ''}" onclick="filterCategory(${cat.categoryId})">
                            ${cat.name}
                        </button>
                    `;
                }
            });
        }
    } catch (error) {
        console.error(error);
    }
}

async function loadMenuProducts() {
    let url = `${API_BASE_URL}/menu/products?page=${currentMenuPage}&pageSize=${menuPageSize}`;
    if (activeCategoryId) url += `&categoryId=${activeCategoryId}`;
    if (currentSearchQuery) url += `&searchKeyword=${encodeURIComponent(currentSearchQuery)}`;

    try {
        // Fetch cart items first if user is logged in
        let cartItemsMap = {};
        if (currentToken && currentUser && currentUser.role === 'Customer') {
            try {
                const cartResponse = await fetch(`${API_BASE_URL}/cart`, {
                    method: 'GET',
                    headers: getHeaders()
                });
                if (cartResponse.ok) {
                    const cartData = await cartResponse.json();
                    if (cartData && cartData.items) {
                        cartData.items.forEach(item => {
                            cartItemsMap[item.productId] = item.quantity || 0;
                        });
                    }
                }
            } catch (e) {
                console.error('Error fetching cart for stock display:', e);
            }
        }

        const response = await fetch(url);
        if (response.ok) {
            const result = await response.json();
            const productsList = result.products || result.items || [];
            const grid = document.getElementById('productsGrid');
            grid.innerHTML = '';

            if (productsList.length === 0) {
                grid.innerHTML = `
                    <div class="col-12 text-center my-5 text-muted">
                        <i class="fa-solid fa-face-frown fs-1 mb-3"></i>
                        <p class="fs-5">Không tìm thấy món ăn nào phù hợp.</p>
                    </div>
                `;
                document.getElementById('productsPagination').innerHTML = '';
                return;
            }

            productsList.forEach(p => {
                // Adjust quantity based on what's already in the cart
                const cartQty = cartItemsMap[p.productId] || 0;
                const displayQty = Math.max(0, p.quantity - cartQty);

                // Generate rating stars
                const rating = p.averageRating || 0;
                let starsHtml = '';
                for (let i = 1; i <= 5; i++) {
                    if (i <= Math.round(rating)) {
                        starsHtml += '<i class="fa-solid fa-star rating-stars"></i>';
                    } else {
                        starsHtml += '<i class="fa-regular fa-star rating-stars"></i>';
                    }
                }

                const ratingText = rating > 0 ? `<small class="text-warning fw-bold ms-1">${rating}/5</small>` : '<small class="text-muted ms-1">(Chưa đánh giá)</small>';

                const imgUrl = p.imageUrl || 'https://images.unsplash.com/photo-1568901346375-23c9450c58cd?q=80&w=300&auto=format&fit=crop';
                
                const addCartBtn = displayQty > 0 
                    ? `<button class="btn btn-warning w-100 rounded-pill mt-3 py-2 fw-bold" id="btn-add-to-cart-${p.productId}" onclick="addToCart(${p.productId})"><i class="fa-solid fa-cart-plus me-1"></i> Thêm vào giỏ</button>`
                    : `<button class="btn btn-secondary w-100 rounded-pill mt-3 py-2 fw-bold" id="btn-add-to-cart-${p.productId}" disabled>Hết hàng</button>`;

                grid.innerHTML += `
                    <div class="col">
                        <div class="card product-card bg-glass border-0 text-light p-3">
                            <div class="product-image-container mb-3" onclick="openProductDetail(${p.productId})">
                                <img src="${imgUrl}" class="product-image" alt="${p.name}">
                            </div>
                            <div class="d-flex justify-content-between align-items-center mb-1">
                                <h5 class="fw-bold mb-0 text-truncate" style="max-width: 70%;" onclick="openProductDetail(${p.productId})">${p.name}</h5>
                                <span class="badge bg-secondary small">${p.categoryName}</span>
                            </div>
                            <div class="d-flex align-items-center mb-2">
                                ${starsHtml} ${ratingText}
                            </div>
                            <p class="text-muted small text-truncate-2 mb-3" style="height: 38px; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden;">
                                ${p.description || 'Hương vị thơm ngon, chế biến sạch sẽ và hấp dẫn từ FastFoodHub.'}
                            </p>
                            <div class="d-flex justify-content-between align-items-center mt-auto">
                                <span class="fs-5 fw-bold text-warning">${p.price.toLocaleString('vi-VN')} đ</span>
                                <small class="text-muted" id="product-stock-${p.productId}">Kho: ${displayQty}</small>
                            </div>
                            ${addCartBtn}
                        </div>
                    </div>
                `;
            });

            renderPagination(result.totalPages);
        }
    } catch (error) {
        console.error(error);
        showToast('Không thể kết nối lấy dữ liệu món ăn.', 'danger');
    }
}

function filterCategory(catId) {
    activeCategoryId = catId;
    currentMenuPage = 1;
    loadMenuCategories();
    loadMenuProducts();
}

function onSearchInput() {
    currentSearchQuery = document.getElementById('searchProductInput').value;
    currentMenuPage = 1;
    loadMenuProducts();
}

function renderPagination(totalPages) {
    const pag = document.getElementById('productsPagination');
    pag.innerHTML = '';

    if (totalPages <= 1) return;

    // Previous button
    pag.innerHTML += `
        <li class="page-item ${currentMenuPage === 1 ? 'disabled' : ''}">
            <a class="page-link" href="#" onclick="changePage(${currentMenuPage - 1})"><i class="fa-solid fa-angle-left"></i></a>
        </li>
    `;

    for (let i = 1; i <= totalPages; i++) {
        pag.innerHTML += `
            <li class="page-item ${currentMenuPage === i ? 'active' : ''}">
                <a class="page-link" href="#" onclick="changePage(${i})">${i}</a>
            </li>
        `;
    }

    // Next button
    pag.innerHTML += `
        <li class="page-item ${currentMenuPage === totalPages ? 'disabled' : ''}">
            <a class="page-link" href="#" onclick="changePage(${currentMenuPage + 1})"><i class="fa-solid fa-angle-right"></i></a>
        </li>
    `;
}

function changePage(page) {
    event.preventDefault();
    currentMenuPage = page;
    loadMenuProducts();
}

// ----------------------------------------------------
// 2. PRODUCT DETAILS & REVIEWS
// ----------------------------------------------------
async function openProductDetail(id) {
    try {
        const response = await fetch(`${API_BASE_URL}/menu/products?pageSize=200`);
        if (response.ok) {
            const data = await response.json();
            const productsList = data.products || data.items || [];
            const p = productsList.find(item => item.productId === id);
            
            if (p) {
                // Adjust quantity in modal based on cart quantity as well
                let cartQty = 0;
                if (currentToken && currentUser && currentUser.role === 'Customer') {
                    try {
                        const cartResponse = await fetch(`${API_BASE_URL}/cart`, {
                            method: 'GET',
                            headers: getHeaders()
                        });
                        if (cartResponse.ok) {
                            const cartData = await cartResponse.json();
                            const cartItem = cartData.items.find(item => item.productId === id);
                            if (cartItem) cartQty = cartItem.quantity || 0;
                        }
                    } catch (e) {
                        console.error('Error fetching cart in product details modal:', e);
                    }
                }
                const displayQty = Math.max(0, p.quantity - cartQty);

                document.getElementById('detailProductName').textContent = p.name;
                document.getElementById('detailProductImage').src = p.imageUrl || 'https://images.unsplash.com/photo-1568901346375-23c9450c58cd?q=80&w=300&auto=format&fit=crop';
                document.getElementById('detailProductPrice').textContent = `${p.price.toLocaleString('vi-VN')} đ`;
                document.getElementById('detailProductQuantity').textContent = `${displayQty} món`;
                document.getElementById('detailProductDescription').textContent = p.description || 'Hương vị thơm ngon vô cùng.';

                const rating = p.averageRating || 0;
                document.getElementById('detailAverageRating').innerHTML = rating > 0 
                    ? `<i class="fa-solid fa-star text-warning"></i> ${rating} / 5`
                    : 'Chưa có đánh giá';

                // Load Reviews list
                loadReviews(id);

                // Show write review card if user is logged in
                const reviewCard = document.getElementById('writeReviewCard');
                if (currentToken) {
                    reviewCard.classList.remove('d-none');
                    document.getElementById('reviewProductId').value = id;
                    document.getElementById('reviewForm').reset();
                } else {
                    reviewCard.classList.add('d-none');
                }

                const modal = new bootstrap.Modal(document.getElementById('productDetailModal'));
                modal.show();
            }
        }
    } catch (error) {
        console.error(error);
    }
}

async function loadReviews(productId) {
    const list = document.getElementById('reviewsList');
    list.innerHTML = '<p class="text-muted small">Đang tải bình luận...</p>';

    try {
        const response = await fetch(`${API_BASE_URL}/products/${productId}/reviews`);
        if (response.ok) {
            const reviews = await response.json();
            list.innerHTML = '';

            if (reviews.length === 0) {
                list.innerHTML = '<p class="text-muted small">Món ăn này chưa có đánh giá nào. Hãy là người mua đầu tiên đánh giá!</p>';
                return;
            }

            reviews.forEach(r => {
                let stars = '';
                for (let i = 1; i <= 5; i++) {
                    stars += i <= r.rating ? '★' : '☆';
                }
                const date = new Date(r.createdDate).toLocaleDateString('vi-VN');

                list.innerHTML += `
                    <div class="border-bottom border-secondary pb-2 mb-2">
                        <div class="d-flex justify-content-between align-items-center mb-1">
                            <span class="fw-bold small text-warning">${r.customerName || 'Khách hàng'}</span>
                            <small class="text-muted">${date}</small>
                        </div>
                        <div class="text-warning small mb-1">${stars}</div>
                        <p class="small text-light-sub mb-0">${r.comment}</p>
                    </div>
                `;
            });
        }
    } catch (error) {
        console.error(error);
        list.innerHTML = '<p class="text-danger small">Lỗi tải bình luận.</p>';
    }
}

async function submitReview(event) {
    event.preventDefault();
    const productId = parseInt(document.getElementById('reviewProductId').value);
    const rating = parseInt(document.getElementById('reviewRating').value);
    const comment = document.getElementById('reviewComment').value;

    try {
        const response = await fetch(`${API_BASE_URL}/reviews`, {
            method: 'POST',
            headers: getHeaders(),
            body: JSON.stringify({ productId, rating, comment })
        });

        if (response.ok) {
            showToast('Đánh giá món ăn thành công!', 'success');
            document.getElementById('reviewForm').reset();
            // Reload reviews and menu
            loadReviews(productId);
            loadMenuProducts();
        } else {
            const data = await response.json();
            showToast(data.message || 'Bạn chỉ có thể đánh giá sản phẩm đã từng đặt mua thành công.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

// ----------------------------------------------------
// 3. CART MANAGEMENT (CUSTOMER)
// ----------------------------------------------------
async function loadCartBadge() {
    if (!currentToken || (currentUser && currentUser.role === 'Admin')) {
        document.getElementById('cartBadge').classList.add('d-none');
        return;
    }
    try {
        const response = await fetch(`${API_BASE_URL}/cart`, {
            method: 'GET',
            headers: getHeaders()
        });
        if (response.ok) {
            const data = await response.json();
            const badge = document.getElementById('cartBadge');
            const totalCount = data.items.reduce((sum, item) => sum + (item.quantity || 0), 0);
            
            if (totalCount > 0) {
                badge.textContent = totalCount;
                badge.classList.remove('d-none');
            } else {
                badge.classList.add('d-none');
            }
        }
    } catch (error) {
        console.error(error);
    }
}

async function loadCart() {
    if (!currentToken || (currentUser && currentUser.role === 'Admin')) {
        const tbody = document.getElementById('cartTableBody');
        tbody.innerHTML = '<tr><td colspan="5" class="text-center text-muted p-5">Tài khoản Quản trị viên không sử dụng giỏ hàng.</td></tr>';
        document.getElementById('cartSubtotal').textContent = '0 đ';
        document.getElementById('cartGrandTotal').textContent = '0 đ';
        return;
    }

    try {
        const response = await fetch(`${API_BASE_URL}/cart`, {
            method: 'GET',
            headers: getHeaders()
        });

        if (response.ok) {
            const data = await response.json();
            lastCartData = data; // Cache details to populate invoice
            const tbody = document.getElementById('cartTableBody');
            tbody.innerHTML = '';

            if (data.items.length === 0) {
                tbody.innerHTML = '<tr><td colspan="5" class="text-center text-muted p-5"><i class="fa-solid fa-cart-flatbed fs-2 mb-3"></i><p>Giỏ hàng trống. Hãy chọn vài món ăn từ Menu!</p></td></tr>';
                document.getElementById('cartSubtotal').textContent = '0 đ';
                document.getElementById('cartGrandTotal').textContent = '0 đ';
                document.getElementById('discountSummaryRow').classList.add('d-none');
                return;
            }

            data.items.forEach(item => {
                const prod = item.product;
                if (!prod) return;

                const imgUrl = prod.imageUrl || 'https://images.unsplash.com/photo-1568901346375-23c9450c58cd?q=80&w=300&auto=format&fit=crop';
                const totalPrice = (prod.price * item.quantity).toLocaleString('vi-VN') + ' đ';

                tbody.innerHTML += `
                    <tr id="cart-item-${item.productId}">
                        <td>
                            <div class="d-flex align-items-center gap-3">
                                <img src="${imgUrl}" style="width: 50px; height: 50px; object-fit: cover;" class="rounded">
                                <b>${prod.name}</b>
                            </div>
                        </td>
                        <td>${prod.price.toLocaleString('vi-VN')} đ</td>
                        <td>
                            <input type="number" class="form-control form-control-sm bg-dark border-secondary text-light w-50" 
                                value="${item.quantity}" min="1" max="${prod.quantity}" 
                                onchange="updateCartQuantity(${item.productId}, this.value)">
                        </td>
                        <td class="text-end fw-bold text-warning">${totalPrice}</td>
                        <td class="text-center">
                            <button class="btn btn-sm btn-outline-danger" onclick="deleteCartItem(${item.productId})"><i class="fa-solid fa-trash"></i></button>
                        </td>
                    </tr>
                `;
            });

            // Update Summary
            document.getElementById('cartSubtotal').textContent = `${data.totalPrice.toLocaleString('vi-VN')} đ`;
            document.getElementById('cartGrandTotal').textContent = `${data.grandTotal.toLocaleString('vi-VN')} đ`;

            const discountRow = document.getElementById('discountSummaryRow');
            if (data.discountPercent > 0) {
                discountRow.classList.remove('d-none');
                document.getElementById('discountPercent').textContent = data.discountPercent;
                document.getElementById('cartDiscountAmount').textContent = `-${data.discountAmount.toLocaleString('vi-VN')} đ`;
            } else {
                discountRow.classList.add('d-none');
            }
        }
    } catch (error) {
        console.error(error);
    }
}

async function addToCart(productId) {
    if (!currentToken) {
        showToast('Vui lòng đăng nhập để thêm món vào giỏ hàng.', 'warning');
        new bootstrap.Modal(document.getElementById('authModal')).show();
        return;
    }

    try {
        const response = await fetch(`${API_BASE_URL}/cart/add`, {
            method: 'POST',
            headers: getHeaders(),
            body: JSON.stringify({ productId: productId, quantity: 1 })
        });

        const data = await response.json();

        if (response.ok) {
            showToast('Đã thêm món vào giỏ hàng!', 'success');
            loadCartBadge();
            
            // Decrement stock quantity locally in the UI
            const stockEl = document.getElementById(`product-stock-${productId}`);
            if (stockEl) {
                const currentText = stockEl.textContent;
                const match = currentText.match(/\d+/);
                if (match) {
                    let qty = parseInt(match[0]);
                    if (qty > 0) {
                        qty--;
                        stockEl.textContent = `Kho: ${qty}`;
                        
                        // If stock reaches 0, update the button to "Hết hàng" (disabled)
                        if (qty === 0) {
                            const btn = document.getElementById(`btn-add-to-cart-${productId}`);
                            if (btn) {
                                btn.className = "btn btn-secondary w-100 rounded-pill mt-3 py-2 fw-bold";
                                btn.disabled = true;
                                btn.innerHTML = "Hết hàng";
                            }
                        }
                    }
                }
            }
        } else {
            showToast(data.message || 'Không thể thêm sản phẩm.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

async function updateCartQuantity(productId, quantity) {
    const qty = parseInt(quantity);
    if (qty <= 0) {
        deleteCartItem(productId);
        return;
    }

    try {
        const response = await fetch(`${API_BASE_URL}/cart/update`, {
            method: 'PUT',
            headers: getHeaders(),
            body: JSON.stringify({ productId: productId, quantity: qty })
        });

        const data = await response.json();

        if (response.ok) {
            loadCart();
            loadCartBadge();
        } else {
            showToast(data.message || 'Không thể cập nhật số lượng.', 'danger');
            loadCart(); // Rollback UI values
        }
    } catch (error) {
        console.error(error);
        loadCart();
    }
}

async function deleteCartItem(productId) {
    if (!confirm('Bạn có muốn xóa món ăn này khỏi giỏ hàng?')) return;

    try {
        const response = await fetch(`${API_BASE_URL}/cart/remove/${productId}`, {
            method: 'DELETE',
            headers: getHeaders()
        });

        if (response.ok) {
            showToast('Đã xóa món ăn khỏi giỏ hàng.', 'success');
            loadCart();
            loadCartBadge();
        } else {
            showToast('Lỗi xóa sản phẩm khỏi giỏ hàng.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

async function applyCoupon() {
    const code = document.getElementById('couponCodeInput').value;
    if (!code) {
        showToast('Vui lòng nhập mã Coupon.', 'warning');
        return;
    }

    try {
        const response = await fetch(`${API_BASE_URL}/cart/apply-coupon`, {
            method: 'POST',
            headers: getHeaders(),
            body: JSON.stringify({ code })
        });

        const data = await response.json();

        if (response.ok) {
            showToast(`Áp dụng Coupon '${code}' thành công!`, 'success');
            loadCart();
        } else {
            showToast(data.message || 'Mã giảm giá không hợp lệ hoặc hết hạn.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

// ----------------------------------------------------
// 4. CHECKOUT (CUSTOMER)
// ----------------------------------------------------
function toggleCheckoutPaymentFields() {
    const payMode = document.querySelector('input[name="paymentMode"]:checked').value;
    const detailsContainer = document.getElementById('creditCardDetailsContainer');
    const inputs = detailsContainer.querySelectorAll('input');

    if (payMode === 'COD') {
        detailsContainer.classList.add('d-none');
        inputs.forEach(input => input.removeAttribute('required'));
    } else {
        detailsContainer.classList.remove('d-none');
        inputs.forEach(input => input.setAttribute('required', 'true'));
    }
}

async function openCheckoutModal() {
    // Check if cart is empty before opening
    const response = await fetch(`${API_BASE_URL}/cart`, {
        method: 'GET',
        headers: getHeaders()
    });

    if (response.ok) {
        const data = await response.json();
        if (data.items.length === 0) {
            showToast('Giỏ hàng trống, không thể thanh toán.', 'warning');
            return;
        }

        // Prefill delivery info from profile
        const profileRes = await fetch(`${API_BASE_URL}/user/profile`, {
            method: 'GET',
            headers: getHeaders()
        });

        if (profileRes.ok) {
            const user = await profileRes.json();
            document.getElementById('chkPayerName').value = user.name || '';
            document.getElementById('chkMobile').value = user.mobile || '';
            document.getElementById('chkAddress').value = user.address || '';
        }

        document.getElementById('checkoutAmount').textContent = `${data.grandTotal.toLocaleString('vi-VN')} đ`;
        
        // Reset card fields and tab selections
        document.getElementById('chkPayModeCard').checked = true;
        toggleCheckoutPaymentFields();

        document.getElementById('chkName').value = '';
        document.getElementById('chkCardNo').value = '';
        document.getElementById('chkExpiry').value = '';

        const modal = new bootstrap.Modal(document.getElementById('checkoutModal'));
        modal.show();
    }
}

async function processCheckout(event) {
    event.preventDefault();
    const paymentMode = document.querySelector('input[name="paymentMode"]:checked').value;
    const name = document.getElementById('chkPayerName').value;
    const mobile = document.getElementById('chkMobile').value;
    const address = document.getElementById('chkAddress').value;
    
    let cardNo = null;
    let expiryDate = null;

    if (paymentMode === 'Card') {
        cardNo = document.getElementById('chkCardNo').value;
        expiryDate = document.getElementById('chkExpiry').value;
        
        if (cardNo.length !== 16 || isNaN(cardNo)) {
            showToast('Số thẻ thanh toán phải chứa 16 chữ số.', 'warning');
            return;
        }
    }

    try {
        const response = await fetch(`${API_BASE_URL}/checkout`, {
            method: 'POST',
            headers: getHeaders(),
            body: JSON.stringify({
                name,
                cardNo,
                expiryDate,
                cvvNo: paymentMode === 'Card' ? 123 : null,
                address,
                mobile,
                paymentMode
            })
        });

        const data = await response.json();

        if (response.ok) {
            showToast('Đặt hàng thành công!', 'success');
            bootstrap.Modal.getInstance(document.getElementById('checkoutModal')).hide();
            
            // Populate invoice details and show Invoice View
            loadInvoice([data.order], data.paymentId, paymentMode, { name, mobile, address, date: new Date() });
            
            // Refresh states
            loadCartBadge();
        } else {
            showToast(data.message || 'Lỗi xử lý đặt hàng.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Thanh toán thất bại, kết nối server hỏng.', 'danger');
    }
}

// ----------------------------------------------------
// 4.5 INVOICE LOADING & PRINTING (CUSTOMER)
// ----------------------------------------------------
function loadInvoice(orders, paymentId, paymentMode, billingInfo) {
    // Set Header/Metadata
    document.getElementById('invPaymentMode').textContent = paymentMode === 'Card' ? 'Thẻ tín dụng' : 'Trả tiền khi nhận (COD)';
    document.getElementById('invCustName').textContent = billingInfo.name;
    document.getElementById('invCustMobile').textContent = billingInfo.mobile;
    document.getElementById('invCustAddress').textContent = billingInfo.address;
    document.getElementById('invPaymentId').textContent = `#${paymentId}`;
    document.getElementById('invOrderDate').textContent = billingInfo.date.toLocaleDateString('vi-VN');
    document.getElementById('invOrderNo').textContent = orders && orders.length > 0 ? orders.map(o => o.orderNo).join(', ') : '---';

    // Set invoice items rows from lastCartData cache
    const tbody = document.getElementById('invItemsBody');
    tbody.innerHTML = '';

    if (lastCartData && lastCartData.items && lastCartData.items.length > 0) {
        lastCartData.items.forEach(item => {
            const prod = item.product;
            const itemTotal = prod.price * item.quantity;
            tbody.innerHTML += `
                <tr>
                    <td><b>${prod.name}</b></td>
                    <td class="text-center">${prod.price.toLocaleString('vi-VN')} đ</td>
                    <td class="text-center">${item.quantity}</td>
                    <td class="text-end fw-bold">${itemTotal.toLocaleString('vi-VN')} đ</td>
                </tr>
            `;
        });

        document.getElementById('invSubtotal').textContent = `${lastCartData.totalPrice.toLocaleString('vi-VN')} đ`;
        
        const discRow = document.getElementById('invDiscountRow');
        if (lastCartData.discountPercent > 0) {
            discRow.classList.remove('d-none');
            document.getElementById('invDiscountPercent').textContent = lastCartData.discountPercent;
            document.getElementById('invDiscountAmount').textContent = `-${lastCartData.discountAmount.toLocaleString('vi-VN')} đ`;
        } else {
            discRow.classList.add('d-none');
        }
        document.getElementById('invGrandTotal').textContent = `${lastCartData.grandTotal.toLocaleString('vi-VN')} đ`;
    } else {
        // Fallback default
        tbody.innerHTML = '<tr><td colspan="4" class="text-center">Không tìm thấy chi tiết hóa đơn hàng.</td></tr>';
    }

    showView('invoice');
}

async function viewInvoiceFromHistory(id) {
    try {
        const response = await fetch(`${API_BASE_URL}/orders/${id}`, {
            headers: getHeaders()
        });
        if (response.ok) {
            const order = await response.json();
            
            // Prefill billing info using current profile details
            const profileRes = await fetch(`${API_BASE_URL}/user/profile`, {
                headers: getHeaders()
            });
            let profile = {};
            if (profileRes.ok) {
                profile = await profileRes.json();
            }
            
            // Populate invoice details
            document.getElementById('invPaymentMode').textContent = 'Đã hoàn tất thanh toán';
            document.getElementById('invCustName').textContent = profile.name || 'Khách hàng';
            document.getElementById('invCustMobile').textContent = profile.mobile || '---';
            document.getElementById('invCustAddress').textContent = profile.address || '---';
            document.getElementById('invPaymentId').textContent = `#${order.paymentId || '---'}`;
            
            const date = new Date(order.orderDate).toLocaleDateString('vi-VN');
            document.getElementById('invOrderDate').textContent = date;
            document.getElementById('invOrderNo').textContent = order.orderNo;
            
            // Multiple item listing
            const tbody = document.getElementById('invItemsBody');
            tbody.innerHTML = '';
            let subtotal = 0;
            if (order.items && order.items.length > 0) {
                order.items.forEach(item => {
                    tbody.innerHTML += `
                        <tr>
                            <td><b>${item.productName}</b></td>
                            <td class="text-center">${item.productPrice.toLocaleString('vi-VN')} đ</td>
                            <td class="text-center">${item.quantity}</td>
                            <td class="text-end fw-bold">${item.itemTotal.toLocaleString('vi-VN')} đ</td>
                        </tr>
                    `;
                    subtotal += item.itemTotal;
                });
            } else {
                tbody.innerHTML = '<tr><td colspan="4" class="text-center">Không có sản phẩm nào.</td></tr>';
            }
            
            document.getElementById('invSubtotal').textContent = `${subtotal.toLocaleString('vi-VN')} đ`;
            document.getElementById('invDiscountRow').classList.add('d-none');
            document.getElementById('invGrandTotal').textContent = `${(order.totalAmount || subtotal).toLocaleString('vi-VN')} đ`;
            
            showView('invoice');
        }
    } catch (error) {
        console.error(error);
        showToast('Không thể tải chi tiết hóa đơn từ máy chủ.', 'danger');
    }
}

function downloadInvoicePDF() {
    showToast("Đang chuẩn bị bản in hóa đơn. Vui lòng chọn 'Lưu dưới dạng PDF' hoặc 'Microsoft Print to PDF' ở mục Máy in.", "info");
    setTimeout(() => {
        window.print();
    }, 500);
}

// ----------------------------------------------------
// 5. PROFILE & ORDER HISTORY (CUSTOMER)
// ----------------------------------------------------
async function loadProfile() {
    try {
        const response = await fetch(`${API_BASE_URL}/user/profile`, {
            method: 'GET',
            headers: getHeaders()
        });

        if (response.ok) {
            const user = await response.json();
            document.getElementById('profileName').value = user.name || '';
            document.getElementById('profileUsername').value = user.username || '';
            document.getElementById('profileMobile').value = user.mobile || '';
            document.getElementById('profileEmail').value = user.email || '';
            document.getElementById('profileAddress').value = user.address || '';
            document.getElementById('profilePostCode').value = user.postCode || '';
        }
    } catch (error) {
        console.error(error);
    }
}

async function updateProfile(event) {
    event.preventDefault();
    const name = document.getElementById('profileName').value;
    const mobile = document.getElementById('profileMobile').value;
    const email = document.getElementById('profileEmail').value;
    const address = document.getElementById('profileAddress').value;
    const postCode = document.getElementById('profilePostCode').value;

    try {
        const response = await fetch(`${API_BASE_URL}/user/profile`, {
            method: 'PUT',
            headers: getHeaders(),
            body: JSON.stringify({ name, mobile, email, address, postCode })
        });

        if (response.ok) {
            showToast('Cập nhật trang cá nhân thành công!', 'success');
            loadProfile();
        } else {
            showToast('Lỗi cập nhật thông tin.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

async function loadOrderHistory() {
    try {
        const response = await fetch(`${API_BASE_URL}/orders/my-orders`, {
            method: 'GET',
            headers: getHeaders()
        });

        if (response.ok) {
            const orders = await response.json();
            const tbody = document.getElementById('orderHistoryTableBody');
            tbody.innerHTML = '';

            if (orders.length === 0) {
                tbody.innerHTML = '<tr><td colspan="6" class="text-center text-muted p-5">Bạn chưa mua đơn hàng nào.</td></tr>';
                return;
            }

            orders.forEach(o => {
                const date = new Date(o.orderDate).toLocaleString('vi-VN');
                const priceFormatted = o.totalAmount.toLocaleString('vi-VN') + ' đ';
                
                // Format the nested items list as "Cheese Burger (x2), Pizza (x1)"
                const itemsList = o.items && o.items.length > 0 
                    ? o.items.map(item => `${item.productName} (x${item.quantity})`).join(', ')
                    : '---';

                tbody.innerHTML += `
                    <tr>
                        <td><b class="text-warning">#${o.orderNo}</b></td>
                        <td>${date}</td>
                        <td style="max-width: 250px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;" title="${itemsList}">${itemsList}</td>
                        <td><b class="text-white">${priceFormatted}</b></td>
                        <td>
                            <span class="badge ${o.status === 'Completed' ? 'bg-success' : o.status === 'Cancelled' ? 'bg-danger' : o.status === 'Processing' ? 'bg-info' : 'bg-warning'}">${o.status}</span>
                        </td>
                        <td class="text-end">
                            <div class="d-flex gap-1 justify-content-end">
                                <button class="btn btn-sm btn-outline-warning rounded-pill px-3" onclick="viewInvoiceFromHistory(${o.orderId})"><i class="fa-solid fa-receipt me-1"></i> Hóa đơn</button>
                            </div>
                        </td>
                    </tr>
                `;
            });
        }
    } catch (error) {
        console.error(error);
    }
}

// ----------------------------------------------------
// 5.5 ABOUT US DETAIL TOGGLE
// ----------------------------------------------------
function toggleAboutDetails() {
    const details = document.getElementById('aboutDetailsPanel');
    const btn = document.getElementById('btnReadMore');
    if (details.classList.contains('d-none')) {
        details.classList.remove('d-none');
        btn.textContent = 'Thu gọn câu chuyện';
    } else {
        details.classList.add('d-none');
        btn.textContent = 'Đọc thêm câu chuyện';
    }
}

// Public Contact form submission
async function submitPublicContact(event) {
    event.preventDefault();
    const name = document.getElementById('pubContactName').value;
    const email = document.getElementById('pubContactEmail').value;
    const subject = document.getElementById('pubContactSubject').value;
    const message = document.getElementById('pubContactMessage').value;

    try {
        const response = await fetch(`${API_BASE_URL}/contact`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ name, email, subject, message })
        });

        const data = await response.json();

        if (response.ok) {
            showToast('Gửi ý kiến liên hệ thành công! Cảm ơn bạn.', 'success');
            document.getElementById('publicContactForm').reset();
        } else {
            showToast(data.message || 'Lỗi gửi ý kiến liên hệ.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

// Initialize on page load
document.addEventListener('DOMContentLoaded', () => {
    // Default load: Home
    showView('home');
    loadCartBadge();
});

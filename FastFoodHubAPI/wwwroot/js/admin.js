// FastFoodHub Admin Dashboard Service
let activeAdminTab = 'dashboard';
let revenueChartInstance = null;
let allAdminCategories = [];
let allAdminProducts = [];
let allAdminOrders = [];
let allAdminUsers = [];
let allAdminContacts = [];
let allAdminCoupons = [];
let allReportOrders = [];

// Tab switcher
function showAdminTab(tabName) {
    // Hide all tabs
    const tabs = document.querySelectorAll('.admin-tab-content');
    tabs.forEach(t => t.classList.add('d-none'));

    // Deactivate pill buttons
    const pills = document.querySelectorAll('.nav-pills btn, .nav-pills button');
    pills.forEach(p => p.classList.remove('active'));

    // Show active tab
    document.getElementById(`admin-tab-${tabName}`).classList.remove('d-none');
    
    // Set active pill
    const activePill = Array.from(document.querySelectorAll('.nav-pills button')).find(b => b.getAttribute('onclick').includes(`'${tabName}'`));
    if (activePill) activePill.classList.add('active');
    
    activeAdminTab = tabName;

    // Load tab data
    if (tabName === 'dashboard') loadRevenueReport();
    else if (tabName === 'categories') {
        clearCategoryForm();
        loadAdminCategories();
    }
    else if (tabName === 'products') {
        clearProductForm();
        loadAdminProducts();
    }
    else if (tabName === 'orders') loadAdminOrders();
    else if (tabName === 'users') loadAdminUsers();
    else if (tabName === 'contacts') loadAdminContacts();
    else if (tabName === 'coupons') loadAdminCoupons();
    else if (tabName === 'audit') loadAdminAuditLogs();
}

// ----------------------------------------------------
// 1. REVENUE REPORT TAB & DASHBOARD STATS
// ----------------------------------------------------
async function loadAdminDashboardStats() {
    try {
        // Fetch categories count
        const catRes = await fetch(`${API_BASE_URL}/admin/categories`, { headers: getHeaders() });
        if (catRes.ok) {
            const cats = await catRes.json();
            document.getElementById('adminTotalCats').textContent = cats.length;
        }

        // Fetch products count
        const prodRes = await fetch(`${API_BASE_URL}/menu/products?pageSize=1000`);
        if (prodRes.ok) {
            const data = await prodRes.json();
            const productsList = data.products || data.items || [];
            document.getElementById('adminTotalProds').textContent = productsList.length;
        }

        // Fetch orders and calculate stats
        const ordRes = await fetch(`${API_BASE_URL}/admin/orders`, { headers: getHeaders() });
        if (ordRes.ok) {
            const orders = await ordRes.json();
            allAdminOrders = orders;
            document.getElementById('adminTotalOrders').textContent = orders.length;
            
            const completed = orders.filter(o => o.status === 'Completed');
            const totalRev = completed.reduce((sum, o) => sum + (o.totalAmount || 0), 0);
            document.getElementById('adminTotalRevenue').textContent = `${totalRev.toLocaleString('vi-VN')} đ`;
        }
    } catch (error) {
        console.error(error);
    }
}

async function loadRevenueReport() {
    // Set default search dates: from 1st of month to today
    const today = new Date();
    const firstDay = new Date(today.getFullYear(), today.getMonth(), 1);
    
    document.getElementById('reportToDate').value = today.toISOString().split('T')[0];
    document.getElementById('reportFromDate').value = firstDay.toISOString().split('T')[0];
    
    searchSellingReport();
    loadAdminDashboardStats();

    try {
        const response = await fetch(`${API_BASE_URL}/report/revenue`, {
            method: 'GET',
            headers: getHeaders()
        });

        if (response.ok) {
            const data = await response.json();
            
            const labels = data.map(item => {
                const date = new Date(item.date);
                return date.toLocaleDateString('vi-VN', { day: '2-digit', month: '2-digit' });
            });
            const revenues = data.map(item => item.totalRevenue);

            if (revenueChartInstance) {
                revenueChartInstance.destroy();
            }

            const ctx = document.getElementById('revenueChart').getContext('2d');
            revenueChartInstance = new Chart(ctx, {
                type: 'line',
                data: {
                    labels: labels,
                    datasets: [{
                        label: 'Doanh thu (VND)',
                        data: revenues,
                        borderColor: '#DC2626',
                        backgroundColor: 'rgba(220, 38, 38, 0.08)',
                        borderWidth: 3,
                        tension: 0.3,
                        fill: true,
                        pointBackgroundColor: '#DC2626',
                        pointBorderColor: '#ffffff',
                        pointHoverBackgroundColor: '#DC2626',
                        pointHoverBorderColor: '#ffffff',
                        pointRadius: 6,
                        pointHoverRadius: 8
                    }]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    plugins: {
                        legend: {
                            labels: { 
                                color: '#1F2937',
                                font: {
                                    weight: 'bold',
                                    size: 12
                                }
                            }
                        }
                    },
                    scales: {
                        y: {
                            ticks: {
                                color: '#1F2937',
                                font: {
                                    weight: 'bold',
                                    size: 11
                                },
                                callback: function(value) {
                                    return value.toLocaleString('vi-VN') + ' đ';
                                }
                            },
                            grid: { color: 'rgba(0, 0, 0, 0.06)' }
                        },
                        x: {
                            ticks: { 
                                color: '#1F2937',
                                font: {
                                    weight: 'bold',
                                    size: 11
                                }
                            },
                            grid: { color: 'rgba(0, 0, 0, 0.06)' }
                        }
                    }
                }
            });
        }
    } catch (error) {
        console.error(error);
        showToast('Không thể tải báo cáo doanh thu.', 'danger');
    }
}

async function searchSellingReport() {
    const fromDateStr = document.getElementById('reportFromDate').value;
    const toDateStr = document.getElementById('reportToDate').value;
    
    if (!fromDateStr || !toDateStr) {
        showToast("Vui lòng chọn đầy đủ thời gian.", "warning");
        return;
    }
    
    const fromDate = new Date(fromDateStr);
    fromDate.setHours(0,0,0,0);
    const toDate = new Date(toDateStr);
    toDate.setHours(23,59,59,999);
    
    if (fromDate > toDate) {
        showToast("Từ ngày không thể lớn hơn đến ngày.", "warning");
        return;
    }
    
    try {
        const response = await fetch(`${API_BASE_URL}/admin/orders`, {
            method: 'GET',
            headers: getHeaders()
        });
        
        if (response.ok) {
            const orders = await response.json();
            
            // Filter completed orders in selected range
            allReportOrders = orders.filter(o => {
                const oDate = new Date(o.orderDate);
                return o.status === 'Completed' && oDate >= fromDate && oDate <= toDate;
            });
            
            renderReportTable(allReportOrders);
        }
    } catch (error) {
        console.error(error);
        showToast("Lỗi tải báo cáo doanh số.", "danger");
    }
}

function renderReportTable(orders) {
    const tbody = document.getElementById('adminReportTableBody');
    tbody.innerHTML = '';
    
    let totalSellingAmount = 0;
    
    if (orders.length === 0) {
        tbody.innerHTML = '<tr><td colspan="7" class="text-center text-muted py-4">Không có giao dịch hoàn thành nào trong thời gian này.</td></tr>';
        document.getElementById('reportPeriodTotal').textContent = '0 đ';
        return;
    }
    
    orders.forEach(o => {
        const date = new Date(o.orderDate).toLocaleDateString('vi-VN');
        const customerName = o.customer ? o.customer.name : '---';
        
        if (o.items && o.items.length > 0) {
            o.items.forEach(item => {
                const price = item.productPrice || 0;
                const qty = item.quantity || 0;
                const total = price * qty;
                totalSellingAmount += total;
                
                tbody.innerHTML += `
                    <tr>
                        <td><b class="text-warning">#${o.orderNo}</b></td>
                        <td><b>${customerName}</b></td>
                        <td>${item.productName || 'Không rõ'}</td>
                        <td>${price.toLocaleString('vi-VN')} đ</td>
                        <td class="text-center">${qty}</td>
                        <td class="fw-bold text-success">${total.toLocaleString('vi-VN')} đ</td>
                        <td>${date}</td>
                    </tr>
                `;
            });
        } else {
            totalSellingAmount += o.totalAmount || 0;
            tbody.innerHTML += `
                <tr>
                    <td><b class="text-warning">#${o.orderNo}</b></td>
                    <td><b>${customerName}</b></td>
                    <td>---</td>
                    <td>---</td>
                    <td class="text-center">---</td>
                    <td class="fw-bold text-success">${(o.totalAmount || 0).toLocaleString('vi-VN')} đ</td>
                    <td>${date}</td>
                </tr>
            `;
        }
    });
    
    document.getElementById('reportPeriodTotal').textContent = `${totalSellingAmount.toLocaleString('vi-VN')} đ`;
}

// ----------------------------------------------------
// IMAGE UPLOAD HELPER
// ----------------------------------------------------
async function uploadImageFile(fileInput, hiddenInputId) {
    const file = fileInput.files[0];
    if (!file) return;

    const formData = new FormData();
    formData.append('file', file);

    const previewId = hiddenInputId === 'adminCatImageUrl' ? 'adminCatImagePreview' : 'adminProdImagePreview';
    const previewImg = document.getElementById(previewId);

    try {
        const response = await fetch(`${API_BASE_URL}/admin/products/upload-image`, {
            method: 'POST',
            headers: {
                'Authorization': `Bearer ${currentToken}`
            },
            body: formData
        });

        const data = await response.json();

        if (response.ok) {
            document.getElementById(hiddenInputId).value = data.imageUrl;
            previewImg.src = data.imageUrl;
            previewImg.classList.remove('d-none');
            showToast('Tải lên ảnh thành công!', 'success');
        } else {
            showToast(data.message || 'Lỗi tải lên ảnh.', 'danger');
            fileInput.value = '';
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
        fileInput.value = '';
    }
}

// ----------------------------------------------------
// 2. CATEGORIES MANAGEMENT TAB (SPLIT-PANE)
// ----------------------------------------------------
async function loadAdminCategories() {
    try {
        const response = await fetch(`${API_BASE_URL}/admin/categories`, {
            method: 'GET',
            headers: getHeaders()
        });

        if (response.ok) {
            allAdminCategories = await response.json();
            renderAdminCategoriesTable(allAdminCategories);
        }
    } catch (error) {
        console.error(error);
    }
}

function renderAdminCategoriesTable(categories) {
    const tbody = document.getElementById('adminCategoriesTableBody');
    tbody.innerHTML = '';

    categories.forEach(cat => {
        const imgHtml = cat.imageUrl 
            ? `<img src="${cat.imageUrl}" style="width: 45px; height: 45px; object-fit: cover;" class="rounded">`
            : `<span class="badge bg-secondary">Không có ảnh</span>`;
        
        const activeHtml = cat.isActive 
            ? `<span class="badge bg-success">Active</span>`
            : `<span class="badge bg-danger">Inactive</span>`;

        const date = cat.createdDate ? new Date(cat.createdDate).toLocaleDateString('vi-VN') : '---';

        tbody.innerHTML += `
            <tr>
                <td class="fw-bold">${cat.name || cat.Name}</td>
                <td>${imgHtml}</td>
                <td>${activeHtml}</td>
                <td>${date}</td>
                <td class="text-end">
                    <div class="d-flex justify-content-end gap-1">
                        <button class="btn btn-sm btn-outline-info" onclick="openEditCategory(${cat.categoryId}, '${cat.name || cat.Name}', '${cat.imageUrl || ''}', ${cat.isActive})"><i class="fa-solid fa-pen"></i></button>
                        <button class="btn btn-sm btn-outline-danger" onclick="deleteCategory(${cat.categoryId})"><i class="fa-solid fa-trash"></i></button>
                    </div>
                </td>
            </tr>
        `;
    });
}

function clearCategoryForm() {
    document.getElementById('adminCategoryForm').reset();
    document.getElementById('adminCatId').value = '';
    document.getElementById('adminCatImageUrl').value = '';
    document.getElementById('adminCatImagePreview').classList.add('d-none');
    document.getElementById('btnSaveCat').textContent = 'Add';
}

function openEditCategory(id, name, imageUrl, isActive) {
    document.getElementById('adminCatId').value = id;
    document.getElementById('adminCatName').value = name;
    document.getElementById('adminCatImageUrl').value = imageUrl;
    document.getElementById('adminCatActive').checked = isActive;
    document.getElementById('btnSaveCat').textContent = 'Update';

    const previewImg = document.getElementById('adminCatImagePreview');
    if (imageUrl) {
        previewImg.src = imageUrl;
        previewImg.classList.remove('d-none');
    } else {
        previewImg.classList.add('d-none');
    }
}

async function saveCategory(event) {
    event.preventDefault();
    const id = document.getElementById('adminCatId').value;
    const name = document.getElementById('adminCatName').value;
    const imageUrl = document.getElementById('adminCatImageUrl').value;
    const isActive = document.getElementById('adminCatActive').checked;

    const isEdit = id !== '';
    const url = isEdit ? `${API_BASE_URL}/admin/categories/${id}` : `${API_BASE_URL}/admin/categories`;
    const method = isEdit ? 'PUT' : 'POST';

    try {
        const response = await fetch(url, {
            method: method,
            headers: getHeaders(),
            body: JSON.stringify({ name, imageUrl, isActive })
        });

        if (response.ok) {
            showToast(isEdit ? 'Cập nhật danh mục thành công!' : 'Tạo danh mục mới thành công!', 'success');
            clearCategoryForm();
            loadAdminCategories();
        } else {
            const data = await response.json();
            showToast(data.message || 'Lỗi lưu danh mục.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

async function deleteCategory(id) {
    if (!confirm('Bạn có chắc chắn muốn xóa danh mục này?')) return;

    try {
        const response = await fetch(`${API_BASE_URL}/admin/categories/${id}`, {
            method: 'DELETE',
            headers: getHeaders()
        });

        if (response.ok) {
            showToast('Xóa danh mục thành công!', 'success');
            loadAdminCategories();
        } else {
            const data = await response.json();
            showToast(data.message || 'Không thể xóa danh mục này.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

function onSearchCat() {
    const q = document.getElementById('searchCatInput').value.toLowerCase();
    const filtered = allAdminCategories.filter(cat => (cat.name || cat.Name || '').toLowerCase().includes(q));
    renderAdminCategoriesTable(filtered);
}

// ----------------------------------------------------
// 3. PRODUCTS MANAGEMENT TAB (SPLIT-PANE)
// ----------------------------------------------------
async function loadAdminProducts() {
    try {
        const response = await fetch(`${API_BASE_URL}/menu/products?pageSize=200`, {
            method: 'GET'
        });

        if (response.ok) {
            const result = await response.json();
            allAdminProducts = result.products || result.items || [];
            renderAdminProductsTable(allAdminProducts);
        }
        await populateCategoriesDropdown();
    } catch (error) {
        console.error(error);
    }
}

function renderAdminProductsTable(products) {
    const tbody = document.getElementById('adminProductsTableBody');
    tbody.innerHTML = '';

    products.forEach(p => {
        const imgHtml = p.imageUrl 
            ? `<img src="${p.imageUrl}" style="width: 45px; height: 45px; object-fit: cover;" class="rounded">`
            : `<span class="badge bg-secondary">Không có ảnh</span>`;
        
        const activeHtml = p.isActive 
            ? `<span class="badge bg-success">Active</span>`
            : `<span class="badge bg-danger">Inactive</span>`;

        tbody.innerHTML += `
            <tr>
                <td class="fw-bold">${p.name}</td>
                <td>${imgHtml}</td>
                <td>${p.categoryName || 'Không rõ'}</td>
                <td class="text-warning fw-bold">${p.price.toLocaleString('vi-VN')} đ</td>
                <td>${p.quantity}</td>
                <td>${activeHtml}</td>
                <td class="text-end">
                    <div class="d-flex justify-content-end gap-1">
                        <button class="btn btn-sm btn-outline-info" onclick="openEditProduct(${p.productId})"><i class="fa-solid fa-pen"></i></button>
                        <button class="btn btn-sm btn-outline-danger" onclick="deleteProduct(${p.productId})"><i class="fa-solid fa-trash"></i></button>
                    </div>
                </td>
            </tr>
        `;
    });
}

async function populateCategoriesDropdown() {
    const response = await fetch(`${API_BASE_URL}/menu/categories`);
    if (response.ok) {
        const categories = await response.json();
        const select = document.getElementById('adminProdCategoryId');
        select.innerHTML = '<option value="">-- Select Category --</option>';
        categories.forEach(cat => {
            select.innerHTML += `<option value="${cat.categoryId}">${cat.name}</option>`;
        });
    }
}

function clearProductForm() {
    document.getElementById('adminProductForm').reset();
    document.getElementById('adminProdId').value = '';
    document.getElementById('adminProdImageUrl').value = '';
    document.getElementById('adminProdImagePreview').classList.add('d-none');
    document.getElementById('btnSaveProd').textContent = 'Add';
}

function openEditProduct(id) {
    const p = allAdminProducts.find(item => item.productId === id);
    if (p) {
        document.getElementById('adminProdId').value = p.productId;
        document.getElementById('adminProdName').value = p.name;
        document.getElementById('adminProdPrice').value = p.price;
        document.getElementById('adminProdQty').value = p.quantity;
        document.getElementById('adminProdCategoryId').value = p.categoryId;
        document.getElementById('adminProdImageUrl').value = p.imageUrl || '';
        document.getElementById('adminProdDescription').value = p.description || '';
        document.getElementById('adminProdActive').checked = p.isActive;
        document.getElementById('btnSaveProd').textContent = 'Update';

        const previewImg = document.getElementById('adminProdImagePreview');
        if (p.imageUrl) {
            previewImg.src = p.imageUrl;
            previewImg.classList.remove('d-none');
        } else {
            previewImg.classList.add('d-none');
        }
    }
}

async function saveProduct(event) {
    event.preventDefault();
    const id = document.getElementById('adminProdId').value;
    const name = document.getElementById('adminProdName').value;
    const price = parseFloat(document.getElementById('adminProdPrice').value);
    const quantity = parseInt(document.getElementById('adminProdQty').value);
    const categoryId = parseInt(document.getElementById('adminProdCategoryId').value);
    const imageUrl = document.getElementById('adminProdImageUrl').value;
    const description = document.getElementById('adminProdDescription').value;
    const isActive = document.getElementById('adminProdActive').checked;

    if (!categoryId) {
        showToast('Vui lòng chọn danh mục.', 'warning');
        return;
    }

    const isEdit = id !== '';
    const url = isEdit ? `${API_BASE_URL}/admin/products/${id}` : `${API_BASE_URL}/admin/products`;
    const method = isEdit ? 'PUT' : 'POST';

    try {
        const response = await fetch(url, {
            method: method,
            headers: getHeaders(),
            body: JSON.stringify({ name, price, quantity, categoryId, imageUrl, description, isActive })
        });

        if (response.ok) {
            showToast(isEdit ? 'Cập nhật món ăn thành công!' : 'Thêm món ăn thành công!', 'success');
            clearProductForm();
            loadAdminProducts();
        } else {
            const data = await response.json();
            showToast(data.message || 'Lỗi lưu món ăn.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

async function deleteProduct(id) {
    if (!confirm('Bạn có chắc chắn muốn xóa món ăn này?')) return;

    try {
        const response = await fetch(`${API_BASE_URL}/admin/products/${id}`, {
            method: 'DELETE',
            headers: getHeaders()
        });

        if (response.ok) {
            showToast('Xóa món ăn thành công!', 'success');
            loadAdminProducts();
        } else {
            const data = await response.json();
            showToast(data.message || 'Lỗi xóa món ăn.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

function onSearchProdAdmin() {
    const q = document.getElementById('searchProdAdminInput').value.toLowerCase();
    const filtered = allAdminProducts.filter(p => p.name.toLowerCase().includes(q) || (p.categoryName || '').toLowerCase().includes(q));
    renderAdminProductsTable(filtered);
}

// ----------------------------------------------------
// 4. ORDERS MANAGEMENT TAB (UPDATE STATUS)
// ----------------------------------------------------
async function loadAdminOrders() {
    try {
        const response = await fetch(`${API_BASE_URL}/admin/orders`, {
            method: 'GET',
            headers: getHeaders()
        });

        if (response.ok) {
            const orders = await response.json();
            allAdminOrders = orders;
            const tbody = document.getElementById('adminOrdersTableBody');
            tbody.innerHTML = '';

            orders.forEach(o => {
                const date = new Date(o.orderDate).toLocaleString('vi-VN');
                const priceFormatted = o.totalAmount ? o.totalAmount.toLocaleString('vi-VN') + ' đ' : '---';
                
                const itemsList = o.items && o.items.length > 0 
                    ? o.items.map(item => `${item.productName} (x${item.quantity})`).join(', ')
                    : '---';
                
                const totalQty = o.items && o.items.length > 0
                    ? o.items.reduce((sum, item) => sum + (item.quantity || 0), 0)
                    : 0;

                const statuses = ['Pending', 'Processing', 'Completed', 'Cancelled'];
                let optionsHtml = '';
                statuses.forEach(status => {
                    optionsHtml += `<option value="${status}" ${status.toLowerCase() === (o.status || '').toLowerCase() ? 'selected' : ''}>${status}</option>`;
                });

                tbody.innerHTML += `
                    <tr>
                        <td><b class="text-warning">#${o.orderNo}</b><br><small class="text-muted">${date}</small></td>
                        <td>
                            <b>${o.customer ? o.customer.name : 'Khách vãng lai'}</b><br>
                            <small class="text-muted">${o.customer ? o.customer.mobile : ''}</small>
                        </td>
                        <td style="max-width: 250px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis;" title="${itemsList}">${itemsList}</td>
                        <td>${totalQty} món <br><span class="text-warning fw-bold">${priceFormatted}</span></td>
                        <td>
                            <span class="badge ${o.status === 'Completed' ? 'bg-success' : o.status === 'Cancelled' ? 'bg-danger' : o.status === 'Processing' ? 'bg-info' : 'bg-warning'}">${o.status}</span>
                        </td>
                        <td>
                            <select class="form-select form-select-sm bg-dark border-secondary text-light" onchange="updateOrderStatus(${o.orderId}, this)">
                                ${optionsHtml}
                            </select>
                        </td>
                    </tr>
                `;
            });
        }
    } catch (error) {
        console.error(error);
    }
}

async function updateOrderStatus(orderId, selectElement) {
    const status = selectElement.value;
    try {
        const response = await fetch(`${API_BASE_URL}/admin/orders/${orderId}/status`, {
            method: 'PUT',
            headers: getHeaders(),
            body: JSON.stringify({ status })
        });

        if (response.ok) {
            showToast(`Cập nhật trạng thái đơn hàng thành ${status} (Có gửi email thông báo).`, 'success');
            loadAdminOrders();
        } else {
            showToast('Lỗi cập nhật trạng thái đơn hàng.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

// ----------------------------------------------------
// 5. USERS MANAGEMENT TAB
// ----------------------------------------------------
async function loadAdminUsers() {
    try {
        const response = await fetch(`${API_BASE_URL}/admin/users`, {
            method: 'GET',
            headers: getHeaders()
        });

        if (response.ok) {
            const users = await response.json();
            allAdminUsers = users;
            const tbody = document.getElementById('adminUsersTableBody');
            tbody.innerHTML = '';

            users.forEach(u => {
                const date = u.createdDate ? new Date(u.createdDate).toLocaleDateString('vi-VN') : '---';
                const verifyHtml = u.isVerified 
                    ? `<span class="badge bg-success">Đã xác thực</span>`
                    : `<span class="badge bg-warning text-dark">Chưa xác thực</span>`;

                tbody.innerHTML += `
                    <tr>
                        <td>${u.userId}</td>
                        <td class="fw-bold text-warning">${u.username}</td>
                        <td>${u.name || '---'}</td>
                        <td>${u.email || '---'}</td>
                        <td>${u.mobile || '---'}</td>
                        <td><span class="badge ${u.role === 'Admin' ? 'bg-danger' : 'bg-info'}">${u.role}</span></td>
                        <td>${date} <br>${verifyHtml}</td>
                        <td class="text-end">
                            <div class="d-flex justify-content-end">
                                <button class="btn btn-sm btn-outline-danger" onclick="deleteUser(${u.userId})"><i class="fa-solid fa-trash"></i></button>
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

async function deleteUser(id) {
    if (!confirm('Bạn có thực sự muốn xóa tài khoản người dùng này?')) return;

    try {
        const response = await fetch(`${API_BASE_URL}/admin/users/${id}`, {
            method: 'DELETE',
            headers: getHeaders()
        });

        if (response.ok) {
            showToast('Xóa người dùng thành công!', 'success');
            loadAdminUsers();
        } else {
            const data = await response.json();
            showToast(data.message || 'Lỗi xóa người dùng.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

// ----------------------------------------------------
// 6. CONTACTS / FEEDBACK MANAGEMENT TAB
// ----------------------------------------------------
async function loadAdminContacts() {
    try {
        const response = await fetch(`${API_BASE_URL}/admin/contacts`, {
            method: 'GET',
            headers: getHeaders()
        });

        if (response.ok) {
            const contacts = await response.json();
            allAdminContacts = contacts;
            const tbody = document.getElementById('adminContactsTableBody');
            tbody.innerHTML = '';

            contacts.forEach(c => {
                const date = c.createDate ? new Date(c.createDate).toLocaleString('vi-VN') : '---';
                tbody.innerHTML += `
                    <tr>
                        <td><b>${c.name}</b></td>
                        <td>${c.email}</td>
                        <td class="fw-bold text-warning">${c.subject}</td>
                        <td><p class="small mb-0" style="max-width: 250px;">${c.message}</p></td>
                        <td><small class="text-muted">${date}</small></td>
                        <td class="text-end">
                            <div class="d-flex justify-content-end">
                                <button class="btn btn-sm btn-outline-danger" onclick="deleteContact(${c.contactId})"><i class="fa-solid fa-trash"></i></button>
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

async function deleteContact(id) {
    if (!confirm('Bạn có chắc chắn muốn xóa thư liên hệ này?')) return;

    try {
        const response = await fetch(`${API_BASE_URL}/admin/contacts/${id}`, {
            method: 'DELETE',
            headers: getHeaders()
        });

        if (response.ok) {
            showToast('Xóa thư phản hồi thành công!', 'success');
            loadAdminContacts();
        } else {
            showToast('Lỗi xóa thư liên hệ.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

// ----------------------------------------------------
// 7. COUPONS TAB
// ----------------------------------------------------
async function loadAdminCoupons() {
    try {
        const response = await fetch(`${API_BASE_URL}/admin/coupons`, {
            method: 'GET',
            headers: getHeaders()
        });

        if (response.ok) {
            const coupons = await response.json();
            allAdminCoupons = coupons;
            const tbody = document.getElementById('adminCouponsTableBody');
            tbody.innerHTML = '';

            coupons.forEach(c => {
                const date = new Date(c.expiryDate).toLocaleString('vi-VN');
                const activeHtml = c.isActive 
                    ? `<span class="badge bg-success">Kích hoạt</span>`
                    : `<span class="badge bg-danger">Hết hạn</span>`;

                tbody.innerHTML += `
                    <tr>
                        <td class="fw-bold text-gradient">${c.code}</td>
                        <td><b>${c.discountPercent}%</b></td>
                        <td>${date}</td>
                        <td>${activeHtml}</td>
                        <td class="text-end">
                            <div class="d-flex justify-content-end">
                                <button class="btn btn-sm btn-outline-danger" onclick="deleteCoupon(${c.couponId})"><i class="fa-solid fa-trash"></i></button>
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

function openAddCouponModal() {
    document.getElementById('adminCouponForm').reset();
    const modal = new bootstrap.Modal(document.getElementById('adminCouponModal'));
    modal.show();
}

async function saveCoupon(event) {
    event.preventDefault();
    const code = document.getElementById('adminCpnCode').value.toUpperCase();
    const discountPercent = parseFloat(document.getElementById('adminCpnPercent').value);
    const expiryDate = document.getElementById('adminCpnExpiry').value;

    try {
        const response = await fetch(`${API_BASE_URL}/admin/coupons`, {
            method: 'POST',
            headers: getHeaders(),
            body: JSON.stringify({ code, discountPercent, expiryDate })
        });

        if (response.ok) {
            showToast('Tạo Coupon thành công!', 'success');
            bootstrap.Modal.getInstance(document.getElementById('adminCouponModal')).hide();
            loadAdminCoupons();
        } else {
            showToast('Mã Coupon này đã tồn tại hoặc không hợp lệ.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

async function deleteCoupon(id) {
    if (!confirm('Bạn có chắc muốn xóa Coupon này?')) return;

    try {
        const response = await fetch(`${API_BASE_URL}/admin/coupons/${id}`, {
            method: 'DELETE',
            headers: getHeaders()
        });

        if (response.ok) {
            showToast('Xóa Coupon thành công!', 'success');
            loadAdminCoupons();
        } else {
            showToast('Lỗi xóa Coupon.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

// ----------------------------------------------------
// 8. AUDIT LOGS TAB
// ----------------------------------------------------
async function loadAdminAuditLogs() {
    try {
        const response = await fetch(`${API_BASE_URL}/admin/audit-logs`, {
            method: 'GET',
            headers: getHeaders()
        });

        if (response.ok) {
            const logs = await response.json();
            const tbody = document.getElementById('adminAuditTableBody');
            tbody.innerHTML = '';

            logs.forEach(log => {
                const date = new Date(log.timestamp).toLocaleString('vi-VN');
                tbody.innerHTML += `
                    <tr>
                        <td>${log.id}</td>
                        <td><span class="badge ${log.action === 'Create' ? 'bg-success' : log.action === 'Update' ? 'bg-info' : 'bg-danger'}">${log.action}</span></td>
                        <td><span class="text-warning">${log.tableName}</span></td>
                        <td>${log.recordId || '---'}</td>
                        <td><b>${log.userId || 'Hệ thống'}</b></td>
                        <td><small class="text-muted">${date}</small></td>
                    </tr>
                `;
            });
        }
    } catch (error) {
        console.error(error);
    }
}

// ----------------------------------------------------
// 9. EXPORTS UTILITY (Copy, CSV, PDF, Print)
// ----------------------------------------------------
function exportData(format, section) {
    let list = [];
    let filename = "";
    
    if (section === 'cat') {
        list = allAdminCategories.map(c => ({ 
            "ID": c.categoryId, 
            "Name": c.name || c.Name, 
            "IsActive": c.isActive ? "Active" : "Inactive", 
            "CreatedDate": c.createdDate ? new Date(c.createdDate).toLocaleDateString('vi-VN') : '---'
        }));
        filename = "categories";
    } else if (section === 'prod') {
        list = allAdminProducts.map(p => ({ 
            "ID": p.productId,
            "Name": p.name, 
            "Category": p.categoryName || '---', 
            "Price": p.price, 
            "Stock": p.quantity, 
            "IsActive": p.isActive ? "Active" : "Inactive"
        }));
        filename = "products";
    } else if (section === 'orders') {
        list = allAdminOrders.map(o => {
            const itemsList = o.items && o.items.length > 0 
                ? o.items.map(item => `${item.productName} (x${item.quantity})`).join(', ')
                : '---';
            const totalQty = o.items && o.items.length > 0
                ? o.items.reduce((sum, item) => sum + (item.quantity || 0), 0)
                : 0;
            return {
                "OrderNo": o.orderNo,
                "Customer": o.customer ? o.customer.name : '---',
                "Product": itemsList,
                "Quantity": totalQty,
                "Status": o.status,
                "Date": new Date(o.orderDate).toLocaleDateString('vi-VN')
            };
        });
        filename = "orders";
    } else if (section === 'users') {
        list = allAdminUsers.map(u => ({
            "ID": u.userId,
            "Username": u.username,
            "Name": u.name || '---',
            "Email": u.email || '---',
            "Mobile": u.mobile || '---',
            "Role": u.role,
            "CreatedDate": u.createdDate ? new Date(u.createdDate).toLocaleDateString('vi-VN') : '---'
        }));
        filename = "users";
    } else if (section === 'contacts') {
        list = allAdminContacts.map(c => ({
            "Name": c.name,
            "Email": c.email,
            "Subject": c.subject,
            "Message": c.message,
            "Date": new Date(c.createDate).toLocaleDateString('vi-VN')
        }));
        filename = "contacts";
    } else if (section === 'coupons') {
        list = allAdminCoupons.map(c => ({
            "Code": c.code,
            "Discount": c.discountPercent + "%",
            "Expiry": new Date(c.expiryDate).toLocaleDateString('vi-VN'),
            "IsActive": c.isActive ? "Active" : "Expired"
        }));
        filename = "coupons";
    } else if (section === 'report') {
        list = [];
        allReportOrders.forEach(o => {
            const date = new Date(o.orderDate).toLocaleDateString('vi-VN');
            const customerName = o.customer ? o.customer.name : '---';
            if (o.items && o.items.length > 0) {
                o.items.forEach(item => {
                    list.push({
                        "OrderNo": o.orderNo,
                        "Customer": customerName,
                        "Product": item.productName || 'Không rõ',
                        "Price": item.productPrice || 0,
                        "Quantity": item.quantity || 0,
                        "Total": (item.productPrice || 0) * (item.quantity || 0),
                        "Date": date
                    });
                });
            } else {
                list.push({
                    "OrderNo": o.orderNo,
                    "Customer": customerName,
                    "Product": '---',
                    "Price": 0,
                    "Quantity": 0,
                    "Total": o.totalAmount || 0,
                    "Date": date
                });
            }
        });
        filename = "selling_report";
    }

    if (list.length === 0) {
        showToast("Không có dữ liệu để xuất.", "warning");
        return;
    }

    if (format === 'copy') {
        const keys = Object.keys(list[0]);
        let textContent = keys.join("\t") + "\n";
        list.forEach(row => {
            textContent += keys.map(k => row[k]).join("\t") + "\n";
        });
        navigator.clipboard.writeText(textContent)
            .then(() => showToast("Đã sao chép dữ liệu vào clipboard thành công!", "success"))
            .catch(err => {
                console.error(err);
                showToast("Không thể sao chép tự động.", "danger");
            });
    } else if (format === 'csv') {
        const keys = Object.keys(list[0]);
        let csvContent = "data:text/csv;charset=utf-8,\uFEFF";
        csvContent += keys.join(",") + "\n";
        list.forEach(row => {
            const values = keys.map(key => {
                const val = row[key];
                return typeof val === 'string' ? `"${val.replace(/"/g, '""')}"` : val;
            });
            csvContent += values.join(",") + "\n";
        });
        const encodedUri = encodeURI(csvContent);
        const link = document.createElement("a");
        link.setAttribute("href", encodedUri);
        link.setAttribute("download", `${filename}.csv`);
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        showToast("Đã xuất file CSV thành công!", "success");
    } else {
        // PDF & Print triggers browser print flow
        showToast("Đang chuẩn bị trang in dữ liệu quản trị.", "info");
        setTimeout(() => {
            window.print();
        }, 500);
    }
}

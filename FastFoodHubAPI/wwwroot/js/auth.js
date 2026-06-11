// FastFoodHub Authentication Service
const API_BASE_URL = window.location.origin + '/api';

// State Management
let currentToken = sessionStorage.getItem('jwtToken') || null;
let currentUser = null;

if (currentToken) {
    currentUser = parseJwt(currentToken);
    // Check if token is expired
    if (currentUser && currentUser.exp * 1000 < Date.now()) {
        logout();
    }
}

// Parse JWT Token helper
function parseJwt(token) {
    try {
        const base64Url = token.split('.')[1];
        const base64 = base64Url.replace(/-/g, '+').replace(/_/g, '/');
        const jsonPayload = decodeURIComponent(window.atob(base64).split('').map(function(c) {
            return '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2);
        }).join(''));

        const claims = JSON.parse(jsonPayload);
        
        // Map standard JWT claim types
        return {
            userId: claims["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"] || claims.nameid || claims.sub,
            username: claims["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name"] || claims.unique_name,
            role: claims["http://schemas.xmlsoap.org/ws/2005/05/identity/claims/role"] || claims.role,
            exp: claims.exp
        };
    } catch (e) {
        return null;
    }
}

// Request Headers Helper
function getHeaders() {
    const headers = {
        'Content-Type': 'application/json'
    };
    if (currentToken) {
        headers['Authorization'] = `Bearer ${currentToken}`;
    }
    return headers;
}

// Update Auth UI elements
function updateAuthUI() {
    const btnLogin = document.getElementById('btnLogin');
    const btnRegister = document.getElementById('btnRegister');
    const btnLogout = document.getElementById('btnLogout');
    const userAccountSection = document.getElementById('userAccountSection');
    const navUsername = document.getElementById('navUsername');
    const navAdmin = document.getElementById('nav-admin');

    if (currentToken && currentUser) {
        if (btnLogin) btnLogin.classList.add('d-none');
        if (btnRegister) btnRegister.classList.add('d-none');
        if (btnLogout) btnLogout.classList.remove('d-none');
        if (userAccountSection) userAccountSection.classList.remove('d-none');
        if (navUsername) navUsername.textContent = currentUser.username;

        if (currentUser.role === 'Admin') {
            if (navAdmin) navAdmin.classList.remove('d-none');
        } else {
            if (navAdmin) navAdmin.classList.add('d-none');
        }
    } else {
        if (btnLogin) btnLogin.classList.remove('d-none');
        if (btnRegister) btnRegister.classList.remove('d-none');
        if (btnLogout) btnLogout.classList.add('d-none');
        if (userAccountSection) userAccountSection.classList.add('d-none');
        if (navAdmin) navAdmin.classList.add('d-none');
    }
}

// Function to switch tabs in auth modal
function showAuthModalTab(tabName) {
    const tabId = tabName === 'login' ? 'login-tab' : 'register-tab';
    const tabEl = document.getElementById(tabId);
    if (tabEl) {
        const tab = new bootstrap.Tab(tabEl);
        tab.show();
    }
}

// Toast Notification helper
function showToast(message, type = 'success') {
    const toastEl = document.getElementById('appToast');
    const toastBody = document.getElementById('toastMessage');
    
    // Set color based on type
    toastEl.className = 'toast align-items-center text-white border-0';
    if (type === 'success') {
        toastEl.classList.add('bg-success');
    } else if (type === 'danger' || type === 'error') {
        toastEl.classList.add('bg-danger');
    } else if (type === 'warning') {
        toastEl.classList.add('bg-warning', 'text-dark');
    }
    
    toastBody.textContent = message;
    const toast = new bootstrap.Toast(toastEl);
    toast.show();
}

// API CALL: Login
async function loginUser(event) {
    event.preventDefault();
    const usernameInput = document.getElementById('loginUsername').value;
    const passwordInput = document.getElementById('loginPassword').value;

    try {
        const response = await fetch(`${API_BASE_URL}/auth/login`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                username: usernameInput,
                password: passwordInput
            })
        });

        const data = await response.json();

        if (response.ok) {
            currentToken = data.token;
            sessionStorage.setItem('jwtToken', currentToken);
            currentUser = parseJwt(currentToken);
            
            showToast('Đăng nhập thành công!', 'success');
            
            // Hide auth modal
            const authModal = bootstrap.Modal.getInstance(document.getElementById('authModal'));
            if (authModal) authModal.hide();

            // Reset Form
            document.getElementById('loginForm').reset();
            
            updateAuthUI();
            
            // Refresh main view and cart badge
            if (currentUser.role === 'Admin') {
                showView('admin');
            } else {
                showView('menu');
            }
            
            // Trigger cart reload
            if (typeof loadCart === 'function') loadCart();
            if (typeof loadCartBadge === 'function') loadCartBadge();
        } else {
            showToast(data.message || 'Sai tên đăng nhập hoặc mật khẩu.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

// API CALL: Register
async function registerUser(event) {
    event.preventDefault();
    const name = document.getElementById('regName').value;
    const username = document.getElementById('regUsername').value;
    const email = document.getElementById('regEmail').value;
    const password = document.getElementById('regPassword').value;
    const mobile = document.getElementById('regMobile').value;
    const address = document.getElementById('regAddress').value;
    const postCode = document.getElementById('regPostCode').value;

    try {
        const response = await fetch(`${API_BASE_URL}/auth/register`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                name,
                username,
                email,
                password,
                mobile,
                address,
                postCode
            })
        });

        const data = await response.json();

        if (response.ok) {
            showToast('Đăng ký thành công! Hãy kiểm tra Gmail nhận mã OTP.', 'warning');
            
            // Show OTP tab
            document.getElementById('otpEmail').value = email;
            document.getElementById('otpTabNavItem').classList.remove('d-none');
            
            const otpTabTrigger = new bootstrap.Tab(document.getElementById('otp-tab'));
            otpTabTrigger.show();
            
            document.getElementById('registerForm').reset();
        } else {
            showToast(data.message || 'Đăng ký thất bại. Email hoặc tài khoản đã tồn tại.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

// API CALL: Verify OTP
async function verifyOtp(event) {
    event.preventDefault();
    const email = document.getElementById('otpEmail').value;
    const otpCode = document.getElementById('otpCode').value;

    try {
        const response = await fetch(`${API_BASE_URL}/auth/verify-otp`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                email,
                otpCode
            })
        });

        const data = await response.json();

        if (response.ok) {
            showToast('Kích hoạt tài khoản thành công! Bạn đã có thể đăng nhập.', 'success');
            
            // Reset OTP layout
            document.getElementById('otpTabNavItem').classList.add('d-none');
            document.getElementById('otpForm').reset();
            
            // Switch to Login tab
            const loginTabTrigger = new bootstrap.Tab(document.getElementById('login-tab'));
            loginTabTrigger.show();
        } else {
            showToast(data.message || 'Mã OTP không chính xác hoặc hết hạn.', 'danger');
        }
    } catch (error) {
        console.error(error);
        showToast('Kết nối server thất bại.', 'danger');
    }
}

// Logout
function logout() {
    currentToken = null;
    currentUser = null;
    sessionStorage.removeItem('jwtToken');
    showToast('Đã đăng xuất.', 'info');
    updateAuthUI();
    showView('menu');
    
    // Clear cart badge
    const badge = document.getElementById('cartBadge');
    badge.textContent = '0';
    badge.classList.add('d-none');
}

// Initialize on page load
document.addEventListener('DOMContentLoaded', () => {
    updateAuthUI();
});

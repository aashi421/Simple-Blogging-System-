// API Client Utilities

const API_BASE = '/api';

// Toast Notification Manager
function showToast(message, type = 'info') {
    let container = document.querySelector('.toast-container');
    if (!container) {
        container = document.createElement('div');
        container.className = 'toast-container';
        document.body.appendChild(container);
    }

    const toast = document.createElement('div');
    toast.className = `toast toast-${type} glass-panel`;
    
    // Choose icon based on type
    let icon = 'ℹ️';
    if (type === 'success') icon = '✅';
    if (type === 'error') icon = '❌';
    if (type === 'warning') icon = '⚠️';

    toast.innerHTML = `<span>${icon}</span> <span>${message}</span>`;
    container.appendChild(toast);

    // Auto-remove toast after 4 seconds
    setTimeout(() => {
        toast.style.animation = 'slideIn 0.3s reverse forwards';
        setTimeout(() => {
            toast.remove();
        }, 300);
    }, 4000);
}

// Request Helper
async function request(method, endpoint, body = null, isMultipart = false) {
    const url = `${API_BASE}${endpoint}`;
    
    const headers = {};
    const token = localStorage.getItem('blog_token');
    if (token) {
        headers['Authorization'] = `Bearer ${token}`;
    }

    let options = {
        method,
        headers
    };

    if (body) {
        if (isMultipart) {
            // FormData sets its own content type and boundaries automatically
            options.body = body;
        } else {
            headers['Content-Type'] = 'application/json';
            options.body = JSON.stringify(body);
        }
    }

    try {
        const response = await fetch(url, options);

        // Handle 401 Unauthorized
        if (response.status === 401) {
            localStorage.removeItem('blog_token');
            localStorage.removeItem('blog_user');
            // Redirect to login if on admin page
            if (window.location.pathname.includes('/admin/')) {
                window.location.href = '/login.html?returnUrl=' + encodeURIComponent(window.location.pathname + window.location.search);
            }
            throw new Error('Unauthorized session. Please login again.');
        }

        // Handle empty or text responses
        const contentType = response.headers.get('content-type');
        let data = null;
        if (contentType && contentType.includes('application/json')) {
            data = await response.json();
        }

        if (!response.ok) {
            const errorMsg = data?.message || data?.title || `Request failed with status ${response.status}`;
            // Extract model validation errors if present
            if (data?.errors) {
                const details = Object.values(data.errors).flat().join(' ');
                throw new Error(`${errorMsg} ${details}`);
            }
            throw new Error(errorMsg);
        }

        return data;
    } catch (error) {
        console.error(`API Error (${method} ${endpoint}):`, error.message);
        throw error;
    }
}

// Global API Object
const API = {
    get: (endpoint) => request('GET', endpoint),
    post: (endpoint, body) => request('POST', endpoint, body),
    postForm: (endpoint, formData) => request('POST', endpoint, formData, true),
    put: (endpoint, body) => request('PUT', endpoint, body),
    putForm: (endpoint, formData) => request('PUT', endpoint, formData, true),
    delete: (endpoint) => request('DELETE', endpoint)
};

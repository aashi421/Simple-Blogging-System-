// Authentication Utilities

const Auth = {
    // Save token and fetch user details
    async login(usernameOrEmail, password) {
        try {
            const data = await API.post('/auth/login', { usernameOrEmail, password });
            localStorage.setItem('blog_token', data.token);
            
            // Get user profile details
            const user = await API.get('/auth/me');
            localStorage.setItem('blog_user', JSON.stringify(user));
            
            showToast(`Welcome back, ${user.username}!`, 'success');
            
            // Redirect based on role
            setTimeout(() => {
                const urlParams = new URLSearchParams(window.location.search);
                const returnUrl = urlParams.get('returnUrl');
                if (returnUrl) {
                    window.location.href = returnUrl;
                } else if (user.role === 'Admin') {
                    window.location.href = '/admin/index.html';
                } else {
                    window.location.href = '/index.html';
                }
            }, 1000);
        } catch (error) {
            showToast(error.message || 'Login failed.', 'error');
            throw error;
        }
    },

    // Register user
    async register(username, email, password) {
        try {
            await API.post('/auth/register', { username, email, password });
            showToast('Registration successful! Please login.', 'success');
            setTimeout(() => {
                window.location.href = '/login.html';
            }, 1500);
        } catch (error) {
            showToast(error.message || 'Registration failed.', 'error');
            throw error;
        }
    },

    // Logout
    logout() {
        localStorage.removeItem('blog_token');
        localStorage.removeItem('blog_user');
        showToast('Logged out successfully.', 'info');
        setTimeout(() => {
            window.location.href = '/index.html';
        }, 800);
    },

    // Retrieve current logged in user
    getUser() {
        const userStr = localStorage.getItem('blog_user');
        return userStr ? JSON.parse(userStr) : null;
    },

    // Verify if user is admin
    isAdmin() {
        const user = this.getUser();
        return user && user.role === 'Admin';
    },

    // Dynamically render Navbar options based on auth state
    initializeNavbar() {
        const navActions = document.getElementById('nav-actions');
        if (!navActions) return;

        const user = this.getUser();

        if (user) {
            const firstLetter = user.username.charAt(0).toUpperCase();
            let adminLink = '';
            if (user.role === 'Admin') {
                adminLink = `<a href="/admin/index.html" class="dropdown-item">🛠️ Admin Panel</a>`;
            }

            navActions.innerHTML = `
                <div class="user-menu" id="user-menu-dropdown">
                    <div class="user-trigger" onclick="Auth.toggleDropdown(event)">
                        <div class="avatar">${firstLetter}</div>
                        <span>${user.username}</span>
                        <span>▼</span>
                    </div>
                    <div class="dropdown-menu" id="user-dropdown-menu">
                        <div class="dropdown-item" style="border-bottom: 1px solid var(--border-color); font-weight:600; color: var(--text-primary)">
                            Role: ${user.role}
                        </div>
                        ${adminLink}
                        <a href="#" onclick="Auth.logout(); return false;" class="dropdown-item">🚪 Logout</a>
                    </div>
                </div>
            `;
        } else {
            navActions.innerHTML = `
                <a href="/login.html" class="btn btn-primary">Login / Register</a>
            `;
        }

        // Close dropdown when clicking outside
        window.addEventListener('click', (e) => {
            const dropdown = document.getElementById('user-dropdown-menu');
            if (dropdown && dropdown.classList.contains('show')) {
                const trigger = document.getElementById('user-menu-dropdown');
                if (!trigger.contains(e.target)) {
                    dropdown.classList.remove('show');
                }
            }
        });
    },

    toggleDropdown(event) {
        event.stopPropagation();
        const dropdown = document.getElementById('user-dropdown-menu');
        if (dropdown) {
            dropdown.classList.toggle('show');
        }
    }
};

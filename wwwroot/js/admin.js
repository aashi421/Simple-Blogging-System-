// Admin Panel Logic

document.addEventListener('DOMContentLoaded', () => {
    // 1. Client-side Security Check: Enforce Admin Role
    if (!Auth.isAdmin()) {
        showToast('Access denied. Administrators only.', 'error');
        setTimeout(() => {
            window.location.href = '/login.html?returnUrl=' + encodeURIComponent(window.location.pathname + window.location.search);
        }, 1000);
        return;
    }

    // 2. Initialize Common Layout
    Auth.initializeNavbar();
    
    // 3. Determine and load current admin page logic
    const path = window.location.pathname;
    if (path.includes('/admin/index.html') || path.endsWith('/admin/')) {
        initDashboard();
    } else if (path.includes('/admin/categories.html')) {
        initCategoriesPage();
    } else if (path.includes('/admin/blog-editor.html')) {
        initBlogEditorPage();
    }
});

// =========================================================================
// DASHBOARD & BLOG POST CRUD MANAGEMENT
// =========================================================================

let dashboardPage = 1;
const dashboardPageSize = 10;
let dashboardSearch = '';
let dashboardSearchTimeout = null;

async function initDashboard() {
    // Load Stats Overview
    loadDashboardStats();

    // Load Blog posts list
    loadDashboardBlogs();

    // Bind Search Input
    const searchInput = document.getElementById('admin-blog-search');
    if (searchInput) {
        searchInput.addEventListener('input', (e) => {
            clearTimeout(dashboardSearchTimeout);
            dashboardSearchTimeout = setTimeout(() => {
                dashboardSearch = e.target.value;
                dashboardPage = 1;
                loadDashboardBlogs();
            }, 400);
        });
    }
}

// Fetch Stats Counter Counters
async function loadDashboardStats() {
    try {
        const stats = await API.get('/blogs/stats');
        
        document.getElementById('stat-blogs').textContent = stats.blogsCount;
        document.getElementById('stat-categories').textContent = stats.categoriesCount;
        document.getElementById('stat-users').textContent = stats.usersCount;
    } catch (error) {
        console.error('Failed to load dashboard stats:', error);
    }
}

// Fetch Blogs list in dashboard table
async function loadDashboardBlogs() {
    const tableBody = document.getElementById('admin-blogs-table-body');
    const pagination = document.getElementById('admin-blogs-pagination');
    if (!tableBody) return;

    tableBody.innerHTML = `
        <tr>
            <td colspan="6" style="text-align: center; padding: 30px;">
                <div class="spinner" style="margin: 0 auto 10px;"></div>
                Loading posts...
            </td>
        </tr>
    `;

    try {
        let endpoint = `/blogs?page=${dashboardPage}&pageSize=${dashboardPageSize}`;
        if (dashboardSearch) {
            endpoint += `&search=${encodeURIComponent(dashboardSearch)}`;
        }

        const data = await API.get(endpoint);
        tableBody.innerHTML = '';

        if (!data.items || data.items.length === 0) {
            tableBody.innerHTML = `
                <tr>
                    <td colspan="6" style="text-align: center; padding: 30px; color: var(--text-secondary);">
                        No blog posts found. Click "Write New Post" to create one.
                    </td>
                </tr>
            `;
            pagination.style.display = 'none';
            return;
        }

        data.items.forEach(blog => {
            const dateStr = new Date(blog.createdAt).toLocaleDateString('en-US', {
                year: 'numeric',
                month: 'short',
                day: 'numeric'
            });

            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td><img src="${blog.imagePath}" class="table-img" onerror="this.src='/uploads/default-blog.svg';"></td>
                <td><strong>${escapeHtml(blog.title)}</strong></td>
                <td><span class="chip" style="padding: 4px 10px; font-size:12px; cursor:default; background: rgba(139,92,246,0.1); border-color: rgba(139,92,246,0.2); color: var(--primary);">${escapeHtml(blog.categoryName)}</span></td>
                <td>${escapeHtml(blog.authorName)}</td>
                <td>${dateStr}</td>
                <td>
                    <div class="action-links">
                        <a href="/admin/blog-editor.html?id=${blog.id}" class="action-link link-edit">✏️ Edit</a>
                        <a href="#" onclick="deleteBlogPost('${blog.id}', event)" class="action-link link-delete">🗑️ Delete</a>
                    </div>
                </td>
            `;
            tableBody.appendChild(tr);
        });

        // Setup table pagination
        renderAdminPagination(data.totalPages);

    } catch (error) {
        tableBody.innerHTML = `
            <tr>
                <td colspan="6" style="text-align: center; padding: 20px; color: var(--error);">
                    ⚠️ Error: ${error.message}
                </td>
            </tr>
        `;
    }
}

// Table Pagination Helper
function renderAdminPagination(totalPages) {
    const container = document.getElementById('admin-blogs-pagination');
    if (!container || totalPages <= 1) {
        container.style.display = 'none';
        return;
    }

    container.style.display = 'flex';
    container.innerHTML = '';

    const prev = document.createElement('button');
    prev.className = 'page-btn';
    prev.innerHTML = '←';
    prev.disabled = dashboardPage === 1;
    prev.onclick = () => { if (dashboardPage > 1) { dashboardPage--; loadDashboardBlogs(); } };
    container.appendChild(prev);

    for (let i = 1; i <= totalPages; i++) {
        const btn = document.createElement('button');
        btn.className = `page-btn ${dashboardPage === i ? 'active' : ''}`;
        btn.textContent = i;
        btn.onclick = () => { dashboardPage = i; loadDashboardBlogs(); };
        container.appendChild(btn);
    }

    const next = document.createElement('button');
    next.className = 'page-btn';
    next.innerHTML = '→';
    next.disabled = dashboardPage === totalPages;
    next.onclick = () => { if (dashboardPage < totalPages) { dashboardPage++; loadDashboardBlogs(); } };
    container.appendChild(next);
}

// Delete Blog Post
async function deleteBlogPost(id, event) {
    event.preventDefault();
    if (!confirm('Are you sure you want to delete this blog post? This action cannot be undone.')) {
        return;
    }

    try {
        await API.delete(`/blogs/${id}`);
        showToast('Blog post deleted successfully.', 'success');
        // Reload list and stats
        loadDashboardStats();
        loadDashboardBlogs();
    } catch (error) {
        showToast(error.message || 'Failed to delete post.', 'error');
    }
}

// =========================================================================
// CATEGORY CRUD MANAGEMENT
// =========================================================================

let editingCategoryId = null;

async function initCategoriesPage() {
    loadCategoriesTable();
}

async function loadCategoriesTable() {
    const tableBody = document.getElementById('admin-categories-table-body');
    if (!tableBody) return;

    tableBody.innerHTML = `
        <tr>
            <td colspan="4" style="text-align: center; padding: 30px;">
                <div class="spinner" style="margin: 0 auto 10px;"></div>
                Loading categories...
            </td>
        </tr>
    `;

    try {
        const categories = await API.get('/categories');
        tableBody.innerHTML = '';

        if (categories.length === 0) {
            tableBody.innerHTML = `
                <tr>
                    <td colspan="4" style="text-align: center; padding: 20px; color: var(--text-secondary);">
                        No categories found. Click "Add Category" to create one.
                    </td>
                </tr>
            `;
            return;
        }

        categories.forEach(cat => {
            const dateStr = new Date(cat.createdAt).toLocaleDateString('en-US', {
                year: 'numeric',
                month: 'short',
                day: 'numeric'
            });

            const tr = document.createElement('tr');
            tr.innerHTML = `
                <td><strong>${escapeHtml(cat.name)}</strong></td>
                <td>${escapeHtml(cat.description || '-')}</td>
                <td>${dateStr}</td>
                <td>
                    <div class="action-links">
                        <a href="#" onclick="openCategoryModal('${cat.id}', '${escapeHtml(cat.name)}', '${escapeHtml(cat.description)}', event)" class="action-link link-edit">✏️ Edit</a>
                        <a href="#" onclick="deleteCategory('${cat.id}', event)" class="action-link link-delete">🗑️ Delete</a>
                    </div>
                </td>
            `;
            tableBody.appendChild(tr);
        });

    } catch (error) {
        tableBody.innerHTML = `
            <tr>
                <td colspan="4" style="text-align: center; padding: 20px; color: var(--error);">
                    ⚠️ Error: ${error.message}
                </td>
            </tr>
        `;
    }
}

// Category Modal Form Handlers
function openCategoryModal(id = null, name = '', description = '', event = null) {
    if (event) event.preventDefault();
    
    editingCategoryId = id;
    const modal = document.getElementById('category-modal');
    const modalTitle = document.getElementById('modal-title');
    
    document.getElementById('cat-name').value = name;
    document.getElementById('cat-desc').value = description;

    if (id) {
        modalTitle.textContent = '✏️ Edit Category';
    } else {
        modalTitle.textContent = '➕ Add Category';
    }

    modal.classList.add('show');
}

function closeCategoryModal() {
    const modal = document.getElementById('category-modal');
    if (modal) {
        modal.classList.remove('show');
    }
    editingCategoryId = null;
}

// Save Category Form (Create or Update)
async function handleCategorySubmit(event) {
    event.preventDefault();
    const saveBtn = document.getElementById('modal-save-btn');
    
    const name = document.getElementById('cat-name').value.trim();
    const description = document.getElementById('cat-desc').value.trim();

    if (!name) {
        showToast('Category name is required.', 'warning');
        return;
    }

    const payload = { name, description };
    
    setButtonLoading(saveBtn, true, 'Saving...');

    try {
        if (editingCategoryId) {
            // Update Existing Category
            await API.put(`/categories/${editingCategoryId}`, payload);
            showToast('Category updated successfully.', 'success');
        } else {
            // Create New Category
            await API.post('/categories', payload);
            showToast('Category created successfully.', 'success');
        }

        closeCategoryModal();
        loadCategoriesTable();
    } catch (error) {
        showToast(error.message || 'Failed to save category.', 'error');
    } finally {
        setButtonLoading(saveBtn, false, 'Save Category');
    }
}

// Delete Category
async function deleteCategory(id, event) {
    event.preventDefault();
    if (!confirm('Are you sure you want to delete this category? Blogs under this category will display "General".')) {
        return;
    }

    try {
        await API.delete(`/categories/${id}`);
        showToast('Category deleted successfully.', 'success');
        loadCategoriesTable();
    } catch (error) {
        showToast(error.message || 'Failed to delete category.', 'error');
    }
}

// =========================================================================
// BLOG EDITOR (ADD / EDIT BLOG POST)
// =========================================================================

let editingBlogId = null;

async function initBlogEditorPage() {
    const categorySelect = document.getElementById('editor-category');
    if (!categorySelect) return;

    // Load categories list for select dropdown
    try {
        const categories = await API.get('/categories');
        categorySelect.innerHTML = '<option value="" disabled selected>-- Select Category --</option>';
        
        categories.forEach(cat => {
            const option = document.createElement('option');
            option.value = cat.id;
            option.textContent = cat.name;
            categorySelect.appendChild(option);
        });

        // Setup File Upload cover preview binding
        const fileInput = document.getElementById('editor-file');
        const previewBox = document.getElementById('editor-image-preview');
        
        if (fileInput && previewBox) {
            fileInput.addEventListener('change', (e) => {
                const file = e.target.files[0];
                if (file) {
                    const reader = new FileReader();
                    reader.onload = (event) => {
                        previewBox.style.backgroundImage = `url(${event.target.result})`;
                        previewBox.textContent = ''; // Clear text helper
                    };
                    reader.readAsDataURL(file);
                }
            });
        }

        // Check if editing (Query Param '?id=...')
        const urlParams = new URLSearchParams(window.location.search);
        const id = urlParams.get('id');

        if (id) {
            editingBlogId = id;
            document.getElementById('editor-page-title').textContent = '✏️ Edit Blog Post';
            document.getElementById('editor-submit-btn-text').textContent = 'Update Post';
            loadBlogIntoEditor(id);
        } else {
            document.getElementById('editor-page-title').textContent = '✍️ Write New Post';
            document.getElementById('editor-submit-btn-text').textContent = 'Publish Post';
        }

    } catch (error) {
        showToast('Error initializing editor dropdown.', 'error');
    }
}

// Pre-fill fields for Edit mode
async function loadBlogIntoEditor(id) {
    try {
        const blog = await API.get(`/blogs/${id}`);
        
        document.getElementById('editor-title').value = blog.title;
        document.getElementById('editor-category').value = blog.categoryId;
        document.getElementById('editor-content').value = blog.content;
        
        const previewBox = document.getElementById('editor-image-preview');
        if (previewBox && blog.imagePath) {
            previewBox.style.backgroundImage = `url(${blog.imagePath})`;
            previewBox.textContent = '';
        }
    } catch (error) {
        showToast('Failed to load blog post details.', 'error');
    }
}

// Submit Blog Post Form (Create or Update)
async function handleBlogSubmit(event) {
    event.preventDefault();
    const submitBtn = document.getElementById('editor-submit-btn');
    const submitText = document.getElementById('editor-submit-btn-text');

    const title = document.getElementById('editor-title').value.trim();
    const categoryId = document.getElementById('editor-category').value;
    const content = document.getElementById('editor-content').value;
    const imageFileInput = document.getElementById('editor-file');

    if (!title || !categoryId || !content) {
        showToast('All fields except cover image are required.', 'warning');
        return;
    }

    // Prepare Multipart FormData
    const formData = new FormData();
    formData.append('title', title);
    formData.append('categoryId', categoryId);
    formData.append('content', content);
    
    if (imageFileInput.files && imageFileInput.files[0]) {
        formData.append('imageFile', imageFileInput.files[0]);
    }

    setButtonLoading(submitBtn, true, 'Publishing...', submitText);

    try {
        if (editingBlogId) {
            // Update
            await API.putForm(`/blogs/${editingBlogId}`, formData);
            showToast('Blog post updated successfully!', 'success');
        } else {
            // Create
            await API.postForm('/blogs', formData);
            showToast('Blog post published successfully!', 'success');
        }

        // Redirect back to dashboard list
        setTimeout(() => {
            window.location.href = '/admin/index.html';
        }, 1200);

    } catch (error) {
        showToast(error.message || 'Failed to save blog post.', 'error');
        setButtonLoading(submitBtn, false, editingBlogId ? 'Update Post' : 'Publish Post', submitText);
    }
}

// =========================================================================
// UTILITIES
// =========================================================================

function setButtonLoading(btn, isLoading, text, textSpan = null) {
    const targetSpan = textSpan || btn.querySelector('span') || btn;
    if (isLoading) {
        btn.disabled = true;
        btn.innerHTML = `<div class="spinner"></div> <span>${text}</span>`;
    } else {
        btn.disabled = false;
        btn.innerHTML = `<span>${text}</span>`;
    }
}

function escapeHtml(str) {
    if (!str) return '';
    return str
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}

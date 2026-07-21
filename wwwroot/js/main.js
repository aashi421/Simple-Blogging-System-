// Homepage Logic

let currentPage = 1;
const pageSize = 6;
let currentCategory = '';
let searchQuery = '';
let searchTimeout = null;

// Initialize Page
document.addEventListener('DOMContentLoaded', () => {
    // Set Auth navbar
    Auth.initializeNavbar();
    
    // Show Admin Link in standard menu if admin
    const adminLink = document.getElementById('admin-panel-link');
    if (adminLink && Auth.isAdmin()) {
        adminLink.style.display = 'block';
    }

    // Load Data
    loadCategories();
    loadBlogs();

    // Event Listener for Search Input (with Debounce)
    const searchInput = document.getElementById('search-input');
    if (searchInput) {
        searchInput.addEventListener('input', (e) => {
            clearTimeout(searchTimeout);
            searchTimeout = setTimeout(() => {
                searchQuery = e.target.value;
                currentPage = 1; // Reset to page 1 for new search
                loadBlogs();
            }, 400); // 400ms debounce delay
        });
    }
});

// Load Categories from API
async function loadCategories() {
    const categoryList = document.getElementById('category-list');
    if (!categoryList) return;

    try {
        const categories = await API.get('/categories');
        
        categories.forEach(cat => {
            const li = document.createElement('li');
            li.className = 'chip';
            li.setAttribute('data-id', cat.id);
            li.textContent = cat.name;
            
            // Add click listener
            li.addEventListener('click', (e) => {
                // Toggle active state
                document.querySelectorAll('.category-chips .chip').forEach(c => c.classList.remove('active'));
                li.classList.add('active');
                
                currentCategory = cat.id;
                currentPage = 1; // Reset page
                loadBlogs();
            });

            categoryList.appendChild(li);
        });

        // Add click listener to the default "All Categories" chip
        const allChip = categoryList.querySelector('[data-id=""]');
        if (allChip) {
            allChip.addEventListener('click', () => {
                document.querySelectorAll('.category-chips .chip').forEach(c => c.classList.remove('active'));
                allChip.classList.add('active');
                currentCategory = '';
                currentPage = 1;
                loadBlogs();
            });
        }

    } catch (error) {
        console.error('Failed to load categories:', error);
    }
}

// Load Blogs from API
async function loadBlogs() {
    const blogsGrid = document.getElementById('blogs-grid');
    const paginationControls = document.getElementById('pagination-controls');
    if (!blogsGrid) return;

    // Show skeletons
    blogsGrid.innerHTML = `
        <div class="blog-card glass-panel loading-pulse" style="height: 380px;"></div>
        <div class="blog-card glass-panel loading-pulse" style="height: 380px;"></div>
        <div class="blog-card glass-panel loading-pulse" style="height: 380px;"></div>
    `;
    paginationControls.style.display = 'none';

    try {
        let endpoint = `/blogs?page=${currentPage}&pageSize=${pageSize}`;
        if (searchQuery) {
            endpoint += `&search=${encodeURIComponent(searchQuery)}`;
        }
        if (currentCategory) {
            endpoint += `&categoryId=${currentCategory}`;
        }

        const data = await API.get(endpoint);
        
        // Clear grid
        blogsGrid.innerHTML = '';

        if (!data.items || data.items.length === 0) {
            blogsGrid.innerHTML = `
                <div style="grid-column: 1/-1; text-align: center; padding: 60px 20px; color: var(--text-secondary);" class="glass-panel">
                    <p style="font-size: 24px; font-weight:bold; margin-bottom: 8px;">No Blogs Found</p>
                    <p style="font-size: 14px; color: var(--text-muted);">We couldn't find any articles matching your filters. Try adjusting your query or category selection.</p>
                </div>
            `;
            return;
        }

        // Render Blogs
        data.items.forEach(blog => {
            const card = document.createElement('article');
            card.className = 'blog-card glass-panel';
            
            const dateStr = new Date(blog.createdAt).toLocaleDateString('en-US', {
                year: 'numeric',
                month: 'short',
                day: 'numeric'
            });

            card.innerHTML = `
                <div class="blog-card-image">
                    <img src="${blog.imagePath}" alt="${escapeHtml(blog.title)}" onerror="this.src='/uploads/default-blog.svg';">
                    <span class="blog-card-badge">${escapeHtml(blog.categoryName)}</span>
                </div>
                <div class="blog-card-body">
                    <div class="blog-card-meta">
                        <span>📅 ${dateStr}</span>
                        <span>⏱️ ${blog.readingTime} min read</span>
                    </div>
                    <h3 class="blog-card-title">${escapeHtml(blog.title)}</h3>
                    <p class="blog-card-content">${escapeHtml(blog.content)}</p>
                    <div class="blog-card-footer">
                        <div class="blog-author">
                            <div class="avatar" style="width:20px; height:20px; font-size:10px;">${blog.authorName.charAt(0).toUpperCase()}</div>
                            <span>By ${escapeHtml(blog.authorName)}</span>
                        </div>
                        <a href="/blog-details.html?id=${blog.id}" class="read-more">Read More →</a>
                    </div>
                </div>
            `;
            blogsGrid.appendChild(card);
        });

        // Setup Pagination
        renderPagination(data.totalPages);

    } catch (error) {
        blogsGrid.innerHTML = `
            <div style="grid-column: 1/-1; text-align: center; padding: 40px; color: var(--error);" class="glass-panel">
                <p style="font-weight: bold; font-size: 18px;">⚠️ Failed to load articles</p>
                <p style="font-size: 14px; margin-top:8px;">${error.message}</p>
            </div>
        `;
    }
}

// Render pagination buttons
function renderPagination(totalPages) {
    const container = document.getElementById('pagination-controls');
    if (!container || totalPages <= 1) {
        container.style.display = 'none';
        return;
    }

    container.style.display = 'flex';
    container.innerHTML = '';

    // Previous Button
    const prevBtn = document.createElement('button');
    prevBtn.className = 'page-btn';
    prevBtn.innerHTML = '←';
    prevBtn.disabled = currentPage === 1;
    prevBtn.addEventListener('click', () => {
        if (currentPage > 1) {
            currentPage--;
            loadBlogs();
        }
    });
    container.appendChild(prevBtn);

    // Number Buttons
    for (let i = 1; i <= totalPages; i++) {
        const btn = document.createElement('button');
        btn.className = `page-btn ${currentPage === i ? 'active' : ''}`;
        btn.textContent = i;
        btn.addEventListener('click', () => {
            currentPage = i;
            loadBlogs();
        });
        container.appendChild(btn);
    }

    // Next Button
    const nextBtn = document.createElement('button');
    nextBtn.className = 'page-btn';
    nextBtn.innerHTML = '→';
    nextBtn.disabled = currentPage === totalPages;
    nextBtn.addEventListener('click', () => {
        if (currentPage < totalPages) {
            currentPage++;
            loadBlogs();
        }
    });
    container.appendChild(nextBtn);
}

// Utility to escape HTML to prevent XSS
function escapeHtml(str) {
    if (!str) return '';
    return str
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}

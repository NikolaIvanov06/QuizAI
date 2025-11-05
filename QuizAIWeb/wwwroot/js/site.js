// Navbar scroll behavior
document.addEventListener('DOMContentLoaded', function () {
    const navbar = document.querySelector('.navbar-black-theme');

    window.addEventListener('scroll', function () {
        if (window.scrollY > 50) {
            navbar.classList.add('navbar-scrolled');
        } else {
            navbar.classList.remove('navbar-scrolled');
        }
    });

    // Initialize scroll state
    if (window.scrollY > 50) {
        navbar.classList.add('navbar-scrolled');
    }
});
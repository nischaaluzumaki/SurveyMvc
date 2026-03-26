(function () {
    const navToggle = document.getElementById("navToggle");
    const navDrawer = document.getElementById("navDrawer");

    if (navToggle && navDrawer) {
        navToggle.addEventListener("click", function () {
            navDrawer.classList.toggle("open");
            const icon = navToggle.querySelector("i");
            if (icon) {
                icon.classList.toggle("fa-bars");
                icon.classList.toggle("fa-times");
            }
        });
    }

    if (navDrawer) {
        navDrawer.querySelectorAll("a").forEach(function (link) {
            link.addEventListener("click", function () {
                navDrawer.classList.remove("open");
            });
        });
    }
})();

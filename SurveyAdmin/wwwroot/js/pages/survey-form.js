(function () {
    const ta = document.querySelector('textarea[name="remark"]');
    const count = document.getElementById("remarkCount");
    if (ta && count) {
        ta.addEventListener("input", function () {
            count.textContent = ta.value.length + "/100";
        });
    }
})();

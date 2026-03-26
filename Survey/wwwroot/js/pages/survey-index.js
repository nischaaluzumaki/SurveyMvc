(function () {
    const form = document.getElementById("surveyForm");
    if (!form) return;
    const btn = document.getElementById("btnSubmit");
    const submittingText = form.dataset.submittingText || "Submitting...";

    form.addEventListener("submit", function () {
        if (!btn) return;
        btn.disabled = true;
        btn.innerHTML = '<i class="fas fa-spinner fa-spin me-2"></i>' + submittingText;
    });
})();

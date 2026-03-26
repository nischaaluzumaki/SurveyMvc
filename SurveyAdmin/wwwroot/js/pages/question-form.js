(function () {
    const root = document.getElementById("questionFormRoot");
    if (!root) return;

    const savedReserve = root.dataset.savedReserve || "";
    const errorField = root.dataset.errorField || "";

    const typeSelect = document.getElementById("objectTypeSelect");
    const digitGroup = document.getElementById("digitNumberGroup");
    const reserveGroup = document.getElementById("reserveGroup");
    const reserveSelect = document.getElementById("reserveSelect");
    const remarkGroup = document.getElementById("remarkGroup");
    const remarkInput = document.getElementById("remarkInput");
    const remarkError = document.getElementById("remarkError");
    const subSection = document.getElementById("subQuestionsSection");
    const answersSection = document.getElementById("manageAnswersSection");
    const form = document.getElementById("questionForm");

    function updateVisibility() {
        const type = typeSelect.value;
        const reserve = reserveSelect ? reserveSelect.value : "";
        const isText = type === "1" || type === "2";
        const isRadio = type === "3";
        const isMatrix = isRadio && reserve === "2";

        digitGroup.style.display = isText ? "block" : "none";
        if (reserveGroup) reserveGroup.style.display = isRadio ? "block" : "none";
        if (!isRadio && reserveSelect) reserveSelect.value = "";
        if (remarkGroup) remarkGroup.style.display = isMatrix ? "block" : "none";
        if (subSection) subSection.style.display = isMatrix ? "block" : "none";
        if (answersSection) {
            answersSection.style.display = ((type === "3" || type === "4") && !isMatrix)
                ? "block" : "none";
        }
    }

    if (form) {
        form.addEventListener("submit", function (e) {
            const type = typeSelect.value;
            const reserve = reserveSelect ? reserveSelect.value : "";
            const isMatrix = type === "3" && reserve === "2";
            if (isMatrix && remarkInput && remarkInput.value.trim() === "") {
                e.preventDefault();
                if (remarkError) remarkError.style.display = "block";
                remarkInput.classList.add("is-invalid");
                remarkInput.focus();
            } else {
                if (remarkError) remarkError.style.display = "none";
                if (remarkInput) remarkInput.classList.remove("is-invalid");
            }
        });
    }

    if (remarkInput) {
        remarkInput.addEventListener("input", function () {
            if (this.value.trim() !== "") {
                this.classList.remove("is-invalid");
                if (remarkError) remarkError.style.display = "none";
            }
        });
    }

    typeSelect.addEventListener("change", updateVisibility);
    if (reserveSelect) reserveSelect.addEventListener("change", updateVisibility);

    if (reserveSelect && savedReserve !== "") reserveSelect.value = savedReserve;
    updateVisibility();

    if (errorField.startsWith("question_content_")) {
        const langId = errorField.replace("question_content_", "");
        const el = document.getElementById(
            langId === "1" ? "questionContentInput" : `questionContentInput_${langId}`
        );
        if (el) el.focus();
    } else if (errorField.startsWith("remark_")) {
        const langId = errorField.replace("remark_", "");
        const el = document.getElementById(langId === "1" ? "remarkInput" : `remarkInput_${langId}`);
        if (el) el.focus();
    } else if (errorField.startsWith("sub_content_")) {
        const langId = errorField.replace("sub_content_", "");
        const el = document.getElementById(
            langId === "1" ? "subContentInput" : `subContentInput_${langId}`
        );
        if (el) el.focus();
    }
})();

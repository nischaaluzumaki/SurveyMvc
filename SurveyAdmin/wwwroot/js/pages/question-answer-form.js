(function () {
    const root = document.getElementById("answerFormRoot");
    if (!root) return;

    const errorField = root.dataset.errorField || "";
    if (errorField.startsWith("answer_content_")) {
        const langId = errorField.replace("answer_content_", "");
        const el = document.getElementById(
            langId === "1" ? "answerContentInput" : `answerContentInput_${langId}`
        );
        if (el) el.focus();
    } else if (errorField.startsWith("answer_remark_")) {
        const langId = errorField.replace("answer_remark_", "");
        const el = document.getElementById(
            langId === "1" ? "answerRemarkInput" : `answerRemarkInput_${langId}`
        );
        if (el) el.focus();
    }
})();

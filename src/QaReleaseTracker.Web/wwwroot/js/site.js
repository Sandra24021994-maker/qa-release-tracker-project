(() => {
    const requiredMessage = "This field is required.";

    function fieldValue(field) {
        if (field.type === "checkbox") {
            return field.checked ? "1" : "";
        }

        return (field.value || "").trim();
    }

    function errorNode(field) {
        const wrap = field.closest(".field");
        if (!wrap) {
            return null;
        }

        let error = wrap.querySelector(".field-error");
        if (!error) {
            error = document.createElement("p");
            error.className = "field-error";
            wrap.appendChild(error);
        }

        return error;
    }

    function setError(field, message) {
        const error = errorNode(field);
        field.classList.toggle("is-invalid", Boolean(message));
        field.setAttribute("aria-invalid", message ? "true" : "false");
        if (!error) {
            return;
        }

        error.hidden = !message;
        error.textContent = message || "";
    }

    function validateField(field) {
        if (field.type === "hidden" || field.disabled || field.type === "submit" || field.type === "button") {
            return true;
        }

        if (!field.required) {
            setError(field, "");
            return true;
        }

        const empty = fieldValue(field) === "";
        setError(field, empty ? requiredMessage : "");
        return !empty;
    }

    function validateForm(form) {
        const fields = [...form.querySelectorAll("input, select, textarea")];
        let firstInvalid = null;

        for (const field of fields) {
            if (!validateField(field) && !firstInvalid) {
                firstInvalid = field;
            }
        }

        if (firstInvalid) {
            firstInvalid.focus();
        }

        return !firstInvalid;
    }

    document.querySelectorAll("form[data-validate]").forEach((form) => {
        form.setAttribute("novalidate", "novalidate");

        form.addEventListener("submit", (event) => {
            if (!validateForm(form)) {
                event.preventDefault();
            }
        });

        form.querySelectorAll("input, select, textarea").forEach((field) => {
            field.addEventListener("blur", () => {
                if (field.required) {
                    validateField(field);
                }
            });

            field.addEventListener("input", () => {
                if (field.classList.contains("is-invalid")) {
                    validateField(field);
                }
            });

            field.addEventListener("change", () => {
                if (field.classList.contains("is-invalid")) {
                    validateField(field);
                }
            });
        });
    });
})();

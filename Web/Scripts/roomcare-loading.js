(function () {
    function findSubmitter(event, form) {
        var submitter = event.submitter;
        if (submitter && form.contains(submitter)) {
            return submitter;
        }

        if (document.activeElement &&
            form.contains(document.activeElement) &&
            /^(BUTTON|INPUT)$/.test(document.activeElement.tagName) &&
            (document.activeElement.type === "submit" ||
             (document.activeElement.tagName === "BUTTON" && !document.activeElement.hasAttribute("type")))) {
            return document.activeElement;
        }

        return form.querySelector("button[type='submit'], button:not([type]), input[type='submit']");
    }

    document.addEventListener("submit", function (event) {
        var form = event.target;
        if (!form || form.tagName !== "FORM" || form.method.toLowerCase() !== "post") {
            return;
        }

        if (event.defaultPrevented) {
            return;
        }

        if (form.classList.contains("is-loading")) {
            event.preventDefault();
            return;
        }

        var submitter = findSubmitter(event, form);
        form.classList.add("is-loading");
        form.setAttribute("aria-busy", "true");

        var main = document.querySelector("main");
        if (main) {
            main.setAttribute("aria-busy", "true");
        }

        var loadingBar = document.getElementById("pageLoadingBar");
        if (loadingBar) {
            loadingBar.classList.add("is-visible");
            loadingBar.setAttribute("aria-hidden", "false");
        }

        if (submitter && submitter.tagName === "BUTTON") {
            submitter.setAttribute("data-rc-loading", "true");
            submitter.setAttribute("data-rc-was-disabled", submitter.disabled ? "true" : "false");
            submitter.setAttribute("aria-busy", "true");
            submitter.classList.add("rc-submit-loading");

            window.setTimeout(function () {
                submitter.disabled = true;
            }, 0);
        }
    });

    window.addEventListener("pageshow", function () {
        document.querySelectorAll("form.is-loading").forEach(function (form) {
            form.classList.remove("is-loading");
            form.removeAttribute("aria-busy");
        });

        document.querySelectorAll("button[data-rc-loading]").forEach(function (button) {
            button.disabled = button.getAttribute("data-rc-was-disabled") === "true";
            button.removeAttribute("data-rc-was-disabled");
            button.removeAttribute("data-rc-loading");
            button.removeAttribute("aria-busy");
            button.classList.remove("rc-submit-loading");
        });

        var main = document.querySelector("main");
        if (main) {
            main.removeAttribute("aria-busy");
        }

        var loadingBar = document.getElementById("pageLoadingBar");
        if (loadingBar) {
            loadingBar.classList.remove("is-visible");
            loadingBar.setAttribute("aria-hidden", "true");
        }
    });
})();

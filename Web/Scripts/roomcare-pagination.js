(function () {
    var defaultPageSize = 10;

    function normalize(value) {
        return (value || "")
            .toLocaleLowerCase()
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/đ/g, "d");
    }

    function getItems(container, selector) {
        if (selector) {
            return Array.prototype.slice.call(container.querySelectorAll(selector));
        }

        return Array.prototype.slice.call(container.children);
    }

    function createElement(tagName, className, text) {
        var element = document.createElement(tagName);
        element.className = className;
        if (text) {
            element.textContent = text;
        }

        return element;
    }

    function initializePagination(container, selector, options) {
        var items = getItems(container, selector);
        if (items.length === 0) {
            return;
        }

        var pageSize = defaultPageSize;
        var currentPage = 1;
        var searchInput = options.searchInput;
        var resultCount = options.resultCount;
        var emptyState;
        var pager;
        var pageSummary;
        var pageLabel;
        var previousButton;
        var nextButton;
        var pageSizeSelect;

        if (searchInput) {
            emptyState = createElement("div", "rc-empty-state rc-pagination-empty", "Không tìm thấy cư dân phù hợp.");
            emptyState.hidden = true;
            container.parentNode.insertBefore(emptyState, container.nextSibling);
        }

        if (items.length > defaultPageSize) {
            pager = createElement("nav", "rc-pagination");
            pager.setAttribute("aria-label", "Phân trang danh sách");
            pageSummary = createElement("span", "rc-pagination-summary");
            pageSummary.setAttribute("aria-live", "polite");

            var pageSizeLabel = createElement("label", "rc-pagination-size");
            pageSizeLabel.appendChild(document.createTextNode("Hiển thị "));
            pageSizeSelect = document.createElement("select");
            pageSizeSelect.setAttribute("aria-label", "Số dòng mỗi trang");
            [10, 25, 50].forEach(function (size) {
                var option = document.createElement("option");
                option.value = size;
                option.textContent = size;
                pageSizeSelect.appendChild(option);
            });
            pageSizeLabel.appendChild(pageSizeSelect);
            pageSizeLabel.appendChild(document.createTextNode(" mỗi trang"));

            previousButton = createElement("button", "rc-pagination-button", "Trước");
            previousButton.type = "button";
            pageLabel = createElement("span", "rc-pagination-page");
            pageLabel.setAttribute("aria-live", "polite");
            nextButton = createElement("button", "rc-pagination-button", "Tiếp");
            nextButton.type = "button";

            pager.appendChild(pageSummary);
            pager.appendChild(pageSizeLabel);
            pager.appendChild(previousButton);
            pager.appendChild(pageLabel);
            pager.appendChild(nextButton);
            var afterElement = emptyState || container;
            afterElement.parentNode.insertBefore(pager, afterElement.nextSibling);

            previousButton.addEventListener("click", function () {
                currentPage--;
                render();
            });
            nextButton.addEventListener("click", function () {
                currentPage++;
                render();
            });
            pageSizeSelect.addEventListener("change", function () {
                pageSize = parseInt(pageSizeSelect.value, 10);
                currentPage = 1;
                render();
            });
        }

        function render() {
            var query = searchInput ? normalize(searchInput.value.trim()) : "";
            var filteredItems = items.filter(function (item) {
                return !query || normalize(item.textContent).indexOf(query) !== -1;
            });
            var pageCount = Math.max(1, Math.ceil(filteredItems.length / pageSize));
            currentPage = Math.min(Math.max(currentPage, 1), pageCount);

            var startIndex = (currentPage - 1) * pageSize;
            var endIndex = Math.min(startIndex + pageSize, filteredItems.length);
            var pageItems = new Set(filteredItems.slice(startIndex, endIndex));

            items.forEach(function (item) {
                item.classList.toggle("rc-page-hidden", !pageItems.has(item));
            });

            if (resultCount) {
                resultCount.textContent = filteredItems.length + " cư dân";
            }
            if (emptyState) {
                emptyState.hidden = filteredItems.length > 0;
            }
            if (pager) {
                pageSummary.textContent = filteredItems.length === 0
                    ? "Không có kết quả"
                    : "Hiển thị " + (startIndex + 1) + "–" + endIndex + " / " + filteredItems.length;
                pageLabel.textContent = "Trang " + currentPage + " / " + pageCount;
                previousButton.disabled = currentPage <= 1;
                nextButton.disabled = currentPage >= pageCount;
            }
        }

        if (searchInput) {
            searchInput.addEventListener("input", function () {
                currentPage = 1;
                render();
            });
        }

        render();
    }

    document.addEventListener("DOMContentLoaded", function () {
        var definitions = [
            { selector: ".rc-member-list" },
            { selector: ".rc-property-grid" },
            { selector: ".rc-member-service-grid" },
            { selector: ".rc-contract-list" },
            { selector: ".rc-invoice-history-list" },
            { selector: ".rc-billing-list" },
            { selector: ".rc-pending-payment-list" },
            { selector: ".rc-table-wrap", itemSelector: "tbody > tr" },
            { selector: ".rc-member-table-wrap", itemSelector: "tbody > tr" }
        ];

        definitions.forEach(function (definition) {
            document.querySelectorAll(definition.selector).forEach(function (container) {
                var isBillingList = container.classList.contains("rc-billing-list");
                initializePagination(container, definition.itemSelector, {
                    searchInput: isBillingList ? document.querySelector("[data-billing-search]") : null,
                    resultCount: isBillingList ? document.querySelector("[data-billing-results]") : null
                });
            });
        });
    });
})();

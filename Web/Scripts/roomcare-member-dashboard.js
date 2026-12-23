(function ($) {
    var $toggle = $("#sidebarToggle");
    var $sidebar = $("#" + $toggle.attr("aria-controls"));

    function showPanel(name) {
        var $panel = $("#panel-" + name);
        if (!$panel.length) {
            return;
        }

        $(".rc-workspace-panel").removeClass("is-active is-entering");
        $panel.addClass("is-active");
        if (!window.matchMedia || !window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
            $panel.addClass("is-entering");
        }
        $(".rc-sidebar-nav button").removeClass("is-active");
        $('.rc-sidebar-nav button[data-panel-target="' + name + '"]').addClass("is-active");
        $sidebar.removeClass("is-open");
        $("#sidebarBackdrop").removeClass("is-visible");
        $toggle.attr("aria-expanded", "false");
        window.scrollTo(0, 0);
    }

    function showLoadingBar() {
        $("#pageLoadingBar").addClass("is-visible").attr("aria-hidden", "false");
    }

    $("[data-panel-target]").on("click", function () {
        showPanel($(this).data("panel-target"));
    });

    var panelMatch = /(?:\?|&)panel=([^&]*)/.exec(window.location.search);
    if (panelMatch) {
        showPanel(decodeURIComponent(panelMatch[1].replace(/\+/g, " ")));
    }

    $("#sidebarToggle, #sidebarBackdrop").on("click", function () {
        var isOpen = !$sidebar.hasClass("is-open");
        $sidebar.toggleClass("is-open", isOpen);
        $("#sidebarBackdrop").toggleClass("is-visible", isOpen);
        $toggle.attr("aria-expanded", isOpen ? "true" : "false");
    });

    $("a[href]").on("click", function (event) {
        var link = this;
        var href = link.getAttribute("href");
        if (event.isDefaultPrevented() ||
            event.which > 1 ||
            event.ctrlKey ||
            event.metaKey ||
            event.shiftKey ||
            event.altKey ||
            (link.target && link.target !== "_self") ||
            link.hasAttribute("download") ||
            !href ||
            href.charAt(0) === "#" ||
            link.protocol !== window.location.protocol ||
            link.host !== window.location.host) {
            return;
        }

        showLoadingBar();
    });

    $(".rc-workspace-panel").on("animationend webkitAnimationEnd", function () {
        $(this).removeClass("is-entering");
    });

})(jQuery);

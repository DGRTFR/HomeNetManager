(function () {
    "use strict";

    var collator = new Intl.Collator("fr", { numeric: true, sensitivity: "base" });
    var hasCommands = "commandForElement" in HTMLButtonElement.prototype;
    var hasPopover = Object.prototype.hasOwnProperty.call(HTMLElement.prototype, "popover");
    var sortStatus;

    function each(list, fn) { Array.prototype.forEach.call(list, fn); }

    function store(key, value) {
        try {
            if (value === null) sessionStorage.removeItem(key);
            else sessionStorage.setItem(key, value);
        } catch (e) { }
    }

    function read(key) {
        try { return sessionStorage.getItem(key); } catch (e) { return null; }
    }

    function ipValue(ip) {
        var p = ip.split(".");
        if (p.length !== 4) return Number.MAX_VALUE;
        return ((+p[0]) * 16777216) + ((+p[1]) * 65536) + ((+p[2]) * 256) + (+p[3]);
    }

    function cellValue(row, index, type) {
        var cell = row.cells[index];
        if (!cell) return type === "text" ? "" : Number.MAX_VALUE;
        var raw = cell.getAttribute("data-sort");
        if (raw === null) raw = cell.textContent.trim();
        if (type === "ip") return ipValue(raw);
        if (type === "num" || type === "date") {
            var n = parseFloat(String(raw).replace(/\s/g, "").replace(",", "."));
            return isNaN(n) ? Number.MAX_VALUE : n;
        }
        return raw;
    }

    function reorder(body, rows) {
        rows.forEach(function (r) {
            if (typeof body.moveBefore === "function") body.moveBefore(r, null);
            else body.appendChild(r);
        });
    }

    function sortBy(button, silent) {
        var th = button.closest("th");
        var table = th.closest("table");
        var type = th.getAttribute("data-type");
        var direction = th.getAttribute("aria-sort") === "ascending" ? "descending" : "ascending";
        each(table.tHead.rows[0].cells, function (h) { h.removeAttribute("aria-sort"); });
        th.setAttribute("aria-sort", direction);
        var factor = direction === "ascending" ? 1 : -1;
        var body = table.tBodies[0];
        var rows = Array.prototype.slice.call(body.rows).map(function (r) {
            return { row: r, value: cellValue(r, th.cellIndex, type) };
        });
        rows.sort(function (a, b) {
            var c = type === "text" ? collator.compare(a.value, b.value) : a.value - b.value;
            return factor * c;
        });
        reorder(body, rows.map(function (x) { return x.row; }));
        store("sort:" + table.id, th.cellIndex + ":" + direction);
        if (!silent && sortStatus) {
            sortStatus.textContent = "Trié par " + button.textContent.trim() + ", " + (direction === "ascending" ? "croissant" : "décroissant") + ", " + rows.length + " lignes";
        }
    }

    function initTable(table) {
        var head = table.tHead;
        var body = table.tBodies[0];
        if (!head || !body) return;
        if (!table.id) table.id = "tbl" + Math.random().toString(36).slice(2, 8);

        each(head.rows[0].cells, function (th) {
            th.setAttribute("scope", "col");
            var type = th.getAttribute("data-type");
            if (!type) return;
            var label = th.textContent.trim();
            if (!label) {
                th.setAttribute("data-label", "");
                label = th.getAttribute("title") || "État";
            }
            var button = document.createElement("button");
            button.type = "button";
            button.className = "wd-sort";
            button.setAttribute("aria-description", "Triable");
            button.setAttribute("commandfor", table.id);
            button.setAttribute("command", "--sort");
            var text = document.createElement("span");
            text.textContent = th.textContent.trim();
            if (!text.textContent) {
                text.className = "wd-visually-hidden";
                text.textContent = label;
            }
            button.appendChild(text);
            button.insertAdjacentHTML("beforeend", '<svg class="wd-sort-icon" viewBox="0 0 8 10" aria-hidden="true"><path d="M4 0L8 5H0z" fill="currentColor"/></svg>');
            th.textContent = "";
            th.appendChild(button);
            if (!hasCommands) button.addEventListener("click", function () { sortBy(button); });
        });

        if (hasCommands) {
            table.addEventListener("command", function (e) {
                if (e.command === "--sort") sortBy(e.source);
            });
        }

        body.addEventListener("click", function (e) {
            var tr = e.target.closest("tr");
            if (!tr || e.target.closest("a,button,input,select,label")) return;
            each(body.querySelectorAll("tr.selected"), function (r) { r.classList.remove("selected"); });
            tr.classList.add("selected");
        });
        body.addEventListener("dblclick", function (e) {
            var tr = e.target.closest("tr[data-href]");
            if (tr && !e.target.closest("a,button,input,select")) window.location.href = tr.getAttribute("data-href");
        });

        var wrap = table.closest(".wd-table-wrap");
        if (wrap && !wrap.hasAttribute("role")) {
            var win = table.closest(".wd-window");
            var title = win && win.querySelector(".wd-window-title");
            wrap.setAttribute("role", "region");
            wrap.setAttribute("tabindex", "0");
            wrap.setAttribute("aria-label", title ? title.textContent.trim() : "Tableau");
        }

        var saved = read("sort:" + table.id);
        if (saved) {
            var parts = saved.split(":");
            var th = head.rows[0].cells[+parts[0]];
            var btn = th && th.querySelector(".wd-sort");
            if (btn) {
                if (parts[1] === "descending") th.setAttribute("aria-sort", "ascending");
                sortBy(btn, true);
            }
        }
    }

    function initFilter(input) {
        var table = document.getElementById(input.getAttribute("data-filter"));
        if (!table) return;
        var counter = document.querySelector("[data-count-for='" + table.id + "']");
        var selects = document.querySelectorAll("select[data-filter-table='" + table.id + "']");
        if (!input.hasAttribute("aria-label")) input.setAttribute("aria-label", input.getAttribute("placeholder") || "Rechercher");
        if (counter) counter.setAttribute("role", "status");

        function apply() {
            var terms = input.value.toLowerCase().split(/\s+/).filter(Boolean);
            var visible = 0;
            each(table.tBodies[0].rows, function (r) {
                var text = (r.getAttribute("data-search") || r.textContent).toLowerCase();
                var ok = terms.every(function (t) { return text.indexOf(t) >= 0; });
                each(selects, function (s) {
                    if (!ok || !s.value) return;
                    var attr = r.getAttribute("data-" + s.getAttribute("data-attr")) || "";
                    if ((" " + attr + " ").indexOf(" " + s.value + " ") < 0) ok = false;
                });
                r.hidden = !ok;
                if (ok) visible++;
            });
            if (counter) counter.textContent = visible + " / " + table.tBodies[0].rows.length + " enregistrement(s)";
            store("filter:" + table.id, JSON.stringify({ q: input.value, s: Array.prototype.map.call(selects, function (s) { return s.value; }) }));
        }

        try {
            var st = JSON.parse(read("filter:" + table.id) || "null");
            if (st) {
                input.value = st.q || "";
                each(selects, function (s, i) { if (st.s && st.s[i] !== undefined) s.value = st.s[i]; });
            }
        } catch (e) { }

        input.addEventListener("input", apply);
        input.addEventListener("keydown", function (e) {
            if (e.key === "Enter") e.preventDefault();
            if (e.key === "Escape") { input.value = ""; apply(); }
        });
        each(selects, function (s) {
            s.addEventListener("change", apply);
            if (!s.hasAttribute("aria-label")) {
                var prev = s.previousElementSibling;
                if (prev && prev.tagName === "LABEL") s.setAttribute("aria-label", prev.textContent.trim());
            }
        });
        apply();
    }

    function initTabs(container) {
        var hidden = document.getElementById(container.getAttribute("data-tabs"));
        var tabs = Array.prototype.slice.call(container.querySelectorAll(".wd-tab"));
        container.setAttribute("role", "tablist");

        tabs.forEach(function (t) {
            var name = t.getAttribute("data-tab");
            var panel = document.getElementById("tab-" + name);
            t.setAttribute("role", "tab");
            t.id = "tabbtn-" + name;
            if (panel) {
                t.setAttribute("aria-controls", panel.id);
                panel.setAttribute("role", "tabpanel");
                panel.setAttribute("aria-labelledby", t.id);
                panel.setAttribute("tabindex", "0");
            }
        });

        function show(name, focus) {
            tabs.forEach(function (t) {
                var on = t.getAttribute("data-tab") === name;
                t.classList.toggle("active", on);
                t.setAttribute("aria-selected", on ? "true" : "false");
                t.setAttribute("tabindex", on ? "0" : "-1");
                if (on && focus) t.focus();
                var panel = document.getElementById("tab-" + t.getAttribute("data-tab"));
                if (panel) panel.classList.toggle("active", on);
            });
            if (hidden) hidden.value = name;
            else store("tabs:" + location.pathname, name);
        }

        tabs.forEach(function (t, i) {
            t.addEventListener("click", function () { show(t.getAttribute("data-tab")); });
            t.addEventListener("keydown", function (e) {
                var next = null;
                if (e.key === "ArrowRight") next = tabs[(i + 1) % tabs.length];
                if (e.key === "ArrowLeft") next = tabs[(i - 1 + tabs.length) % tabs.length];
                if (e.key === "Home") next = tabs[0];
                if (e.key === "End") next = tabs[tabs.length - 1];
                if (e.key === "Enter" || e.key === " ") { e.preventDefault(); show(t.getAttribute("data-tab")); }
                if (next) { e.preventDefault(); show(next.getAttribute("data-tab"), true); }
            });
        });

        var initial = (hidden && hidden.value) || (!hidden && read("tabs:" + location.pathname)) || (tabs[0] && tabs[0].getAttribute("data-tab"));
        if (initial) show(initial);
    }

    var msgbox;

    function confirmBox(text, danger) {
        if (!msgbox) {
            msgbox = document.createElement("dialog");
            msgbox.className = "wd-msgbox";
            msgbox.setAttribute("aria-labelledby", "wdMsgboxTitle");
            msgbox.setAttribute("aria-describedby", "wdMsgboxText");
            msgbox.innerHTML =
                '<div class="wd-titlebar"><h1 id="wdMsgboxTitle">Confirmation</h1></div>' +
                '<div class="wd-msgbox-body"><svg aria-hidden="true"><use href="#i-warn"/></svg><p id="wdMsgboxText"></p></div>' +
                '<form method="dialog"><button class="wd-btn" value="ok" data-role="ok">Oui</button><button class="wd-btn" value="cancel" data-role="cancel">Non</button></form>';
            document.body.appendChild(msgbox);
        }
        msgbox.querySelector("#wdMsgboxText").textContent = text;
        var ok = msgbox.querySelector("[data-role=ok]");
        var cancel = msgbox.querySelector("[data-role=cancel]");
        ok.className = "wd-btn " + (danger ? "danger" : "primary");
        ok.autofocus = !danger;
        cancel.autofocus = !!danger;
        msgbox.returnValue = "";
        return new Promise(function (resolve) {
            msgbox.addEventListener("close", function handler() {
                msgbox.removeEventListener("close", handler);
                var result = msgbox.returnValue === "ok";
                msgbox.returnValue = "";
                resolve(result);
            });
            msgbox.showModal();
        });
    }

    function initConfirms() {
        document.addEventListener("click", function (e) {
            var el = e.target.closest("[data-confirm]");
            if (!el) return;
            if (el.getAttribute("data-confirmed") === "1") {
                el.removeAttribute("data-confirmed");
                return;
            }
            e.preventDefault();
            e.stopImmediatePropagation();
            var danger = el.classList.contains("danger") || el.hasAttribute("data-danger");
            confirmBox(el.getAttribute("data-confirm"), danger).then(function (yes) {
                if (!yes) return;
                el.setAttribute("data-confirmed", "1");
                el.click();
            });
        }, true);
    }

    function announce(text) {
        if (typeof document.ariaNotify === "function") {
            document.ariaNotify(text);
            return;
        }
        var live = document.getElementById("wdLive");
        if (live) {
            live.textContent = "";
            setTimeout(function () { live.textContent = text; }, 50);
        }
    }

    function layoutToasts() {
        var offset = 34;
        each(document.querySelectorAll(".wd-toast"), function (t) {
            if (!t.matches(":popover-open")) return;
            t.style.setProperty("--wd-toast-offset", offset + "px");
            offset += t.offsetHeight + 8;
        });
    }

    function toast(text) {
        var region = document.getElementById("wdToasts");
        if (!region || !hasPopover) return false;
        var t = document.createElement("div");
        t.className = "wd-toast";
        t.setAttribute("popover", "manual");
        var id = "toast" + Date.now();
        t.id = id;
        t.innerHTML = '<div class="wd-toast-body"><svg class="wd-ico16" aria-hidden="true"><use href="#i-check"/></svg><span class="wd-toast-text"></span>' +
            '<button type="button" class="wd-msg-close" popovertarget="' + id + '" popovertargetaction="hide" aria-label="Fermer la notification">&#215;</button></div>';
        t.querySelector(".wd-toast-text").textContent = text;
        region.appendChild(t);
        t.showPopover();
        layoutToasts();
        announce(text);

        var timer;
        function arm() {
            clearTimeout(timer);
            timer = setTimeout(function () {
                if (t.matches(":hover") || t.contains(document.activeElement)) { arm(); return; }
                t.hidePopover();
            }, 7000);
        }
        t.addEventListener("toggle", function (e) {
            if (e.newState !== "closed") return;
            var hadFocus = t.contains(document.activeElement);
            setTimeout(function () {
                t.remove();
                layoutToasts();
                if (hadFocus) {
                    var next = document.querySelector(".wd-toast .wd-msg-close");
                    if (next) next.focus();
                }
            }, 250);
        });
        arm();
        return true;
    }

    function initMessages() {
        each(document.querySelectorAll(".wd-msg.ok[data-toast]"), function (m) {
            var text = m.textContent.replace("×", "").trim();
            if (toast(text)) m.remove();
        });
    }

    function initTheme() {
        var meta = document.querySelector('meta[name="color-scheme"]');
        var select = document.getElementById("themeSelect");
        function apply(value) {
            if (meta) meta.content = value || "light dark";
        }
        function current() {
            try { return localStorage.getItem("color-scheme") || ""; } catch (e) { return ""; }
        }
        if (select) {
            var system = window.matchMedia("(prefers-color-scheme: dark)");
            var sysOption = select.querySelector('option[value=""]');
            function label() {
                if (sysOption) sysOption.textContent = "Système (actuellement " + (system.matches ? "sombre" : "clair") + ")";
            }
            label();
            system.addEventListener("change", label);
            select.value = current();
            select.addEventListener("change", function () {
                try {
                    if (select.value) localStorage.setItem("color-scheme", select.value);
                    else localStorage.removeItem("color-scheme");
                } catch (e) { }
                apply(select.value);
            });
        }
        window.addEventListener("storage", function (e) {
            if (e.key !== "color-scheme") return;
            apply(e.newValue);
            if (select) select.value = e.newValue || "";
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        sortStatus = document.createElement("div");
        sortStatus.className = "wd-visually-hidden";
        sortStatus.setAttribute("role", "status");
        document.body.appendChild(sortStatus);

        each(document.querySelectorAll("table.wd-table"), initTable);
        each(document.querySelectorAll("input[data-filter]"), initFilter);
        each(document.querySelectorAll("[data-tabs]"), initTabs);
        initConfirms();
        initMessages();
        initTheme();

        document.addEventListener("keydown", function (e) {
            var sel = document.querySelector("table.wd-table tbody tr.selected");
            if (!sel || (document.activeElement && /INPUT|TEXTAREA|SELECT|BUTTON/.test(document.activeElement.tagName))) return;
            var next = null;
            if (e.key === "ArrowDown") { next = sel.nextElementSibling; while (next && next.hidden) next = next.nextElementSibling; }
            if (e.key === "ArrowUp") { next = sel.previousElementSibling; while (next && next.hidden) next = next.previousElementSibling; }
            if (next) { e.preventDefault(); sel.classList.remove("selected"); next.classList.add("selected"); next.scrollIntoView({ block: "nearest" }); }
            if (e.key === "Enter" && sel.getAttribute("data-href")) window.location.href = sel.getAttribute("data-href");
        });
    });
})();

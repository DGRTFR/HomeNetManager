(function () {
    "use strict";

    function cellValue(row, idx) {
        var cell = row.cells[idx];
        if (!cell) return "";
        var s = cell.getAttribute("data-sort");
        return s !== null ? s : cell.textContent.trim();
    }

    function compare(a, b, type) {
        if (type === "num" || type === "ip" || type === "date") {
            var x = parseFloat(a), y = parseFloat(b);
            if (isNaN(x)) x = Number.MAX_VALUE;
            if (isNaN(y)) y = Number.MAX_VALUE;
            return x - y;
        }
        return a.localeCompare(b, "fr", { sensitivity: "base", numeric: true });
    }

    function ipValue(ip) {
        var p = ip.split(".");
        if (p.length !== 4) return "";
        return String(((+p[0]) * 16777216) + ((+p[1]) * 65536) + ((+p[2]) * 256) + (+p[3]));
    }

    function initTable(table) {
        var head = table.tHead;
        if (!head) return;
        var body = table.tBodies[0];
        Array.prototype.forEach.call(head.rows[0].cells, function (th, idx) {
            var type = th.getAttribute("data-type");
            if (!type) return;
            th.classList.add("sortable");
            th.addEventListener("click", function () {
                var asc = !th.classList.contains("sorted-asc");
                Array.prototype.forEach.call(head.rows[0].cells, function (o) { o.classList.remove("sorted-asc", "sorted-desc"); });
                th.classList.add(asc ? "sorted-asc" : "sorted-desc");
                var rows = Array.prototype.slice.call(body.rows);
                rows.sort(function (r1, r2) {
                    var a = cellValue(r1, idx), b = cellValue(r2, idx);
                    if (type === "ip") { a = ipValue(a); b = ipValue(b); }
                    var c = compare(a, b, type);
                    return asc ? c : -c;
                });
                rows.forEach(function (r) { body.appendChild(r); });
                try { sessionStorage.setItem("sort:" + table.id, idx + ":" + (asc ? 1 : 0)); } catch (e) { }
            });
        });

        body.addEventListener("click", function (e) {
            var tr = e.target.closest("tr");
            if (!tr || e.target.closest("a,button,input,select")) return;
            Array.prototype.forEach.call(body.querySelectorAll("tr.selected"), function (r) { r.classList.remove("selected"); });
            tr.classList.add("selected");
        });
        body.addEventListener("dblclick", function (e) {
            var tr = e.target.closest("tr[data-href]");
            if (tr && !e.target.closest("a,button,input,select")) window.location.href = tr.getAttribute("data-href");
        });

        try {
            var saved = sessionStorage.getItem("sort:" + table.id);
            if (saved) {
                var parts = saved.split(":");
                var th = head.rows[0].cells[+parts[0]];
                if (th && th.classList.contains("sortable")) {
                    th.click();
                    if (parts[1] === "0") th.click();
                }
            }
        } catch (e) { }
    }

    function initFilter(input) {
        var table = document.getElementById(input.getAttribute("data-filter"));
        if (!table) return;
        var counter = document.querySelector("[data-count-for='" + table.id + "']");
        var selects = document.querySelectorAll("select[data-filter-table='" + table.id + "']");

        function apply() {
            var terms = input.value.toLowerCase().split(/\s+/).filter(Boolean);
            var visible = 0;
            Array.prototype.forEach.call(table.tBodies[0].rows, function (r) {
                var text = (r.getAttribute("data-search") || r.textContent).toLowerCase();
                var ok = terms.every(function (t) { return text.indexOf(t) >= 0; });
                Array.prototype.forEach.call(selects, function (s) {
                    if (!ok || !s.value) return;
                    var attr = r.getAttribute("data-" + s.getAttribute("data-attr")) || "";
                    if ((" " + attr + " ").indexOf(" " + s.value + " ") < 0) ok = false;
                });
                r.style.display = ok ? "" : "none";
                if (ok) visible++;
            });
            if (counter) counter.textContent = visible + " / " + table.tBodies[0].rows.length + " enregistrement(s)";
            try {
                sessionStorage.setItem("filter:" + table.id, JSON.stringify({ q: input.value, s: Array.prototype.map.call(selects, function (s) { return s.value; }) }));
            } catch (e) { }
        }

        try {
            var st = JSON.parse(sessionStorage.getItem("filter:" + table.id) || "null");
            if (st) {
                input.value = st.q || "";
                Array.prototype.forEach.call(selects, function (s, i) { if (st.s && st.s[i] !== undefined) s.value = st.s[i]; });
            }
        } catch (e) { }

        input.addEventListener("input", apply);
        input.addEventListener("keydown", function (e) {
            if (e.key === "Enter") e.preventDefault();
            if (e.key === "Escape") { input.value = ""; apply(); }
        });
        Array.prototype.forEach.call(selects, function (s) { s.addEventListener("change", apply); });
        apply();
    }

    function initTabs(container) {
        var hidden = document.getElementById(container.getAttribute("data-tabs"));
        var tabs = container.querySelectorAll(".wd-tab");
        function show(name) {
            Array.prototype.forEach.call(tabs, function (t) { t.classList.toggle("active", t.getAttribute("data-tab") === name); });
            Array.prototype.forEach.call(document.querySelectorAll(".wd-tabpage"), function (p) { p.classList.toggle("active", p.id === "tab-" + name); });
            if (hidden) hidden.value = name;
        }
        Array.prototype.forEach.call(tabs, function (t) {
            t.addEventListener("click", function () { show(t.getAttribute("data-tab")); });
        });
        var initial = (hidden && hidden.value) || (tabs[0] && tabs[0].getAttribute("data-tab"));
        if (initial) show(initial);
    }

    document.addEventListener("DOMContentLoaded", function () {
        Array.prototype.forEach.call(document.querySelectorAll("table.wd-table"), initTable);
        Array.prototype.forEach.call(document.querySelectorAll("input[data-filter]"), initFilter);
        Array.prototype.forEach.call(document.querySelectorAll("[data-tabs]"), initTabs);

        document.addEventListener("keydown", function (e) {
            var sel = document.querySelector("table.wd-table tbody tr.selected");
            if (!sel || document.activeElement && /INPUT|TEXTAREA|SELECT/.test(document.activeElement.tagName)) return;
            var next = null;
            if (e.key === "ArrowDown") { next = sel.nextElementSibling; while (next && next.style.display === "none") next = next.nextElementSibling; }
            if (e.key === "ArrowUp") { next = sel.previousElementSibling; while (next && next.style.display === "none") next = next.previousElementSibling; }
            if (next) { e.preventDefault(); sel.classList.remove("selected"); next.classList.add("selected"); next.scrollIntoView({ block: "nearest" }); }
            if (e.key === "Enter" && sel.getAttribute("data-href")) window.location.href = sel.getAttribute("data-href");
        });

        Array.prototype.forEach.call(document.querySelectorAll(".wd-msg.ok"), function (m) {
            setTimeout(function () { m.style.transition = "opacity .6s"; m.style.opacity = "0"; setTimeout(function () { m.style.display = "none"; }, 650); }, 6000);
        });
    });
})();

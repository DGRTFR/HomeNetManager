(function () {
    "use strict";

    var chart = document.getElementById("liveChart");
    if (!chart) return;
    var url = chart.closest("form").getAttribute("action").replace(/[^\/]*$/, "") + "ConsoLive.ashx";
    var rxLine = document.getElementById("liveRx");
    var txLine = document.getElementById("liveTx");
    var now = document.getElementById("liveNow");
    var status = document.getElementById("liveStatus");
    var maxLabel = document.getElementById("liveMax");
    var points = 90;
    var width = 600;
    var height = 140;
    var windowMs = 10000;
    var rx = [];
    var tx = [];
    var raw = [];
    var timer = null;
    var running = false;
    var scaleMax = 1e6;
    var nf = new Intl.NumberFormat("fr-FR", { maximumFractionDigits: 1, minimumFractionDigits: 1 });

    function mbps(bitsPerSecond) {
        return nf.format(bitsPerSecond / 1e6);
    }

    function draw() {
        var peak = Math.max.apply(null, rx.concat(tx, [0])) * 1.15;
        scaleMax = Math.max(1e6, peak, scaleMax * 0.98);
        function line(values) {
            var step = width / (points - 1);
            var offset = (points - values.length) * step;
            return values.map(function (v, i) {
                return (offset + i * step).toFixed(1) + "," + (height - 4 - (v / scaleMax) * (height - 10)).toFixed(1);
            }).join(" ");
        }
        rxLine.setAttribute("points", line(rx));
        txLine.setAttribute("points", line(tx));
        maxLabel.textContent = "échelle : " + mbps(scaleMax) + " Mbit/s";
    }

    function push(down, up) {
        rx.push(down);
        tx.push(up);
        if (rx.length > points) { rx.shift(); tx.shift(); }
        now.textContent = mbps(down) + " / " + mbps(up);
        draw();
    }

    var wrap = 4294967296;
    var offsetRx = 0;
    var offsetTx = 0;
    var prevRaw = null;

    function unwrap(d) {
        if (prevRaw) {
            if (d.rx < prevRaw.rx && prevRaw.rx < wrap) offsetRx += wrap;
            if (d.tx < prevRaw.tx && prevRaw.tx < wrap) offsetTx += wrap;
        }
        prevRaw = { rx: d.rx, tx: d.tx };
        return { t: d.t, rx: d.rx + offsetRx, tx: d.tx + offsetTx };
    }

    function record(d) {
        d = unwrap(d);
        var last = raw.length ? raw[raw.length - 1] : null;
        if (last && d.t <= last.t) return;
        if (last && (d.rx < last.rx || d.tx < last.tx)) raw = [];
        last = raw.length ? raw[raw.length - 1] : null;
        if (last && raw.length && d.rx === last.rx && d.tx === last.tx) {
            if (d.t - last.t > windowMs * 2) push(0, 0);
            else if (rx.length) push(rx[rx.length - 1], tx[tx.length - 1]);
            return;
        }
        raw.push(d);
        while (raw.length > 2 && d.t - raw[1].t >= windowMs) raw.shift();
        if (raw.length < 2) return;
        var first = raw[0];
        var seconds = (d.t - first.t) / 1000;
        if (seconds <= 0) return;
        push(Math.max(0, (d.rx - first.rx) * 8 / seconds), Math.max(0, (d.tx - first.tx) * 8 / seconds));
    }

    function schedule() {
        if (running) timer = setTimeout(tick, 2000);
    }

    function tick() {
        fetch(url, { cache: "no-store", credentials: "same-origin" })
            .then(function (r) { return r.json(); })
            .then(function (d) {
                if (d.error) throw new Error(d.error);
                record(d);
                status.textContent = "moyenne glissante sur 10 s";
            })
            .catch(function (e) {
                status.textContent = "Livebox injoignable : " + e.message;
            })
            .then(schedule);
    }

    function start() {
        if (running) return;
        running = true;
        raw = [];
        prevRaw = null;
        offsetRx = 0;
        offsetTx = 0;
        tick();
    }

    function stop() {
        running = false;
        clearTimeout(timer);
    }

    document.addEventListener("visibilitychange", function () {
        if (document.hidden) stop(); else start();
    });
    start();
})();

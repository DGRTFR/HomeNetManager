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
    var points = 60;
    var width = 600;
    var height = 140;
    var rx = [];
    var tx = [];
    var previous = null;
    var timer = null;
    var nf = new Intl.NumberFormat("fr-FR", { maximumFractionDigits: 1, minimumFractionDigits: 1 });

    function mbps(bitsPerSecond) {
        return nf.format(bitsPerSecond / 1e6);
    }

    function draw() {
        var max = Math.max(1e6, Math.max.apply(null, rx.concat(tx, [0])) * 1.15);
        function line(values) {
            var step = width / (points - 1);
            var offset = (points - values.length) * step;
            return values.map(function (v, i) {
                return (offset + i * step).toFixed(1) + "," + (height - 4 - (v / max) * (height - 10)).toFixed(1);
            }).join(" ");
        }
        rxLine.setAttribute("points", line(rx));
        txLine.setAttribute("points", line(tx));
        maxLabel.textContent = "échelle : " + mbps(max) + " Mbit/s";
    }

    function tick() {
        fetch(url, { cache: "no-store", credentials: "same-origin" })
            .then(function (r) { return r.json(); })
            .then(function (d) {
                if (d.error) throw new Error(d.error);
                if (previous && d.t > previous.t) {
                    var seconds = (d.t - previous.t) / 1000;
                    var down = d.rx >= previous.rx ? (d.rx - previous.rx) * 8 / seconds : 0;
                    var up = d.tx >= previous.tx ? (d.tx - previous.tx) * 8 / seconds : 0;
                    rx.push(down);
                    tx.push(up);
                    if (rx.length > points) { rx.shift(); tx.shift(); }
                    now.textContent = mbps(down) + " / " + mbps(up);
                    draw();
                }
                previous = d;
                status.textContent = "mesure toutes les 3 s";
            })
            .catch(function (e) {
                status.textContent = "Livebox injoignable : " + e.message;
            });
    }

    function start() {
        if (timer) return;
        previous = null;
        tick();
        timer = setInterval(tick, 3000);
    }

    function stop() {
        clearInterval(timer);
        timer = null;
    }

    document.addEventListener("visibilitychange", function () {
        if (document.hidden) stop(); else start();
    });
    start();
})();

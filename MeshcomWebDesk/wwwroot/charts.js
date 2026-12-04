// Charts page: click (or tap) in a chart to pick the data point nearest to the pointer.
// A marker, a guide line and a label "Station - time - value unit" are drawn inside the SVG itself
// (so a re-render of the chart removes them together with the old chart). A second click on the
// same point, or a click far away from every point, clears the pick.
(function () {
    var NS = 'http://www.w3.org/2000/svg';
    var MAX_DIST = 36; // in SVG user units (the chart is 720 wide)

    function el(name, attrs) {
        var e = document.createElementNS(NS, name);
        for (var k in attrs) e.setAttribute(k, attrs[k]);
        return e;
    }

    function clear(svg) {
        var old = svg.querySelector('g.chart-sel');
        if (old) old.remove();
    }

    function pick(svg, c) {
        var plot = (svg.getAttribute('data-plot') || '50,12,706,270').split(',').map(Number); // left, top, right, bottom
        var cx = c.cx.baseVal.value, cy = c.cy.baseVal.value;
        var color = c.getAttribute('data-c') || 'currentColor';

        var g = el('g', { 'class': 'chart-sel', 'data-key': cx.toFixed(1) + ',' + cy.toFixed(1) + ',' + (c.getAttribute('data-tip') || '') });
        g.appendChild(el('line', { 'class': 'chart-sel-line', x1: cx, x2: cx, y1: plot[1], y2: plot[3] }));
        g.appendChild(el('circle', { cx: cx, cy: cy, r: 5.5, fill: 'none', stroke: color, 'stroke-width': 2 }));
        g.appendChild(el('circle', { cx: cx, cy: cy, r: 3, fill: color }));

        var label = el('text', { 'class': 'chart-sel-text', x: 0, y: 0 });
        label.textContent = c.getAttribute('data-tip') || '';
        var bg = el('rect', { 'class': 'chart-sel-bg', rx: 4, ry: 4 });
        g.appendChild(bg);
        g.appendChild(label);
        svg.appendChild(g);

        // Place the label: right of the point unless it would leave the plot; at the top unless the point is up there.
        var bb = label.getBBox();
        var w = bb.width + 12, h = bb.height + 6;
        var x = cx + 10;
        if (x + w > plot[2]) x = cx - 10 - w;
        if (x < plot[0]) x = plot[0];
        var y = cy < plot[1] + h + 14 ? plot[3] - h - 6 : plot[1] + 6;
        bg.setAttribute('x', x); bg.setAttribute('y', y);
        bg.setAttribute('width', w); bg.setAttribute('height', h);
        label.setAttribute('x', x + 6);
        label.setAttribute('y', y + 3 - bb.y); // the text was measured at y=0, so shift by -bb.y
    }

    document.addEventListener('click', function (e) {
        var svg = e.target.closest ? e.target.closest('svg.chart-svg') : null;
        if (!svg) return;
        var ctm = svg.getScreenCTM();
        if (!ctm) return;
        var p = svg.createSVGPoint();
        p.x = e.clientX; p.y = e.clientY;
        p = p.matrixTransform(ctm.inverse());

        var best = null, bd = Infinity;
        svg.querySelectorAll('circle.chart-pt').forEach(function (c) {
            var dx = c.cx.baseVal.value - p.x, dy = c.cy.baseVal.value - p.y;
            var d = dx * dx + dy * dy;
            if (d < bd) { bd = d; best = c; }
        });

        var cur = svg.querySelector('g.chart-sel');
        var curKey = cur ? cur.getAttribute('data-key') : null;
        clear(svg);
        if (!best || Math.sqrt(bd) > MAX_DIST) return;
        var key = best.cx.baseVal.value.toFixed(1) + ',' + best.cy.baseVal.value.toFixed(1) + ',' + (best.getAttribute('data-tip') || '');
        if (key === curKey) return; // same point again: toggle off
        pick(svg, best);
    });
})();

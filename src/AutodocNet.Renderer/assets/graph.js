"use strict";
(() => {
  const svg = document.getElementById("graph");
  const dataElement = document.getElementById("graph-data");
  if (!svg || !dataElement) return;
  const data = JSON.parse(dataElement.textContent);
  const viewport = document.getElementById("graph-viewport");
  const selection = document.getElementById("graph-selection");
  const filter = document.getElementById("graph-filter");
  const inferred = document.getElementById("graph-inferred");
  const ns = "http://www.w3.org/2000/svg";
  let scale = 1, tx = 0, ty = 0, drag = null;
  const position = new Map();
  data.nodes.forEach((node, index) => position.set(node.id, { x: 55 + (index % 4) * 235, y: 45 + Math.floor(index / 4) * 115 }));
  const maxY = Math.max(650, Math.ceil(data.nodes.length / 4) * 115 + 45);
  const element = (name, attrs = {}, text) => {
    const result = document.createElementNS(ns, name);
    for (const [key, value] of Object.entries(attrs)) result.setAttribute(key, value);
    if (text !== undefined) result.textContent = text;
    return result;
  };
  const transform = () => viewport.setAttribute("transform", `translate(${tx} ${ty}) scale(${scale})`);
  const select = node => {
    selection.replaceChildren();
    if (!node) { selection.textContent = "Select a node to see its details."; return; }
    selection.append(document.createTextNode(node.label + " (" + node.type + ")"));
    if (node.url) { const link = document.createElement("a"); link.href = node.url; link.textContent = "Open details"; selection.append(document.createElement("br"), link); }
  };
  const edgePath = (a, b) => {
    if (a.x === b.x && a.y === b.y) return "";
    const dx = b.x - a.x, dy = b.y - a.y;
    const horizontal = Math.abs(dx) > Math.abs(dy);
    const start = horizontal ? (dx > 0 ? [a.x + 205, a.y + 25] : [a.x, a.y + 25]) : [a.x + 102, a.y + (dy > 0 ? 50 : 0)];
    const end = horizontal ? (dx > 0 ? [b.x, b.y + 25] : [b.x + 205, b.y + 25]) : [b.x + 102, b.y + (dy > 0 ? 0 : 50)];
    return `M${start[0]},${start[1]} C${(start[0] + end[0]) / 2},${start[1]} ${(start[0] + end[0]) / 2},${end[1]} ${end[0]},${end[1]}`;
  };
  const draw = () => {
    viewport.replaceChildren(); select(null);
    const visible = new Set(data.nodes.filter(n => filter.value === "all" || n.type === filter.value).map(n => n.id));
    for (const edge of data.edges) {
      if (!visible.has(edge.from) || !visible.has(edge.to) || (edge.inferred && !inferred.checked)) continue;
      const path = element("path", { d: edgePath(position.get(edge.from), position.get(edge.to)), class: "graph-edge" + (edge.inferred ? " inferred" : ""), "marker-end": "url(#arrow)" });
      const title = edge.kind + (edge.inferred ? " (inferred)" : " (confirmed)") + (edge.evidence ? ": " + edge.evidence : "");
      path.append(element("title", {}, title)); viewport.append(path);
    }
    for (const node of data.nodes) {
      if (!visible.has(node.id)) continue;
      const p = position.get(node.id);
      const group = element("g", { class: "graph-node", transform: `translate(${p.x} ${p.y})`, tabindex: node.url ? "-1" : "0", role: node.url ? "link" : "button", "aria-label": node.label + " (" + node.type + ")" });
      group.append(element("rect", { width: 205, height: 50, rx: 6 }), element("text", { x: 9, y: 22 }, node.label.length > 24 ? node.label.slice(0, 23) + "…" : node.label), element("text", { x: 9, y: 40 }, node.type));
      const open = () => { if (node.url) window.location.href = node.url; };
      group.addEventListener("click", () => { select(node); open(); });
      group.addEventListener("focus", () => select(node));
      group.addEventListener("keydown", event => { if (event.key === "Enter" || event.key === " ") { event.preventDefault(); select(node); open(); } });
      if (node.url) {
        const anchor = element("a", { href: node.url, tabindex: "0", role: "link", "aria-label": node.label + " (" + node.type + ")" });
        anchor.addEventListener("focus", () => select(node));
        anchor.addEventListener("keydown", event => { if (event.key === "Enter" || event.key === " ") { event.preventDefault(); select(node); open(); } });
        anchor.append(group); viewport.append(anchor);
      } else viewport.append(group);
    }
  };
  const zoom = factor => { scale = Math.min(3, Math.max(.25, scale * factor)); transform(); };
  for (const button of document.querySelectorAll("[data-graph]")) button.addEventListener("click", () => {
    if (button.dataset.graph === "zoom-in") zoom(1.2);
    if (button.dataset.graph === "zoom-out") zoom(1 / 1.2);
    if (button.dataset.graph === "reset") { scale = 1; tx = 0; ty = 0; transform(); }
  });
  filter.addEventListener("change", draw); inferred.addEventListener("change", draw);
  svg.addEventListener("keydown", event => {
    if (event.target !== svg) return;
    if (event.key === "+" || event.key === "=") { zoom(1.2); event.preventDefault(); }
    if (event.key === "-") { zoom(1 / 1.2); event.preventDefault(); }
    if (event.key.startsWith("Arrow")) {
      if (event.key === "ArrowLeft") tx += 35; if (event.key === "ArrowRight") tx -= 35;
      if (event.key === "ArrowUp") ty += 35; if (event.key === "ArrowDown") ty -= 35;
      transform(); event.preventDefault();
    }
  });
  svg.addEventListener("wheel", event => { event.preventDefault(); zoom(event.deltaY < 0 ? 1.1 : 1 / 1.1); }, { passive: false });
  svg.addEventListener("pointerdown", event => { if (event.target.closest(".graph-node")) return; drag = [event.clientX, event.clientY, tx, ty]; svg.setPointerCapture(event.pointerId); });
  svg.addEventListener("pointermove", event => { if (!drag) return; tx = drag[2] + (event.clientX - drag[0]) * 1000 / svg.clientWidth; ty = drag[3] + (event.clientY - drag[1]) * 650 / svg.clientHeight; transform(); });
  svg.addEventListener("pointerup", () => { drag = null; });
  svg.addEventListener("pointercancel", () => { drag = null; });
  svg.setAttribute("viewBox", `0 0 1000 ${maxY}`);
  draw(); transform();
})();

"use strict";
(() => {
  const input = document.getElementById("site-search");
  const results = document.getElementById("search-results");
  if (!input || !results) return;
  const data = window.AUTODOC_SEARCH || [];
  const base = document.querySelector('script[src$="search-index.js"]').getAttribute("src").replace(/search-index\.js$/, "");
  const root = base.replace(/assets\/$/, "");
  const clear = () => { results.replaceChildren(); results.hidden = true; };
  const search = () => {
    const query = input.value.trim().toLowerCase();
    clear();
    if (!query) return;
    const matches = data.filter(item => (item.title + " " + item.type + " " + item.text).toLowerCase().includes(query)).slice(0, 20);
    if (!matches.length) {
      const item = document.createElement("li"); item.textContent = "No results"; results.append(item);
    }
    for (const match of matches) {
      const item = document.createElement("li"); const link = document.createElement("a");
      link.href = root + match.url; link.textContent = match.title + " (" + match.type + ")";
      item.append(link); results.append(item);
    }
    results.hidden = false;
  };
  input.addEventListener("input", search);
  input.addEventListener("keydown", event => {
    if (event.key === "Escape") clear();
    if (event.key === "ArrowDown" && !results.hidden) { const first = results.querySelector("a"); if (first) { first.focus(); event.preventDefault(); } }
  });
  document.addEventListener("click", event => { if (!event.target.closest(".search")) clear(); });
})();

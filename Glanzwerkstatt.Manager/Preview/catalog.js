(() => {
  const { data, isGallery, setLink } = window.managerSite;
  const one = (selector, root = document) => root.querySelector(selector);
  const all = (selector, root = document) => [...root.querySelectorAll(selector)];
  const visible = (items) => items.filter((item) => item.Enabled !== false);
  const groupName = (item) => item.Group.trim();

  function element(tag, className = "", text = "") {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text) node.textContent = text;
    return node;
  }

  // Map preserves both the order of the groups and the order inside each group.
  function grouped(items, category) {
    const groups = new Map();
    for (const item of items) {
      const key = category(item);
      if (!groups.has(key)) groups.set(key, []);
      groups.get(key).push(item);
    }
    return groups;
  }

  function action(item, className) {
    if (!item.Label || !item.Link) return null;
    const link = element("a", className, item.Label);
    if (!setLink(link, item.Link)) return null;
    return link;
  }

  function priceTag(tag, value) {
    const price = element(tag, "", value);
    // The regular short prices stay on one line. Longer descriptions need to wrap.
    if (value.length > 12) price.style.whiteSpace = "normal";
    return price;
  }

  function packageDetails(item, original) {
    const details = original ?? element("details");
    const summary = element("summary", "", item.Title);
    summary.append(priceTag("small", item.Price));
    const content = one(".package-detail", details) ?? element("div", "package-detail");
    const button = one("a", content);
    button?.remove();

    // Preserve the original headings and lists if only the price or name changed.
    if (!original || item.Body !== item.Original?.Body) {
      const headings = new Set(all("h4", content).map((h) => h.textContent.trim()));
      content.replaceChildren();
      for (const line of item.Body.split(/\r?\n/)) {
        if (/^[•-]\s+/.test(line)) {
          if (content.lastElementChild?.tagName !== "UL") content.append(element("ul"));
          content.lastElementChild.append(element("li", "", line.slice(2)));
        } else if (line.trim()) {
          content.append(element(headings.has(line) ? "h4" : "p", "", line));
        }
      }
    }

    const link = action(item, button?.className ?? "btn secondary");
    if (link) {
      if (item.Link === "#kontakt") {
        if (item.Title === item.Original?.Title) {
          link.dataset.package = item.Title;
        } else {
          // The original contact helper only knows the three factory package names.
          link.addEventListener("click", () => {
            const hint = one("#requestHint");
            if (!hint) return;
            hint.textContent = item.Title + " ausgewählt – nenne uns bitte Fahrzeugmodell, Baujahr und den aktuellen Zustand.";
            hint.classList.add("selected-request");
          });
        }
      }
      content.append(link);
    }
    details.replaceChildren(summary, content);
    return details;
  }

  function priceRow(item) {
    const row = element("div", "row");
    const name = element(item.Body ? "div" : "span", "", item.Title);
    if (item.Body) {
      const copy = element("p", "", item.Body);
      copy.style.whiteSpace = "pre-line";
      name.append(copy);
    }
    const link = action(item, "line-link");
    if (link) {
      if (!item.Body) name.append(element("br"));
      name.append(link);
    }
    row.append(name, priceTag("span", item.Price));
    return row;
  }

  function prices() {
    const items = visible(data.Prices);
    const packages = one("#pakete .packages");
    const originals = new Map(all("details", packages).map((node, i) => ["r" + i, node]));
    const isPackage = (item) => groupName(item).toLowerCase() === "pakete";
    packages.replaceChildren(
      ...items.filter(isPackage).map((item) => packageDetails(item, originals.get(item.Key))),
    );
    if (!packages.childElementCount) packages.closest(".package-layout").remove();

    const tabs = one("#preise .tabs");
    const buttons = one(".tab-buttons", tabs);
    const existing = new Map(all('[role="tab"]', tabs).map((button) => [button.textContent.trim(), button]));
    const categories = grouped(items.filter((item) => !isPackage(item)),
      (item) => groupName(item).split(" · ")[0] || "Weitere Preise");
    buttons.replaceChildren();
    const panels = [];
    for (const [title, rows] of categories) {
      const button = existing.get(title) ?? element("button", "", title);
      const id = button.dataset.tab || "tab-entwurf-" + panels.length;
      const panel = document.getElementById(id) ?? element("div", "tab-panel");
      const grid = one(".price-grid", panel) ?? element("div", "price-grid");
      const selected = panels.length === 0;
      button.type = "button";
      button.id = "tab-button-" + id.slice(4);
      button.dataset.tab = id;
      button.setAttribute("role", "tab");
      button.setAttribute("aria-controls", id);
      button.setAttribute("aria-selected", String(selected));
      button.tabIndex = selected ? 0 : -1;
      button.classList.toggle("active", selected);
      panel.id = id;
      panel.setAttribute("role", "tabpanel");
      panel.setAttribute("aria-labelledby", button.id);
      panel.classList.toggle("active", selected);
      panel.hidden = !selected;
      grid.replaceChildren();
      for (const [name, group] of grouped(rows, groupName)) {
        const card = element("div", "price-card");
        card.append(element("h3", "", name.split(" · ").slice(1).join(" · ") || title));
        card.append(...group.map(priceRow));
        grid.append(card);
      }
      panel.prepend(grid);
      buttons.append(button);
      panels.push(panel);
    }
    // Keep service links usable even after every row of their tab has been removed.
    tabs.replaceChildren(buttons, ...panels);
    if (!panels.length) tabs.remove();
    for (const link of all("[data-price]")) {
      if (!document.getElementById("tab-button-" + link.dataset.price)) delete link.dataset.price;
    }
  }

  function galleryCard(item, original) {
    const card = original ?? element("article", "media-card");
    if (!original) {
      const image = element("img");
      image.loading = "lazy";
      card.append(image, element("span", "tag"));
    }
    one(".tag", card).textContent = item.Title;
    if (item.IsVideo) {
      const video = one("video", card);
      video.setAttribute("aria-label", item.Title || item.Alt);
      if (card.hasAttribute("aria-label")) card.setAttribute("aria-label", item.Title);
      // site.js creates the poster button after this script has run.
      document.addEventListener("DOMContentLoaded", () => {
        const poster = one(".video-launch img", card);
        if (poster) poster.alt = item.Alt;
      }, { once: true });
    } else {
      const image = one("img", card);
      image.alt = item.Alt;
      if (item.MediaUrl) {
        image.src = item.MediaUrl;
        card.dataset.img = item.MediaUrl;
      }
    }
    return card;
  }

  function gallery() {
    const items = visible(data.Gallery);
    const originals = new Map(all("article.media-card").map((node, i) => ["g" + i, node]));
    const cards = new Map(items.map((item) => [item, galleryCard(item, originals.get(item.Key))]));
    const nav = one(".album-nav");
    const stills = one("#showcase .stills");
    const print = one(".print", stills);
    const ford = items.find((item) => item.Key === "g18");
    if (!ford) print.remove();
    else {
      if (ford.MediaUrl) print.src = ford.MediaUrl;
      if (ford.Alt !== ford.Original?.Alt || ford.MediaUrl) print.alt = ford.Alt;
    }

    const film = items.find((item) => item.Key === "g0" && groupName(item) === "Film");
    if (!film) {
      originals.get("g0").remove();
      originals.get("g0").classList.remove("showcase-card");
      one('a[href="#showcase"]', nav)?.remove();
      if (ford) {
        print.style.position = "static";
        print.style.width = "100%";
        stills.style.paddingTop = "0";
      } else stills.remove();
    }

    // Keep the text editor's headings, including deliberately hidden ones.
    const albums = new Map([
      ["Porsche", ["bilder", one("#bilder .section-head")]],
      ["BMW", ["bmw", one("#bmw")]],
      ["Weitere Arbeiten", ["videos", one("#videos .section-head")]],
    ]);
    const links = new Map(all("a", nav).map((link) => [link.hash.slice(1), link]));
    const source = one("#bilder");
    const other = one("#videos");
    const groups = grouped(items.filter((item) => item !== film), (item) => groupName(item) || "Galerie");
    const chapters = [];
    for (const [name, group] of groups) {
      const known = albums.get(name);
      const [id, heading] = known ?? ["album-" + chapters.length, element("div", "section-head")];
      let link = links.get(id);
      if (!known) {
        heading.append(element("h2", "", name));
        link = element("a", "", name);
        link.href = "#" + id;
        nav.append(link);
      }
      if (link) nav.append(link);

      // BMW shares the Porsche section in the original gallery.
      const share = id === "bmw" && chapters.at(-1) === source;
      const section = id === "bilder" || share ? source : id === "videos" ? other : element("section", "section");
      const container = one(".container", section) ?? element("div", "container");
      if (!share) {
        if (id !== "bmw") section.id = id;
        container.replaceChildren();
        section.append(container);
        chapters.push(section);
      }
      const grid = element("div", "media-grid");
      container.append(heading, grid);
      const photos = group.map((item) => cards.get(item));
      if (id === "bilder") {
        grid.id = "porsche";
        grid.append(...photos.splice(0, 5));
        if (photos.length) {
          const continuation = element("div", "media-grid continuation");
          continuation.append(...photos);
          container.append(continuation);
        }
      } else grid.append(...photos);
    }
    for (const [name, [id]] of albums) if (!groups.has(name)) links.get(id)?.remove();
    source.remove();
    other.remove();
    nav.after(...chapters);
    if (!nav.childElementCount) nav.remove();
    const browse = one('#showcase a[href="#bilder"]');
    if (browse && !groups.has("Porsche")) {
      if (!chapters.length) browse.remove();
      else browse.href = "#" + (chapters[0].id || "bmw");
    }
  }

  if (isGallery) gallery();
  else prices();
})();

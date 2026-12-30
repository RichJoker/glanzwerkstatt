(() => {
  const { data, isGallery, setLink } = window.managerSite;
  const pages = data.Pages.filter(page => page.Enabled !== false);
  const entries = new Map(pages.map(page => [page.Key, page]));
  const page = number => entries.get("p" + number);
  const changed = (item, field) => item[field] !== item.Original?.[field];
  const find = (selector, root = document) => root.querySelector(selector);
  const all = (selector, root = document) => [...root.querySelectorAll(selector)];
  const blocks = body => body.replaceAll("\r", "").trim().split(/\n\s*\n/).filter(Boolean);

  function write(node, value) {
    node.textContent = value;
    if (value.includes("\n")) node.style.whiteSpace = "pre-line";
    return node;
  }

  function add(parent, tag, value = "", className = "") {
    const node = document.createElement(tag);
    if (className) node.className = className;
    parent.append(node);
    return write(node, value);
  }

  // Keep the site's inline icons and their position relative to the label.
  function action(anchor, item, label = item?.Label, target = item?.Link) {
    if (!anchor) return;
    if (!item || !label || !target) {
      anchor.remove();
      return;
    }
    const caption = [...anchor.childNodes].find(n => n.nodeType === Node.TEXT_NODE && n.data.trim());
    if (caption) caption.data = label;
    else if (!find("svg", anchor)) anchor.textContent = label;
    if (anchor.hasAttribute("aria-label")) anchor.setAttribute("aria-label", label);
    if (target !== "#preise") anchor.removeAttribute("data-price");
    setLink(anchor, target);
  }

  function extraLink(parent, item) {
    if (item.Label && item.Link) action(add(parent, "a", "", "line-link"), item);
  }

  // Keep structural containers and IDs in place for the gallery and price tabs.
  function heading(root, item, body = item?.Body) {
    if (!item) {
      root.replaceChildren();
      root.style.display = "none";
      return;
    }
    if (changed(item, "Title")) write(find("h2", root), item.Title);
    if (changed(item, "Body")) write(find("p", root), body);
    extraLink(root, item);
  }

  // Keys follow Texte.json, never the editable titles or the current list order.
  function collection(parent, selector, first, render) {
    const nodes = new Map(all(selector, parent).map((node, i) => ["p" + (first + i), node]));
    for (const [key, node] of nodes) if (!entries.has(key)) node.remove();
    for (const item of pages) {
      const node = nodes.get(item.Key);
      if (!node) continue;
      render(node, item);
      parent.append(node);
    }
  }

  const meta = page(isGallery ? 30 : 29);
  document.title = meta?.Title ?? "";
  find('meta[name="description"]').content = meta?.Body ?? "";

  const intro = find(isGallery ? ".gallery-intro" : ".intro");
  const hero = page(isGallery ? 12 : 0);
  for (const [tag, field] of [["h1", "Title"], ["p", "Body"]]) {
    if (!hero) find(tag, intro).remove();
    else if (changed(hero, field)) write(find(tag, intro), hero[field]);
  }
  action(find(".actions .btn", intro), hero);

  // Keep the default call and mail actions in sync with edited contact details.
  // A deliberately entered link always takes precedence.
  function contactTarget(item) {
    if (!item || changed(item, "Link") || !changed(item, "Body")) return item?.Link;
    const value = item.Body.trim();
    if (item.Key === "p18") {
      const number = value.replace(/[\s/().-]/g, "");
      if (/^\+?\d{5,15}$/.test(number)) return "tel:" + number;
    }
    if (item.Key === "p19" && /^[^\s@?&#]+@[^\s@?&#]+\.[^\s@?&#]+$/.test(value))
      return "mailto:" + value + item.Link.replace(/^[^?]*/, "");
    return item.Link;
  }

  // The phone, social links and appointment bar occur on both pages.
  const phone = page(18), email = page(19), instagram = page(20), whatsapp = page(23);
  const call = find(".call");
  if (!phone) call.remove();
  else {
    if (changed(phone, "Body")) {
      write(find("span", call), phone.Body);
      call.setAttribute("aria-label", phone.Body + " anrufen");
    }
    setLink(call, contactTarget(phone));
  }
  for (const a of all('a[href^="https://www.instagram.com/"]')) {
    if (!a.closest(".contact-card")) action(a, instagram,
      a.matches(".social") && instagram ? instagram.Label + " öffnen" : instagram?.Label);
  }
  const appointment = page(0);
  for (const a of all(".contact-dock > a, .gallery-intro .actions .line-link"))
    action(a, appointment);

  // index.html and site.js also set the WhatsApp message. Apply edited links last.
  const waLinks = all('.links a[href^="https://wa.me/"], .socials a[href^="https://wa.me/"]');
  const contactButton = find(".contact-actions a");
  const contact = page(16);
  let waUrl = whatsapp?.Link;
  if (whatsapp && !changed(whatsapp, "Link") && changed(whatsapp, "Body"))
    waUrl = waUrl.split("?")[0] + "?text=" + encodeURIComponent(whatsapp.Body);
  document.addEventListener("DOMContentLoaded", () => {
    for (const a of waLinks) action(a, whatsapp, a.matches(".social") ? whatsapp?.Label : whatsapp?.Title, waUrl);
    if (contactButton) {
      const ownLink = contact && changed(contact, "Link");
      action(contactButton, contact, contact?.Label, ownLink ? contact.Link : waUrl ?? "");
    }
  }, { once: true });

  if (isGallery) {
    ["bilder", "bmw", "videos"].forEach((id, i) => {
      const item = page(13 + i);
      heading(find(id === "bmw" ? "#bmw" : "#" + id + " .section-head"), item);
      const link = find('.album-nav a[href="#' + id + '"]');
      if (!item) link.remove();
      else if (changed(item, "Title")) write(link, item.Title);
    });
  } else {
    for (const [n, selector] of [[1, ".location"], [2, ".hero-foot a"]]) {
      const item = page(n);
      const anchor = find(selector);
      if (item?.Body) anchor.after(write(document.createElement("p"), item.Body));
      action(anchor, item, item && changed(item, "Label") ? item.Label : item?.Title);
    }
    const visit = page(3);
    if (!visit) find(".visit").remove();
    else {
      const title = find(".visit h2");
      if (changed(visit, "Title")) write(title, visit.Title);
      if (visit.Body) title.after(write(document.createElement("p"), visit.Body));
      action(find(".visit a"), visit);
    }
    const services = find(".service-copy");
    const overview = page(4);
    const servicesTitle = find("h2", services);
    if (!overview) servicesTitle.remove();
    else {
      write(servicesTitle, overview.Title);
      if (overview.Body) servicesTitle.after(write(document.createElement("p"), overview.Body));
    }
    action(find("#leistungen figcaption a"), overview);
    collection(services, "details", 5, (node, item) => {
      write(find("summary", node), item.Title);
      if (changed(item, "Body")) {
        const [intro = "", ...lines] = item.Body.replaceAll("\r", "").split("\n");
        write(find("p", node), intro);
        const list = find("ul", node);
        list.replaceChildren();
        for (const line of lines.filter(Boolean)) add(list, "li", line);
      }
      action(find("a", node), item);
    });
    heading(find("#pakete .section-head"), page(9));
    const prices = page(10);
    const [introPrice = "", polish = "", ...other] = blocks(prices?.Body ?? "");
    heading(find("#preise .section-head"), prices, introPrice);
    if (!prices || changed(prices, "Body")) {
      write(find("#tab-lack .note"), polish);
      write(find("#tab-extra .note"), other.join("\n\n"));
    }

    const process = page(11);
    if (!process) find("#ablauf").remove();
    else {
      const steps = find("#ablauf .steps");
      write(find("h2", steps), process.Title);
      if (changed(process, "Body")) {
        for (const node of all(".step", steps)) node.remove();
        for (const block of blocks(process.Body)) {
          const [first, ...lines] = block.split("\n");
          const step = add(steps, "div", "", "step");
          const number = first.match(/^\d+\s+/)?.[0] ?? "";
          if (number) add(step, "div", number.trim(), "num");
          const text = add(step, "div");
          add(text, "h3", first.slice(number.length));
          if (lines.length) add(text, "p", lines.join("\n"));
        }
      }
      extraLink(steps, process);
    }

    if (!contact) all("#kontakt h2, #kontakt .cta p").forEach(node => node.remove());
    else {
      write(find("#kontakt h2"), contact.Title);
      if (changed(contact, "Body")) {
        const [intro = "", ...hint] = blocks(contact.Body);
        write(find("#kontakt .cta p"), intro);
        write(find("#requestHint"), hint.join("\n\n"));
      }
    }
    action(find('.contact-actions a[href^="tel:"]'), phone, phone?.Label, contactTarget(phone));
    action(find('.contact-actions a[href^="mailto:"]'), email, email?.Label, contactTarget(email));
    action(find(".map-actions a"), page(22));
    collection(find(".contact-card"), ".contact-item", 17, (node, item) => {
      write(find("span", node), item.Title);
      const link = find("strong a", node);
      if (link && (changed(item, "Link") || changed(item, "Body"))) {
        const target = contactTarget(item);
        setLink(link, item === email && !changed(item, "Link") ? target.split("?")[0] : target);
      }
      if (changed(item, "Body")) write(link || find("button", node) || find("strong", node), item.Body);
      if (item === page(17) || item === page(21)) extraLink(find("strong", node), item);
    });

    heading(find("#rechtliches .section-head"), page(24));
    collection(find(".legal"), "details", 25, (node, item) => {
      write(find("summary", node), item.Title);
      const body = find(".legal-content", node);
      if (changed(item, "Body")) {
        body.replaceChildren();
        for (const part of blocks(item.Body)) {
          const [title, ...lines] = part.split("\n");
          if (lines.length) add(body, "h3", title);
          add(body, "p", lines.length ? lines.join("\n") : title);
        }
      }
      extraLink(body, item);
    });
    const cookie = page(28);
    if (!cookie) find("#cookie").remove();
    else {
      const paragraph = find("#cookie p");
      paragraph.replaceChildren(write(document.createElement("strong"), cookie.Title), " – " + cookie.Body);
      extraLink(paragraph, cookie);
    }
  }

  // New blocks keep the editor's order within their chosen section.
  const extra = document.createDocumentFragment();
  for (const item of pages) {
    if (item.Original || !item.Title && !item.Body && !item.Label) continue;
    const group = item.Group.trim().toLowerCase();
    if ((group === "galerie") !== isGallery) continue;
    const parent = {
      leistungen: ".service-copy", ablauf: ".steps", kontakt: ".contact-card", rechtliches: ".legal",
    }[group];
    const section = typeof parent === "string" && find(parent);
    const node = add(section || extra, "div", "", section ? "note" : "container");
    if (!section) node.style.paddingBlock = "calc(var(--space) / 2)";
    if (item.Title) add(node, section ? "h3" : "h2", item.Title);
    if (item.Body) add(node, "p", item.Body);
    extraLink(node, item);
  }
  find(isGallery ? "#showcase" : "#home").after(extra);
})();

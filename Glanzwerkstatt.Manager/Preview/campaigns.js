(() => {
  const { data, isGallery, setLink } = window.managerSite;
  const now = new Date();
  const pad = n => String(n).padStart(2, "0");
  const today = [now.getFullYear(), pad(now.getMonth() + 1), pad(now.getDate())].join("-");

  function active(item) {
    const target = item.Group.toLowerCase().trim();
    const matches = ["", "alle", "alle seiten", "beide"].includes(target) ||
      (isGallery ? ["galerie", "galerie.html"] : ["startseite", "home", "index.html"]).includes(target);
    return matches && item.Enabled && (item.Title || item.Body || item.MediaUrl || item.Label) &&
      (!item.Start || item.Start.slice(0, 10) <= today) && (!item.End || item.End.slice(0, 10) >= today);
  }

  function content(container, item) {
    container.dataset.palette = item.Palette;
    const copy = document.createElement("div");
    for (const [tag, value] of [["strong", item.Title], ["p", item.Body]]) {
      if (!value) continue;
      const element = document.createElement(tag);
      element.textContent = value;
      copy.append(element);
    }
    container.append(copy);
    if (item.Label) {
      const link = document.createElement("a");
      link.textContent = item.Label;
      if (setLink(link, item.Link)) container.append(link);
    }
  }

  function closeButton(label, close) {
    const button = document.createElement("button");
    button.type = "button";
    button.ariaLabel = label;
    button.textContent = "×";
    button.addEventListener("click", close);
    return button;
  }

  const banners = document.createDocumentFragment();
  for (const item of data.Banners.filter(active)) {
    const banner = document.createElement("aside");
    banner.className = "gw-banner";
    content(banner, item);
    banner.append(closeButton("Banner schließen", () => banner.remove()));
    banners.append(banner);
  }
  document.querySelector(".nav").after(banners);

  // Show consecutive campaigns one at a time, after the intro has finished.
  const queue = data.Popups.filter(active);
  function showNext() {
    if (!queue.length || document.querySelector("dialog[open], .map-popover.show, .modal.show")) return;
    const item = queue.shift();
    const id = "gw.popup." + item.Key;
    const token = item.Frequency === 1 ? today : "visit";
    try {
      const storage = item.Frequency === 1 ? localStorage : sessionStorage;
      if (item.Frequency !== 2 && storage.getItem(id) === token) return showNext();
      if (item.Frequency !== 2) storage.setItem(id, token);
    } catch { /* Local browser storage is optional. */ }

    const dialog = document.createElement("dialog");
    dialog.className = "gw-popup";
    dialog.ariaLabel = item.Title || "Hinweis";
    dialog.append(closeButton("Pop-up schließen", () => dialog.close()));
    if (item.MediaUrl) {
      const image = document.createElement("img");
      image.src = item.MediaUrl;
      image.alt = item.Alt;
      dialog.append(image);
    }
    content(dialog, item);
    let navigating = false;
    dialog.querySelector("a")?.addEventListener("click", () => {
      navigating = true;
      dialog.close();
    });
    dialog.addEventListener("close", () => {
      dialog.remove();
      if (!navigating) showNext();
    });
    document.body.append(dialog);
    dialog.showModal();
  }
  const header = document.querySelector(".nav");
  if (queue.length && header.classList.contains("welcoming")) {
    const afterIntro = new MutationObserver(() => {
      if (!header.classList.contains("welcoming")) {
        afterIntro.disconnect();
        requestAnimationFrame(showNext);
      }
    });
    afterIntro.observe(header, { attributes: true, attributeFilter: ["class"] });
  } else {
    document.addEventListener("DOMContentLoaded", showNext);
  }
})();

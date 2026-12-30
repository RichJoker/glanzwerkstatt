(() => {
  const { data, originals, images } = window.managerContent;
  const isGallery = location.pathname.endsWith("/galerie.html");
  for (const section of Object.values(data)) {
    for (const item of section) {
      item.Original = originals[item.Key] ?? null;
      item.MediaUrl = images[item.Key] ?? null;
    }
  }

  // Editor inputs are text and links, never executable code or arbitrary file paths.
  function setLink(anchor, value) {
    let href = value?.trim() || "";
    if (/^#[\w-]+$/.test(href)) {
      if (!document.getElementById(href.slice(1))) {
        href = (isGallery ? "index.html" : "galerie.html") + href;
      }
    } else if (!/^(?:index|galerie)\.html(?:#[\w-]+)?$/i.test(href)) {
      try {
        const url = new URL(href);
        if (!["https:", "http:", "tel:", "mailto:"].includes(url.protocol)) href = "";
      } catch {
        href = "";
      }
    }
    if (!href) {
      anchor.removeAttribute("href");
      return false;
    }
    anchor.setAttribute("href", href);
    // The original contact script rewrites WhatsApp links during page setup.
    if (document.readyState === "loading" && href.startsWith("https://wa.me/")) {
      document.addEventListener("DOMContentLoaded", () => anchor.setAttribute("href", href), { once: true });
    }
    anchor.rel = "noopener noreferrer";
    return true;
  }

  // A map must not contact Google on startup.
  const frame = document.querySelector("iframe[data-map]");
  document.getElementById("mapOpen")?.addEventListener("click", () => {
    if (frame && !frame.src) frame.src = frame.dataset.map;
  }, { once: true });

  window.managerSite = { data, isGallery, setLink };
})();

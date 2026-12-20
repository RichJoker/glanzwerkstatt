const menu = document.querySelector(".menu");
const links = document.querySelector(".links");
function setMenu(open) {
  links.classList.toggle("open", open);
  menu.setAttribute("aria-expanded", String(open));
  menu.setAttribute("aria-label", open ? "Menü schließen" : "Menü öffnen");
}
menu.addEventListener("click", () =>
  setMenu(!links.classList.contains("open")),
);
document.addEventListener("click", (event) => {
  if (!menu.contains(event.target)) setMenu(false);
});
document.addEventListener("focusin", (event) => {
  if (!links.contains(event.target) && event.target !== menu) setMenu(false);
});
document.addEventListener("keydown", (event) => {
  if (event.key === "Escape" && links.classList.contains("open")) {
    setMenu(false);
    menu.focus();
  }
});
matchMedia("(max-width: 1080px)").addEventListener("change", () =>
  setMenu(false),
);
document.getElementById("year").textContent = new Date().getFullYear();

// Horizontal gestures supplement the buttons without blocking page scrolling.
function enableSwipe(surface, change) {
  let start;
  surface.addEventListener(
    "touchstart",
    (event) => {
      start = event.touches.length === 1 ? event.touches[0] : null;
    },
    { passive: true },
  );
  surface.addEventListener(
    "touchend",
    (event) => {
      if (!start) return;
      const dx = event.changedTouches[0].clientX - start.clientX;
      const dy = event.changedTouches[0].clientY - start.clientY;
      if (Math.abs(dx) > Math.max(50, Math.abs(dy) * 2))
        change(dx < 0 ? 1 : -1);
      start = null;
    },
    { passive: true },
  );
}

const hero = document.querySelector(".hero");
if (hero) {
  const images = [...hero.querySelectorAll(".scenes img")];
  let index = 0;
  function selectImage(direction) {
    index = (index + direction + images.length) % images.length;
    images.forEach((image, i) => {
      image.classList.toggle("current", i === index);
      image.setAttribute("aria-hidden", String(i !== index));
    });
    hero.querySelector(".index").textContent = String(index + 1).padStart(
      2,
      "0",
    );
    hero.style.setProperty("--offset", index * 100 + "%");
  }
  enableSwipe(hero, selectImage);
  hero.querySelector(".next").onclick = () => selectImage(1);
  hero.querySelector(".prev").onclick = () => selectImage(-1);

  document.querySelectorAll("[data-price]").forEach((link) => {
    link.addEventListener("click", () => {
      document.getElementById("tab-button-" + link.dataset.price).click();
    });
  });
}

const film = document.getElementById("film");
function playFilm(video) {
  if (video.dataset.source) {
    video.src = video.dataset.source;
    video.currentTime = Number(video.dataset.resume);
  }
  film.showModal();
  video.play().catch(() => {
    /* Keep native controls available. */
  });
}
film.querySelector(".close").onclick = () => film.close();
film.addEventListener("click", (event) => {
  if (event.target === film) film.close();
});
film.addEventListener("close", () => {
  if (film.open) return;
  const video = film.querySelector("video");
  video.pause();
  // Release the stream so paused clips don't exhaust browser connections.
  video.dataset.source = video.src;
  video.dataset.resume = video.ended ? 0 : video.currentTime;
  video.removeAttribute("src");
  video.load();
});

if (hero) {
  hero.querySelector(".play").onclick = () =>
    playFilm(film.querySelector("video"));
}

// Preserve native controls as a fallback. With scripting, play at full size.
document.querySelectorAll(".video-card video").forEach((video) => {
  const button = document.createElement("button");
  button.className = "video-launch";
  button.setAttribute(
    "aria-label",
    video.getAttribute("aria-label") + " abspielen",
  );
  button.setAttribute("aria-haspopup", "dialog");
  button.innerHTML =
    '<img alt=""><span class="circle"><svg aria-hidden="true" viewBox="0 0 24 24"><path fill="currentColor" stroke="none" d="M7 4 20 12 7 20Z"/></svg></span>';
  const image = button.querySelector("img");
  if (!video.closest(".showcase-card")) image.loading = "lazy";
  image.src = video.poster;
  video.replaceWith(button);
  video.className = "gallery-video";
  button.onclick = () => {
    film.querySelector("video")?.remove();
    film.append(video);
    playFilm(video);
  };
});

const viewer = document.getElementById("modal");
if (viewer) {
  const photos = [...document.querySelectorAll("[data-img]")];
  function browse(step) {
    const next =
      (photos.indexOf(lastFocusedCard) + step + photos.length) % photos.length;
    const control = document.activeElement;
    openGalleryModal(photos[next]);
    control.focus();
  }
  enableSwipe(viewer, browse);
  viewer.querySelector(".prev").onclick = () => browse(-1);
  viewer.querySelector(".next").onclick = () => browse(1);
  viewer.addEventListener("keydown", (event) => {
    if (event.key === "ArrowLeft") browse(-1);
    if (event.key === "ArrowRight") browse(1);
  });
}

// Keep focus and pointer input inside the open map or photo viewer.
const overlay = viewer || document.getElementById("mapPopover");
new MutationObserver(() => {
  for (const element of document.querySelectorAll(
    ".page-scroll, .contact-dock",
  )) {
    element.inert = overlay.classList.contains("show");
  }
}).observe(overlay, { attributes: true, attributeFilter: ["class"] });

// Preserve the original contact message on both pages.
document
  .querySelectorAll('.contact-dock a[href^="https://wa.me/"]')
  .forEach((link) => {
    link.href =
      "https://wa.me/4915128823940?text=" +
      encodeURIComponent(
        "Hallo GlanzWerkstatt Alzey, ich m\u00f6chte einen Termin f\u00fcr die Fahrzeugaufbereitung anfragen.",
      );
  });
const motionPreference = matchMedia("(prefers-reduced-motion: reduce)");
const revealObserver = new IntersectionObserver(
  (entries) => {
    for (const entry of entries)
      if (entry.isIntersecting) {
        if (!motionPreference.matches) entry.target.classList.add("revealed");
        revealObserver.unobserve(entry.target);
      }
  },
  { threshold: 0.15 },
);
document
  .querySelectorAll(".section-head, .gallery-intro, .reviews h2")
  .forEach((element) => revealObserver.observe(element));

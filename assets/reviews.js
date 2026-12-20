(() => {
  const section = document.querySelector("#bewertungen");
  if (!section) return;
  const config = window.googleReviewsConfig || {};
  const loadButton = section.querySelector("[data-load]");
  const status = section.querySelector("[role=status]");
  const more = section.querySelector("[data-more]");
  const write = section.querySelector("[data-write]");
  const list = section.querySelector("[data-reviews]");
  const element = (tag, text, className) => {
    const node = document.createElement(tag);
    node.textContent = text;
    if (className) node.className = className;
    return node;
  };
  function link(label, uri) {
    const node = element("a", label);
    try {
      const url = new URL(uri);
      if (url.protocol === "https:") {
        node.href = url.href;
        node.target = "_blank";
        node.rel = "noopener noreferrer";
      }
    } catch {}
    return node;
  }
  if (config.placeId) {
    more.href =
      "https://www.google.com/maps/search/?api=1&query=GlanzWerkstatt+Alzey&query_place_id=" +
      encodeURIComponent(config.placeId);
    more.textContent = "Auf Google ansehen";
    write.href =
      "https://search.google.com/local/writereview?placeid=" +
      encodeURIComponent(config.placeId);
    write.hidden = false;
  }
  if (!config.apiKey || !config.placeId) return;
  loadButton.hidden = false;
  status.textContent =
    "Beim Laden der Bewertungen wird eine Verbindung zu Google hergestellt. Dabei wird deine IP-Adresse übermittelt.";
  let apiPromise;
  function loadGoogle() {
    if (window.google?.maps?.importLibrary) return Promise.resolve();
    if (apiPromise) return apiPromise;
    apiPromise = new Promise((resolve, reject) => {
      const script = document.createElement("script");
      const timer = setTimeout(() => reject(new Error("timeout")), 15000);
      window.glanzReviewsReady = () => {
        clearTimeout(timer);
        resolve();
      };
      script.onerror = () => {
        clearTimeout(timer);
        script.remove();
        apiPromise = null;
        reject(new Error("network"));
      };
      script.async = true;
      script.src =
        "https://maps.googleapis.com/maps/api/js?" +
        new URLSearchParams({
          key: config.apiKey,
          loading: "async",
          callback: "glanzReviewsReady",
          v: "weekly",
          language: "de",
        });
      document.head.append(script);
    });
    return apiPromise;
  }
  loadButton.addEventListener("click", async () => {
    loadButton.disabled = true;
    loadButton.textContent = "Wird geladen …";
    section.setAttribute("aria-busy", "true");
    try {
      await loadGoogle();
      const { Place } = await google.maps.importLibrary("places");
      const place = new Place({ id: config.placeId });
      await Promise.race([
        place.fetchFields({
          fields: [
            "rating",
            "userRatingCount",
            "reviews",
            "googleMapsURI",
            "attributions",
          ],
        }),
        new Promise((_, reject) =>
          setTimeout(() => reject(new Error("timeout")), 15000),
        ),
      ]);
      const summary = section.querySelector("[data-summary]");
      summary.replaceChildren();
      if (Number.isFinite(place.rating))
        summary.append(
          element(
            "p",
            new Intl.NumberFormat("de-DE", { maximumFractionDigits: 1 }).format(
              place.rating,
            ) + " / 5",
            "review-total",
          ),
        );
      if (Number.isFinite(place.userRatingCount))
        summary.append(
          element(
            "p",
            new Intl.NumberFormat("de-DE").format(place.userRatingCount) +
              " Bewertungen auf Google",
          ),
        );
      list.replaceChildren();
      for (const review of place.reviews || []) {
        const article = element("article", "", "review-entry");
        const meta = element("div", "", "review-meta");
        if (review.authorAttribution?.displayName)
          meta.append(
            link(
              review.authorAttribution.displayName,
              review.authorAttribution.uri,
            ),
          );
        if (review.publishTime && !isNaN(new Date(review.publishTime))) {
          const date = new Date(review.publishTime);
          const time = element(
            "time",
            new Intl.DateTimeFormat("de-DE", { dateStyle: "medium" }).format(
              date,
            ),
          );
          time.dateTime = date.toISOString();
          meta.append(time);
        }
        article.append(meta);
        if (Number.isFinite(review.rating)) {
          const stars = element(
            "p",
            "★".repeat(Math.round(review.rating)) +
              "☆".repeat(5 - Math.round(review.rating)),
            "review-stars",
          );
          stars.setAttribute("aria-label", review.rating + " von 5 Sternen");
          article.append(stars);
        }
        if (review.text) article.append(element("blockquote", review.text));
        if (review.googleMapsURI)
          article.append(
            link("Bewertung auf Google ansehen", review.googleMapsURI),
          );
        list.append(article);
      }
      if (place.googleMapsURI)
        more.href = link("", place.googleMapsURI).href || more.href;
      more.textContent = "Weitere Bewertungen auf Google";
      const attribution = section.querySelector("[data-attribution]");
      attribution.replaceChildren(
        element("p", "Google Maps", "google-attribution"),
      );
      for (const source of place.attributions || [])
        attribution.append(link(source.provider, source.providerURI));
      status.textContent = list.children.length
        ? "Auswahl von Google, nach Relevanz sortiert."
        : "Google stellt derzeit keine Rezensionstexte zur Verfügung.";
      loadButton.hidden = true;
    } catch {
      status.textContent =
        "Die Bewertungen konnten nicht geladen werden. Du kannst sie direkt auf Google ansehen.";
      loadButton.textContent = "Erneut laden";
      loadButton.disabled = false;
    } finally {
      section.removeAttribute("aria-busy");
    }
  });
})();

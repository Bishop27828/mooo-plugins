/* Jellyfin Discovery 1.0.1.0 — labels only the Discovery section.
   Media titles, actions, links and card-builder layout remain native. */
(() => {
    "use strict";
    const selector = ".b67c311e-93f1-4edd-a878-e2cc9c76924d .itemsContainer";
    const prefix = "MoooDiscoveryLibrary:";
    const mark = Symbol.for("MoooDiscovery.LibraryLabels");
    const id = item => String(item?.Id || item?.ItemId || "").replaceAll("-", "").toLowerCase();

    function labelFor(item) {
        const tags = Array.isArray(item?.Taglines) ? item.Taglines : [];
        for (let i = tags.length - 1; i >= 0; i--) {
            if (typeof tags[i] === "string" && tags[i].startsWith(prefix)) {
                return tags[i].slice(prefix.length).trim();
            }
        }
        return "";
    }

    function decorate(html, items) {
        if (typeof html !== "string" || !Array.isArray(items) || !items.some(labelFor))
            return html;

        // Parse the native card builder's HTML. Library names are inserted with
        // textContent (not HTML) so user-defined names cannot inject markup.
        const template = document.createElement("template");
        template.innerHTML = html;
        const cards = template.content.querySelectorAll(".card[data-id]");
        const labelsById = new Map();
        for (const item of items) {
            const key = id(item);
            if (!labelsById.has(key)) labelsById.set(key, []);
            labelsById.get(key).push(item);
        }
        for (const card of cards) {
            const cardId = String(card.dataset.id || "").replaceAll("-", "").toLowerCase();
            let item = items[Number(card.dataset.index)];
            // Card index is preferred. ID queue handles builder variations;
            // duplicate IDs keep their relative ordering.
            const queue = labelsById.get(cardId);
            if (!item || id(item) !== cardId) item = queue?.[0];
            if (queue && item) {
                const offset = queue.indexOf(item);
                if (offset >= 0) queue.splice(offset, 1);
            }
            const name = labelFor(item);
            const imageBox = card.querySelector(".cardScalable");
            if (!name || !imageBox || !imageBox.parentElement || card.querySelector(".mooo-discovery-library-label"))
                continue;
            const caption = document.createElement("div");
            caption.className = "mooo-discovery-library-label";
            caption.textContent = name;
            caption.title = name;
            caption.style.cssText = "font-size:.9em;font-weight:600;line-height:1.3;text-align:center;padding:0 .35em .4em;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;";
            imageBox.before(caption);
        }
        return template.innerHTML;
    }

    function attach(container) {
        const original = container.getItemsHtml;
        if (typeof original !== "function" || original[mark]) return;
        const wrapped = function(items) {
            const html = original.apply(this, arguments);
            try {
                return decorate(html, items);
            } catch (error) {
                // If Jellyfin changes markup, preserve the working native row.
                console.warn("[Mooo Discovery] Could not add library labels.", error);
                return html;
            }
        };
        Object.defineProperty(wrapped, mark, {value: true});
        container.getItemsHtml = wrapped;
    }

    function scan() {
        if (typeof document === "undefined" || !document.documentElement) return;
        document.querySelectorAll(selector).forEach(attach);
    }

    // HSS creates the container and assigns getItemsHtml synchronously, then
    // fetches recommendations asynchronously. Observe creation and re-render.
    const observer = new MutationObserver(scan);
    observer.observe(document.documentElement, {childList: true, subtree: true});
    scan();
})();

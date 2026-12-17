import { h, useCallback, useEffect, useMemo, useRef, useState } from "../../core/react-runtime.js";
import { amount, count, currencyMark, highlightPieces, partDetail, shortBrand, toNumber } from "./part-format.js";
import { PartIcon } from "./part-icons.js";
import { usePartSearch } from "./use-part-search.js";

function compactNumber(value) {
  return String(value || "").toUpperCase().replace(/[^\p{L}\p{N}]/gu, "");
}

function isExactMatch(part, typed) {
  const text = compactNumber(typed);
  return text.length > 2 && [part.oemNumber, part.barcode, part.internalCode].some((value) => compactNumber(value) === text);
}

function Chip({ active, label, total, onClick }) {
  return h("button", { type: "button", className: active ? "m3p-chip is-on" : "m3p-chip", "aria-pressed": active, onClick },
    h("span", null, label, total !== undefined && h("b", null, count(total)))
  );
}

function PriceEditor({ part, isSaving, onSave, onCancel }) {
  const [value, setValue] = useState(part.salePrice > 0 ? String(part.salePrice) : "");
  const input = useRef(null);
  useEffect(() => { input.current?.focus(); input.current?.select(); }, []);

  return h("form", {
    className: "m3p-price-edit",
    onSubmit: (event) => { event.preventDefault(); if (toNumber(value) > 0) onSave(toNumber(value)); },
    onKeyDown: (event) => {
      event.stopPropagation();
      if (event.key === "Escape") onCancel();
    }
  },
    h("span", null, currencyMark(part.currency)),
    h("input", {
      ref: input,
      inputMode: "decimal",
      value,
      disabled: isSaving,
      "aria-label": `Price for ${part.shortName}`,
      onChange: (event) => setValue(event.target.value),
      onBlur: () => { if (!isSaving && !(toNumber(value) > 0)) onCancel(); }
    }),
    h("button", { type: "submit", disabled: isSaving || !(toNumber(value) > 0) }, isSaving ? "…" : "Save")
  );
}

function StockCell({ part, inSale }) {
  const left = part.availableQuantity - inSale;
  if (part.availableQuantity > 0) {
    return h("div", { className: "m3p-stock" }, h("b", null, count(Math.max(0, left))), h("small", null, inSale ? `${inSale} in sale` : "in stock"));
  }
  return h("div", { className: "m3p-stock is-none" },
    h("b", null, "0"),
    h("small", null, part.reservedQuantity > 0 ? "reserved" : part.soldInvoiceNumber ? "sold" : "in stock")
  );
}

function PartRow({ part, query, showCar, isActive, inSale, isEditingPrice, isSavingPrice, onHover, onAdd, onEditPrice, onSavePrice, onCancelPrice }) {
  const canAdd = part.availableQuantity - inSale > 0;
  const isSold = part.availableQuantity <= 0 && part.soldInvoiceNumber;
  const row = useRef(null);
  useEffect(() => { if (isActive) row.current?.scrollIntoView({ block: "nearest" }); }, [isActive]);

  return h("div", {
    ref: row,
    role: "row",
    "aria-selected": isActive,
    className: ["m3p-row", isActive && "is-on", part.availableQuantity <= 0 && "is-out"].filter(Boolean).join(" "),
    onMouseMove: onHover
  },
    h("div", { className: "m3p-name", role: "cell" },
      h("h3", { title: part.name }, highlightPieces(part.shortName, query).map((piece, index) =>
        piece.hit ? h("mark", { key: index }, piece.text) : piece.text
      )),
      h("p", null,
        showCar && part.carName && h("span", { className: "m3p-car" }, h(PartIcon, { name: "car" }), part.carName),
        h("span", { className: "m3p-note", title: part.notes || undefined }, isSold ? part.soldInvoiceNumber : partDetail(part, showCar))
      )
    ),
    h("div", { className: "m3p-number", role: "cell" }, part.oemNumber || part.internalCode),
    h("div", { role: "cell" }, h(StockCell, { part, inSale })),
    h("div", { className: "m3p-price-cell", role: "cell" },
      isSold
        ? h("span", { className: "m3p-tag" }, h("span", null, `Sold ${currencyMark(part.soldCurrency)}${amount(part.soldPrice)}`))
        : isEditingPrice
          ? h(PriceEditor, { part, isSaving: isSavingPrice, onSave: onSavePrice, onCancel: onCancelPrice })
          : part.salePrice > 0
            ? h("button", { type: "button", className: "m3p-price", title: "Change price", onClick: onEditPrice },
              h("sup", null, currencyMark(part.currency)), amount(part.salePrice))
            : h("button", { type: "button", className: "m3p-set-price", onClick: onEditPrice }, h("i", null, "$"), "Set price")
    ),
    h("div", { className: "m3p-act", role: "cell" },
      part.availableQuantity > 0 && h("button", {
        type: "button",
        className: isActive && canAdd ? "m3p-btn is-red is-small" : "m3p-btn is-small",
        disabled: !canAdd,
        onClick: onAdd
      }, h("span", null, canAdd ? "Add" : "Added", isActive && canAdd && h("kbd", null, "↵")))
    )
  );
}

/**
 * The part search of the sale screen: type a name, part number or barcode, see the matching parts
 * of every car, set a missing price and add to the sale.
 */
export function PartFinder({ api, warehouseId, quantities, onAdd, onStatus, refreshKey }) {
  const [query, setQuery] = useState("");
  const [brand, setBrand] = useState("");
  const [inStock, setInStock] = useState(false);
  const [withPrice, setWithPrice] = useState(false);
  const [active, setActive] = useState(0);
  const [pricing, setPricing] = useState(null);
  const [isSavingPrice, setIsSavingPrice] = useState(false);
  const box = useRef(null);

  const filters = useMemo(
    () => ({ q: query.trim(), brand, inStock, withPrice, warehouseId }),
    [brand, inStock, query, warehouseId, withPrice]
  );
  const { result, isSearching, error, settle, showMore, refresh, updateItem } = usePartSearch(api, filters);
  const { items, totalCount, allCount, brands } = result;

  useEffect(() => { setActive(0); }, [filters]);
  useEffect(() => { if (refreshKey) refresh(); }, [refreshKey]);
  useEffect(() => { box.current?.focus(); }, []);

  const add = useCallback((part) => {
    if (part.availableQuantity - (quantities.get(part.id) || 0) <= 0) {
      onStatus(part.availableQuantity > 0
        ? `${part.shortName}: everything in stock (${part.availableQuantity}) is already in this sale.`
        : `${part.shortName} is not in stock.`);
      return;
    }
    if (!(part.salePrice > 0)) {
      setPricing({ id: part.id, addAfter: true });
      return;
    }
    onAdd(part);
  }, [onAdd, onStatus, quantities]);

  const savePrice = useCallback(async (part, salePrice) => {
    setIsSavingPrice(true);
    try {
      await api.put(`/api/parts/${part.id}/price`, { salePrice });
      updateItem(part.id, { salePrice });
      if (pricing?.addAfter) onAdd({ ...part, salePrice });
      else onStatus(`Price of ${part.shortName} saved.`);
      setPricing(null);
      box.current?.focus();
    } catch (failure) {
      onStatus(failure.message || "Could not save the price.");
    } finally {
      setIsSavingPrice(false);
    }
  }, [api, onAdd, onStatus, pricing, updateItem]);

  const onKeyDown = useCallback(async (event) => {
    if (event.key === "ArrowDown" || event.key === "ArrowUp") {
      event.preventDefault();
      const step = event.key === "ArrowDown" ? 1 : -1;
      setActive((current) => Math.max(0, Math.min(items.length - 1, current + step)));
    } else if (event.key === "Enter") {
      event.preventDefault();
      const fresh = await settle();
      const list = fresh ? fresh.items : items;
      const chosen = fresh ? list[0] : list[active];
      if (!chosen) return;
      // A list that just changed under the user's hand is only acted on when there is no doubt.
      if (fresh && list.length > 1 && (!isExactMatch(chosen, query) || isExactMatch(list[1], query))) return;
      add(chosen);
      if (isExactMatch(chosen, query)) event.target.select?.();
    } else if (event.key === "Escape" && query) {
      setQuery("");
    }
  }, [active, add, items, query, settle]);

  const clear = () => { setQuery(""); box.current?.focus(); };

  return h("section", { className: "m3p-panel m3p-find" },
    h("div", { className: "m3p-panel-in" },
      h("div", { className: "m3p-box" },
        h(PartIcon, { name: "search" }),
        h("input", {
          ref: box,
          type: "text",
          value: query,
          maxLength: 100,
          autoComplete: "off",
          spellCheck: false,
          placeholder: "Part name, number or barcode…",
          "aria-label": "Search parts",
          onChange: (event) => setQuery(event.target.value),
          onKeyDown
        }),
        isSearching && h("i", { className: "m3p-busy", "aria-label": "Searching" }),
        query && h("button", { type: "button", className: "m3p-icon-btn", "aria-label": "Clear search", onClick: clear }, h(PartIcon, { name: "close" })),
        h("button", {
          type: "button",
          className: "m3p-icon-btn m3p-scan",
          title: "Scan a barcode with the scanner",
          "aria-label": "Scan a barcode",
          onClick: () => { clear(); onStatus("Ready. Scan the barcode now."); }
        }, h(PartIcon, { name: "scan" }))
      ),
      h("div", { className: "m3p-filters" },
        h(Chip, { active: !brand, label: "All cars", total: allCount, onClick: () => setBrand("") }),
        brands.filter((item) => item.name).map((item) => h(Chip, {
          key: item.name,
          active: brand === item.name,
          label: shortBrand(item.name),
          total: item.count,
          onClick: () => setBrand(brand === item.name ? "" : item.name)
        })),
        h("span", { className: "m3p-gap" }),
        h(Chip, { active: inStock, label: "In stock", onClick: () => setInStock(!inStock) }),
        h(Chip, { active: withPrice, label: "With price", onClick: () => setWithPrice(!withPrice) })
      ),
      h("div", { className: "m3p-table", role: "table", "aria-label": "Matching parts", "aria-busy": isSearching },
        h("div", { className: "m3p-cols", role: "row" },
          ["Part", "Part number", "Stock", "Price", ""].map((label) => h("span", { key: label || "action", role: "columnheader" }, label))
        ),
        h("div", { className: "m3p-rows" },
          error
            ? h("div", { className: "m3p-empty", role: "alert" }, h("b", null, error), h("button", { type: "button", className: "m3p-btn is-small", onClick: refresh }, h("span", null, "Try again")))
            : items.length === 0 && !isSearching
              ? h("div", { className: "m3p-empty" }, h("b", null, "No parts found"), h("span", null, "Check the spelling, or try the part number."))
              : items.map((part, index) => h(PartRow, {
                key: part.id,
                part,
                query,
                showCar: true,
                isActive: index === active,
                inSale: quantities.get(part.id) || 0,
                isEditingPrice: pricing?.id === part.id,
                isSavingPrice,
                onHover: () => { if (index !== active) setActive(index); },
                onAdd: () => add(part),
                onEditPrice: () => setPricing({ id: part.id, addAfter: false }),
                onSavePrice: (price) => savePrice(part, price),
                onCancelPrice: () => setPricing(null)
              }))
        )
      ),
      h("footer", { className: "m3p-foot" },
        h("span", null, h("b", null, count(items.length)), " of ", h("b", null, count(totalCount)), " shown"),
        items.length < totalCount && h("button", { type: "button", className: "m3p-more", disabled: isSearching, onClick: showMore }, "Show more", h(PartIcon, { name: "down" })),
        h("span", { className: "m3p-keys" }, h("kbd", null, "↑"), h("kbd", null, "↓"), " choose ", h("kbd", null, "↵"), " add")
      )
    )
  );
}

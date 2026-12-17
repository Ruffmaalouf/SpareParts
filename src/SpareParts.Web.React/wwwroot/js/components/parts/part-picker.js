import { h, useCallback, useEffect, useMemo, useRef, useState } from "../../core/react-runtime.js";
import { amount, count, currencyMark, highlightPieces } from "./part-format.js";
import { PartIcon } from "./part-icons.js";
import { usePartSearch } from "./use-part-search.js";

const PAGE_SIZE = 20;

function chosenLabel(part) {
  return [part.shortName, part.carName, part.oemNumber || part.internalCode].filter(Boolean).join(" · ");
}

function Option({ part, query, isActive, id, onChoose, onHover }) {
  const row = useRef(null);
  useEffect(() => { if (isActive) row.current?.scrollIntoView({ block: "nearest" }); }, [isActive]);

  return h("button", {
    ref: row,
    id,
    type: "button",
    role: "option",
    tabIndex: -1,
    "aria-selected": isActive,
    className: isActive ? "m3p-option is-on" : "m3p-option",
    onMouseMove: onHover,
    // The box keeps the focus, so its blur does not close the list before the click lands.
    onMouseDown: (event) => event.preventDefault(),
    onClick: onChoose
  },
    h("b", null, highlightPieces(part.shortName, query).map((piece, index) =>
      piece.hit ? h("mark", { key: index }, piece.text) : piece.text
    )),
    part.salePrice > 0
      ? h("strong", null, currencyMark(part.currency), amount(part.salePrice))
      : h("em", null, "No price"),
    h("small", null, part.carName || part.categoryName, " · ", h("span", { className: "m3p-number" }, part.oemNumber || part.internalCode)),
    h("small", null, part.availableQuantity > 0 ? `${count(part.availableQuantity)} in stock` : part.soldInvoiceNumber ? "Sold" : "Not in stock")
  );
}

/** One-line part search for forms: type, pick from the list, get the part back through onSelect. */
export function PartPicker({ api, part, onSelect, label, warehouseId, placeholder = "Part name or number…" }) {
  const [query, setQuery] = useState("");
  const [isOpen, setIsOpen] = useState(false);
  const [active, setActive] = useState(0);
  const listId = useRef(`m3-list-${Math.random().toString(36).slice(2)}`);

  const filters = useMemo(() => ({ q: query.trim(), warehouseId }), [query, warehouseId]);
  const { result, isSearching, error, settle } = usePartSearch(api, filters, { pageSize: PAGE_SIZE, enabled: isOpen });
  const { items, totalCount } = result;

  useEffect(() => { setActive(0); }, [filters]);

  const choose = useCallback((next) => {
    onSelect(next);
    setQuery("");
    setIsOpen(false);
  }, [onSelect]);

  const onKeyDown = useCallback(async (event) => {
    if (event.key === "ArrowDown" || event.key === "ArrowUp") {
      event.preventDefault();
      if (!isOpen) { setIsOpen(true); return; }
      const step = event.key === "ArrowDown" ? 1 : -1;
      setActive((current) => Math.max(0, Math.min(items.length - 1, current + step)));
    } else if (event.key === "Enter" && isOpen) {
      // Enter picks a part here; it must not submit the form around the picker.
      event.preventDefault();
      const fresh = await settle();
      const list = fresh ? fresh.items : items;
      if (fresh ? list.length === 1 : list[active]) choose(fresh ? list[0] : list[active]);
    } else if (event.key === "Escape" && isOpen) {
      event.preventDefault();
      setIsOpen(false);
      setQuery("");
    }
  }, [active, choose, isOpen, items, settle]);

  return h("div", { className: "m3p-root m3p-picker" },
    h("div", { className: "m3p-box" },
      h(PartIcon, { name: "search" }),
      h("input", {
        type: "text",
        role: "combobox",
        "aria-label": label,
        "aria-expanded": isOpen,
        "aria-controls": listId.current,
        "aria-activedescendant": isOpen && items[active] ? `${listId.current}-${items[active].id}` : undefined,
        autoComplete: "off",
        spellCheck: false,
        maxLength: 100,
        value: isOpen ? query : part ? chosenLabel(part) : "",
        title: part ? chosenLabel(part) : undefined,
        placeholder: isOpen && part ? chosenLabel(part) : placeholder,
        onFocus: () => setIsOpen(true),
        onClick: () => setIsOpen(true),
        onBlur: () => { setIsOpen(false); setQuery(""); },
        onChange: (event) => { setIsOpen(true); setQuery(event.target.value); },
        onKeyDown
      }),
      isSearching && h("i", { className: "m3p-busy", "aria-label": "Searching" }),
      part && h("button", { type: "button", className: "m3p-icon-btn", "aria-label": "Clear part", onClick: () => onSelect(null) },
        h(PartIcon, { name: "close" }))
    ),
    isOpen && h("div", { className: "m3p-drop", id: listId.current, role: "listbox", "aria-label": label, onMouseDown: (event) => event.preventDefault() },
      error
        ? h("p", { className: "m3p-drop-foot", role: "alert" }, error)
        : items.length === 0
          ? h("p", { className: "m3p-drop-foot" }, isSearching ? "Searching…" : "No parts found.")
          : items.map((item, index) => h(Option, {
            key: item.id,
            id: `${listId.current}-${item.id}`,
            part: item,
            query,
            isActive: index === active,
            onHover: () => { if (index !== active) setActive(index); },
            onChoose: () => choose(item)
          })),
      items.length > 0 && totalCount > items.length && h("p", { className: "m3p-drop-foot" },
        `First ${items.length} of ${count(totalCount)}. Keep typing to narrow it down.`)
    )
  );
}

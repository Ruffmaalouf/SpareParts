import { h, useCallback, useEffect, useMemo, useRef, useState } from "../core/react-runtime.js";
import { Icon } from "../components/ui/CockpitIcons.js";

// Ignition Parts Catalog — the manufacturer parts catalog loaded per used car
// (dbo.UsedCarCatalogParts, read through /api/usedcars/.../catalog).
// Two views of one screen:
//   Cars   — pick a car → group → diagram → its part numbers.
//   Search — a part number or name across every car, one row per part number.
// Read-only: nothing here changes stock, parts or cars.

const SEARCH_DEBOUNCE_MS = 350;
const MIN_SEARCH_LENGTH = 2;
const SHORT_NOTE_LENGTH = 28;

// Abbreviations that stay upper-case when an ALL-CAPS catalog name is tidied.
const KEEP_UPPER = new Set([
  "ABS", "A/C", "AC", "ECU", "LED", "USB", "GPS", "DSC", "DXC", "CD", "DVD", "TV", "LH", "RH", "OBD", "SRS",
  "EGR", "ESP", "ASR", "CVT", "AWD", "4WD", "2WD", "RDC", "PDC", "TPMS", "HVAC", "EPS", "MAF", "PCV", "VIN", "DX", "EX", "LX"
]);

function count(value) {
  return Number(value || 0).toLocaleString("en-US");
}

// Catalogs mix "Caliper housing left" with "CALIPER HOUSING RIGHT"; show both the same way.
// Mixed-case text and short codes are left exactly as the catalog gives them.
export function tidyName(value) {
  const text = String(value || "").trim();
  if (!text || text !== text.toUpperCase() || !/[A-Z]{4,}/.test(text)) return text;
  let first = true;
  return text.replace(/[A-Z0-9/]+/g, (token) => {
    if (/\d/.test(token) || KEEP_UPPER.has(token)) {
      first = false;
      return token;
    }
    const lower = token.toLowerCase();
    const result = first ? lower.charAt(0).toUpperCase() + lower.slice(1) : lower;
    first = false;
    return result;
  });
}

function brandMark(brand) {
  const parts = String(brand || "").split(/[\s-]+/).filter(Boolean);
  if (!parts.length) return "··";
  return (parts.length > 1 ? parts[0][0] + parts[1][0] : parts[0].slice(0, 2)).toUpperCase();
}

function shortBrand(brand) {
  return String(brand || "").split("-")[0];
}

function carName(car, short = false) {
  return `${short ? shortBrand(car.brand) : car.brand || ""} ${car.model || ""}`.trim() || `Car ${car.usedCarId}`;
}

// Catalog production dates arrive as "from-to" with either side optional ("09/2009-", "-03/2010").
export function builtText(value) {
  const text = String(value || "").trim();
  if (!text || text === "-") return "";
  const match = text.match(/^([^-]*)-([^-]*)$/);
  if (!match) return text;
  const from = match[1].trim();
  const to = match[2].trim();
  if (from && to) return `${from} – ${to}`;
  if (from) return `from ${from}`;
  if (to) return `until ${to}`;
  return "";
}

export function replacedBy(comment) {
  const match = String(comment || "").match(/Replaced by\s+([A-Z]?\s?\d[\d ]{4,}\d)/i);
  return match ? match[1].replace(/\s+/g, "") : "";
}

function shortNote(comment) {
  const text = String(comment || "").trim();
  return text && text.length <= SHORT_NOTE_LENGTH && !/replaced by/i.test(text) ? text : "";
}

function CopyButton({ text, copied, onCopy, label }) {
  return h("button", {
    type: "button",
    className: copied === text ? "pc-copy is-done" : "pc-copy",
    title: copied === text ? "Copied" : `Copy ${label || text}`,
    "aria-label": `Copy ${label || text}`,
    onClick: (event) => {
      event.stopPropagation();
      onCopy(text);
    }
  }, h(Icon, { name: copied === text ? "bookmark" : "dup", size: 13 }));
}

function DiagramPicture({ url, alt, tag, onZoom }) {
  if (!url) {
    return h("div", { className: "pc-pic is-empty" }, h("span", { className: "ig-muted" }, "No diagram picture"));
  }
  return h("button", { type: "button", className: "pc-pic", onClick: () => onZoom(url), title: "Enlarge diagram" },
    h("img", { src: url, alt, loading: "lazy", referrerPolicy: "no-referrer" }),
    h("span", { className: "pc-zoom", "aria-hidden": "true" }, h(Icon, { name: "plus", size: 14 })),
    tag && h("span", { className: "pc-tag" }, tag));
}

export function PartsCatalogView({ api }) {
  const [mode, setMode] = useState("cars");
  const [overview, setOverview] = useState(null);
  const [overviewError, setOverviewError] = useState("");
  const [carId, setCarId] = useState(null);
  const [groups, setGroups] = useState([]);
  const [groupCode, setGroupCode] = useState(null);
  const [diagrams, setDiagrams] = useState([]);
  const [diagramCode, setDiagramCode] = useState(null);
  const [parts, setParts] = useState([]);
  const [browseLoading, setBrowseLoading] = useState(false);
  const [browseError, setBrowseError] = useState("");
  const [selectedRowId, setSelectedRowId] = useState(null);
  const [queryText, setQueryText] = useState("");
  const [search, setSearch] = useState(null);
  const [searchLoading, setSearchLoading] = useState(false);
  const [searchError, setSearchError] = useState("");
  const [selectedNumber, setSelectedNumber] = useState(null);
  const [carFilter, setCarFilter] = useState(null);
  const [zoomUrl, setZoomUrl] = useState("");
  const [copied, setCopied] = useState("");
  const jumpRef = useRef(null);
  const searchInputRef = useRef(null);
  const activeThumbRef = useRef(null);

  const copy = useCallback((text) => {
    if (!navigator.clipboard) return;
    navigator.clipboard.writeText(text).then(() => {
      setCopied(text);
      window.setTimeout(() => setCopied((current) => (current === text ? "" : current)), 1400);
    }).catch(() => {});
  }, []);

  const selectCar = useCallback((id, keepJump = false) => {
    if (!keepJump) jumpRef.current = null;
    setCarId(id);
    setGroups([]);
    setGroupCode(null);
    setDiagrams([]);
    setDiagramCode(null);
    setParts([]);
    setSelectedRowId(null);
  }, []);

  const selectGroup = useCallback((code, keepJump = false) => {
    if (!keepJump) jumpRef.current = null;
    setGroupCode(code);
    setDiagrams([]);
    setDiagramCode(null);
    setParts([]);
    setSelectedRowId(null);
  }, []);

  const selectDiagram = useCallback((code, keepJump = false) => {
    if (!keepJump) jumpRef.current = null;
    setDiagramCode(code);
    setParts([]);
    setSelectedRowId(null);
  }, []);

  // ---- data loading -------------------------------------------------------
  useEffect(() => {
    let cancelled = false;
    api.get("/api/usedcars/catalog")
      .then((data) => {
        if (cancelled) return;
        const cars = Array.isArray(data?.cars) ? data.cars : [];
        setOverview({ totalCars: Number(data?.totalCars || 0), cars });
        setCarId((current) => current ?? (cars[0] ? cars[0].usedCarId : null));
      })
      .catch((error) => {
        if (!cancelled) setOverviewError(error.message || "The catalog could not be loaded.");
      });
    return () => { cancelled = true; };
  }, [api]);

  useEffect(() => {
    if (carId == null) return undefined;
    let cancelled = false;
    setBrowseLoading(true);
    setBrowseError("");
    api.get(`/api/usedcars/${carId}/catalog/groups`)
      .then((rows) => {
        if (cancelled) return;
        const list = Array.isArray(rows) ? rows : [];
        setGroups(list);
        const wanted = jumpRef.current?.groupCode;
        const next = list.find((group) => group.groupCode === wanted) || list[0];
        setGroupCode(next ? next.groupCode : null);
        if (!next) setBrowseLoading(false);
      })
      .catch((error) => {
        if (cancelled) return;
        setBrowseError(error.message || "The groups could not be loaded.");
        setBrowseLoading(false);
      });
    return () => { cancelled = true; };
  }, [api, carId]);

  useEffect(() => {
    if (carId == null || groupCode == null) return undefined;
    let cancelled = false;
    setBrowseLoading(true);
    setBrowseError("");
    api.get(`/api/usedcars/${carId}/catalog/diagrams?groupCode=${encodeURIComponent(groupCode)}`)
      .then((rows) => {
        if (cancelled) return;
        const list = Array.isArray(rows) ? rows : [];
        setDiagrams(list);
        const wanted = jumpRef.current?.diagramCode;
        const next = list.find((diagram) => diagram.diagramCode === wanted) || list[0];
        setDiagramCode(next ? next.diagramCode : null);
        if (!next) setBrowseLoading(false);
      })
      .catch((error) => {
        if (cancelled) return;
        setBrowseError(error.message || "The diagrams could not be loaded.");
        setBrowseLoading(false);
      });
    return () => { cancelled = true; };
  }, [api, carId, groupCode]);

  useEffect(() => {
    if (carId == null || groupCode == null || diagramCode == null) return undefined;
    let cancelled = false;
    setBrowseLoading(true);
    setBrowseError("");
    api.get(`/api/usedcars/${carId}/catalog/parts?groupCode=${encodeURIComponent(groupCode)}&diagramCode=${encodeURIComponent(diagramCode)}`)
      .then((rows) => {
        if (cancelled) return;
        const list = Array.isArray(rows) ? rows : [];
        setParts(list);
        const wantedNumber = jumpRef.current?.partNumber;
        jumpRef.current = null;
        const row = wantedNumber ? list.find((part) => part.partNumber === wantedNumber) : null;
        setSelectedRowId(row ? row.id : null);
        setBrowseLoading(false);
      })
      .catch((error) => {
        if (cancelled) return;
        setBrowseError(error.message || "The parts could not be loaded.");
        setBrowseLoading(false);
      });
    return () => { cancelled = true; };
  }, [api, carId, groupCode, diagramCode]);

  const trimmedQuery = queryText.trim();
  useEffect(() => {
    if (trimmedQuery.length < MIN_SEARCH_LENGTH) {
      setSearch(null);
      setSearchError("");
      setSearchLoading(false);
      return undefined;
    }
    let cancelled = false;
    setSearchLoading(true);
    const timer = window.setTimeout(() => {
      api.get(`/api/usedcars/catalog/search?q=${encodeURIComponent(trimmedQuery)}`)
        .then((data) => {
          if (cancelled) return;
          setSearch({
            query: data?.query || trimmedQuery,
            totalLines: Number(data?.totalLines || 0),
            lines: Array.isArray(data?.lines) ? data.lines : []
          });
          setSearchError("");
          setSelectedNumber(null);
          setCarFilter(null);
          setSearchLoading(false);
        })
        .catch((error) => {
          if (cancelled) return;
          setSearchError(error.message || "The search could not be run.");
          setSearchLoading(false);
        });
    }, SEARCH_DEBOUNCE_MS);
    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [api, trimmedQuery]);

  useEffect(() => {
    const handleKeyDown = (event) => {
      if ((event.ctrlKey || event.metaKey) && String(event.key).toLowerCase() === "k") {
        event.preventDefault();
        if (searchInputRef.current) searchInputRef.current.focus();
      } else if (event.key === "Escape" && zoomUrl) {
        setZoomUrl("");
      }
    };
    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, [zoomUrl]);

  useEffect(() => {
    // Centre the selected thumbnail by scrolling the strip itself; scrollIntoView would also scroll the page.
    const thumb = activeThumbRef.current;
    const strip = thumb ? thumb.parentElement : null;
    if (strip) strip.scrollLeft = thumb.offsetLeft - (strip.clientWidth - thumb.offsetWidth) / 2;
  }, [diagramCode, diagrams]);

  // ---- derived ------------------------------------------------------------
  const cars = overview ? overview.cars : [];
  const car = cars.find((item) => item.usedCarId === carId) || null;
  const totalLines = cars.reduce((sum, item) => sum + Number(item.partLines || 0), 0);
  const group = groups.find((item) => item.groupCode === groupCode) || null;
  const diagramIndex = diagrams.findIndex((item) => item.diagramCode === diagramCode);
  const diagram = diagramIndex >= 0 ? diagrams[diagramIndex] : null;

  const share = useMemo(() => {
    const sorted = [...groups].sort((a, b) => b.partLines - a.partLines);
    const total = sorted.reduce((sum, item) => sum + item.partLines, 0);
    const top = sorted.slice(0, 6);
    return { total, top, rest: total - top.reduce((sum, item) => sum + item.partLines, 0) };
  }, [groups]);

  const results = useMemo(() => {
    const allLines = search ? search.lines : [];
    const carFacet = new Map();
    const groupFacet = new Map();
    const brandNumbers = new Map();
    for (const line of allLines) {
      const carEntry = carFacet.get(line.usedCarId) || { usedCarId: line.usedCarId, label: carName(line, true), lines: 0 };
      carEntry.lines += 1;
      carFacet.set(line.usedCarId, carEntry);
      const groupLabel = tidyName(line.groupName) || "Other";
      const groupKey = groupLabel.toLowerCase();
      const groupEntry = groupFacet.get(groupKey) || { key: groupKey, label: groupLabel, lines: 0 };
      groupEntry.lines += 1;
      groupFacet.set(groupKey, groupEntry);
      const numbers = brandNumbers.get(line.brand || "Other") || new Set();
      numbers.add(line.partNumber);
      brandNumbers.set(line.brand || "Other", numbers);
    }

    const byNumber = new Map();
    for (const line of allLines) {
      if (carFilter != null && line.usedCarId !== carFilter) continue;
      let entry = byNumber.get(line.partNumber);
      if (!entry) {
        entry = { partNumber: line.partNumber, name: tidyName(line.partName), note: shortNote(line.comment), replaced: "", lines: [], cars: new Map(), places: new Set() };
        byNumber.set(line.partNumber, entry);
      }
      entry.lines.push(line);
      if (!entry.replaced) entry.replaced = replacedBy(line.comment);
      if (!entry.cars.has(line.usedCarId)) entry.cars.set(line.usedCarId, line);
      entry.places.add(`${line.groupCode}|${line.diagramCode}`);
    }

    return {
      numbers: [...byNumber.values()],
      carFacet: [...carFacet.values()].sort((a, b) => b.lines - a.lines),
      groupFacet: [...groupFacet.values()].sort((a, b) => b.lines - a.lines),
      brands: [...brandNumbers.entries()].map(([brand, numbers]) => ({ brand, numbers: numbers.size })).sort((a, b) => b.numbers - a.numbers),
      loadedLines: allLines.length
    };
  }, [search, carFilter]);

  const selected = results.numbers.find((entry) => entry.partNumber === selectedNumber) || results.numbers[0] || null;
  const supersedes = selected ? results.numbers.filter((entry) => entry.replaced === selected.partNumber).map((entry) => entry.partNumber) : [];

  const openPlace = (line) => {
    const targetGroup = line.groupCode || "";
    const targetDiagram = line.diagramCode || "";
    setMode("cars");
    if (line.usedCarId !== carId) {
      jumpRef.current = { groupCode: targetGroup, diagramCode: targetDiagram, partNumber: line.partNumber };
      selectCar(line.usedCarId, true);
    } else if (targetGroup !== groupCode) {
      jumpRef.current = { diagramCode: targetDiagram, partNumber: line.partNumber };
      selectGroup(targetGroup, true);
    } else if (targetDiagram !== diagramCode) {
      jumpRef.current = { partNumber: line.partNumber };
      selectDiagram(targetDiagram, true);
    } else {
      const row = parts.find((part) => part.partNumber === line.partNumber);
      setSelectedRowId(row ? row.id : null);
    }
  };

  // ---- shared bar ---------------------------------------------------------
  const bar = h("div", { className: "pc-bar" },
    h("h2", { className: "pc-title" }, "Parts Catalog"),
    h("label", { className: mode === "search" && trimmedQuery ? "pc-search is-live" : "pc-search" },
      h(Icon, { name: "search", size: 15 }),
      h("span", { className: "ig-sr-only" }, "Search the parts catalog"),
      h("input", {
        ref: searchInputRef,
        type: "search",
        value: queryText,
        maxLength: 60,
        placeholder: "Search a part number or name across all your cars…",
        onChange: (event) => {
          setQueryText(event.target.value);
          if (event.target.value.trim()) setMode("search");
        },
        onFocus: () => { if (trimmedQuery) setMode("search"); },
        onKeyDown: (event) => {
          if (event.key === "Escape") {
            setQueryText("");
            setMode("cars");
          }
        }
      }),
      h("kbd", null, mode === "search" && trimmedQuery ? "Esc" : "Ctrl K")),
    h("div", { className: "pc-seg", role: "tablist", "aria-label": "Catalog view" },
      h("button", { type: "button", role: "tab", "aria-selected": mode === "cars" ? "true" : "false", onClick: () => setMode("cars") }, "Cars"),
      h("button", {
        type: "button", role: "tab", "aria-selected": mode === "search" ? "true" : "false",
        onClick: () => {
          setMode("search");
          if (searchInputRef.current) searchInputRef.current.focus();
        }
      }, "Search")),
    overview && h("div", { className: "pc-cover" },
      h("span", { className: "pc-dot", "aria-hidden": "true" }),
      h("span", null, h("b", null, count(cars.length)), ` of ${count(overview.totalCars)} cars loaded · `, h("b", null, count(totalLines)), " part lines")));

  // ---- Cars view ----------------------------------------------------------
  const renderCars = () => {
    if (overviewError) {
      return h("div", { className: "ig-error-banner", role: "alert" }, overviewError);
    }
    if (!overview) {
      return h("div", { className: "pc-empty" }, h("span", { className: "ig-skeleton", style: { width: "240px", height: "18px" } }));
    }
    if (!cars.length) {
      return h("div", { className: "pc-empty" },
        h("h3", null, "No parts catalog loaded yet"),
        h("p", { className: "ig-muted" }, "Once a car's catalog is loaded it appears here with every group, diagram and part number."));
    }

    const coverage = overview.totalCars ? Math.round((cars.length / overview.totalCars) * 100) : 0;
    const missing = Math.max(0, overview.totalCars - cars.length);
    const shareColors = ["var(--ig-accent)", "#fb923c", "#fdba74", "#71717a", "#5b5b63", "#4a4a52"];

    return h("div", { className: "pc-cars-layout" },
      h("nav", { className: "pc-cars", "aria-label": "Cars with a catalog" },
        h("div", { className: "pc-eyebrow" }, `Cars with a catalog · ${cars.length}`),
        h("div", { className: "pc-cars-list" },
          cars.map((item) => h("button", {
            key: item.usedCarId,
            type: "button",
            className: item.usedCarId === carId ? "pc-car is-on" : "pc-car",
            "aria-current": item.usedCarId === carId ? "true" : undefined,
            onClick: () => selectCar(item.usedCarId)
          },
            h("span", { className: "pc-mark" }, brandMark(item.brand)),
            h("span", { className: "pc-car-main" },
              h("span", { className: "pc-car-name" }, carName(item, true)),
              h("span", { className: "pc-car-sub" }, `${item.modelYear || "—"} · UC-${item.usedCarId}`)),
            h("span", { className: "pc-car-n" }, count(item.partLines))))),
        h("div", { className: "pc-pending" },
          h("div", { className: "pc-pending-row" }, h("span", null, "Catalog coverage"), h("b", null, `${cars.length} / ${overview.totalCars}`)),
          h("div", { className: "pc-track" }, h("i", { style: { width: `${coverage}%` } })),
          h("div", { className: "pc-pending-hint" }, missing ? `${missing} car${missing === 1 ? "" : "s"} without a catalog yet` : "Every car has a catalog"))),

      h("div", { className: "pc-work" },
        car && h("section", { className: "pc-card pc-head" },
          h("span", { className: "pc-mark is-lg" }, brandMark(car.brand)),
          h("div", { className: "pc-ident" },
            h("h1", null, carName(car), h("span", { className: "ig-pill ig-pill-orange" }, `UC-${car.usedCarId}`)),
            h("div", { className: "pc-meta" },
              h("span", null, [car.modelYear || null, car.catalogModel ? `catalog model ${car.catalogModel}` : null].filter(Boolean).join(" · ")),
              car.vinNumber && h("span", { className: "pc-vin" }, car.vinNumber),
              car.vinNumber && h(CopyButton, { text: car.vinNumber, copied, onCopy: copy, label: "VIN" }))),
          h("div", { className: "pc-stats" },
            h("div", { className: "pc-stat is-hero" }, h("span", { className: "pc-eyebrow" }, "Part lines"), h("b", null, count(car.partLines))),
            h("div", { className: "pc-stat" }, h("span", { className: "pc-eyebrow" }, "Part numbers"), h("b", null, count(car.partNumbers))),
            h("div", { className: "pc-stat" }, h("span", { className: "pc-eyebrow" }, "Diagrams"), h("b", null, count(car.diagrams)))),
          share.total > 0 && h("div", { className: "pc-share" },
            h("span", { className: "pc-eyebrow" }, "Where the parts are"),
            h("div", { className: "pc-stack" },
              share.top.map((item, index) => h("i", {
                key: item.groupCode,
                title: `${tidyName(item.groupName)} · ${count(item.partLines)}`,
                style: { width: `${(item.partLines / share.total) * 100}%`, background: shareColors[index] }
              })),
              share.rest > 0 && h("i", { title: `Other groups · ${count(share.rest)}`, style: { flex: 1, background: "var(--ig-bg-elevated-2)" } })),
            h("div", { className: "pc-legend" },
              share.top.slice(0, 3).map((item, index) => h("span", { key: item.groupCode },
                h("em", { style: { background: shareColors[index] } }),
                h("span", { className: "pc-legend-name" }, tidyName(item.groupName)),
                h("b", null, count(item.partLines))))))),

        browseError && h("div", { className: "ig-error-banner", role: "alert" }, browseError),

        h("div", { className: "pc-split" },
          h("section", { className: "pc-card pc-groups" },
            h("div", { className: "pc-card-head" }, h("h3", null, "Groups"), h("span", { className: "ig-pill ig-pill-neutral" }, groups.length)),
            h("div", { className: "pc-groups-list" },
              groups.map((item) => h("button", {
                key: item.groupCode,
                type: "button",
                className: item.groupCode === groupCode ? "pc-group is-on" : "pc-group",
                onClick: () => selectGroup(item.groupCode)
              },
                h("span", { className: "pc-group-code" }, item.groupCode),
                h("span", { className: "pc-group-name" }, tidyName(item.groupName)),
                h("span", { className: "pc-group-n" }, count(item.partLines)))))),

          h("section", { className: "pc-card pc-panel" },
            h("div", { className: "pc-panel-head" },
              group && h("span", { className: "pc-crumb" }, `${group.groupCode} ${tidyName(group.groupName)}`, h("i", null, "›")),
              h("h3", null, diagram ? tidyName(diagram.diagramName) : browseLoading ? "Loading…" : "No diagram"),
              diagram && h("span", { className: "ig-pill ig-pill-neutral" }, `${count(parts.length || diagram.partLines)} parts`),
              diagrams.length > 1 && h("div", { className: "pc-pager" },
                h("button", { type: "button", disabled: diagramIndex <= 0, "aria-label": "Previous diagram", onClick: () => selectDiagram(diagrams[diagramIndex - 1].diagramCode) }, "‹"),
                h("span", null, `${diagramIndex + 1} / ${diagrams.length}`),
                h("button", { type: "button", disabled: diagramIndex >= diagrams.length - 1, "aria-label": "Next diagram", onClick: () => selectDiagram(diagrams[diagramIndex + 1].diagramCode) }, "›"))),

            diagrams.length > 1 && h("div", { className: "pc-strip" },
              diagrams.map((item) => h("button", {
                key: item.diagramCode,
                ref: item.diagramCode === diagramCode ? activeThumbRef : undefined,
                type: "button",
                className: item.diagramCode === diagramCode ? "pc-thumb is-on" : "pc-thumb",
                title: tidyName(item.diagramName),
                onClick: () => selectDiagram(item.diagramCode)
              },
                h("span", { className: "pc-thumb-pic" }, item.diagramImageUrl && h("img", { src: item.diagramImageUrl, alt: "", loading: "lazy", referrerPolicy: "no-referrer" })),
                h("span", { className: "pc-thumb-cap" }, tidyName(item.diagramName))))),

            diagram && h("div", { className: "pc-detail" },
              h(DiagramPicture, { url: diagram.diagramImageUrl, alt: `Diagram: ${tidyName(diagram.diagramName)}`, tag: `Diagram ${diagram.diagramCode}`, onZoom: setZoomUrl }),
              h("div", { className: "pc-table-wrap" },
                h("table", { className: "pc-table" },
                  h("thead", null, h("tr", null,
                    h("th", { className: "is-pos" }, "#"),
                    h("th", null, "Part"),
                    h("th", { className: "is-pn" }, "Part number"),
                    h("th", { className: "is-qty" }, "Qty"),
                    h("th", { className: "is-note" }, "Built / note"))),
                  h("tbody", null,
                    parts.map((part) => {
                      const built = builtText(part.productionDate);
                      return h("tr", {
                        key: part.id,
                        className: part.id === selectedRowId ? "is-on" : undefined,
                        onClick: () => setSelectedRowId(part.id === selectedRowId ? null : part.id)
                      },
                        h("td", { className: "is-pos" }, part.position || ""),
                        h("td", { className: "is-name", title: tidyName(part.partName) }, tidyName(part.partName) || "—"),
                        h("td", { className: "is-pn" }, h("span", null, part.partNumber), h(CopyButton, { text: part.partNumber, copied, onCopy: copy, label: "part number" })),
                        h("td", { className: "is-qty" }, part.quantity || ""),
                        h("td", { className: "is-note", title: [built, part.comment].filter(Boolean).join(" · ") },
                          built && h("b", null, built),
                          built && part.comment ? " · " : "",
                          part.comment || ""));
                    }))),
                !parts.length && h("div", { className: "pc-empty is-small" }, browseLoading ? "Loading parts…" : "No parts on this diagram.")))))));
  };

  // ---- Search view --------------------------------------------------------
  const renderSearch = () => {
    if (trimmedQuery.length < MIN_SEARCH_LENGTH) {
      return h("div", { className: "pc-empty" },
        h("h3", null, "Search every car at once"),
        h("p", { className: "ig-muted" }, "Type a part number (with or without spaces and dashes) or part of a name, for example “brake disc” or “34116855000”."));
    }
    if (searchError) return h("div", { className: "ig-error-banner", role: "alert" }, searchError);
    if (!search) {
      return h("div", { className: "pc-empty" }, h("span", { className: "ig-skeleton", style: { width: "240px", height: "18px" } }));
    }

    const brandTotal = results.brands.reduce((sum, item) => sum + item.numbers, 0);
    const brandColors = ["var(--ig-accent)", "#71717a", "#5b5b63", "#4a4a52"];
    const carMax = results.carFacet[0] ? results.carFacet[0].lines : 1;
    const groupMax = results.groupFacet[0] ? results.groupFacet[0].lines : 1;
    const selectedCarIds = selected ? new Set(selected.cars.keys()) : new Set();
    const capped = search.totalLines > results.loadedLines;

    const summary = h("section", { className: "pc-card pc-sum" },
      h("div", { className: "pc-sum-query" },
        h("span", { className: "pc-eyebrow" }, "Results for"),
        h("div", { className: "pc-qq" }, h("i", null, "“"), search.query, h("i", null, "”"))),
      h("div", { className: "pc-stats" },
        h("div", { className: "pc-stat is-hero" }, h("span", { className: "pc-eyebrow" }, "Part numbers"), h("b", null, count(results.numbers.length))),
        h("div", { className: "pc-stat" }, h("span", { className: "pc-eyebrow" }, "On your cars"), h("b", null, count(results.carFacet.length))),
        h("div", { className: "pc-stat" }, h("span", { className: "pc-eyebrow" }, "Catalog lines"), h("b", null, count(search.totalLines)))),
      brandTotal > 0 && h("div", { className: "pc-share" },
        h("span", { className: "pc-eyebrow" }, "Part numbers by make"),
        h("div", { className: "pc-stack" },
          results.brands.map((item, index) => h("i", {
            key: item.brand,
            title: `${item.brand} · ${count(item.numbers)}`,
            style: { width: `${(item.numbers / brandTotal) * 100}%`, background: brandColors[Math.min(index, brandColors.length - 1)] }
          }))),
        h("div", { className: "pc-legend" },
          results.brands.slice(0, 3).map((item, index) => h("span", { key: item.brand },
            h("em", { style: { background: brandColors[Math.min(index, brandColors.length - 1)] } }),
            h("span", { className: "pc-legend-name" }, item.brand),
            h("b", null, count(item.numbers)))))));

    if (!results.loadedLines) {
      return h("div", { className: "pc-search-layout" }, summary,
        h("div", { className: "pc-empty" },
          h("h3", null, `Nothing in the catalog matches “${search.query}”`),
          h("p", { className: "ig-muted" }, `${count(cars.length)} of ${count(overview ? overview.totalCars : 0)} cars have a catalog loaded, so a part on another car will not show yet.`)));
    }

    return h("div", { className: "pc-search-layout" },
      summary,
      capped && h("div", { className: "pc-capped", role: "status" },
        `Showing the first ${count(results.loadedLines)} of ${count(search.totalLines)} matching lines. Type more of the name or number to narrow it down.`),
      h("div", { className: "pc-cols" },
        h("section", { className: "pc-card pc-facets" },
          h("div", { className: "pc-eyebrow" }, "Lines by car"),
          results.carFacet.map((item) => h("button", {
            key: item.usedCarId,
            type: "button",
            className: ["pc-facet", selectedCarIds.has(item.usedCarId) ? "is-on" : "", carFilter === item.usedCarId ? "is-filter" : ""].filter(Boolean).join(" "),
            "aria-pressed": carFilter === item.usedCarId ? "true" : "false",
            title: carFilter === item.usedCarId ? "Show every car again" : "Show only this car",
            onClick: () => {
              setCarFilter(carFilter === item.usedCarId ? null : item.usedCarId);
              setSelectedNumber(null);
            }
          },
            h("span", { className: "pc-facet-row" }, h("span", null, item.label, h("small", null, `UC-${item.usedCarId}`)), h("b", null, count(item.lines))),
            h("span", { className: "pc-track" }, h("i", { style: { width: `${(item.lines / carMax) * 100}%` } })))),
          h("div", { className: "pc-facet-sep" }),
          h("div", { className: "pc-eyebrow" }, "Lines by group"),
          results.groupFacet.slice(0, 8).map((item) => h("div", { key: item.key, className: "pc-facet" },
            h("span", { className: "pc-facet-row" }, h("span", null, item.label), h("b", null, count(item.lines))),
            h("span", { className: "pc-track" }, h("i", { style: { width: `${(item.lines / groupMax) * 100}%` } }))))),

        h("section", { className: "pc-card pc-results" },
          h("div", { className: "pc-rhead" }, h("span", null, "Part number"), h("span", null, "Part"), h("span", null, "On your cars"), h("span", null, "Qty")),
          h("div", { className: "pc-results-list" },
            results.numbers.map((entry) => {
              const first = entry.lines[0];
              const carLines = [...entry.cars.values()];
              const morePlaces = entry.places.size - 1;
              return h("button", {
                key: entry.partNumber,
                type: "button",
                className: selected && entry.partNumber === selected.partNumber ? "pc-r is-on" : "pc-r",
                onClick: () => setSelectedNumber(entry.partNumber)
              },
                h("span", { className: "pc-r-pn" }, entry.partNumber),
                h("span", { className: "pc-r-main" },
                  h("span", { className: "pc-r-name" }, entry.name || "—",
                    entry.note && h("small", null, entry.note),
                    entry.replaced && h("span", { className: "ig-pill ig-pill-warning" }, `Replaced by ${entry.replaced}`)),
                  h("span", { className: "pc-r-where" },
                    `${tidyName(first.groupName)} › ${tidyName(first.diagramName)}`,
                    morePlaces > 0 ? ` · +${morePlaces} more` : "")),
                h("span", { className: "pc-r-cars" },
                  carLines.slice(0, 2).map((line) => h("span", { key: line.usedCarId, className: "pc-chip" }, h("i", null, `UC-${line.usedCarId}`), line.model || line.brand)),
                  carLines.length > 2 && h("span", { className: "pc-chip" }, `+${carLines.length - 2}`)),
                h("span", { className: "pc-r-qty" }, first.quantity || ""));
            }))),

        selected && h("section", { className: "pc-card pc-side" },
          h("span", { className: "pc-eyebrow" }, "Part number"),
          h("div", { className: "pc-side-num" }, selected.partNumber, h(CopyButton, { text: selected.partNumber, copied, onCopy: copy, label: "part number" })),
          h("div", { className: "pc-side-what" }, selected.name || "—"),
          selected.replaced && h("div", { className: "pc-note" }, h(Icon, { name: "return", size: 15 }), h("span", null, "Replaced by ", h("b", null, selected.replaced))),
          supersedes.length > 0 && h("div", { className: "pc-note" }, h(Icon, { name: "return", size: 15 }), h("span", null, "Newer number for ", h("b", null, supersedes.join(", ")))),
          h("span", { className: "pc-eyebrow is-sec" }, `On ${selected.cars.size} of your cars`),
          h("div", { className: "pc-own-list" },
            [...selected.cars.values()].map((line) => h("button", {
              key: line.usedCarId,
              type: "button",
              className: "pc-own",
              title: "Open this diagram in the car's catalog",
              onClick: () => openPlace(line)
            },
              h("span", { className: "pc-mark is-on" }, brandMark(line.brand)),
              h("span", { className: "pc-own-main" },
                h("span", { className: "pc-own-a" }, carName(line)),
                h("span", { className: "pc-own-b" }, [line.modelYear || null, `UC-${line.usedCarId}`, `${tidyName(line.diagramName)}${line.position ? `, item ${line.position}` : ""}`].filter(Boolean).join(" · "))),
              line.quantity && h("span", { className: "pc-own-x" }, `×${line.quantity}`, h("small", null, "per car"))))),
          selected.lines[0].comment && !shortNote(selected.lines[0].comment) && h("p", { className: "pc-side-comment" }, selected.lines[0].comment),
          h(DiagramPicture, {
            url: selected.lines[0].diagramImageUrl,
            alt: `Diagram: ${tidyName(selected.lines[0].diagramName)}`,
            tag: `Diagram ${selected.lines[0].groupCode || ""} · ${selected.lines[0].diagramCode || ""}`,
            onZoom: setZoomUrl
          }))));
  };

  return h("div", { className: "ignition-root", id: "ig-parts-catalog" },
    bar,
    mode === "cars"
      ? renderCars()
      : h("div", { className: searchLoading ? "pc-search-host is-loading" : "pc-search-host" }, renderSearch()),
    zoomUrl && h("div", { className: "pc-zoom-backdrop", role: "dialog", "aria-modal": "true", "aria-label": "Diagram", onClick: () => setZoomUrl("") },
      h("img", { src: zoomUrl, alt: "Diagram enlarged", referrerPolicy: "no-referrer" }),
      h("button", { type: "button", className: "ig-btn", onClick: () => setZoomUrl("") }, "Close")));
}

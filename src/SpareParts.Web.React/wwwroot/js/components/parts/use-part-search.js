import { useCallback, useEffect, useRef, useState } from "../../core/react-runtime.js";
import { partSearchPath } from "./part-lookup.js";

const DEBOUNCE_MS = 200;
const EMPTY = { items: [], totalCount: 0, allCount: 0, brands: [], categories: [] };

// Asks the server for one page of matching parts. Answers that arrive after a newer search are dropped.
export function usePartSearch(api, filters, { pageSize = 50, enabled = true } = {}) {
  const [result, setResult] = useState(EMPTY);
  const [isSearching, setIsSearching] = useState(false);
  const [error, setError] = useState("");
  const ticket = useRef(0);
  const timer = useRef(null);
  const page = useRef(1);
  const key = JSON.stringify(filters);
  const loadedKey = useRef(null);

  const run = useCallback(async (nextPage) => {
    clearTimeout(timer.current);
    timer.current = null;
    const mine = ++ticket.current;
    setIsSearching(true);
    try {
      const next = await api.get(partSearchPath(JSON.parse(key), nextPage, pageSize));
      if (mine !== ticket.current) return null;
      page.current = nextPage;
      loadedKey.current = key;
      setError("");
      setResult((current) => nextPage === 1
        ? next
        : { ...next, brands: current.brands, categories: current.categories, items: [...current.items, ...next.items] });
      return next;
    } catch (failure) {
      if (mine === ticket.current) setError(failure.message || "Could not search parts.");
      return null;
    } finally {
      if (mine === ticket.current) setIsSearching(false);
    }
  }, [api, key, pageSize]);

  useEffect(() => {
    if (!enabled) return undefined;
    timer.current = setTimeout(() => run(1), loadedKey.current === null ? 0 : DEBOUNCE_MS);
    return () => clearTimeout(timer.current);
  }, [enabled, run]);

  useEffect(() => () => { ticket.current += 1; }, []);

  // Enter (and barcode scanners, which type then press Enter) must act on what is typed now, not on an older list.
  const settle = useCallback(
    () => (loadedKey.current === key ? Promise.resolve(null) : run(1)),
    [key, run]
  );
  const showMore = useCallback(() => run(page.current + 1), [run]);
  const refresh = useCallback(() => run(1), [run]);
  const updateItem = useCallback((id, changes) => {
    setResult((current) => ({
      ...current,
      items: current.items.map((item) => (item.id === id ? { ...item, ...changes } : item))
    }));
  }, []);

  return { result, isSearching, error, settle, showMore, refresh, updateItem };
}

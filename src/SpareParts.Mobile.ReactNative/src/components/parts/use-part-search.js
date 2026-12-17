const React = require("react");
const { buildSearchPath } = require("../../core/part-search-text");

const { useCallback, useEffect, useRef, useState } = React;
const DEBOUNCE_MS = 250;
const EMPTY = { items: [], totalCount: 0, allCount: 0, brands: [], categories: [] };

// Asks the server for one page of matching parts. Answers that arrive after a newer search are dropped.
function usePartSearch(api, filters, { pageSize = 50, enabled = true } = {}) {
  const [result, setResult] = useState(EMPTY);
  const [isSearching, setIsSearching] = useState(enabled);
  const [error, setError] = useState("");
  const ticket = useRef(0);
  const timer = useRef(null);
  const page = useRef(1);
  const isRunning = useRef(false);
  const loadedKey = useRef(null);
  const key = JSON.stringify(filters);

  const run = useCallback(async (nextPage) => {
    clearTimeout(timer.current);
    const mine = ++ticket.current;
    isRunning.current = true;
    setIsSearching(true);
    try {
      const next = await api.get(buildSearchPath(JSON.parse(key), nextPage, pageSize));
      if (mine !== ticket.current) return null;
      page.current = nextPage;
      loadedKey.current = key;
      setError("");
      setResult((current) => {
        if (nextPage === 1) return next;
        const known = new Set(current.items.map((item) => item.id));
        return {
          ...next,
          brands: current.brands,
          categories: current.categories,
          items: [...current.items, ...next.items.filter((item) => !known.has(item.id))]
        };
      });
      return next;
    } catch (failure) {
      if (mine === ticket.current) setError(failure.message || "Could not search parts.");
      return null;
    } finally {
      if (mine === ticket.current) {
        isRunning.current = false;
        setIsSearching(false);
      }
    }
  }, [api, key, pageSize]);

  useEffect(() => {
    if (!enabled) return undefined;
    timer.current = setTimeout(() => run(1), loadedKey.current === null ? 0 : DEBOUNCE_MS);
    return () => clearTimeout(timer.current);
  }, [enabled, run]);

  useEffect(() => () => { ticket.current += 1; }, []);

  // The keyboard's search key and barcode scanners must act on what is typed now, not on an older list.
  const settle = useCallback(
    () => (loadedKey.current === key ? Promise.resolve(null) : run(1)),
    [key, run]
  );
  const showMore = useCallback(() => {
    if (!isRunning.current && loadedKey.current === key) run(page.current + 1);
  }, [key, run]);
  const refresh = useCallback(() => run(1), [run]);
  const updateItem = useCallback((id, changes) => {
    setResult((current) => ({
      ...current,
      items: current.items.map((item) => (item.id === id ? { ...item, ...changes } : item))
    }));
  }, []);

  return { result, isSearching, error, settle, showMore, refresh, updateItem };
}

module.exports = { usePartSearch };

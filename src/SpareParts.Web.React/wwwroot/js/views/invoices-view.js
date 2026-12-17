import { h, useCallback, useEffect, useMemo, useState } from "../core/react-runtime.js";
import { money } from "../core/formatters.js";
import { CommunicationPayloadFactory } from "../services/communication-payload-factory.js";
import { DataTable } from "../components/shared.js";
import { PartFinder } from "../components/parts/part-finder.js";
import { Slashes } from "../components/parts/part-icons.js";
import { SaleCart } from "../components/parts/sale-cart.js";
import { count, toNumber } from "../components/parts/part-format.js";

function todayInputValue() {
  const today = new Date();
  const year = today.getFullYear();
  const month = String(today.getMonth() + 1).padStart(2, "0");
  const day = String(today.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

function createEmptySale(warehouseId = "") {
  return { customerId: "", warehouseId, invoiceDate: todayInputValue(), payment: "Cash", paidText: null, notes: "" };
}

function round2(value) {
  return Math.round((value + Number.EPSILON) * 100) / 100;
}

function profitClass(value) {
  const n = Number(value || 0);
  if (n > 0) return "is-profit";
  if (n < 0) return "is-loss";
  return "";
}

export function InvoicesView({ api }) {
  const [search, setSearch] = useState("");
  const [invoices, setInvoices] = useState([]);
  const [customers, setCustomers] = useState([]);
  const [warehouses, setWarehouses] = useState([]);
  const [status, setStatus] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [selectedInvoice, setSelectedInvoice] = useState(null);
  const [sale, setSale] = useState(() => createEmptySale());
  const [draftItems, setDraftItems] = useState([]);
  const [partCount, setPartCount] = useState(null);
  const [saleNumber, setSaleNumber] = useState(0);
  const [profitHistory, setProfitHistory] = useState([]);

  const load = useCallback(async () => {
    setIsLoading(true);
    try {
      const query = search.trim() ? `?search=${encodeURIComponent(search.trim())}` : "";
      setInvoices(await api.get(`/api/sales${query}`));
    } catch (error) {
      setStatus(error.message || "Could not load invoices.");
    } finally {
      setIsLoading(false);
    }
  }, [api, search]);

  useEffect(() => { load(); }, [load]);

  const loadLookups = useCallback(async () => {
    try {
      const [customerRows, warehouseRows] = await Promise.all([
        api.get("/api/customers?page=1&pageSize=100"),
        api.get("/api/warehouses")
      ]);

      setCustomers(customerRows);
      setWarehouses(warehouseRows);
      setSale((current) => {
        if (current.warehouseId) return current;
        const defaultWarehouse = warehouseRows.find((warehouse) => warehouse.isMain) || warehouseRows[0];
        return { ...current, warehouseId: defaultWarehouse ? String(defaultWarehouse.id) : "" };
      });
    } catch (error) {
      setStatus(error.message || "Could not load invoice creation options.");
    }
  }, [api]);

  useEffect(() => { loadLookups(); }, [loadLookups]);

  useEffect(() => {
    api.get("/api/sales/profit-history?months=12")
      .then((rows) => setProfitHistory(Array.isArray(rows) ? rows : []))
      .catch(() => setProfitHistory([]));
  }, [api]);

  useEffect(() => {
    api.get("/api/parts/summary")
      .then((summary) => setPartCount(summary.total))
      .catch(() => setPartCount(null));
  }, [api]);

  const loadInvoiceDetail = useCallback(async (invoiceId) => {
    try {
      const detail = await api.get(`/api/sales/${invoiceId}`);
      setSelectedInvoice(detail);
    } catch (error) {
      setStatus(error.message || "Could not load invoice detail.");
    }
  }, [api]);

  const sendInvoice = useCallback(async (invoiceId, templateKey) => {
    setStatus("Preparing WhatsApp message...");
    try {
      const payload = templateKey === "PaymentReminder"
        ? CommunicationPayloadFactory.paymentReminder(invoiceId)
        : CommunicationPayloadFactory.salesInvoice(invoiceId);
      await api.post("/api/communications/send", payload);
      setStatus(templateKey === "PaymentReminder" ? "Payment reminder sent." : "Invoice sent.");
    } catch (error) {
      setStatus(error.message || "Message failed.");
    }
  }, [api]);

  const draftTotal = useMemo(
    () => round2(draftItems.reduce((sum, item) => sum + item.quantity * toNumber(item.priceText), 0)),
    [draftItems]
  );

  const quantities = useMemo(
    () => new Map(draftItems.map((item) => [item.partId, item.quantity])),
    [draftItems]
  );

  const profitTrend = useMemo(() => {
    const byDate = new Map();
    (Array.isArray(invoices) ? invoices : []).forEach((inv) => {
      if (!inv.invoiceDate) return;
      const dateKey = new Date(inv.invoiceDate).toLocaleDateString();
      byDate.set(dateKey, (byDate.get(dateKey) || 0) + Number(inv.totalAmount || 0));
    });
    const sorted = Array.from(byDate.entries())
      .sort((a, b) => new Date(b[0]) - new Date(a[0]))
      .slice(0, 7)
      .reverse();
    const maxAmount = sorted.reduce((m, [, v]) => Math.max(m, v), 0);
    return sorted.map(([date, amount]) => ({ date, amount, width: maxAmount > 0 ? Math.round((amount / maxAmount) * 100) : 0 }));
  }, [invoices]);

  const changeSale = useCallback(async (changes) => {
    setSale((current) => ({ ...current, ...changes }));
    if (!changes.warehouseId || draftItems.length === 0) return;

    // Stock is counted per warehouse, so the parts already in the sale are checked again.
    try {
      const rows = await Promise.all(draftItems.map((item) =>
        api.get(`/api/parts/search?partId=${item.partId}&warehouseId=${encodeURIComponent(changes.warehouseId)}`)
      ));
      const available = new Map(rows.flatMap((row) => row.items).map((part) => [part.id, part.availableQuantity]));
      setDraftItems((current) => current.map((item) => ({ ...item, available: available.get(item.partId) ?? null })));
    } catch (error) {
      setStatus(error.message || "Could not check the stock of this warehouse.");
    }
  }, [api, draftItems]);

  const addPart = useCallback((part) => {
    setDraftItems((current) => current.some((item) => item.partId === part.id)
      ? current.map((item) => (item.partId === part.id ? { ...item, quantity: item.quantity + 1, available: part.availableQuantity } : item))
      : [...current, {
        partId: part.id,
        shortName: part.shortName,
        carName: part.carName,
        number: part.oemNumber || part.internalCode,
        quantity: 1,
        priceText: String(part.salePrice),
        available: part.availableQuantity
      }]);
    setStatus(`${part.shortName} added.`);
  }, []);

  const changeItem = useCallback((partId, changes) => {
    setDraftItems((current) => current.map((item) => (item.partId === partId ? { ...item, ...changes } : item)));
  }, []);

  const removeItem = useCallback((partId) => {
    setDraftItems((current) => current.filter((item) => item.partId !== partId));
  }, []);

  const createInvoice = useCallback(async () => {
    if (isSaving) return;
    if (!sale.warehouseId) {
      setStatus("Choose a warehouse before creating the invoice.");
      return;
    }
    if (draftItems.length === 0) {
      setStatus("Add at least one part.");
      return;
    }
    const unpriced = draftItems.find((item) => !(toNumber(item.priceText) > 0));
    if (unpriced) {
      setStatus(`Enter a price for ${unpriced.shortName}.`);
      return;
    }
    const paidAmount = sale.payment === "Later" ? 0 : sale.paidText === null ? draftTotal : toNumber(sale.paidText);
    if (paidAmount < 0 || paidAmount > draftTotal) {
      setStatus("The paid amount must be between 0 and the total.");
      return;
    }
    // Without a customer the open amount belongs to nobody: it is booked as cash and can never be collected.
    if (paidAmount < draftTotal && !sale.customerId) {
      setStatus("Choose the customer first. This sale is not fully paid, so it has to go on a customer's account.");
      return;
    }

    setIsSaving(true);
    setStatus("Creating invoice...");
    try {
      const response = await api.post("/api/sales", {
        invoiceDate: sale.invoiceDate ? `${sale.invoiceDate}T00:00:00` : new Date().toISOString(),
        customerId: sale.customerId ? Number(sale.customerId) : null,
        warehouseId: Number(sale.warehouseId),
        paymentMethod: sale.payment,
        paidAmount,
        notes: sale.notes,
        items: draftItems.map((item) => ({
          partId: item.partId,
          quantity: item.quantity,
          unitPrice: toNumber(item.priceText),
          discountAmount: 0,
          taxRate: 0
        }))
      });

      setDraftItems([]);
      setSale(createEmptySale(sale.warehouseId));
      setSaleNumber((current) => current + 1);
      await load();
      setStatus(`Invoice ${response.invoiceNumber} created. Total ${money(response.totalAmount, response.currencyCode || "USD")}.`);
    } catch (error) {
      setStatus(error.message || "Could not create invoice.");
    } finally {
      setIsSaving(false);
    }
  }, [api, draftItems, draftTotal, isSaving, load, sale]);

  useEffect(() => {
    const onKey = (event) => {
      if (event.key !== "F2") return;
      event.preventDefault();
      createInvoice();
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [createInvoice]);

  const maxProfit = profitHistory.reduce((max, row) => Math.max(max, Math.abs(row.profit || 0)), 0);

  return h("section", { className: "m3p-root m3p-screen", id: "m3-sale" },
    h("header", { className: "m3p-title" },
      h(Slashes),
      h("h2", { className: "m3p-chrome" }, "New sale"),
      partCount !== null && h("span", { className: "m3p-mono" }, `${count(partCount)} parts`),
      status && h("span", { className: "m3p-message", role: "status" }, status)
    ),
    h("div", { className: "m3p-sale" },
      h(PartFinder, {
        api,
        warehouseId: sale.warehouseId,
        quantities,
        onAdd: addPart,
        onStatus: setStatus,
        refreshKey: saleNumber
      }),
      h(SaleCart, {
        items: draftItems,
        total: draftTotal,
        customers,
        warehouses,
        sale,
        onSaleChange: changeSale,
        onItemChange: changeItem,
        onItemRemove: removeItem,
        onCreate: createInvoice,
        isSaving
      })
    ),
    selectedInvoice && h(InvoiceDetail, { invoice: selectedInvoice, onClose: () => setSelectedInvoice(null) }),
    h("section", { className: "m3p-panel" },
      h("div", { className: "m3p-panel-in m3p-history" },
        h("form", {
          className: "m3p-history-head",
          onSubmit: (event) => { event.preventDefault(); load(); }
        },
          h(Slashes),
          h("h3", { className: "m3p-chrome" }, "Invoices"),
          h("input", {
            className: "m3p-field",
            value: search,
            onChange: (event) => setSearch(event.target.value),
            placeholder: "Search invoices",
            "aria-label": "Search invoices"
          }),
          h("button", { type: "submit", className: "m3p-btn is-small", disabled: isLoading }, h("span", null, "Search"))
        ),
        h("div", { className: "m3p-scroll" },
          h(DataTable, {
            columns: [
              { key: "invoice", label: "Invoice", render: (invoice) => h("span", { className: "m3p-number" }, invoice.invoiceNumber) },
              { key: "customer", label: "Customer", render: (invoice) => invoice.customerName || "Walk-in" },
              { key: "date", label: "Date", render: (invoice) => invoice.invoiceDate ? new Date(invoice.invoiceDate).toLocaleDateString() : "" },
              { key: "total", label: "Total", render: (invoice) => money(invoice.totalAmount, invoice.counterCurrencyCode || "USD") },
              { key: "paid", label: "Paid", render: (invoice) => money(invoice.paidAmount, invoice.counterCurrencyCode || "USD") },
              {
                key: "actions",
                label: "Actions",
                render: (invoice) => h("div", { className: "row-actions" },
                  h("button", { type: "button", onClick: () => loadInvoiceDetail(invoice.invoiceId) }, "View Profit"),
                  h("button", { type: "button", onClick: () => sendInvoice(invoice.invoiceId, "SalesInvoice") }, "Send Invoice"),
                  h("button", { type: "button", onClick: () => sendInvoice(invoice.invoiceId, "PaymentReminder") }, "Reminder")
                )
              }
            ],
            rows: invoices,
            getRowKey: (invoice) => invoice.invoiceId,
            emptyText: "No invoices found."
          })
        )
      )
    ),
    (profitTrend.length > 0 || profitHistory.length > 0) && h("div", { className: "m3p-charts" },
      profitTrend.length > 0 && h(ChartPanel, { title: "Recent profit trend (last 7 days)" },
        profitTrend.map(({ date, amount, width }) =>
          h("div", { className: "m3p-bar", key: date },
            h("span", null, date),
            h("i", null, h("u", { style: { width: `${width}%` } })),
            h("b", null, money(amount, "USD"))
          )
        )
      ),
      profitHistory.length > 0 && h(ChartPanel, { title: "Profit history (last 12 months)" },
        profitHistory.map(({ period, profit, marginPercent, revenue, invoiceCount }) =>
          h("div", { className: "m3p-bar", key: period },
            h("span", null, period),
            h("i", null, h("u", {
              className: profit < 0 ? "is-loss" : undefined,
              style: { width: `${maxProfit > 0 ? Math.round((Math.abs(profit) / maxProfit) * 100) : 0}%` }
            })),
            h("b", { className: profitClass(profit) }, money(profit, "USD")),
            h("span", null, revenue > 0 ? `${marginPercent}%` : "—"),
            h("span", null, `${invoiceCount} sale${invoiceCount === 1 ? "" : "s"}`)
          )
        )
      )
    )
  );
}

function ChartPanel({ title, children }) {
  return h("section", { className: "m3p-panel" },
    h("div", { className: "m3p-panel-in m3p-history" },
      h("div", { className: "m3p-history-head" }, h(Slashes), h("h3", { className: "m3p-chrome" }, title)),
      children
    )
  );
}

function InvoiceDetail({ invoice, onClose }) {
  const currency = invoice.counterCurrencyCode || "USD";
  const items = invoice.items || [];
  const totalRevenue = items.reduce((sum, item) => sum + item.quantity * item.unitPrice, 0);
  const totalProfit = totalRevenue - items.reduce((sum, item) => sum + item.quantity * (item.costPrice || 0), 0);
  const margin = (profit, revenue) => (revenue > 0 ? `${((profit / revenue) * 100).toFixed(1)}%` : null);

  return h("section", { className: "m3p-panel" },
    h("div", { className: "m3p-panel-in m3p-history" },
      h("div", { className: "m3p-history-head" },
        h(Slashes),
        h("h3", { className: "m3p-chrome" }, `Invoice ${invoice.invoiceNumber}`),
        h("button", { type: "button", className: "m3p-link", onClick: onClose }, "Close")
      ),
      items.length === 0
        ? h("div", { className: "m3p-empty" }, "No line items.")
        : items.map((item, index) => {
          const revenue = item.quantity * item.unitPrice;
          const profit = revenue - item.quantity * (item.costPrice || 0);
          const itemMargin = margin(profit, revenue);
          return h("div", { className: "m3p-detail-line", key: index },
            h("div", null, item.description, h("small", null, `${item.quantity} × ${money(item.unitPrice, currency)}`)),
            h("span", null,
              money(revenue, currency),
              item.costPrice > 0 && h("b", { className: profitClass(profit) }, `Profit: ${money(profit, currency)}${itemMargin ? ` (${itemMargin})` : ""}`)
            )
          );
        }),
      items.some((item) => item.costPrice > 0) && h("div", { className: "m3p-detail-line" },
        h("b", null, `Revenue: ${money(totalRevenue, currency)}`),
        h("b", { className: profitClass(totalProfit) },
          `Profit: ${money(totalProfit, currency)}${margin(totalProfit, totalRevenue) ? ` · Margin: ${margin(totalProfit, totalRevenue)}` : ""}`)
      )
    )
  );
}

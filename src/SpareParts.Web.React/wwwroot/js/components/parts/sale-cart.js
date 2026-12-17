import { h, useState } from "../../core/react-runtime.js";
import { amount, toNumber } from "./part-format.js";
import { PartIcon, Slashes } from "./part-icons.js";

const PAYMENTS = [["Cash", "Cash"], ["Card", "Card"], ["Later", "Later"]];

function CartLine({ item, onChange, onRemove }) {
  const tooMany = item.available !== null && item.quantity > item.available;
  return h("div", { className: "m3p-line" },
    h("div", { className: "m3p-line-text" },
      h("h3", null, item.shortName),
      item.carName && h("p", null, item.carName),
      h("p", { className: "m3p-number" }, item.number),
      tooMany && h("p", { className: "m3p-warn" }, `Only ${item.available} in stock`)
    ),
    h("div", { className: "m3p-line-side" },
      h("label", { className: "m3p-line-price" },
        h("sup", null, "$"),
        h("input", {
          inputMode: "decimal",
          value: item.priceText,
          size: Math.max(2, String(item.priceText).length),
          "aria-label": `Price of ${item.shortName} in this sale`,
          onChange: (event) => onChange({ priceText: event.target.value })
        })
      ),
      h("div", { className: "m3p-step" },
        h("button", {
          type: "button",
          "aria-label": item.quantity > 1 ? "One less" : `Remove ${item.shortName}`,
          onClick: () => (item.quantity > 1 ? onChange({ quantity: item.quantity - 1 }) : onRemove())
        }, "−"),
        h("input", {
          inputMode: "numeric",
          value: item.quantity,
          "aria-label": `Quantity of ${item.shortName}`,
          onChange: (event) => onChange({ quantity: Math.max(1, Math.trunc(toNumber(event.target.value))) })
        }),
        h("button", {
          type: "button",
          "aria-label": "One more",
          disabled: item.available !== null && item.quantity >= item.available,
          onClick: () => onChange({ quantity: item.quantity + 1 })
        }, "+")
      ),
      h("button", { type: "button", className: "m3p-remove", onClick: onRemove }, "Remove")
    )
  );
}

/** The sale being made: customer, parts, payment and the button that creates the invoice. */
export function SaleCart({ items, total, customers, warehouses, sale, onSaleChange, onItemChange, onItemRemove, onCreate, isSaving }) {
  const [showMore, setShowMore] = useState(false);

  return h("section", { className: "m3p-panel m3p-cart" },
    h("div", { className: "m3p-panel-in" },
      h("header", { className: "m3p-cart-head" },
        h(Slashes),
        h("h2", { className: "m3p-chrome" }, "This sale"),
        h("span", { className: "m3p-mono" }, `${items.length} ${items.length === 1 ? "part" : "parts"}`)
      ),
      h("label", { className: "m3p-customer" },
        h("span", { className: "m3p-avatar" }, h(PartIcon, { name: "user" })),
        h("span", { className: "m3p-customer-text" },
          h("small", null, "Customer"),
          h("select", { value: sale.customerId, onChange: (event) => onSaleChange({ customerId: event.target.value }) },
            h("option", { value: "" }, "Walk-in customer"),
            customers.map((customer) => h("option", { key: customer.id, value: customer.id }, customer.name))
          )
        ),
        h(PartIcon, { name: "down" })
      ),
      h("div", { className: "m3p-lines" },
        items.length === 0
          ? h("div", { className: "m3p-empty" }, h("b", null, "No parts yet"), h("span", null, "Find a part and press Add."))
          : items.map((item) => h(CartLine, {
            key: item.partId,
            item,
            onChange: (changes) => onItemChange(item.partId, changes),
            onRemove: () => onItemRemove(item.partId)
          }))
      ),
      h("div", { className: "m3p-total" },
        h("button", { type: "button", className: "m3p-more", "aria-expanded": showMore, onClick: () => setShowMore(!showMore) },
          showMore ? "Hide details" : "Warehouse, date, notes", h(PartIcon, { name: "down" })
        ),
        showMore && h("div", { className: "m3p-details" },
          h("label", null, "Warehouse",
            h("select", { value: sale.warehouseId, onChange: (event) => onSaleChange({ warehouseId: event.target.value }) },
              h("option", { value: "" }, "Choose warehouse"),
              warehouses.map((warehouse) => h("option", { key: warehouse.id, value: warehouse.id }, warehouse.name))
            )
          ),
          h("label", null, "Invoice date",
            h("input", { type: "date", value: sale.invoiceDate, onChange: (event) => onSaleChange({ invoiceDate: event.target.value }) })
          ),
          h("label", { className: "is-wide" }, "Notes",
            h("textarea", { rows: 2, value: sale.notes, placeholder: "Optional invoice note", onChange: (event) => onSaleChange({ notes: event.target.value }) })
          )
        ),
        h("div", { className: "m3p-pay" },
          h("span", null, "Payment"),
          h("div", { className: "m3p-seg", role: "group", "aria-label": "Payment" },
            PAYMENTS.map(([value, label]) => h("button", {
              key: value,
              type: "button",
              className: sale.payment === value ? "is-on" : undefined,
              "aria-pressed": sale.payment === value,
              onClick: () => onSaleChange({ payment: value, paidText: null })
            }, h("span", null, label)))
          )
        ),
        sale.payment !== "Later" && h("label", { className: "m3p-pay" },
          h("span", null, "Paid now"),
          h("span", { className: "m3p-paid" }, "$",
            h("input", {
              inputMode: "decimal",
              value: sale.paidText ?? String(total),
              onChange: (event) => onSaleChange({ paidText: event.target.value })
            })
          )
        ),
        h("div", { className: "m3p-sum" },
          h("span", null, "Total"),
          h("strong", null, h("sup", { className: "m3p-chrome" }, "$"), h("span", { className: "m3p-chrome" }, amount(total)))
        ),
        h("button", { type: "button", className: "m3p-btn is-red is-wide", disabled: isSaving || items.length === 0, onClick: onCreate },
          h("span", null, isSaving ? "Creating…" : "Create invoice", !isSaving && h("kbd", null, "F2"))
        )
      )
    )
  );
}

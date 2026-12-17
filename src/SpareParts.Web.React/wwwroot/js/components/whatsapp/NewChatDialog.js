import { h, useEffect, useRef, useState } from "../../core/react-runtime.js";
import { ChatIcon, SlantButton, Slashes } from "./chat-icons.js";

export function NewChatDialog({ onStart, onClose }) {
  const [name, setName] = useState("");
  const [phone, setPhone] = useState("");
  const [problem, setProblem] = useState("");
  const dialog = useRef(null);

  useEffect(() => {
    const box = dialog.current;
    box.showModal();
    return () => box.close();
  }, []);

  const start = (event) => {
    event.preventDefault();
    if (phone.replace(/\D/g, "").length < 7) {
      setProblem("Write the full phone number.");
      return;
    }

    onStart({ name: name.trim(), phone: phone.trim() });
  };

  return h("dialog", { className: "wa-dialog", ref: dialog, onCancel: (event) => { event.preventDefault(); onClose(); }, "aria-labelledby": "wa-new-chat-title" },
    h("form", { className: "wa-panel", onSubmit: start, noValidate: true }, h("div", { className: "wa-panel-in" },
      h("header", { className: "wa-panel-head" },
        h(Slashes),
        h("h2", { className: "wa-chrome", id: "wa-new-chat-title" }, "New chat"),
        h("button", { type: "button", className: "wa-dialog-close", onClick: onClose, "aria-label": "Close" }, h(ChatIcon, { name: "close" }))),
      h("div", { className: "wa-dialog-body" },
        h("label", null, "Phone",
          h("input", {
            type: "tel",
            dir: "ltr",
            autoFocus: true,
            value: phone,
            placeholder: "03 123 456",
            "aria-invalid": Boolean(problem),
            onChange: (event) => { setPhone(event.target.value); setProblem(""); }
          })),
        problem && h("p", { className: "wa-composer-note is-bad", role: "alert" }, problem),
        h("label", null, "Name",
          h("input", { dir: "auto", value: name, placeholder: "Optional", onChange: (event) => setName(event.target.value) })),
        h(SlantButton, { type: "submit", tone: "is-red" }, "Start chat"))))
  );
}

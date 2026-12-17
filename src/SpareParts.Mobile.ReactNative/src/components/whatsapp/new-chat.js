const React = require("react");
const { KeyboardAvoidingView, Modal, Text, TextInput, View } = require("react-native");
const { useTheme } = require("../../theme/theme-context");
const { ChatButton } = require("./chat-button");
const { C, s } = require("./chat-style");
const { IconButton } = require("./icon-button");
const { Label } = require("./label");

const { useState } = React;
const el = React.createElement;
const MIN_DIGITS = 7;

function NewChat({ onStart, onClose }) {
  const { t } = useTheme();
  const [phone, setPhone] = useState("");
  const [name, setName] = useState("");
  const [problem, setProblem] = useState("");

  const start = () => {
    if (phone.replace(/\D/g, "").length < MIN_DIGITS) {
      setProblem(t("whatsapp.fullNumber", "Write the full phone number."));
      return;
    }

    onStart({ name: name.trim(), phone: phone.trim() });
  };

  return el(Modal, { visible: true, transparent: true, animationType: "fade", onRequestClose: onClose, statusBarTranslucent: true, navigationBarTranslucent: true },
    el(KeyboardAvoidingView, { style: s.dim, behavior: "padding" },
      el(View, { style: s.dialog },
        el(View, { style: s.dialogHead },
          el(Label, { style: s.dialogTitle, accessibilityRole: "header" }, t("whatsapp.newChat", "New chat")),
          el(IconButton, { icon: "close", label: t("whatsapp.close", "Close"), onPress: onClose })
        ),
        el(View, { style: s.dialogBody },
          el(Text, { style: s.label }, t("fields.phone", "Phone")),
          el(TextInput, {
            style: [s.input, Boolean(problem) && s.inputBad],
            value: phone,
            autoFocus: true,
            keyboardType: "phone-pad",
            selectionColor: C.red2,
            placeholder: "03 123 456",
            placeholderTextColor: C.mute,
            accessibilityLabel: t("fields.phone", "Phone"),
            onChangeText: (text) => { setPhone(text); setProblem(""); }
          }),
          Boolean(problem) && el(Text, { style: [s.noteText, s.bad, { flex: 0 }], accessibilityLiveRegion: "polite" }, problem),
          el(Text, { style: s.label }, t("whatsapp.nameOptional", "Name (optional)")),
          el(TextInput, {
            style: s.input,
            value: name,
            selectionColor: C.red2,
            accessibilityLabel: t("whatsapp.nameOptional", "Name (optional)"),
            onChangeText: setName,
            onSubmitEditing: start
          }),
          el(ChatButton, { title: t("whatsapp.startChat", "Start chat"), onPress: start, style: { marginTop: 12 } })
        )
      )
    )
  );
}

module.exports = { NewChat };

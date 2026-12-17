const React = require("react");
const { Keyboard, Platform } = require("react-native");

const { useEffect, useState } = React;

// With the keyboard up, the space for the phone's home bar is not needed.
function useKeyboardOpen() {
  const [isOpen, setIsOpen] = useState(false);
  useEffect(() => {
    const isApple = Platform.OS === "ios";
    const shown = Keyboard.addListener(isApple ? "keyboardWillShow" : "keyboardDidShow", () => setIsOpen(true));
    const hidden = Keyboard.addListener(isApple ? "keyboardWillHide" : "keyboardDidHide", () => setIsOpen(false));
    return () => {
      shown.remove();
      hidden.remove();
    };
  }, []);
  return isOpen;
}

module.exports = { useKeyboardOpen };

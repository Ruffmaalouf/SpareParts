import { h, useCallback, useEffect, useMemo, useRef, useState } from "../core/react-runtime.js";
import { facebookAppId, googleClientId } from "../core/config.js";
import { ApiClient } from "../core/api-client.js";
import { LanguagePicker } from "./layout.js";
import { Logo, Slashes } from "./m3/atoms.js";
import { M3Icon } from "./m3/icons.js";

function useLoginApi(apiBaseUrl) {
  return useMemo(() => new ApiClient(apiBaseUrl, ""), [apiBaseUrl]);
}

// Standalone staff sign-in page (M3LOUF). The storefront normally hosts
// LoginPanel in its own sign-in dialog; this page is the full-screen variant.
export function LoginScreen({ initialApiBaseUrl, languageKey, onLanguage, onLogin, t }) {
  return h("main", { className: "m3-login-page" },
    h("section", { className: "m3-pn m3-login-card", "aria-label": t("login.garageAccess", "Garage access") },
      h("header", { className: "m3-login-head" },
        h(Logo, { className: "m3-login-logo", alt: t("login.brand", "M3LOUF German Auto Parts") }),
        h("div", { className: "m3-login-title" },
          h(Slashes, null),
          h("h1", { className: "m3-chrome" }, t("login.garageAccess", "Garage access"))),
        h("p", null, t("login.subtitle", "Parts, sales, inventory, and customers from the heart of the workshop."))
      ),
      h(LoginPanel, { initialApiBaseUrl, onLogin, t }),
      h(LanguagePicker, { value: languageKey, onChange: onLanguage, t })
    )
  );
}

export function LoginPanel({ initialApiBaseUrl, onLogin, t }) {
  const [apiBaseUrl, setApiBaseUrl] = useState(initialApiBaseUrl);
  const [username, setUsername] = useState("");
  const [password, setPassword] = useState("");
  const [status, setStatus] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const api = useLoginApi(apiBaseUrl);

  const submit = useCallback(async (event) => {
    event.preventDefault();
    setIsLoading(true);
    setStatus(t("login.signingIn", "Signing in..."));
    try {
      const response = await api.post("/api/auth/login", { username, password });
      onLogin(apiBaseUrl, response);
    } catch (error) {
      // The API answers 401 here for a wrong username or password, not an expired session.
      setStatus(error.status === 401
        ? t("login.invalidCredentials", "Wrong username or password.")
        : error.message || t("login.failed", "Login failed."));
    } finally {
      setIsLoading(false);
    }
  }, [api, apiBaseUrl, username, password, onLogin, t]);

  const handleExternalLogin = useCallback(async (provider, payload) => {
    setIsLoading(true);
    setStatus(t("login.signingInWith", `Signing in with ${provider}...`, { provider }));
    try {
      const response = await api.post("/api/auth/external-login", {
        provider,
        ...payload
      });
      onLogin(apiBaseUrl, response);
    } catch (error) {
      setStatus(error.message || t("login.providerFailed", `${provider} login failed.`, { provider }));
    } finally {
      setIsLoading(false);
    }
  }, [api, apiBaseUrl, onLogin, t]);

  return h("div", { className: "m3-auth" },
    h("form", { className: "m3-auth-form", onSubmit: submit },
      h("label", { className: "m3-field" },
        h("span", null, t("login.crewId", "Crew ID")),
        h("input", {
          value: username,
          onChange: (event) => setUsername(event.target.value),
          autoComplete: "username",
          autoCapitalize: "none",
          spellCheck: false
        })
      ),
      h("label", { className: "m3-field" },
        h("span", null, t("login.ignitionKey", "Ignition key")),
        h("input", {
          value: password,
          onChange: (event) => setPassword(event.target.value),
          type: "password",
          autoComplete: "current-password"
        })
      ),
      h("label", { className: "m3-field m3-auth-api" },
        h("span", null, h(M3Icon, { name: "link", size: 12 }), t("login.workshopApi", "Workshop API")),
        h("input", {
          value: apiBaseUrl,
          onChange: (event) => setApiBaseUrl(event.target.value),
          spellCheck: false,
          autoCapitalize: "none",
          inputMode: "url"
        })
      ),
      status && h("p", { className: "m3-auth-status", role: "status", "aria-live": "polite" }, status),
      h("button", { className: "m3-btn is-red is-lg is-block", disabled: isLoading },
        isLoading ? t("login.warmingUp", "Warming up") : t("login.startEngine", "Start engine"),
        h(M3Icon, { name: "chevron-right", size: 13 }))
    ),
    h(ExternalLoginButtons, { disabled: isLoading, onExternalLogin: handleExternalLogin, t })
  );
}

export function ExternalLoginButtons({ disabled, onExternalLogin, t }) {
  const googleButtonRef = useRef(null);
  const [facebookReady, setFacebookReady] = useState(Boolean(window.FB));

  useEffect(() => {
    if (!googleClientId || !googleButtonRef.current) return;

    let tries = 0;
    const timer = window.setInterval(() => {
      tries += 1;
      if (!window.google?.accounts?.id) {
        if (tries > 20) window.clearInterval(timer);
        return;
      }

      window.clearInterval(timer);
      window.google.accounts.id.initialize({
        client_id: googleClientId,
        callback: (response) => {
          if (response?.credential) {
            onExternalLogin("google", { idToken: response.credential });
          }
        },
        locale: "en"
      });
      window.google.accounts.id.renderButton(googleButtonRef.current, {
        type: "standard",
        theme: "filled_black",
        size: "large",
        width: 320,
        text: "continue_with",
        locale: "en"
      });
    }, 250);

    return () => window.clearInterval(timer);
  }, [onExternalLogin]);

  useEffect(() => {
    if (!facebookAppId || window.FB) {
      setFacebookReady(Boolean(window.FB));
      return;
    }

    window.fbAsyncInit = function fbAsyncInit() {
      window.FB.init({
        appId: facebookAppId,
        cookie: true,
        xfbml: false,
        version: "v19.0"
      });
      setFacebookReady(true);
    };

    if (!document.getElementById("facebook-jssdk")) {
      const script = document.createElement("script");
      script.id = "facebook-jssdk";
      script.src = "https://connect.facebook.net/en_US/sdk.js";
      script.async = true;
      script.defer = true;
      document.body.appendChild(script);
    }
  }, []);

  const loginWithFacebook = useCallback(() => {
    if (!window.FB) return;
    window.FB.login((response) => {
      const accessToken = response?.authResponse?.accessToken;
      if (accessToken) {
        onExternalLogin("facebook", { accessToken });
      }
    }, { scope: "public_profile,email" });
  }, [onExternalLogin]);

  return h("div", { className: "m3-auth-ext" },
    h("div", { className: "m3-auth-divider" }, h("span", null, t("login.customerLane", "Customer lane"))),
    googleClientId
      ? h("div", { className: "m3-auth-google", ref: googleButtonRef })
      : h("button", { className: "m3-btn is-block", type: "button", disabled: true }, t("login.configureGoogleLogin", "Configure Google login")),
    h("button", {
      className: "m3-btn is-block",
      type: "button",
      disabled: disabled || !facebookAppId || !facebookReady,
      onClick: loginWithFacebook
    }, facebookAppId ? t("login.continueFacebook", "Continue with Facebook") : t("login.configureFacebookLogin", "Configure Facebook login"))
  );
}

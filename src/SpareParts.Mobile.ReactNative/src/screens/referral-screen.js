const React = require("react");
const { Linking, Text, View } = require("react-native");
const { copyText } = require("../core/copy-text");
const { asRows, money, shortDate } = require("../core/formatters");
const { EmptyState, ListRow, Panel, PrimaryButton, ScreenHeader, ScreenScroll, SecondaryButton, StatusText } = require("../components/ui");
const { StatusPill } = require("../components/ui/index");
const { useTheme } = require("../theme/theme-context");

const { useCallback, useEffect, useState } = React;
const el = React.createElement;

// The server still builds links on this placeholder address, which has no sign-up page.
const placeholderSignupUrl = "https://sparepartsapp.com/";

function CopyRow({ label, value }) {
  const { styles, t } = useTheme();
  const [note, setNote] = useState("");

  const copy = async () => {
    setNote("");
    try {
      if (await copyText(value)) setNote(t("referral.copied", "Copied."));
    } catch {
      setNote(t("referral.copyError", "Could not copy. Hold the text to select it."));
    }
  };

  return el(View, { style: { gap: 8 } },
    el(Text, { style: styles.fieldLabel }, label),
    el(Text, { style: styles.listRowTitle, selectable: true }, value),
    el(View, { style: styles.inlineButtons }, el(SecondaryButton, { title: t("referral.copy", "Copy"), onPress: copy })),
    el(StatusText, { value: note })
  );
}

function Stat({ label, value }) {
  const { styles } = useTheme();
  return el(View, { style: styles.compatMetric },
    el(Text, { style: styles.compatMetricLabel }, label),
    el(Text, { style: styles.compatMetricValue }, value)
  );
}

function ReferralCode({ code }) {
  const { t } = useTheme();
  const [problem, setProblem] = useState("");

  const shareOnWhatsApp = async () => {
    setProblem("");
    try {
      await Linking.openURL(`https://wa.me/?text=${encodeURIComponent(`Join SpareParts using my referral link: ${code.referralUrl}`)}`);
    } catch {
      setProblem(t("parts.whatsappError", "Could not open WhatsApp."));
    }
  };

  return el(Panel, { title: t("referral.yourCode", "Your referral code") },
    el(CopyRow, { label: t("referral.code", "Referral code"), value: code.code }),
    el(CopyRow, { label: t("referral.link", "Referral link"), value: code.referralUrl }),
    code.referralUrl.startsWith(placeholderSignupUrl) && el(StatusText, {
      value: t("referral.noSignupPage", "The sign-up page is not online yet, so nobody can join with this link.")
    }),
    el(PrimaryButton, { title: t("referral.whatsapp", "Share via WhatsApp"), onPress: shareOnWhatsApp }),
    el(StatusText, { value: problem })
  );
}

function ReferredUsers({ referrals }) {
  const { styles, t } = useTheme();
  const credits = referrals.reduce((sum, referral) => sum + (referral.creditAmount || 0), 0);
  const currency = (referrals[0] && referrals[0].currency) || "USD";

  return el(React.Fragment, null,
    el(View, { style: styles.compatMetricGrid },
      el(Stat, { label: t("referral.total", "Total referrals"), value: referrals.length.toLocaleString() }),
      el(Stat, { label: t("referral.credits", "Total credits earned"), value: money(credits, currency) })
    ),
    el(Panel, { title: t("referral.users", "Referred users") },
      referrals.map((referral) => el(View, { key: String(referral.id), style: { gap: 4 } },
        el(ListRow, {
          title: referral.referredEmail || "-",
          subtitle: shortDate(referral.createdAt),
          value: money(referral.creditAmount, referral.currency)
        }),
        el(StatusPill, {
          label: referral.creditPaid ? t("referral.paid", "Paid") : t("referral.pending", "Pending"),
          tone: referral.creditPaid ? "good" : "warn",
          style: { alignSelf: "flex-start" }
        })
      )),
      referrals.length === 0 && el(EmptyState, { text: t("referral.noUsers", "Nobody has joined with your code yet.") })
    )
  );
}

function ReferralScreen({ api }) {
  const { styles, t } = useTheme();
  const [code, setCode] = useState(null);
  // Null until the list was read, so a failed read never looks like "nobody joined".
  const [referrals, setReferrals] = useState(null);
  const [status, setStatus] = useState("");
  const [isLoaded, setIsLoaded] = useState(false);
  const [isLoading, setIsLoading] = useState(false);
  const [isGenerating, setIsGenerating] = useState(false);

  const load = useCallback(async () => {
    setIsLoading(true);
    setReferrals(null);
    setStatus(t("referral.loading", "Loading referral info..."));
    try {
      // "Not found" is the server's normal answer for a user without a code.
      const nextCode = await api.get("/api/referral/my-code").catch((error) => {
        if (error.status === 404) return null;
        throw error;
      });
      setCode(nextCode);
      setIsLoaded(true);
      setReferrals(nextCode ? asRows(await api.get("/api/referral/my-referrals")) : []);
      setStatus(t("referral.intro", "Share your referral code and earn credits when friends join SpareParts."));
    } catch (error) {
      setStatus(error.message || t("referral.loadError", "Could not load referral data."));
    } finally {
      setIsLoading(false);
    }
  }, [api, t]);

  useEffect(() => { load(); }, [load]);

  const generate = async () => {
    setIsGenerating(true);
    setStatus(t("referral.generating", "Generating your referral code..."));
    try {
      setCode(await api.post("/api/referral/generate", {}));
      setStatus(t("referral.generated", "Referral code generated."));
    } catch (error) {
      setStatus(error.message || t("referral.generateError", "Could not generate referral code."));
    } finally {
      setIsGenerating(false);
    }
  };

  return el(ScreenScroll, null,
    el(ScreenHeader, {
      title: t("screens.referral", "Referral Program"),
      actionTitle: t("common.refresh", "Refresh"),
      onAction: load,
      loading: isLoading
    }),
    el(StatusText, { value: status }),
    code
      ? el(React.Fragment, null,
        el(ReferralCode, { code }),
        referrals && el(ReferredUsers, { referrals })
      )
      : isLoaded && el(Panel, { title: t("referral.yourCode", "Your referral code") },
        el(Text, { style: styles.listRowSubtitle }, t("referral.none", "You don't have a referral code yet.")),
        el(PrimaryButton, {
          title: isGenerating ? t("referral.generatingShort", "Generating...") : t("referral.generate", "Generate my referral code"),
          onPress: generate,
          disabled: isGenerating
        })
      )
  );
}

module.exports = { ReferralScreen };

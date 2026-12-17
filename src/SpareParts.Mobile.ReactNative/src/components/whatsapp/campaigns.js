const React = require("react");
const { Pressable, RefreshControl, ScrollView, Text, TextInput, View } = require("react-native");
const { useTheme } = require("../../theme/theme-context");
const { EmptyState, Field, PrimaryButton, StatusText } = require("../ui");

const { useCallback, useEffect, useMemo, useState } = React;
const el = React.createElement;

const campaignSegments = [
  { value: "AllCustomers", label: "All" },
  { value: "ActiveCustomers", label: "Active" },
  { value: "UnpaidCustomers", label: "Unpaid" },
  { value: "WaitingForParts", label: "Waiting" },
  { value: "RecentBuyers", label: "Recent" },
  { value: "InactiveCustomers", label: "Inactive" }
];

const campaignLanguages = [
  { value: "ArabicEnglish", label: "AR + EN" },
  { value: "Arabic", label: "Arabic" },
  { value: "English", label: "English" }
];

function assetKey(asset) {
  return `${asset.assetType}:${asset.id}`;
}

function money(value, currency = "USD") {
  if (value === null || value === undefined) return "";
  return `${currency || "USD"} ${Number(value || 0).toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;
}

function Campaigns({ api }) {
  const { styles, palette, t } = useTheme();
  const [status, setStatus] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [campaignAssets, setCampaignAssets] = useState([]);
  const [selectedAssetKeys, setSelectedAssetKeys] = useState([]);
  const [recentCampaigns, setRecentCampaigns] = useState([]);
  const [campaignSegment, setCampaignSegment] = useState("AllCustomers");
  const [campaignLanguage, setCampaignLanguage] = useState("ArabicEnglish");
  const [campaignIncludeImages, setCampaignIncludeImages] = useState(true);
  const [campaignName, setCampaignName] = useState("");
  const [campaignNote, setCampaignNote] = useState("");
  const [campaignMessage, setCampaignMessage] = useState("");
  const [campaignPreview, setCampaignPreview] = useState({ recipientCount: 0, attachmentCount: 0, recipients: [] });

  const selectedAssets = useMemo(
    () => campaignAssets.filter((asset) => selectedAssetKeys.includes(assetKey(asset))),
    [campaignAssets, selectedAssetKeys]
  );

  const loadCampaignBuilder = useCallback(async () => {
    setIsLoading(true);
    setStatus(t("whatsapp.campaignLoading", "Loading campaign builder..."));
    try {
      const [assets, campaigns] = await Promise.all([
        api.get("/api/communications/campaign-assets"),
        api.get("/api/communications/campaigns/recent?take=30")
      ]);
      setCampaignAssets(assets);
      setSelectedAssetKeys((current) => current.filter((key) => assets.some((asset) => assetKey(asset) === key)));
      setRecentCampaigns(campaigns);
      setStatus(t("whatsapp.campaignLoaded", "Campaign builder loaded."));
    } catch (error) {
      setStatus(error.message || t("whatsapp.campaignLoadError", "Could not load campaigns."));
    } finally {
      setIsLoading(false);
    }
  }, [api, t]);

  const buildCampaignRequest = useCallback(() => {
    const selected = campaignAssets.filter((asset) => selectedAssetKeys.includes(assetKey(asset)));
    return {
      segment: campaignSegment,
      language: campaignLanguage,
      includeImages: campaignIncludeImages,
      note: campaignNote,
      maxRecipients: 100,
      partIds: selected.filter((asset) => asset.assetType === "Part").map((asset) => asset.id),
      usedCarIds: selected.filter((asset) => asset.assetType === "Car").map((asset) => asset.id)
    };
  }, [campaignAssets, campaignIncludeImages, campaignLanguage, campaignNote, campaignSegment, selectedAssetKeys]);

  const previewCampaign = useCallback(async () => {
    setIsLoading(true);
    setStatus(t("whatsapp.campaignPreviewing", "Generating campaign message..."));
    try {
      const response = await api.post("/api/communications/campaign-preview", buildCampaignRequest());
      setCampaignMessage(response.messageBody || "");
      setCampaignPreview(response);
      setStatus(t("whatsapp.campaignPreviewReady", "Preview ready for {count} customer(s).", { count: response.recipientCount || 0 }));
    } catch (error) {
      setStatus(error.message || t("whatsapp.campaignPreviewError", "Could not preview campaign."));
    } finally {
      setIsLoading(false);
    }
  }, [api, buildCampaignRequest, t]);

  const sendCampaign = useCallback(async () => {
    setIsLoading(true);
    setStatus(t("whatsapp.campaignSending", "Sending campaign..."));
    try {
      const response = await api.post("/api/communications/campaigns/send", {
        ...buildCampaignRequest(),
        name: campaignName,
        messageBodyOverride: campaignMessage
      });
      setCampaignPreview({
        recipientCount: response.recipientCount || 0,
        attachmentCount: response.attachmentCount || 0,
        recipients: []
      });
      setCampaignMessage(response.messageBody || campaignMessage);
      await loadCampaignBuilder();
      setStatus(t("whatsapp.campaignSent", "Campaign {status}: {sent} prepared/sent, {failed} failed.", {
        status: String(response.status || "sent").toLowerCase(),
        sent: (response.sentCount || 0) + (response.preparedCount || 0),
        failed: response.failedCount || 0
      }));
    } catch (error) {
      setStatus(error.message || t("whatsapp.campaignSendError", "Could not send campaign."));
    } finally {
      setIsLoading(false);
    }
  }, [api, buildCampaignRequest, campaignMessage, campaignName, loadCampaignBuilder, t]);

  const toggleAsset = useCallback((asset) => {
    const key = assetKey(asset);
    setSelectedAssetKeys((current) =>
      current.includes(key)
        ? current.filter((item) => item !== key)
        : [...current, key]
    );
  }, []);

  useEffect(() => {
    loadCampaignBuilder();
  }, [loadCampaignBuilder]);

  const segmentButton = (value, label, selectedValue, onPress) => el(Pressable, {
    key: value,
    style: [styles.segmentButton, selectedValue === value && styles.segmentButtonActive],
    onPress: () => onPress(value)
  }, el(Text, { style: [styles.segmentText, selectedValue === value && styles.segmentTextActive] }, label));

  return el(ScrollView, {
    style: styles.threadList,
    contentContainerStyle: styles.whatsAppCampaignContent,
    refreshControl: el(RefreshControl, { refreshing: false, onRefresh: loadCampaignBuilder }),
    keyboardShouldPersistTaps: "handled"
  },
    el(StatusText, { value: status }),
    el(View, { style: styles.newChatPanel },
      el(Text, { style: styles.panelTitle }, t("whatsapp.campaignSetup", "Campaign setup")),
      el(Text, { style: styles.fieldLabel }, t("whatsapp.segment", "Segment")),
      el(ScrollView, { horizontal: true, showsHorizontalScrollIndicator: false, contentContainerStyle: styles.segmentRail },
        campaignSegments.map((segment) => segmentButton(segment.value, segment.label, campaignSegment, setCampaignSegment))
      ),
      el(Text, { style: styles.fieldLabel }, t("whatsapp.language", "Language")),
      el(ScrollView, { horizontal: true, showsHorizontalScrollIndicator: false, contentContainerStyle: styles.segmentRail },
        campaignLanguages.map((language) => segmentButton(language.value, language.label, campaignLanguage, setCampaignLanguage))
      ),
      el(Field, { label: t("whatsapp.campaignName", "Campaign name"), value: campaignName, onChangeText: setCampaignName, placeholder: t("common.optional", "Optional") }),
      el(Field, { label: t("whatsapp.note", "Extra note"), value: campaignNote, onChangeText: setCampaignNote, multiline: true, numberOfLines: 3 }),
      el(Pressable, {
        style: [styles.whatsAppToggle, campaignIncludeImages && styles.whatsAppToggleActive],
        onPress: () => setCampaignIncludeImages((value) => !value)
      },
        el(Text, { style: styles.whatsAppToggleText }, t("whatsapp.attachImages", "Attach used-car images")),
        el(Text, { style: styles.whatsAppToggleValue }, campaignIncludeImages ? t("common.yes", "Yes") : t("common.no", "No"))
      ),
      el(View, { style: styles.inlineButtons },
        el(PrimaryButton, { title: t("whatsapp.preview", "Preview"), onPress: previewCampaign, disabled: isLoading, compact: true }),
        el(PrimaryButton, { title: t("whatsapp.sendCampaign", "Send campaign"), onPress: sendCampaign, disabled: isLoading, compact: true })
      )
    ),
    el(View, { style: styles.whatsAppCampaignStats },
      el(View, { style: styles.whatsAppCampaignStat }, el(Text, { style: styles.usedCarDetailValue }, String(campaignPreview.recipientCount || 0)), el(Text, { style: styles.usedCarDetailLabel }, t("whatsapp.recipients", "Recipients"))),
      el(View, { style: styles.whatsAppCampaignStat }, el(Text, { style: styles.usedCarDetailValue }, String(campaignPreview.attachmentCount || 0)), el(Text, { style: styles.usedCarDetailLabel }, t("whatsapp.images", "Images"))),
      el(View, { style: styles.whatsAppCampaignStat }, el(Text, { style: styles.usedCarDetailValue }, String(selectedAssets.length)), el(Text, { style: styles.usedCarDetailLabel }, t("whatsapp.assets", "Assets")))
    ),
    el(View, { style: styles.newChatPanel },
      el(Text, { style: styles.panelTitle }, t("whatsapp.partsCars", "Parts and cars")),
      campaignAssets.map((asset) => {
        const selected = selectedAssetKeys.includes(assetKey(asset));
        return el(Pressable, {
          key: assetKey(asset),
          style: [styles.whatsAppCampaignAsset, selected && styles.whatsAppCampaignAssetActive],
          onPress: () => toggleAsset(asset)
        },
          el(View, { style: styles.usedCarInventoryMark }, el(Text, { style: styles.usedCarInventoryMarkText }, asset.assetType === "Car" ? "CAR" : "PART")),
          el(View, { style: styles.usedCarInventoryCopy },
            el(Text, { style: styles.usedCarCardTitle, numberOfLines: 1 }, asset.title),
            el(Text, { style: styles.usedCarCardMeta, numberOfLines: 2 }, asset.subtitle)
          ),
          el(Text, { style: styles.usedCarInventoryValue }, money(asset.price, asset.currency))
        );
      })
    ),
    el(View, { style: styles.newChatPanel },
      el(Text, { style: styles.panelTitle }, t("whatsapp.generatedMessage", "Generated message")),
      el(TextInput, {
        style: styles.whatsAppCampaignMessage,
        value: campaignMessage,
        onChangeText: setCampaignMessage,
        placeholder: t("whatsapp.previewPlaceholder", "Preview generates the Arabic/English message here."),
        placeholderTextColor: palette.soft,
        multiline: true
      })
    ),
    el(View, { style: styles.newChatPanel },
      el(Text, { style: styles.panelTitle }, t("whatsapp.previewRecipients", "Preview recipients")),
      (campaignPreview.recipients || []).slice(0, 10).map((recipient) =>
        el(View, { key: recipient.phone, style: styles.listRow },
          el(View, { style: styles.listRowCopy },
            el(Text, { style: styles.listRowTitle }, recipient.name),
            el(Text, { style: styles.listRowSubtitle }, recipient.phone)
          )
        )
      ),
      (!campaignPreview.recipients || campaignPreview.recipients.length === 0) && el(EmptyState, { text: t("whatsapp.noPreviewRecipients", "Preview a campaign to see recipients.") })
    ),
    el(View, { style: styles.newChatPanel },
      el(Text, { style: styles.panelTitle }, t("whatsapp.recentCampaigns", "Recent campaigns")),
      recentCampaigns.slice(0, 8).map((campaign) =>
        el(View, { key: String(campaign.id), style: styles.listRow },
          el(View, { style: styles.listRowCopy },
            el(Text, { style: styles.listRowTitle }, campaign.name),
            el(Text, { style: styles.listRowSubtitle }, `${campaign.recipientCount || 0} sent · ${campaign.replyCount || 0} replies · ${campaign.salesCount || 0} sales`)
          ),
          el(Text, { style: styles.listRowValue }, campaign.status)
        )
      )
    )
  );
}

module.exports = { Campaigns };

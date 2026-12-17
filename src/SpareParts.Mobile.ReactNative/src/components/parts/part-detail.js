const React = require("react");
const { KeyboardAvoidingView, Linking, Platform, Pressable, ScrollView, Share, Text, TextInput, View } = require("react-native");
const { CommunicationPayloadFactory } = require("../../core/communication-payload-factory");
const { amount, buildPartMessage, conditionLabel, count, currencyMark, priceText, stockStatus } = require("../../core/part-search-text");
const { useTheme } = require("../../theme/theme-context");
const { CarbonBackground } = require("./carbon-background");
const { PartIcon } = require("./part-icon");
const { PartPriceEditor } = require("./part-price-editor");
const { SlantButton } = require("./slant-button");
const { C, s } = require("./parts-style");

const { useCallback, useState } = React;
const el = React.createElement;

function Fact({ label, value }) {
  if (!value) return null;
  return el(View, { style: s.fact },
    el(Text, { style: s.caption }, label),
    el(Text, { style: s.factText, selectable: true }, value)
  );
}

function LabeledInput({ label, ...input }) {
  return el(View, { style: s.grow },
    el(Text, { style: s.label }, label),
    el(TextInput, { ...input, style: s.input, accessibilityLabel: label })
  );
}

// One part: its exact number, price, stock, and what can be done with it.
// `recipient` lives on the screen so the customer's name and phone stay while moving between parts.
function PartDetail({ api, part, recipient, onRecipient, onBack, onPriceSaved, onMechanic }) {
  const { t } = useTheme();
  const hasPrice = Number(part.salePrice || 0) > 0;
  const [isPricing, setIsPricing] = useState(!hasPrice);
  const [busy, setBusy] = useState("");
  const [message, setMessage] = useState("");
  const [listing, setListing] = useState(null);
  const isSold = stockStatus(part) === "Sold";

  const savePrice = useCallback(async (salePrice) => {
    setBusy("price");
    try {
      await api.put(`/api/parts/${part.id}/price`, { salePrice });
      onPriceSaved(part.id, salePrice);
      setIsPricing(false);
      setListing(null);
      setMessage(t("parts.priceSaved", "Price saved."));
    } catch (error) {
      setMessage(error.message || t("parts.priceError", "Could not save the price."));
    } finally {
      setBusy("");
    }
  }, [api, onPriceSaved, part.id, t]);

  const sendAvailability = useCallback(async () => {
    if (!recipient.phone.trim()) {
      setMessage(t("parts.enterPhone", "Enter a WhatsApp phone number first."));
      return;
    }
    setBusy("send");
    setMessage(t("parts.sending", "Sending availability..."));
    try {
      await api.post("/api/communications/send", CommunicationPayloadFactory.partAvailability({
        recipientName: recipient.name || t("contacts.customers", "Customer"),
        recipientPhone: recipient.phone,
        part
      }));
      setMessage(t("parts.sent", "Availability sent."));
    } catch (error) {
      setMessage(error.message || t("parts.sendError", "Could not send availability."));
    } finally {
      setBusy("");
    }
  }, [api, part, recipient, t]);

  const openWhatsApp = useCallback(async () => {
    const phone = recipient.phone.replace(/[^\d]/g, "");
    try {
      await Linking.openURL(`https://wa.me/${phone}?text=${encodeURIComponent(buildPartMessage(part))}`);
      setMessage(phone
        ? t("parts.whatsappOpened", "WhatsApp share opened.")
        : t("parts.whatsappNoPhone", "WhatsApp share opened without a recipient number."));
    } catch {
      setMessage(t("parts.whatsappError", "Could not open WhatsApp."));
    }
  }, [part, recipient.phone, t]);

  const makeListing = useCallback(async () => {
    setBusy("listing");
    setMessage("");
    try {
      setListing(await api.get(`/api/parts/${part.id}/listing-package`));
    } catch (error) {
      setMessage(error.message || t("parts.listingError", "Could not generate the listing package."));
    } finally {
      setBusy("");
    }
  }, [api, part.id, t]);

  const shareListing = useCallback(async () => {
    try {
      await Share.share({ message: `${listing.title}\n\n${listing.description}` });
    } catch {
      setMessage(t("parts.listingShareError", "Could not open the share sheet."));
    }
  }, [listing, t]);

  const openMarketplace = useCallback((url) => {
    Linking.openURL(url).catch(() => setMessage(t("parts.listingLinkError", "Could not open that marketplace.")));
  }, [t]);

  const stockNotes = [
    t("parts.inStock", "in stock"),
    part.reservedQuantity > 0 ? t("parts.reservedCount", "{count} reserved", { count: part.reservedQuantity }) : ""
  ].filter(Boolean).join(" · ");
  const soldNotes = [
    t("parts.soldOn", "Sold on {invoice}", { invoice: part.soldInvoiceNumber }),
    part.soldPrice > 0 ? priceText(part.soldPrice, part.soldCurrency || part.currency) : ""
  ].filter(Boolean).join(" · ");

  return el(View, { style: s.layer },
    el(CarbonBackground),
    el(View, { style: s.backRow },
      el(Pressable, { accessibilityRole: "button", accessibilityLabel: t("parts.backToParts", "Back to parts"), style: ({ pressed }) => [s.back, pressed && s.pressed], onPress: onBack },
        el(PartIcon, { name: "left", size: 24 }),
        el(Text, { style: s.backText }, t("parts.title", "Parts"))
      )
    ),
    el(KeyboardAvoidingView, { style: s.grow, behavior: Platform.OS === "ios" ? "padding" : undefined },
      el(ScrollView, { contentContainerStyle: s.body, keyboardShouldPersistTaps: "handled" },
        el(View, { style: s.panel },
          el(View, { style: s.pad },
            el(Text, { style: s.bigName }, part.shortName || part.name),
            Boolean(part.carName) && el(View, { style: [s.car, s.bigCar] },
              el(PartIcon, { name: "car", size: 19, color: C.mute }),
              el(Text, { style: [s.carText, s.bigCarText] }, part.carName)
            ),
            el(Text, { style: s.bigNumber, selectable: true }, part.oemNumber || part.internalCode),
            Boolean(part.detail) && el(Text, { style: s.caption }, part.detail)
          ),
          isPricing && el(View, { style: [s.pad, s.topLine] },
            el(Text, { style: s.heading }, hasPrice ? t("parts.changePrice", "Change price") : t("parts.setPrice", "Set the price")),
            el(PartPriceEditor, { part, isSaving: busy === "price", onSave: savePrice, autoFocus: hasPrice }),
            hasPrice && el(Pressable, { accessibilityRole: "button", style: s.linkTap, onPress: () => setIsPricing(false) },
              el(Text, { style: s.link }, t("common.cancel", "Cancel"))
            )
          ),
          el(View, { style: s.split },
            !isPricing && el(View, { style: s.cell },
              el(Text, { style: s.bigPrice, numberOfLines: 1, adjustsFontSizeToFit: true },
                el(Text, { style: s.bigPriceMark }, currencyMark(part.currency)), amount(part.salePrice)
              ),
              el(Pressable, { accessibilityRole: "button", style: s.linkTap, onPress: () => setIsPricing(true) },
                el(Text, { style: s.link }, t("parts.changePrice", "Change price"))
              )
            ),
            el(View, { style: [s.cell, !isPricing && s.cellLine] },
              el(Text, { style: s.bigPrice }, count(Math.max(0, part.availableQuantity || 0))),
              el(Text, { style: s.caption }, stockNotes),
              isSold && el(Text, { style: s.caption }, soldNotes),
              part.demandCount > 0 && el(Text, { style: s.link }, t("parts.wanted", "Wanted by {count} open request(s)", { count: part.demandCount }))
            )
          ),
          el(Fact, { label: t("parts.place", "Place on the car"), value: part.place || part.categoryName }),
          el(Fact, { label: t("parts.condition", "Condition"), value: conditionLabel(part) }),
          el(Fact, { label: t("parts.code", "Our code"), value: part.internalCode }),
          el(Fact, { label: t("parts.barcode", "Barcode"), value: part.barcode })
        ),

        Boolean(message) && el(Text, { style: s.factText, accessibilityLiveRegion: "polite" }, message),

        el(View, { style: [s.panel, s.pad] },
          el(Text, { style: s.heading }, t("parts.tellCustomer", "Tell a customer")),
          el(View, { style: s.columns },
            el(LabeledInput, { label: t("parts.recipientName", "Recipient name"), value: recipient.name, onChangeText: (name) => onRecipient({ ...recipient, name }) }),
            el(LabeledInput, { label: t("parts.whatsappPhone", "WhatsApp phone"), value: recipient.phone, keyboardType: "phone-pad", onChangeText: (phone) => onRecipient({ ...recipient, phone }) })
          ),
          el(View, { style: s.columns },
            el(SlantButton, { grow: true, title: t("parts.send", "Send"), disabled: Boolean(busy), onPress: sendAvailability }),
            el(SlantButton, { grow: true, title: "WhatsApp", onPress: openWhatsApp })
          )
        ),

        el(SlantButton, { tone: "red", title: t("parts.openMechanic", "Reserve, photo or request"), onPress: () => onMechanic(part) }),
        el(SlantButton, {
          title: busy === "listing" ? t("parts.makingListing", "Making the listing…") : t("parts.makeListing", "Make a listing"),
          disabled: Boolean(busy),
          onPress: makeListing
        }),

        listing && el(View, { style: [s.panel, s.pad] },
          el(Text, { style: s.heading }, t("parts.listingPackage", "Listing Package")),
          el(Text, { style: s.rowName, selectable: true }, listing.title),
          el(Text, { style: s.caption, selectable: true }, listing.description),
          el(Text, { style: s.caption }, t("parts.listingPhotoCount", "{count} photo(s) ready in the donor car's gallery to attach to the listing.", { count: listing.photoCount })),
          el(View, { style: s.wrap },
            el(SlantButton, { small: true, title: t("parts.shareListing", "Share"), onPress: shareListing }),
            (listing.marketplaceLinks || []).map((link) => el(SlantButton, { key: link.name, small: true, title: link.name, onPress: () => openMarketplace(link.url) }))
          )
        )
      )
    )
  );
}

module.exports = { PartDetail };

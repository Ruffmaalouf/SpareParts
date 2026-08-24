# Campaign — 10% Off Any Website Order (Code: WEB10)

**Status: DRAFT for Ralph's review only. Nothing in this file has been posted, scheduled, or configured anywhere. No discount code has been created in any system.**

**Goal:** drive traffic from TikTok + Instagram to the Maalouf Auto Parts website ({{WEBSITE_URL}}) using a 10% off code on any order placed there.

**Sources read before drafting this:**
- `marketing/README.md` — shop marketing workflow and voice
- `marketing/strategy/weekly-calendar-2026-08-17.md` — current weekly calendar format/voice (this campaign layers on top of, not replaces, the normal weekly calendar)
- `marketing/content-queue.csv` — 46 rows; **all rows are currently `Posted`, none `Pending`**, as of today (2026-08-21). This campaign re-features real, already-catalogued parts with a new angle (the discount + website CTA), not new/invented inventory.
- `marketing/reports/profit-feedback-2026-08-17.md` — most recent profit feedback, itself built from `parts-profit-export.csv` (6,494 rows, but filesystem-dated 2026-07-01 — **47 days stale**, flagged by every report since). Used below for real margin figures.

---

## 1. Offer mechanics

### Code vs. automatic
**Use a code (`WEB10`), not an automatic discount.** Reasons specific to this shop:
- The shop appears to have one product database serving both in-store/POS and the website (`SpareParts.Web.React`). An automatic site-wide discount risks bleeding into other flows if the storefront and POS ever share pricing logic. A code is scoped to checkout and easy to reason about.
- A code gives a hard measurement signal (redemption count) that an automatic discount doesn't — see Section 5.
- A code is trivial to disable at the end date without touching pricing elsewhere.
- Ralph asked for a code-shaped offer ("10% off any order placed on the website") — a discrete code matches that literally. He can rename or change it later; `WEB10` is the placeholder proposed here.

**Dependency to flag, not fix here:** this plan assumes the website checkout has (or will have) a working promo-code field that applies a 10% discount and is restricted to online orders. If that doesn't exist yet in `SpareParts.Web.React` / the API, that's an engineering task for Ralph's dev team, not something this marketing plan can build — flag it to him directly, don't assume it's live.

### Minimum order
No minimum order is needed to protect margin — see below, the margin cushion is large across the board. A small optional minimum (e.g. **$30**) is worth considering only if the shop pays for shipping/packaging on small orders (a $20 filter minus 10% minus a shipping cost could be a net loss on fulfillment even though the product margin is fine) — that's a fulfillment-cost question outside this file's data, worth a one-line check with whoever handles shipping before launch. If there's no meaningful per-order fulfillment cost, skip the minimum entirely — simpler is better for conversion.

### Which categories can safely carry 10% off
Using real numbers from `profit-feedback-2026-08-17.md` (itself pulling `parts-profit-export.csv`):

| Category | Margin range in the data | Can it absorb 10% off? |
|---|---|---|
| Salvage parts (alternators, engine assemblies, transmissions, long blocks, etc. — the bulk of `content-queue.csv`) | 485% – 3,701% | Yes, with enormous room to spare. Cost is an allocated slice of the donor vehicle, so even after 10% off, dollar margin barely moves. |
| Generic reorderable catalog SKUs (P-001–P-008: filters, plugs, pads, belts) | 87% – 260% | Yes. Even the thinnest item in the whole 6,494-row export (Oil Filter, P-001, 87.5% margin) still nets roughly 68% margin after a 10% price cut — comfortably healthy. |

**Bottom line: the real data shows no category that needs to be excluded from the 10% on margin grounds** — the report explicitly notes "Flops / dead stock: None," and the lowest-margin item in the entire export still clears well above break-even after a 10% discount. Apply `WEB10` store-wide.

**The real exclusion is availability, not margin** — don't let the code apply to (or don't market) items already confirmed sold/out of stock per the same report: the three flagged catalytic converters (BMW 650I, BMW X5 4.8, Mercedes C230), the 2004 Honda Civic DX's six sold-out parts (Alternator, Air Cleaner Box, Rear-Left Door Trim, Engine ECM, O2 Sensor, plus its taillights), and the BMW 335I "Secondary Cats." A discount on an item that isn't actually purchasable just generates frustrated customers, independent of the margin question.

**Caveat on the data itself:** the underlying export is 47 days stale (last refreshed 2026-07-01). The report also flags that realized sale prices on some SKUs (catalytic converters especially) have historically landed well below list price — that's an existing pricing pattern in the shop's own sales history, not something invented for this campaign, and it's a separate issue from the 10% code. Worth asking whoever runs the export to refresh it before or during this campaign so featured items reflect current stock.

---

## 2. Duration

**Start: Monday, August 24, 2026. End: Sunday, September 6, 2026 (14 days / 2 weeks).**

Why a deadline matters here (general marketing rule of thumb, not a claim about this shop's past results): an open-ended discount gives people no reason to act *now* — a visible end date is what converts "I'll check that out sometime" into a purchase this week. Two weeks is long enough to run a real content cadence across both platforms without the offer going stale, and short enough that "ends September 6" reads as a real deadline rather than a permanent price cut.

Practical notes:
- Starting Monday 8/24 gives Ralph the current week (through 8/23) to get the code built and tested in checkout before anything goes live — don't launch content before the code actually works on the site.
- Early September also lines up naturally with the back-to-school/fall-driving-prep period this shop's regular weekly calendars have already been leaning into (see 8/17 calendar) — the campaign doesn't need to invent a new seasonal hook, it can ride the one already in motion.

---

## 3. Content plan — TikTok + Instagram, Aug 24 – Sep 6

All featured parts below are real rows from `content-queue.csv` with their actual price/margin as logged. Note: every row is already marked `Posted`, meaning these parts have been featured once before under the normal weekly calendar — this campaign re-features a select few of the highest-margin, most visually distinct ones under the discount angle, which is a legitimately different post (different hook, different CTA, drives to website+code) rather than a duplicate. Ralph should confirm each is still physically in stock before the day it's scheduled, since these are one-off salvage units.

| Day | Platform | Format | Content |
|---|---|---|---|
| Mon 8/24 | TikTok + Instagram | Reel / TikTok video | **Campaign launch.** "Our website now ships with 10% off any order — code WEB10." Quick hook, show the website on screen, show code being typed at checkout. No specific part; this is the offer announcement. |
| Tue 8/25 | Instagram | Carousel (photo) | Featured part: **Alternator — 2008 BMW 328I, $205, 852% margin, 1 in stock.** Carousel: bench shot, part tag/tested sticker, price with 10% off math shown, "order on the website, code WEB10 at checkout." |
| Wed 8/26 | TikTok | Video | Evergreen/trust-building: "why order used parts online instead of just walking in" — salvage parts are tested/tagged, fitment-checked, and now 10% cheaper through the site. Soft code reminder at the end, no hard product push. |
| Thu 8/27 | Instagram | Story series | 3-4 story frames: code reminder graphic, a screen-recording style walkthrough of applying WEB10 at checkout, countdown sticker ("10 days left"). |
| Fri 8/28 | TikTok + Instagram | Reel / TikTok video | Featured part: **Engine Assembly — 2004 Honda Civic DX, $940, 486% margin, 1 in stock.** Walkaround/reveal video, price with discount shown on screen, CTA to site. |
| Sat 8/29 | TikTok | Video | Community/behind-the-scenes: salvage yard walkthrough or "guess the part," light-touch, code mentioned only in the caption, not the main content — keeps the week from feeling like a wall of ads. |
| Sun 8/30 | Instagram | Photo/carousel | Evergreen "how it works" graphic: 3 steps — browse {{WEBSITE_URL}}, enter WEB10 at checkout, get 10% off. No specific part. Caption notes campaign is at the halfway point (7 days left). |
| Mon 8/31 | TikTok + Instagram | Reel / TikTok video | Featured part: **Transmission Assembly — 2010 BMW X3 3.0, $1,590, 1,640% margin, 1 in stock.** Demo/reveal video, discount math on screen. |
| Tue 9/1 | TikTok | Video | Evergreen educational: OEM vs. used/salvage cost comparison, positions the shop's normal pricing as already a deal, then layers "and it's 10% off site-wide right now." |
| Wed 9/2 | Instagram | Carousel (photo) | Featured part: **Alternator — 2012 Audi A4 2.0T, 2nd unit (SKU UC0024), $205, 807% margin, 1 in stock.** Call out in copy that this is a distinct donor car from the earlier-posted A4 2.0T unit, same as the 8/19 daily post did. |
| Thu 9/3 | Instagram | Story series | FAQ-style stickers: "Does the code work in-store?" (no, website only), "How long is it valid?" (through 9/6), poll sticker for engagement. Countdown: "3 days left." |
| Fri 9/4 | TikTok + Instagram | Reel / TikTok video | Featured part: **Long Block Assembly — 2013 BMW X6 35, $2,015, 1,179% margin, 1 in stock.** Urgency framing in the hook: "2 days left on 10% off." |
| Sat 9/5 | TikTok | Video | Urgency montage: quick cuts of the week's featured parts with prices, on-screen "ends tomorrow night," code overlay throughout. |
| Sun 9/6 | TikTok + Instagram | Reel/TikTok video + Story | **Campaign close.** "Last call — WEB10 expires tonight." Feed post + story push, no new part, pure urgency/CTA. |

Note on captions/scripts: this file plans *what* runs *when* — actual captions go to shop-marketing (static/photo days) and shootable scripts to shop-video-scriptwriter (video days), same handoff as the normal weekly calendar.

---

## 4. Organic vs. paid

**Organic (default — no cost, no account setup needed):** every post in the Section 3 table runs organically regardless of whether Ralph decides to spend on ads. This is the core of the campaign and works on its own.

**Paid — only if Ralph wants to put money behind it, and only with two things confirmed first:**
1. A **Meta Business Suite / Ads Manager account** (with a linked payment method) to boost the Instagram posts — I have not verified whether this exists for the shop's account; do not assume it's set up.
2. A **TikTok Ads Manager business account** (separately, with its own payment method) to boost TikTok posts — same caveat, not verified.

If both exist (or Ralph sets them up), a sensible small test budget for a Lebanon-market small shop, as a general small-business starting-budget rule of thumb (not a claim about what this shop has spent or earned before):
- **$5–10/day, run for 5–7 days, on 1–2 posts only** → roughly **$35–70 total** for the campaign. Small enough to be low-risk, enough to see whether boosting moves the needle before committing more.

**Which posts to boost:** the **Mon 8/24 launch post** and the **Sun 8/30 "how it works" post** — these two are the only ones that pitch the offer itself rather than a single one-off part, so they have the widest appeal (a single-fitment alternator post only reaches people who own that exact car; the offer/how-it-works posts reach anyone who might buy anything).

**Targeting (general, to fill in with Ralph's actuals):**
- Location: radius around {{SHOP_LOCATION}} (fill in city/area) — Lebanon-based audience, since fulfillment is presumably local/regional.
- Age: roughly 22–55, skewed toward car owners rather than a broad general audience.
- Interests: auto repair, car maintenance, and — since the real in-stock donor vehicles skew German/Japanese (BMW, Audi, Mercedes, Honda, Nissan, GMC per the content queue) — interest targeting on those specific makes if the ad platform allows it, rather than generic "cars" interest.

---

## 5. How to measure whether it worked

Realistic checks for a small shop with no analytics team — nothing here assumes tooling that doesn't already exist:

1. **WEB10 redemption count.** The single clearest signal — how many checkouts actually used the code during 8/24–9/6. This requires the code to be trackable in whatever system processes website orders; confirm with the dev side that redemptions are logged before launch, otherwise this number won't exist to check.
2. **Website order count during the campaign vs. the two weeks before it.** A plain before/after comparison Ralph can read off the order list/admin panel himself — no dashboard needed, just a manual count.
3. **Which featured parts actually sold via the code**, cross-checked against the Section 3 schedule — tells Ralph which specific posts converted, not just which got views.
4. **Free native platform metrics** (no ad spend required): Instagram Insights (views, likes, comments, saves, profile visits, and link-in-bio clicks if a link tool is used) and TikTok's built-in analytics (views, likes, shares, profile visits). Check these per-post, especially on the two boosted posts if paid is running.
5. **DMs/comments asking about the code or the website** — a rough, informal but real signal of interest even before/without a purchase.
6. **If paid ran:** the ad platform's own reported reach, clicks, and spend — this comes free with running the ad, no extra setup.

Keep it to a simple before/during comparison log (a few numbers Ralph jots down), not a dashboard — that matches the scale of the shop.

---

## 6. Risks

1. **In-store customers wanting the discount too.** The code is website-only by design. Decide the policy now, before it comes up at the counter: recommend **not honoring it in-store** (keeps the two channels distinct and protects the reason for driving traffic online), but brief whoever's working the counter with one consistent, polite line so it doesn't feel arbitrary in the moment.
2. **Code sharing/leakage.** A single flat code (`WEB10`) posted publicly on TikTok/Instagram can spread beyond the intended audience (coupon-aggregator sites, resharing) — there's no way to fully prevent this with one shared code. Mitigate with the hard end date (Section 2) and plan to disable the code in checkout the moment the campaign ends on 9/6, not just stop posting about it.
3. **Featured items are one-off salvage units (1 in stock each).** Every part named in Section 3 can sell out mid-campaign, in-store or online, independent of this campaign. Whoever owns `content-queue.csv` should flip a part's status the same day it sells so a scheduled post doesn't advertise something no longer available — same discipline the shop already uses week to week.
4. **Fulfillment capacity.** Driving website traffic only helps if website orders get packed/shipped promptly, especially for physical salvage parts (engines, transmissions) that aren't small-parcel items. Confirm someone owns website order fulfillment before this campaign is expected to move volume.
5. **Stale/low-stock generic SKUs.** Per the 8/17 profit report, three generic catalog items (Timing Belt Kit P-006, Brake Pads Front P-003, Bosch Alternator P-007) are already sitting at their minimum stock line. A 10% push that drives above-normal volume could pull these below minimum mid-campaign — worth a stock check partway through, not just at the start.
6. **Paid setup isn't instant.** If Ralph wants to boost and doesn't already have Meta Business Suite / TikTok Ads Manager set up with a payment method, that setup has its own lead time and shouldn't be assumed to be ready by 8/24 — organic can (and should) launch on schedule regardless.
7. **Checkout dependency.** This entire campaign assumes the website checkout can accept and apply a promo code correctly, restricted to online orders. If that isn't built/tested yet, that's a prerequisite engineering task, not a marketing one — confirm it works (test-order it yourself) before Monday's launch post goes out.

---

## Assumptions made (flag for Ralph to correct)
- Campaign window: Mon 8/24 – Sun 9/6 (14 days), chosen for lead time + a real deadline; easy to shift if Ralph wants it shorter/longer or tied to a specific date he has in mind.
- Discount code left as `WEB10` per the brief; easy to rename before anything goes live.
- No minimum order enforced by default — flagged as a fulfillment-cost question, not a margin one, since the margin data supports 10% off with no minimum.
- `{{WEBSITE_URL}}` and `{{SHOP_LOCATION}}` are literal placeholders — fill in before any post or ad goes live.

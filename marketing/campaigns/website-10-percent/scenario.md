# "ONE SEARCH" — advert scenario

24 seconds · 1080×1920 · TikTok, Instagram Reels, Facebook Reels
Maalouf Auto Parts — website launch, 10% off with code **WEB10**

---

## The idea in one line

**Three shops and two weeks — or one search.**

The current advert opens by showing the website. That is a brochure, not an
advert. Nobody stops scrolling for a website. They stop for a problem they
recognise, and in Lebanon every car owner recognises this one: the part exists
somewhere, but finding it costs you a fortnight and three trips to Bourj Hammoud.

So the advert spends its first seven seconds on the pain, not the product. The
website arrives as the *relief*, which is the only way a viewer is grateful to
see it. Everything after that is proof, offer, and where to go.

Structure: **PAIN → TURN → PROOF → OFFER → CTA.**

---

## Beat sheet

| # | Time | On screen | Text (EN) | Text (AR) | Voice | Sound |
|---|---|---|---|---|---|---|
| 1 | 0.0–2.6 | Black. A red hairline sweeps in and stamps the line. | YOUR CAR NEEDS A PART | سيارتك بدّها قطعة | *"Your car needs a part."* — flat, cold | Engine cranks and fails to catch. No music. |
| 2 | 2.6–4.2 | Word stamps hard, red X strikes through it | 3 SHOPS | ٣ محلات | *"Three shops."* | Metal clank |
| 3 | 4.2–5.6 | Same, faster | 2 WEEKS | أسبوعين | *"Two weeks."* | Metal clank, higher |
| 4 | 5.6–7.0 | Same, fastest | STILL NOTHING | ولا شي | *"Still nothing."* — falling, defeated | Clank, then dead silence |
| 5 | 7.0–9.0 | **THE TURN.** Everything drops out of frame. Phone rises, website on it, red glow blooms | OR — ONE SEARCH | أو… بحث واحد | *"Or… one search."* — lifts | 0.4s of pure silence, then the music drops in |
| 6 | 9.0–11.2 | `05-search-typed.png` — the query types itself | BMW · MERCEDES · AUDI · VW | قطع ألمانية | *"German parts. BMW, Mercedes, Audi."* | Keyboard ticks |
| 7 | 11.2–13.6 | `06-search-results.png` pans up, tap ripple on Add to Cart | 33 IN STOCK · FROM $85 | ٣٣ متوفرة | *"Found. In seconds."* | UI tap |
| 8 | 13.6–16.0 | `04-passport.png` — the part passport | FITMENT · CONDITION · ORIGIN | مفحوصة ومضمونة | *"Every part checked."* | Soft confirm tone |
| 9 | 16.0–20.0 | Offer card. $240 strikes through, counts down to $216. Big 10% | 10% OFF · ONLINE ONLY | خصم ١٠٪ عالموقع | *"And ten percent — **off!** Online only."* | Bass hit on "off" |
| 10 | 20.0–24.0 | End card. Mark, dashed code box, URL | MAALOUF AUTO PARTS<br>CODE: WEB10<br>*(website)* | معلوف لقطع السيارات<br>الأفضل بلبنان للقطع الألمانية | *"Maalouf Auto Parts. Code: web ten."* | Music resolves, tail out |

Runtime 24.0s exactly.

---

## Why it is built this way

**The first 1.5 seconds decide everything.** A failed engine crank over black
is a sound every driver has felt in their stomach. It earns the next two seconds
before a single logo appears.

**Beats 2–4 accelerate.** 1.6s, then 1.4s, then 1.4s, each landing harder. The
viewer feels the frustration compounding rather than being told about it.

**Beat 5 is the whole advert.** Cut the music and the motion dead for four tenths
of a second before the phone rises. Silence is the most expensive thing in a
24-second cut and this is where to spend it. Everything before is grey and
static; everything after moves and glows.

**Beats 6–8 are proof, not features.** Real query, real stock count, real price,
real part passport. The passport shot is the one that separates you from a man
selling parts out of a WhatsApp group — it says fitment, condition and origin,
in writing.

**Beat 9 sells the discount as an event.** The price physically strikes through
and counts down. "OFF" is punched — dragged slower, pitched up, louder. That one
word is the whole commercial offer.

**Beat 10 gives one instruction.** A code and an address. Nothing else.

---

## Voice direction

Female, confident, dry — a woman who knows cars, not a bubbly presenter. The
delivery is already built as separately-performed fragments, so each of these is
directly settable:

| Line | Direction |
|---|---|
| "Your car needs a part." | flat, almost bored — this is the setup |
| "Three shops." / "Two weeks." | clipped, rising irritation |
| "Still nothing." | drop the pitch, slow down, let it die |
| "Or… one search." | the lift — pitch up, open out |
| "German parts. BMW, Mercedes, Audi." | fast, punchy, tight gaps |
| "Found. In seconds." | hard stop after "Found", then land |
| "Every part checked." | slow, deliberate, trustworthy |
| "And ten percent — **off!**" | push fast, then drag "off" 40% slower, +20% pitch, louder |
| "Maalouf Auto Parts. Code: web ten." | slow, warm, unhurried |

---

## Music

Do not license a track — pick one in TikTok's own library at upload, which also
helps the advert's reach. The cut is built for it:

- **Silence from 0.0 to 7.0.** Only engine and metal.
- **The drop lands at 7.0**, on the phone rising.
- **A hit at 16.0** for the discount.
- **Resolve by 22.5** so the sign-off is clear.

Look for something around 100–110 BPM with a hard first beat. Anything with
vocals will fight the voiceover — instrumental only.

---

## Cutdowns

**15 seconds** (feed placements) — keep beats 1, 4, 5, 7, 9, 10. Drop the middle
proof. Pain, turn, one proof shot, offer, code.

**9 seconds** (stories, top-of-funnel) — beats 5, 9, 10 only. Phone rises,
discount, code. No pain setup; it is too short to build one.

---

## What is already in place

- All six website screens are captured and real (`test/ad/screens/`).
- The renderer is frame-accurate, so any of these timings can be dialled in
  exactly — nothing here needs new footage.
- The voice is built and directed; the eight lines above replace the current ones.
- `WEB10` works end to end and is verified signed-out: USD 240 → 216.

## What is not, and needs a decision

1. **The website address.** Every version still carries the `{{WEBSITE_URL}}`
   placeholder, including the end card. Nothing can be posted until this is real.
2. **"The best website in Lebanon."** An unverifiable superlative. Fine on organic
   posts; paid review on Meta and TikTok sometimes rejects them. It sits on the
   end card in Arabic where it does the most good and the least harm.
3. **"Used German parts" — settled, and stronger than assumed.** Measured against
   the live catalogue on 2026-08-24: BMW 3,342 · Mercedes 961 · Audi 1,016 =
   **5,319 of 6,477 parts, 82% German**. This is not a positioning stretch, it is
   what the shop actually stocks, and the site's own hero already says "keep your
   German build in motion". Two notes that follow from the same measurement:
   Volkswagen and Porsche return **zero** results despite appearing in the site's
   marque filter, so they are kept out of the advert and the filter is worth
   fixing; and the catalogue search is single-term, so "BMW alternator" finds
   nothing while "BMW" finds thousands — the advert only ever shows a one-word
   search.
4. **The Arabic.** Written as Lebanese, not formal. Worth thirty seconds with a
   native speaker before posting.
5. **The engine-crank sound.** Needs a real recording — it is the first thing the
   viewer hears. Your own car, phone microphone, ten seconds of work.

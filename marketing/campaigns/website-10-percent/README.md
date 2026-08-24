# Campaign — 10% off website orders (code WEB10)

Everything for the TikTok + Instagram campaign driving traffic to the website.
**All of it is DRAFT. Nothing has been posted anywhere.**

## What is in here

| File | What it is |
|---|---|
| `strategy.md` | The plan — offer mechanics, 14-day schedule, which parts to feature, organic vs paid, how to measure, risks |
| `copy.md` | Ready-to-paste copy, English + Lebanese Arabic — Reel caption, TikTok caption, 3 Story frames, 5-slide carousel, bio lines, pinned comment, DM replies |
| `scenario.md` | **The advert scenario** — "One Search". Beat sheet with timecodes, on-screen text (EN + AR), voice direction, sound design, and the 15s/9s cutdowns |
| `video-scripts.md` | Three phone-filmable scripts for when you shoot real footage in the shop |
| `scenario.md` | **The advert scenario** — "One Search". Beat sheet with timecodes, on-screen text (EN + AR), voice direction, sound design, and the 15s/9s cutdowns |
| `storyboard.html` | The scenario as a visual storyboard. Open it directly, or `node design-system/serve.mjs 5091 marketing/campaigns/website-10-percent storyboard.html` |
| `footage/cuts/ad-one-search-WEB10-voice.mp4` | **The current advert — "One Search".** 24s, built from `scenario.md`, Aria voiceover, real BMW stock on screen |
| `footage/cuts/ad-one-search-WEB10.mp4` | The same cut with no voice, if you would rather lay your own sound under it |
| `footage/cuts/ad-site-WEB10.mp4` | **The previous advert.** 24s, 1080x1920 |
| `footage/cuts/ad-site-15s-WEB10.mp4` | 15-second cut of the same |
| `footage/cuts/ad-motion-WEB10.mp4` | Earlier version — product cards of your own wheels, no website |
| `footage/stills/` | Full-page website screenshots |
| `footage/rejected/` | **Do not post.** The first screen-recording attempt, kept only as a reference for what not to ship |

## Before anything goes live

1. **The website address.** Every file uses the placeholder `{{WEBSITE_URL}}`, including
   the end card of the video. Nothing can be posted until this is real.
2. **`WEB10` must work at checkout.** It exists server-side and is verified, but confirm a
   real customer can apply it end to end.
3. **Delivery terms.** `copy.md` leaves a blank where your real terms go. The site already
   claims 48h regional dispatch and a 14-day fitment guarantee — if those are true, use them.
4. **Stock check.** Do not feature a part that has sold. `strategy.md` lists the ones the
   profit report had as sold out.

## Re-rendering the advert

The video is generated, not edited by hand, so any change is a re-run. Scripts live in
`D:\Ralph\FbMarketplacePoster\test`.

```bash
cd D:\Ralph\FbMarketplacePoster

# 1. Start the shop so the screenshots show real stock
#    (API on 5000, web on 5078 — both must be running)

# 2. Re-capture the website at phone size
node test/ad/capture-site.mjs

# 3. Re-render and encode
SCENE=scene2.html TAG=site DURATION=24 PRICE=150 WEBSITE_URL=yoursite.com \
  node test/render-ad2.mjs
```

Knobs: `PROMO_CODE`, `PRICE` (the price shown in the discount reveal), `STOCK`,
`DURATION`, `FPS`, `WEBSITE_URL`.

To change wording, timing or the order of scenes, edit `test/ad/scene2.html` — the
`__render(t)` function at the bottom is the whole timeline, one block per scene.

## How the video is made

Not a screen recording. `scene2.html` is an animated page built from the shop's own Apex
design tokens (`#ff2e17`, Oswald, IBM Plex Mono, the chamfered corners). The renderer
calls `render(t)` for each frame and screenshots it, then ffmpeg assembles the stills.
Because every frame is computed rather than captured in real time, the motion cannot
stutter or drop frames.

Screenshots of the storefront are embedded and panned inside a device frame, so the ad
shows the actual shop rather than abstract graphics.

## Known gaps

- **No audio.** Pick a sound in TikTok's own library at upload — the cut is paced to hold
  on the beats. This is the single biggest remaining quality gap.
- **Real footage would beat this.** Motion graphics can only go so far; 30 seconds of the
  yard, the racks, and a part being pulled would lift it further. `video-scripts.md` has
  the shot lists ready for when you film.

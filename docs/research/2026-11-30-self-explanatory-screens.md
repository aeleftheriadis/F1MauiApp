# Research: making a data-dense mobile screen explain itself (end users, not developers)

**Date.** 2026-11-30. **Written for.** `C:\projects\F1MauiApp` — intended home `docs/research/2026-11-30-self-explanatory-screens.md`
(not written there: this run's output path was the harness artifact path, so the file must be copied into the repo).
**Question.** How do you make a data-dense mobile screen explain itself to someone who has never seen the app?
**Trigger.** `docs/research/2026-11-29-ux-review.md`: five tabs named with jargon, a flat More list, screens that show
data without saying what it is; the fix so far is a one-line `Surfaces.PageIntro` under each title.

**Method.** Primary sources only (NN/g, W3C/WAI, Apple HIG, Microsoft Learn, Android developer docs), fetched and read,
not summarised from blogs. Every claim below carries the URL of the page that states it. Where I could not fetch a
publisher's own page (Material Design 3 is client-rendered) the claim is marked **unverified** and is not used as
evidence. The app's own state was read from `AppShell.cs`, the page files, `Theme/Surfaces.cs`, `Theme/A11y.cs`,
`docs/deploy/ui-tests.md` and the UX review. **No source file was modified.**

**How to read this.** Every claim is tagged `[EVIDENCE]` (the source states it) or `[INFERENCE]` (my reasoning from
evidence plus this app's constraints) or `[OPINION]` (a judgement call with no study behind it; say so where it matters).

---

## 1. What the evidence says

### 1.1 What actually makes a screen self-explanatory

**1. A label decides whether the screen is opened at all; the text beside the label decides whether it is
understood.** `[EVIDENCE]`
NN/g defines *information scent* as the user's estimate, made before clicking, of how likely a destination is to answer
their question — built from "the link label, the content that accompanies the link, the context in which the link
appears, and any background knowledge". The label is "perhaps the most important component"; a label that "contains
words that are not easily understood by the target audience" produces low scent and "may end up ignored".
→ https://www.nngroup.com/articles/information-scent/

**2. Context is a weak substitute for a specific label, and weaker on a phone.** `[EVIDENCE]`
Same article: designers "often make the mistake of relying too much on it. Especially on small screens, the context is
not always entirely visible or may get ignored… it's always good to be as specific as possible with the link names
instead of relying on the context to provide the extra cues."
→ https://www.nngroup.com/articles/information-scent/

**3. Text next to a label is not decoration — it is the only thing that can make a weak label survivable.** `[EVIDENCE]`
Same article: summary text "should convey the gist of that information source and add detail to the link label"; a poor
summary is "a wasted opportunity". `[INFERENCE]` For this app that is the entire argument for `PageIntro`: five of the
thirteen destinations have labels a newcomer cannot resolve, and a line under the title is the cheapest way to add
detail to a label that cannot be renamed (a tab bar label cannot hold a subtitle; see §5).

**4. Progressive disclosure is real, and it has a hard limit of two levels.** `[EVIDENCE]`
NN/g: show "only a few" options first, disclose the rest on request; "designs that go beyond 2 disclosure levels
typically have low usability because users often get lost"; and the progression must be labelled so it "sets clear
expectations" — i.e. the door needs scent too.
→ https://www.nngroup.com/articles/progressive-disclosure/

**5. Explanation must be persistently available, and too much of it is as harmful as too little.** `[EVIDENCE]`
WCAG 2.2 Understanding 3.3.2: "The intent of this success criterion is not to clutter the page with unnecessary
information but to provide important cues and instructions… **Too much information or instruction can be just as
harmful as too little.**" And: "When labels or instructions are provided, they need to be persistently available to
users."
→ https://www.w3.org/WAI/WCAG22/Understanding/labels-or-instructions

**6. A label must describe the topic; it need not be long.** `[EVIDENCE]`
WCAG 2.2 SC 2.4.6 (AA): "Headings and labels describe topic or purpose." The Understanding doc: "Labels and headings do
not need to be lengthy. A word, or even a single character, may suffice if it provides an appropriate cue to finding and
navigating content."
→ https://www.w3.org/WAI/WCAG22/Understanding/headings-and-labels.html

**7. Explanation that exists only in the accessibility tree does not count as explaining the screen.** `[EVIDENCE for
the rule, INFERENCE for the application]`
WCAG 3.3.2 Understanding: it is possible to have "an appropriate accessible name or description (for example, using
`aria-label="…"`) and therefore pass Success Criterion 4.1.2 Name, Role, Value, but to still fail this success criterion
(because the labels or instructions are not presented to all users, but only to those using assistive technologies)".
`[INFERENCE]` The app's habit of putting prose into `SemanticProperties.Description` therefore cannot be the home of a
screen's explanation: a sighted user never sees it. The rule is normative for *inputs*; for a read-only data screen it
is the strongest available analogy, not a conformance requirement.

**8. In-context teaching beats a tutorial, with numbers.** `[EVIDENCE]`
NN/g ran a between-subjects, remote unmoderated study: 70 participants, 4 iOS apps, 35 always read the deck-of-cards
tutorial and 35 always skipped it. Task success **91 % vs 94 %** (p = 0.443, not significant). Perceived difficulty
(SEQ, 1–7) **4.92 vs 5.49** (p = 0.047) — reading the tutorial made the task feel *harder*.
→ https://www.nngroup.com/articles/mobile-tutorials/

**9. Push help is ignored; pull help works.** `[EVIDENCE]`
NN/g: tutorials "interrupt users who are attempting to do something else at that moment, they don't tend to be
memorable, and they also don't result in better task performance." Push revelations "are often ignored by users because
they get in the way… This type of help also lacks context." Pull revelations — context-specific, shown where the task
is — "are less likely to be ignored because they provide timely information to help users accomplish a task."
→ https://www.nngroup.com/articles/onboarding-tutorials/ and
→ https://www.nngroup.com/articles/help-and-documentation/

**10. Context-specific tips placed near the thing they describe are Apple's own recommendation.** `[EVIDENCE]`
HIG, Onboarding: "Ideally, people can understand your app or game simply by experiencing it, but if onboarding is
necessary, design a flow that's fast, fun, and optional." … "Consider providing a collection of context-specific tips
instead of a single onboarding flow… **When you have instructional content that refers to a specific area of the
interface, display these instructions near that area.**" … "if you try to teach too much, people can feel overwhelmed."
→ https://developer.apple.com/design/human-interface-guidelines/onboarding

**11. An empty state is a teacher, but only the empty state — not a first-run tour.** `[EVIDENCE]`
NN/g: intentionally designed empty states "communicate system status… help users discover unused features and increase
learnability… provide direct pathways for getting started"; in-context cues shown once the user has started "are
generally more successful than forced tutorials shown to the user at initial use". A *misleading* empty state ("No
records" while content is still loading) is called out as "particularly harmful".
→ https://www.nngroup.com/articles/empty-state-interface-design/

**12. People read a fraction of any prose you add.** `[EVIDENCE]`
NN/g, from Weinreich et al.'s instrumented study of 45 237 page views: "users have time to read at most 28 % of the
words during an average visit; 20 % is more likely."
→ https://www.nngroup.com/articles/how-little-do-users-read/

**13. Attention collapses below the fold.** `[EVIDENCE]`
NN/g eyetracking, 120 participants, 130 000+ fixations: "users spent about 57 % of their page-viewing time above the
fold. 74 % of the viewing time was spent in the first two screenfuls"; "more than 42 % of the viewing time fell within
the top 20 % of the page".
→ https://www.nngroup.com/articles/scrolling-and-attention/

**14. The smaller the viewport, the worse comprehension gets.** `[EVIDENCE]`
NN/g: "If mobile users are important to you, be even briefer and simplify even more. The smaller viewport hurts
comprehension because users can see little context at a glance and can't easily refer back to previously read
information."
→ https://www.nngroup.com/articles/legibility-readability-comprehension/

**15. Repeating the title in the description is noise, and users do not read it as confirmation.** `[EVIDENCE]`
NN/g: "Duplicating features adds significant overhead to both the scanning process and the comprehension process";
users "have to spend additional time figuring out whether the duplicate is a new feature or an old feature."
→ https://www.nngroup.com/articles/reduce-redundancydecrease-duplicated-design-decisions/
Tooltip guidance makes the same point for micro-content: a button labelled *Add new line* with a tooltip reading *Add
new line* is "repetitive and unnecessary".
→ https://www.nngroup.com/articles/tooltip-guidelines/

### 1.2 Jargon and domain vocabulary

**16. Jargon is relative, and there is a published decision procedure.** `[EVIDENCE]`
NN/g's two questions: (1) Do most readers know this term? (2) How important is it that this particular term be used?
The tree: *most/all know it → use it without explanation*; *some/few know it and the term matters → use it **with an
in-context explanation***; *not important → use a plain-language alternative instead*. It also warns the other way:
for domain experts, "explaining a commonly known, basic term may backfire" — they read it as a sign the content was not
written for them.
→ https://www.nngroup.com/articles/technical-jargon/

**17. For an enthusiast audience, keep the specialist vocabulary.** `[EVIDENCE]`
NN/g comprehension guidance: "If targeting a specialized audience (e.g., a B2B, scientific, or enthusiast/fan/hobbyist
site), use the specialized terminology of that field, even if some of these words are difficult for a broad consumer
audience, and thus lower your readability score."
→ https://www.nngroup.com/articles/legibility-readability-comprehension/

**18. Therefore "avoid jargon" is the wrong rule here, and "rename everything" is also wrong.** `[INFERENCE]`
Applying §1.2-16 to this app's five tab labels: *tyre compound*, *stint*, *sector*, *DRS* are terms a fan knows — keep
them and do not explain them. *Pit wall*, *Paddock*, *Facts* are **not** the name of a screen's content; they name a
place or an abstraction. Per the tree they fail question 2 ("is this term important?"): the screen's job can be said in
plainer words, so the plain alternative wins. That is the evidence-based half of the rename question; the other half
(does your actual audience know the word?) can only be answered by testing (§4).

**19. Experts and newcomers in one app is a known, solvable split — solve it with progressive disclosure, not with a
mode.** `[EVIDENCE for the heuristic, INFERENCE for the design]`
Heuristic #7: shortcuts "hidden from novice users" may speed up experts, so one design "can cater to both inexperienced
and experienced users".
→ https://www.nngroup.com/articles/ten-usability-heuristics/
`[INFERENCE]` The app already does this: the glance/long-form split (Pit wall vs Timing, Pit stops vs Strategy) is a
two-level disclosure. The one-line intro is the level-1 label; the destination is level 2.

### 1.3 Where the explanation belongs on a phone

| Placement | Survives sighted use | Survives screen reader | Evidence |
| --- | --- | --- | --- |
| Subtitle under the title, always visible | yes — above the fold, in the reading path | yes — a `Label` in document order is reachable, and some readers read the whole page on appearance | §1.1-3, §1.1-5, §1.1-13; Microsoft Learn below |
| Row hint / first-row explanation | only if the first row is data-free; otherwise it competes with the data | yes, but confusable with row content | §1.1-6 (labels describe topic); `[OPINION]` |
| Info affordance ("?" / "i" opening a sheet) | only for users who already suspect they need it | reachable, but the sheet must be dismissible without a pointer | §1.1-9; tooltips "can be used only on devices with a mouse or keyboard. They are not normally available on touchscreens." → https://www.nngroup.com/articles/tooltip-guidelines/ |
| One-time coach mark | poor — skipped, forgotten, no performance gain | often not announced in a useful order | §1.1-8, §1.1-9 |
| Tooltip on hover | **does not exist on a phone** | n/a | https://www.nngroup.com/articles/tooltip-guidelines/ |

**20. WCAG on accessible name vs description, precisely.** `[EVIDENCE]`
- 2.5.3 Label in Name (A): "For user interface components with labels that include text or images of text, the name
  contains the text that is presented visually." A visible label that is not in the accessible name breaks voice control
  ("tap Pit wall") and creates "extra cognitive load".
  → https://www.w3.org/WAI/WCAG22/Understanding/label-in-name.html
- 3.3.2 requires labels/instructions for input, presented to **all** users, not only AT users (quoted in §1.1-7).
- 4.1.2 Name, Role, Value is the criterion that an `aria-label`-style name satisfies; it does **not** require the
  explanation to be visible.

**21. In .NET MAUI specifically, `Description` is not a description slot — it is the name, and it suppresses text.**
`[EVIDENCE]`
Microsoft Learn, *Build accessible apps with semantic properties*: `Description` "represents a short, descriptive string
that a screen reader uses to announce an element". Warnings on the same page:
- "Avoid setting the `Description` attached property on a `Label`. **This will stop the `Text` property being spoken by
  the screen reader.** This is because the visual text should ideally match the text read aloud by the screen reader."
- "On iOS, if you set the `Description` property on any control that has children **the screen reader will be unable to
  reach the children**."
- `Hint` "is similar to `Description`, but provides additional context"; on Android, for controls with text, "the hint
  is not displayed and is read after the text value".
- `HeadingLevel` exists, maps to a single level on Android/iOS, and "some screen readers enable users to quickly jump
  between headings".
→ https://learn.microsoft.com/en-us/dotnet/maui/fundamentals/accessibility
`[INFERENCE]` Three consequences for this app: (a) a page's explanation must be a `Label`, never a `Description` on the
header container; (b) setting `Description` on a row `Grid` (the app does this for results/roster/news rows) is a
deliberate replacement of the row's contents — fine where an `AccessibleText` covers the whole row, wrong if the row
ever needs per-cell navigation; (c) no screen I read sets `HeadingLevel`, so the page title is not a heading a screen
reader can jump to.

**22. Android's own guidance says the same thing about descriptions and redundancy.** `[EVIDENCE]`
"Use descriptions to convey the purpose and result of the interaction, not the visual details." "Avoid redundancies in
descriptions… make the button's description `Submit`, not `Submit button`." "Each description should be unique."
→ https://developer.android.com/guide/topics/ui/accessibility/apps

**23. Type size, contrast and touch are specified, and this app already meets them.** `[EVIDENCE]`
- Apple: custom type minimum 11 pt on iOS/iPadOS; support enlargement to at least 200 %; contrast 4.5:1 up to 17 pt.
  → https://developer.apple.com/design/human-interface-guidelines/accessibility
- Android: contrast ≥ 4.5:1 below 18 sp (or bold below 14 sp); touch targets ≥ 48×48 dp.
  → https://developer.android.com/guide/topics/ui/accessibility/apps
- WCAG 1.4.4 (AA): text resizable to 200 % "without loss of content or functionality".
  → https://www.w3.org/WAI/WCAG22/Understanding/resize-text.html
- **No primary source sets a 12 pt floor.** Apple's own minimum is 11 pt. The app's 12 pt floor is a house rule that is
  *stricter* than the platforms; keep it, but do not cite accessibility as the reason.
- This app's own measured contrast (`docs/deploy/ui-tests.md`): `TextSecondary` #475569 on #F4F6F9 = **5.53:1**; dark
  `TextSecondary` on #15151E = **6.00:1**. A 12 pt intro in `TextSecondary` therefore passes AA in both palettes
  *today* — the intro has no contrast problem, and that is measured, not assumed.

### 1.4 Measurable tests for "self-explanatory"

**24. Comprehension is testable with questions, and that is the right instrument here.** `[EVIDENCE]`
NN/g: "Comprehension measures whether a user can understand the intended meaning of a text and can draw the correct
conclusions from the text"; "The main way to test comprehension… is standard user testing"; after tasks, "we can further
measure comprehension by giving them various forms of exams… a simple memory test to more complex questions that truly
probe people's understanding." A rewrite case study moved recall from 33 % to 65 % on the same questions — i.e. the
instrument is sensitive to the change this document proposes.
→ https://www.nngroup.com/articles/legibility-readability-comprehension/

**25. Five users is the right sample for finding problems; twenty to thirty for a score.** `[EVIDENCE]`
NN/g on quantitative questionnaires: they "require larger sample sizes (typically at least 20–30 users)"; with small
samples "you will almost certainly not generate statistically significant findings", but pairing a rating with "Why?"
gives usable qualitative insight.
→ https://www.nngroup.com/articles/measuring-perceived-usability/

**26. The named instruments, with their real cost.** `[EVIDENCE for descriptions, OPINION for the verdicts]`

| Instrument | What it measures | Cost | Verdict for this app |
| --- | --- | --- | --- |
| **Comprehension questions** (per screen: *what / where from / what can I do / where next*) | whether the meaning landed | write 4 questions × 13 screens; 5 people × ~20 min | **Use.** The only instrument that tests the thing being asked about. |
| **Task-based usability test** (do X, watch) | whether the screen works, not whether it explains | 5 users, an hour each, a facilitator | Use for the *actions* (replay, search), not for the intros. |
| **First-click test** | whether the label has scent (nothing about the screen's content) | 10 min per participant, can be unmoderated | Use once, for the five tab labels, if renames are on the table. |
| **5-second test** | first impression only | 15 min | Weak — see §1.4-27. |
| **SEQ** (single ease question, 7-point) | perceived difficulty of a task | 1 question | Cheap add-on to the task test. Benchmarked around 5.5 in MeasuringU's data (secondary source). |
| **SUS** (10 items, 0–100) | perceived usability of the whole app | 10 items **and n ≥ 20–30** | **Do not use.** Wrong sample size for a solo pass; tells you nothing about a screen's line. Brooke 1996 method: https://hci-studies.org/methods-and-measures/downloads/SUS_Brooke1996.pdf |
| **Cloze test** (delete words, score restoration) | readability of one passage | needs ~10 readers per passage | Only if a single line is disputed and cannot be settled by talking to five people. |
| **Readability score** (Flesch-Kincaid/Fry) | word/sentence length | free | Do not use as a gate — it fights §1.2-17 (specialist vocabulary is correct here). |

**27. The "5-second" rule is folklore with a caveat attached, not a law.** `[EVIDENCE for the critique]`
NN/g presents the 5-second test as a first-impression technique
(https://www.nngroup.com/videos/5-second-usability-test/). A peer-reviewed critique finds the rule of thumb
"misrepresents the reality of human cognition", with first impressions varying by cognitive ability and visual
complexity (Kuric, Demcak, Krajcovic et al., *Behaviour & Information Technology*, 2023,
https://doi.org/10.1080/0144929X.2023.2272747 — abstract only, publisher-paywalled). `[INFERENCE]` Use time limits to
bound the task ("answer within 10 s, no scrolling"), not as a theory of attention.

### 1.5 Evidence vs folklore, explicitly

| Claim you will hear | Verdict | Source |
| --- | --- | --- |
| Labels with weak scent are skipped | **evidence** | §1.1-1, §1.1-2 |
| A subtitle/summary next to a label raises scent | **evidence** (for links/summaries) | §1.1-3 |
| Tutorials don't improve performance and feel harder | **evidence** (n=70, controlled) | §1.1-8 |
| Coach marks / carousels are skipped | **evidence** + NN/g observation | §1.1-8, §1.1-9 |
| Explanation must be visible to all users, not just AT | **evidence** (WCAG, for inputs) | §1.1-7 |
| Too much explanation is as bad as too little | **evidence** (WCAG wording) | §1.1-5 |
| Attention collapses below the fold | **evidence** (eyetracking) | §1.1-13 |
| Users read 20–28 % of prose | **evidence** (instrumented browsing) | §1.1-12 |
| Domain terms should be replaced by plain words | **half-folklore**: only when the term is not important and the audience is mixed | §1.2-16, §1.2-17 |
| An "i" button is a good place for an explanation | **folklore on touch**: needs the user to already suspect they need it; no hover | §1.3 table, tooltip guidelines |
| "Five seconds is how long first impressions take" | **contested** | §1.4-27 |
| SUS ≥ 68 means "good" | **unverified here** — a benchmark convention; the 68 threshold is widely cited but I did not find it in a primary source, and §1.4-25 says n must be 20–30 anyway | — |
| A 12 pt type floor is an accessibility requirement | **false** — Apple's minimum is 11 pt; no WCAG minimum exists | §1.3-23 |
| Empty states teach faster than onboarding | **mostly evidence**, partly guidance: the "in-context > forced tutorial" claim is supported by the same studies as §1.1-8; the rest of the article is expert guidance | §1.1-11 |

---

## 2. What this app actually has (measured, not assumed)

Read from the working tree on 2026-11-30.

1. **Every destination now has a `PageIntro`, including Settings and Report a problem** — the UX review's "still not
   done" list is out of date. The app has fifteen titled destinations (the review's "thirteen" is the smoke walk's 13
   routes; `More` and `Report a problem` are the two it leaves out). `[EVIDENCE: code]`
2. **The lines work as a set, and they are too long.** Word counts: Season 27, Pit wall 30, Archive 26, Paddock 25,
   More 21, Weekend 26, Results 12, Strategy 28, Track 25, Compare 26, Timing 24, Facts 28, News 24, Settings 21,
   Report 26. At 12 pt on a 360 dp phone (≈ 328 dp of text width) that is **two to three lines on most screens**,
   roughly a sixth of the header block, on screens whose value is the data underneath. `[EVIDENCE: code + arithmetic]`
3. **One line is factually wrong, and it is the tab a newcomer lands on.** `SeasonHubPage`'s intro says "Open a round's
   weekend from here". Tapping a round calls `SeasonHubViewModel.ReplayAsync`, which calls `SessionRunner.SwitchToAsync`
   and stays on Season ("replaying X; the Timing and Track screens now follow this session"). **No weekend screen opens
   from a round row.** `[EVIDENCE: code]`
4. **Four lines name "Results" as the only place a session is chosen.** Timing, Track, Compare and Pit wall all say so.
   Since 2026-11-29 a Season round also switches the replay (§2-3), so those four lines are incomplete rather than
   wrong — but a reader who learns "Results chooses it" will not find the second door. `[EVIDENCE: code]`
5. **Two lines reference things the reader cannot see from that screen.** `More` says "grouped the way the desktop
   sidebar groups it" — a phone user has never seen the desktop sidebar, and may never. `Paddock` says "a driver's whole
   career opens from a Standings row" — `Standings` is a toolbar item on `Facts`, two taps away and not named on
   Paddock. `[EVIDENCE: code]`
6. **One line contains a number that will rot.** News: "Headlines from thirteen public feeds". The feed list changed
   once already (nine → thirteen, 2026-11-29). `[EVIDENCE: AGENTS.md + NewsPage.cs]`
7. **One line describes a split that is only true on a wide window.** Archive: "the record book beside it" — on a phone
   the record book is behind a RACES/RECORDS segment, not beside anything. `[EVIDENCE: code]`
8. **`Facts` uses a sentence to compensate for a toolbar.** Its line lists Standings, Pit stops and Regulations because
   "nothing signals that the record book has doors behind it". After the Regulations addition the app bar carries four
   items including `Refresh`; `docs/deploy/ui-tests.md` still records "three toolbar items still fit at 360 dp"
   (screenshot `96-facts-toolbar.jpg`), a measurement that predates the fourth. `[EVIDENCE: code + doc; the overflow
   itself is unverified without a device]`
9. **The intro is a plain `Label` in the header block on every page**, above the first data row, at `FontCaption`
   (12 pt) in `TextSecondary`, `WordWrap`. On a phone it is above the fold on all fifteen screens — the header is row 0
   of a two-row grid on most of them. `[EVIDENCE: code]`
10. **No screen sets `SemanticProperties.HeadingLevel`**, so the page title is not a heading a screen reader can jump to.
    `[EVIDENCE: the page files I read]`
11. **The app has no hover-only affordance anywhere** and no "?" affordance; the only on-request help is the platform
    browser (News, Regulations). `[EVIDENCE: code]`

---

## 3. Recommendations for THIS app's screens

### 3.1 The rules the lines must satisfy (derived from §1, applied to §2)

- **R1. The label names the thing; the line says only what the label cannot** — the source, the scope (which session,
  which season), and what the screen leads to. (From §1.1-1, §1.1-3, §1.1-15.)
- **R2. One claim per line. Target ≤ 60 characters, hard ceiling two lines at 360 dp, never three.** (From §1.1-5,
  §1.1-12, §1.1-13, §1.1-14; 60 ≈ one line of Barlow Regular at 12 pt on 360 dp — `[INFERENCE]`, to be confirmed by
  measuring one screenshot. The app's own measured figure for the platform mono face at 12 pt is 7.2 dp per character,
  `docs/deploy/ui-tests.md`, which is the worst case.)
- **R3. No sentence may name a destination the reader cannot reach from where they are standing.** Every reference must
  be a name that is visible on this screen (a tab, or the screen's own control) or the line must stop naming it.
  (From §1.1-2, §1.2-16; the Paddock→Standings and More→desktop-sidebar cases in §2-5.)
- **R4. Every clause must be true of this build.** A line is a promise (§1.1-1); the Season line currently breaks this.
- **R5. No counts of live collections.** "Thirteen feeds" rots; "public feeds" does not.
- **R6. The line is a `Label`. Never a `SemanticProperties.Description`, never a `Hint`, never a tooltip, never a coach
  mark.** (From §1.1-7, §1.3-21, §1.1-8, §1.1-9.)
- **R7. The line explains the screen, not the domain.** Terms a fan knows stay unglossed (§1.2-17); a term that is the
  screen's own name is never re-explained (§1.1-15).

### 3.2 The thirteen, one by one

`One line?` — whether the screen needs **more** than one line. My answer, after applying R1–R7: **none of the thirteen
does.** Two of them need a *control* fixed instead (Archive's segment, Facts' toolbar). The two outside the thirteen that
do need prose — Settings and Report a problem — already have it and should keep it, because their text is instructions
for input, where WCAG 3.3.2 wants more rather than less (§1.1-5).

| # | Screen (label) | Current line | Verdict | Proposed line (chars) | One line? | Why |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | **Season** (tab) | "The chosen season's calendar: the next race at the top with its countdown, every round below. Open a round's weekend from here, or the full field from Paddock." (27 w) | **rewrite — it is false** (§2-3) | "Tap a race to replay it; Timing and Track then follow it." (58) | yes | The screen's own subhead already says "2026 season · 24 rounds · 4 circuits" and the hero says NEXT RACE; only the *action* is invisible. R4 forbids the weekend promise. |
| 2 | **Pit wall** (tab) | "The replayed session at a glance: conditions, flags, the order and the speed trace. Timing is the full tower for the same session, and Results is where it is chosen." (30 w) | **shorten, drop the cross-references** | "The replayed session at a glance: order, gaps, speed." (54) | yes | "Conditions, flags" are visible labels on the screen already (R7). Naming Timing is the Paddock→Standings problem on a phone (R3); the rename in §3.3 is the cheaper fix for the Pit wall/Timing overlap. The session-choice fact belongs on Results and Season, where the action is. |
| 3 | **Archive** (tab) | "Every race since 1950 and the record book beside it. A race opens its classification, lap chart and pit stops; Records ranks champions, poles and podiums." (26 w) | **shorten; fix the "beside it" claim** | "Every race since 1950; a race opens its own classification." (60) | yes — but the *segment* is the real fix | On a phone the two panes are a labelled segment (`RACES` / `RECORDS`), which is progressive disclosure done properly (§1.1-4); a sentence restating the segment duplicates it (R7). |
| 4 | **Paddock** (tab) | "This season's grid. Pick a driver for their dossier; a driver's whole career opens from a Standings row, and teams open from there too." (25 w) | **shorten; remove the unreachable reference** | "This season's grid; pick a driver for their dossier." (50) | yes | "Standings" is not reachable from Paddock by that name (R3). The career screen is reachable from a Standings row — a real navigation finding for `docs/plan.md`, not a sentence's job. |
| 5 | **More** (tab) | "The five tabs hold what opens on a race weekend. Everything else is here, grouped the way the desktop sidebar groups it." (21 w) | **rewrite — references the invisible** | "The rest of the app, grouped by the question it answers." (55) | yes | The desktop sidebar is not on the reader's phone (R3). The group headings (THIS RACE / THE LAP / RECORDS / ELSEWHERE) then carry the structure, which is what §1.1-4 asks of a disclosure level. |
| 6 | **Weekend** | "The meeting running now or next, its whole timetable and a countdown to the next session; a past session is replayed from Results instead." (26 w) | **shorten** | "This meeting's timetable and a countdown to the next session." (60) | yes | The second clause is a redirect for a case the reader is not in; keep redirects where the wrong action is available, not where it is not. |
| 7 | **Results** | "Replaying a session switches the Timing tower and the Track map to it." (12 w) | **keep the idea, widen the truth** | "Replaying a session switches what the other screens show." (58) | yes — this is the one line that must stay | The replay currently moves Pit wall, Timing, Track, Strategy and Compare (and is now also set from Season, §2-4). Naming two of five is a promise that misleads; "the other screens" is vague but true, which is the right trade at 60 characters. If precision is wanted, "the Timing, Track and Strategy screens" costs a third line and is rejected on R2. |
| 8 | **Strategy** | "Each driver's stint strips for the session being replayed: one box per stint, coloured by compound and sized by laps; Pit stops ranks the quickest stops of a season instead." (28 w) | **shorten; drop the cross-reference** | "One strip per stint per driver, coloured by tyre compound." (57) | yes | "Pit stops" is a toolbar item on Facts — naming it here without a path is R3. Facts' own line already names the door (and is the right place to). |
| 9 | **Track** | "Every circuit of the season, drawn from one car's recorded GPS lap; the markers appear only while the map is the session Results chose to replay." (25 w) | **shorten; fix "Results chose"** | "Circuit shape from a real lap; markers follow the replay." (56) | yes | "Results chose" is no longer the only chooser (§2-4). "Real lap" keeps the claim that matters (the geometry is measured, not drawn) in four words. |
| 10 | **Compare** | "Two drivers' speed traces over the same window of the session being replayed, plotted against elapsed time rather than distance; Results is where that session is chosen." (26 w) | **shorten; keep the axis disclosure** | "Two drivers' speed traces over the replay window, by time." (59) | yes | The x-axis disclosure is the one clause a reader cannot infer and would otherwise assume wrongly (distance). Drop the Results clause (R3, §2-4). |
| 11 | **Timing** | "The full timing tower for the session being replayed. The Pit wall tab is the same session at a glance; Results is where the session is chosen." (24 w) | **shorten** | "Every driver and column for the replayed session." (49) | yes | The screen already carries a source badge, a status line, conditions and flags — more self-describing than any other (§1.1-11: status text carries the "where from"). The Pit wall contrast is handled by the rename. |
| 12 | **Facts** | "One world champion per season, newest first. Standings, Pit stops and Regulations, in the toolbar, open the season tables, the quickest pit-lane stops and the FIA's own regulation PDFs." (28 w) | **cut to the first sentence; fix the toolbar instead** | "One world champion per season, newest first." (43) | yes | The toolbar items *are* visible labels (Standings, Pit stops, Regulations, Refresh). The sentence exists because the app bar is crowded (§2-8); the fix is an overflow, not a paragraph. A line that enumerates four doors is exactly the "too much instruction" WCAG 3.3.2 warns about. |
| 13 | **News** | "Headlines from thirteen public feeds, as links only: a tap opens the article on the publisher's site, which keeps the page and the copyright." (24 w) | **shorten; remove the count** | "Headlines only; a tap opens the publisher's own page." (53) | yes | R5 (the count rots, §2-6). "Which keeps the page and the copyright" is a rationale, not something the reader can act on (§1.1-12). |

**Two outside the thirteen, for completeness — leave alone:**
- **Settings** (21 w) and **Report a problem** (26 w): both are input screens, where WCAG 3.3.2 wants labels *and*
  instructions, persistently available (§1.1-5), and where the paragraph is the task rather than an obstacle to it.
  Settings' caveat that the live feed drives no screen is the one piece of text in the app that must not be shortened —
  it prevents a wrong belief, which is the case §1.1-11 calls out as harmful when omitted.

### 3.3 Where the label itself is the problem

Applied to the five tabs, using the two-question tree (§1.2-16). "Most readers" is unproven — see §7; the verdicts
below are `[OPINION]` built on the tree plus this app's own vocabulary.

| Label | Rename? | To | Reason | Cost |
| --- | --- | --- | --- | --- |
| **Pit wall** | **yes — highest value** | **Live** | It names a *place at a circuit*, not the screen's content; the app itself already calls this group **Live** in the desktop flyout (`AppShell.Group("Live", …)` contains Pit wall and Season), so the better word is already shipped and the two shells currently disagree about the same screen. The tree's question 2 ("is this term important?") is answered *no*. | Every doc that mentions the label, one Windows UI flow (`ATapInThePaneReachesAPageWhoseContentIsExposed` taps `Pit wall`, per `docs/deploy/ui-tests.md`), and the screenshot names containing `pitwall` (`21-pitwall-dark.jpg`, `103-tab-pitwall.jpg`, `91-pitwall-12pt.jpg`). **Cheap lever:** keep the route id `pitwall` and the `AutomationId`s — then no route, no test locator and no Android flow changes; only the visible `Title` and the doc/screenshot names move. |
| **Facts** | **yes — second** | **Champions** | The screen is a champions list; "Facts" promises nothing and, per §2-8, forced a sentence listing its own toolbar. The three doors stay where they are. | Same shape as above: the Windows flow asserts the group name (`People`) rather than this item; screenshot names `58-facts`, `96-facts-toolbar`; the More group heading **RECORDS** stays and remains accurate (both the champions list and the Archive's record pane are records). `[OPINION]` "Champions" is the strongest candidate because it is the screen's content word; "Records" would collide with the Archive segment. |
| **Paddock** | **no** | — | F1-native, one word, and the More group **PEOPLE** already frames it; the intro carries the load (§3.2-4). A rename here buys less than it costs because the failure is the unreachable reference, not the noun. | — |
| **Archive** | **no** | — | High scent: it is where old races are. | — |
| **Season** | **no** | — | High scent for a fan; the line's job is the action, not the noun. | — |
| **More** | **no** | — | The platform's own overflow convention on both iOS and Android; renaming it would break the one navigation word a phone user already knows. | — |

**Do not batch the renames with the line rewrites.** A rename touches tests and screenshot names; a line touches one
string. Land the lines first, then rename one label at a time, each with its own screenshot (`102-tab-…` → `…-live`).

---

## 4. A measurable acceptance test a person can run on a phone

Two gates. Gate A needs no participants and runs on every build; Gate B needs five people and runs before a release.

### Gate A — mechanical, ~15 minutes, one phone

Run the existing harness: `F1APP_SMOKE=1 F1APP_SHOTS=1` walks every route and saves a PNG per screen
(`AppShell.WalkAsync` + `CaptureAsync`, `docs/deploy/ui-tests.md`). Then, per screenshot:

| # | Check | Pass bar | Source |
| --- | --- | --- | --- |
| A1 | Exactly **one** `Surfaces.PageIntro` per destination, in the header block, **above** the first data row | 1 per screen, 15/15 | §1.1-3, §1.1-13 |
| A2 | Length on the screenshot at 360 dp | ≤ 2 lines, never 3; ≥ 13 of 15 screens at 1 line | §1.1-12, §1.1-14 |
| A3 | The line does not repeat the screen title or any visible column heading | 15/15 | §1.1-15 |
| A4 | Every destination named in a line is visible on that same screen (a tab, or a control on it) | 15/15 | R3, §1.1-2 |
| A5 | No count of a live collection ("thirteen feeds") | 15/15 | R5 |
| A6 | The line is a `Label`; no `SemanticProperties.Description` carries screen-level prose | 15/15 | §1.3-21, §1.1-7 |
| A7 | Text size Largest (Android **Settings → Display → Font size**, or `adb shell settings put system font_scale 1.3`), re-check the 13 screens | the line wraps; nothing clipped or overlapped | WCAG 1.4.4 |
| A8 | TalkBack: open a screen, swipe left-to-right once from the nav bar | the line is announced **before** the first data row, and is not announced twice | §1.3-21, §1.3-22 |
| A9 | Contrast of the line's colour on its surface | ≥ 4.5:1 (already measured 5.53:1 and 6.00:1 — re-measure only if the palette changes) | §1.3-23 |

Optional, one line of code per screen and worth it: set `SemanticProperties.HeadingLevel(Level1)` on the title `Label`,
so "what is this screen" is a jump target (§1.3-21).

### Gate B — cold read, 5 people, ~2 hours

**Who.** Five people who have not used the app. Not the author, not a developer who has read this document. A fan is
better than a non-fan for §3.3 (the jargon question *is* the audience question); a non-fan is better for the lines.

**How.** Phone in hand, one screen at a time, **in the app's own navigation order, starting from the app's first screen**.
No scrolling. Ten seconds to answer each question. Do not read the intro aloud and do not point at it.

**The four questions, asked of every screen:**

| Q | Question | What a correct answer sounds like (Season, after the rewrite) |
| --- | --- | --- |
| Q1 | "What is on this screen?" | "The season's races" — the content, not the title repeated |
| Q2 | "Where does this data come from, and which race or season is it for?" | "From the calendar (the app's data source); 2026" |
| Q3 | "What happens if you tap a race?" (only where an action exists) | "It replays that race and changes the timing screens" |
| Q4 | "Where would you go to see the full timing tower?" (the screen's named neighbour) | "Timing, under The lap in More" |

**Pass bar, per screen:**

- **Q1 and Q2: 5 of 5**, each within 10 s, without scrolling. One miss = a defect, not a re-test.
- **Q3: 4 of 5** where the screen has a stateful action (Season, Results, Timing, Archive, Paddock).
- **Q4: 3 of 5.** Navigation scent is weaker evidence than on-screen comprehension, and the label renames (§3.3) are
  a separate experiment; a Q4 miss is a finding to record, not a gate failure.

**Why those numbers.** n = 5 is NN/g's sample for finding problems qualitatively; a percentage would need 20–30
(§1.4-25). So the bar is deliberately written as *"no participant fails Q1/Q2"* — a defect detector — and not as a
success rate. `[OPINION, informed by §1.4-25]`

**Run it twice.** Once with the current fifteen lines, once after the rewrites. The comparison is the only evidence that
the lines did anything; the comprehension case study in §1.4-24 moved recall 33 % → 65 % on the same questions, which
is the size of effect this instrument can see.

**Cost.** 5 people × 20 min + 30 min setup + 45 min analysis ≈ **3 hours**, once per release. Gate A is 15 minutes per
build.

---

## 5. What I would drop from the literature

Each of these is a real recommendation from a primary source that does **not** survive this app's constraints (no
onboarding, 12 pt floor, one-handed phone, must work for screen readers) or its audience.

1. **An onboarding flow / coach marks / card carousel.** The app has none, and the evidence says keep it that way:
   tutorials produced 91 % vs 94 % success (n.s.) and *worse* perceived ease (4.92 vs 5.49, p = 0.047) (§1.1-8); HIG
   wants onboarding "fast, fun, and optional", ideally none (§1.1-10). Dropped permanently, not deferred.
2. **Tooltips and hover.** No hover exists on a phone; NN/g states tooltips "are not normally available on
   touchscreens", and warns against putting "information that is vital to task completion" behind one (§1.3). Dropped.
3. **An info ("?" / "i") affordance per screen.** It hides the one sentence behind a tap, needs the reader to already
   suspect they need it, and adds a second thing to make accessible. The always-visible `Label` satisfies WCAG 3.3.2's
   "persistently available" without a control (§1.1-5, §1.1-9). Dropped for data screens; keep the pattern only where
   the text is long and optional (none today).
4. **`SemanticProperties.Description` as the home for the explanation.** It is invisible to sighted users (fails the
   spirit of §1.1-7), it is the *name* rather than a description in MAUI (§1.3-21), it suppresses `Label.Text` on the
   same element, and on iOS it makes children unreachable. Dropped — except where it already does the right job:
   summarising a *row* into one `AccessibleText`.
5. **SUS (and NPS) as the acceptance instrument.** Needs n ≥ 20–30 for a number to mean anything (§1.4-25); tells you
   nothing about which line failed. Dropped. Keep SEQ as a one-question add-on if a task test is run anyway.
6. **An 8th-grade reading level / a plain-language rewrite of domain terms.** It fights §1.2-17: for an enthusiast
   audience NN/g says use the field's own vocabulary. Dropped as a gate. Keep as a check for *non-domain* words only
   ("at a glance", "dossier", "the record book" are editorial choices, not F1 terms).
7. **Subtitles under the tab-bar labels.** The platform tab bar renders an icon and one label; there is no subtitle slot
   on iOS or Android, and the app uses that tab bar unchanged. The explanation must live on the screen the tab opens
   (§1.3 table). Dropped as an option.
8. **A glossary screen or an "About this app" page.** A second place that explains is a place the reader has to know
   about; reactive help "is rarely consumed" (§1.1-9). One line where the confusion happens beats one page nobody
   opens. Dropped.
9. **A first-run banner or "What's new" modal.** Push revelation; ignored, and it would be the only chrome in an app
   that currently has none (§1.1-9). Dropped.
10. **Repeating the title in the line, in any form.** "News: headlines from…", "Facts: one world champion…" — the noun
    is already above it. §1.1-15. Dropped, and it is enforceable as check A3.
11. **Two-line lines everywhere.** The instinct after reading §1.1-3 is "more detail = more scent". WCAG's own wording
    forbids it: "Too much information or instruction can be just as harmful as too little" (§1.1-5), and attention
    below the fold collapses (§1.1-13). One line, with no exceptions among the thirteen (§3.2).

**What I would keep that the app does not yet do:** `SemanticProperties.HeadingLevel` on each screen's title (§1.3-21),
and a real overflow menu on `Facts` so its line does not have to enumerate its own toolbar (§2-8).

---

## 6. Contradictions and disputes in the literature

1. **"Avoid jargon" vs "use the specialist term".** Two NN/g articles pull opposite ways: the technical-jargon article's
   headline advice is to avoid jargon; the comprehension guidance says an enthusiast audience should get the field's
   terminology. *Resolution:* the jargon article's own decision tree resolves it — avoid the term only when the audience
   is mixed **and** the term is not important. Recorded, not silently resolved, because for "Pit wall"/"Facts" the
   "audience is mixed" premise is exactly what is untested (§7).
2. **"Instructions may be available on request" vs "never hide vital information".** WCAG 3.3.2's Understanding doc
   explicitly allows labels/instructions "available on request" in some cases (a toolbar combobox's label on focus); the
   tooltip guidance says vital information must never live in a disappearing affordance. *Resolution:* the allowance is
   for *identifying a control*, not for *orienting a reader* to a screen. This document follows the stricter reading.
3. **Labels may be one character (WCAG 2.4.6) vs "every screen gets a sentence" (the app's rule).** Not a real conflict:
   2.4.6 governs the label, the app's rule governs the relation between screens. But it does mean the sentence is a
   *design* decision supported by information-scent research, not a conformance requirement. Do not claim WCAG requires
   `PageIntro`.
4. **The app's own three vocabularies.** The desktop flyout calls the Pit wall group **Live**; the phone tab calls the
   same screen **Pit wall**; the Timing screen's own in-page title is **Live timing**. Three names for one session view.
   This is an internal contradiction the evidence (§1.1-1, §1.2-16) says is expensive, and it is cheaper to fix by
   renaming than by explaining.

---

## 7. Missing evidence (be honest about these)

1. **No study measures a persistent one-line subtitle on a *data* screen against no subtitle.** The support is
   information scent applied to navigation labels (§1.1-1, §1.1-3), WCAG's persistence rule (§1.1-5), and the
   above-the-fold data (§1.1-13). The pattern is well-founded by analogy, **not** by a direct trial.
2. **No evidence that a 12 pt secondary line *above* a table reduces data reading.** It clearly costs vertical space
   (≈ 48 dp of ~800 dp on a phone, `[INFERENCE]`), and the current three-line versions cost roughly 4 % of the screen.
   Whether that trade is worth it is not measured anywhere I could find — and it is measurable here (Gate B, plus one
   A/B on the three longest screens).
3. **Whether F1 fans know "pit wall" and "paddock" as *screen names*.** No data. NN/g's advice is to find out from your
   audience by testing, not by reasoning (§1.2-16: "If you haven't tested or investigated your jargon words, don't
   assume people will know what they mean"). The renames in §3.3 are therefore hypotheses with a cheap test: one
   first-click question, five people, ten minutes.
4. **Material Design 3 could not be verified.** `m3.material.io` and `m2.material.io` are client-rendered; direct fetch
   returned a JavaScript shell, and the search index exposed only component anatomy ("Supporting text (optional)"), not
   guidance text. **No claim in this document rests on Material guidance.** The Google-owned sources used instead are
   `developer.android.com` (text contrast, touch targets, content descriptions), which are server-rendered and quoted
   above.
5. **The SUS "68" threshold** is widely cited but I did not find it in a primary source; do not repeat it as fact (§1.5).
6. **The exact set of tests and screenshot names containing "Pit wall" / "facts".** I read `docs/deploy/ui-tests.md` and
   quoted what it states; a grep (`rg -l "Pit wall"`) would settle it, but no shell was available in this session. The
   cost estimate in §3.3 is therefore a floor, not a total.
7. **Whether `Facts`' four toolbar items overflow at 360 dp.** `docs/deploy/ui-tests.md` records "three toolbar items
   still fit" (`96-facts-toolbar.jpg`), which predates `Regulations`. Unverified on a device.
8. **TalkBack order and announcements are unverified** — `docs/deploy/ui-tests.md` already lists this as an open
   question, and Gate A's A8 check depends on it.

---

## 8. Sources

**Kept (used as evidence above):**

- *Information Scent: How Users Decide Where to Go Next* — https://www.nngroup.com/articles/information-scent/ — the
  single most load-bearing source: labels decide clicks, context is weaker on phones, adjunct text adds scent.
- *Progressive Disclosure* — https://www.nngroup.com/articles/progressive-disclosure/ — the two-level limit and the
  "label the progression" rule that justifies the grouped `More`.
- *Mobile Tutorials: Wasted Effort or Efficiency Boost?* — https://www.nngroup.com/articles/mobile-tutorials/ — the only
  controlled numbers in this space (n=70, 91 %/94 %, SEQ 4.92/5.49).
- *Onboarding Tutorials vs. Contextual Help* — https://www.nngroup.com/articles/onboarding-tutorials/ — push vs pull,
  and why the app's always-visible line is the pull variant.
- *Help and Documentation (Heuristic #10)* — https://www.nngroup.com/articles/help-and-documentation/ — proactive vs
  reactive, push revelations ignored.
- *Designing Empty States in Complex Applications: 3 Guidelines* —
  https://www.nngroup.com/articles/empty-state-interface-design/ — in-context learning beats forced tutorials; a
  misleading empty state is harmful.
- *Dealing with Technical or Professional Jargon* — https://www.nngroup.com/articles/technical-jargon/ — the decision
  tree used in §3.3.
- *Legibility, Readability, and Comprehension* — https://www.nngroup.com/articles/legibility-readability-comprehension/
  — the enthusiast-audience exception, mobile comprehension, and how to test comprehension.
- *How Little Do Users Read?* — https://www.nngroup.com/articles/how-little-do-users-read/ — 20–28 %.
- *Scrolling and Attention* — https://www.nngroup.com/articles/scrolling-and-attention/ — 57 % / 74 % above the fold.
- *Reduce Redundancy* — https://www.nngroup.com/articles/reduce-redundancydecrease-duplicated-design-decisions/ — the
  anti-title-repetition rule.
- *Tooltip Guidelines* — https://www.nngroup.com/articles/tooltip-guidelines/ — no tooltips on touch; never vital
  information.
- *Beyond the NPS: SUS, NASA-TLX, SEQ* — https://www.nngroup.com/articles/measuring-perceived-usability/ — the n≥20–30
  rule that rules out SUS here.
- *5-Second Usability Test* (video) — https://www.nngroup.com/videos/5-second-usability-test/ — paired with the 2023
  critique so the claim is not over-stated.
- *Cognitive abilities and visual complexity impact first impressions in five-second testing* —
  https://doi.org/10.1080/0144929X.2023.2272747 — abstract only; used solely to mark the 5-second rule as contested.
- *SUS: A "Quick and Dirty" Usability Scale* (Brooke 1996) —
  https://hci-studies.org/methods-and-measures/downloads/SUS_Brooke1996.pdf — the instrument's primary description.
- WCAG 2.2 — https://www.w3.org/TR/WCAG22/ ; Understanding 3.3.2
  https://www.w3.org/WAI/WCAG22/Understanding/labels-or-instructions ; 2.4.6
  https://www.w3.org/WAI/WCAG22/Understanding/headings-and-labels.html ; 2.5.3
  https://www.w3.org/WAI/WCAG22/Understanding/label-in-name.html ; 1.4.4
  https://www.w3.org/WAI/WCAG22/Understanding/resize-text.html — normative and conformance requirements.
- Apple HIG *Onboarding* — https://developer.apple.com/design/human-interface-guidelines/onboarding (markdown:
  `…/onboarding.md`) — optional onboarding, context-specific tips near the area.
- Apple HIG *Accessibility* — https://developer.apple.com/design/human-interface-guidelines/accessibility — type
  minimums, 200 % text, contrast.
- Microsoft Learn, *.NET MAUI semantic properties* —
  https://learn.microsoft.com/en-us/dotnet/maui/fundamentals/accessibility — `Description` semantics and the three
  warnings that decide where the line may live.
- Android, *Increase text visibility* — https://developer.android.com/guide/topics/ui/accessibility/apps — contrast,
  48 dp targets, "convey the purpose… not the visual details", no redundant descriptions.

**Rejected / deprioritised:**

- Material Design 3 (`m3.material.io`, `m2.material.io`) — client-rendered; could not fetch the guidance text. Not used.
- `appguidelines.com`, `miniring.gitbook.io`, the Japanese HIG translation — third-party mirrors of Apple's HIG; the
  `.md` endpoint on developer.apple.com is the primary source, so the mirrors were dropped.
- Blog/SEO summaries of NN/g ("insideuxdesign.com", "sanjayshrestha.com", "geeetansh.com", "uxportfolio.cc",
  "lainagency.com") — discovery only; every claim above is quoted from the publisher's own page instead.
- `usability.gov`, `measuringu.com`, `optimalworkshop.com`, `userinterviews.com`, `lyssna.com` — useful practitioner
  descriptions of first-click/SEQ, but secondary; cited only inside the instruments table where no primary page exists
  (and the SEQ benchmark is marked as a secondary-source figure).
- 2003–2004 NN/g articles on information foraging — superseded by the 2020 information-scent article that cites them.

---

## 9. Next steps (the smallest set that would settle the open questions)

1. **Land the thirteen lines** in §3.2 (one commit, one string each, no renames), then run Gate A. The Season line is
   the only one that is currently *wrong*, so it is the one to do first.
2. **Run Gate B once with the current lines** before changing them, or there is no before/after. Five people, twenty
   minutes, the four questions.
3. **Test the two renames as a first-click question, not as an opinion**: show the five tab labels and ask "where would
   you go to see the live timing?" — five people, ten minutes. Rename **Pit wall → Live** if it wins; the cost is one
   test string and three screenshot names if the route id stays `pitwall`.
4. **Fix the two controls the lines are compensating for**: an overflow on `Facts` (so its line can be one sentence) and
   a real link from `Paddock`'s dossier to the driver's career (so no line has to name an unreachable screen).
5. **Add `SemanticProperties.HeadingLevel(Level1)`** to each screen's title — one line per page, and the only
   screen-reader improvement this research found that the app does not already do.

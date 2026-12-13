# Journey 1: replay navigation baseline and Spec Kit pilot

**2026-12-06 · baseline `faa6c815452b6095c744bfcc96d1d4c0b34a3c22`.** Device baseline and isolated tooling pilot completed; positive replay and independent review are separate gates. No fix is implied.

## What the devices showed

Fresh exports of the pinned commit built on Windows (`net11.0-windows10.0.19041.0`, Debug unpackaged) and Android (`net11.0-android`, Release signed) with zero warnings/errors. The worker used Windows WinCore native input on a 1440×753 window and Android 16 ADB native input (~411 dp, default text, gesture navigation). Neither run used route jumps or simulated data.

| Check | Observed on the pinned build |
| --- | --- |
| Weekend to Results | Abu Dhabi Qualifying was on the timetable; tapping it did not open Results. The user had to open Results separately. Qualifying was its default; that wasn't a context handoff. Windows required an unlabeled, icon-only tab to reach Results; the native tree exposed a generic `NavigationViewItem` name. |
| Request replay | No classification was shown. Pressing **Replay this session** kept the user on Results and claimed that Timing and Track now followed Qualifying. |
| Verify actual replay | Timing on both builds showed an empty `no data · Qualifying` tower. The displayed `204` was the app's “car 44 completed no full lap in the outline window” outcome, not a measured HTTP response. It doesn't establish that all qualifying data is absent. |
| Check the map | Track opened with a real Melbourne outline. Selecting Yas Marina returned a visible 404, left `loading circuit...` on screen, and retained Melbourne's photo and credit. No valid Yas Marina markers were observed. |
| Android return | The Season tab **did switch successfully** from pushed Weekend; More returned to its preserved Weekend stack. The historical inert-tab issue did not reproduce on that combination. Native toolbar Up, system Back and edge Back from the selected pushed pages returned to More. This doesn't prove focus restoration or behavior on every pushed page. |
| Windows return | Timing was a root; no visible or exposed Back control. Alt+Left moved focus, not the page. That is not evidence about nested Windows Back. The closed Results picker text was clipped in the tested window. |

**Still unproven:** successful switch to a different replay with matching moving markers; usable geometry for a chosen historical qualifying session; native return focus/scroll; Windows keyboard-only, TalkBack and Narrator journeys; compact/large-text cases; and iOS. An anonymous 200 from `/meetings?year=2026` did not prove classification or replay-window coverage. For the positive gate, choose a completed recorded session with a verified usable window and matching geometry, then check data availability separately from navigation. Do not retry around provider gates or invent frames.

Build logs and screen/tree evidence were retained locally in `%LOCALAPPDATA%/Temp/f1-t8-faa6c81.vSRz1q/` (`windows-06-replay`, `windows-11-timing`, `android-12-replay-status`, `android-14-timing`, `android-20-yasmarina`, among others). No NUnit UI suite was run for this baseline.

## Spec Kit: what actually ran

- Official [pinned Spec Kit source](https://github.com/github/spec-kit/tree/be0c8d65066b576ddf734ea7a58db0b45c0e0b0f), CLI `1.4.9.dev0`, installed only into a disposable Python venv. `specify init --here --integration pi --script py --non-interactive` succeeded there, generating **9 Pi prompts and 28 `.specify` files**. No global installation, product checkout scaffolding or git commits.
- The worker applied the generated Specify prompt manually and ran its bundled template resolver. This was **not** a Pi slash invocation or a nested agent run. It produced one draft story, Given/When/Then scenarios and a requirements self-check. The separate checklist helper exited 1 because it requires `plan.md`; no plan or tasks phase was run.
- One cold run measured ~78.5 s of setup commands and 37 scaffold files. This is measured pilot overhead, not a side-by-side productivity benchmark. Raw workspace, draft and logs: `%LOCALAPPDATA%/Temp/f1-speckit-be0c8d6.1wGw08/` (`workspace/specs/001-handoff-recorded-replay/spec.md`, `logs/cli-init.log`, `logs/checklist-prerequisites.log`).

**Recommendation:** don't adopt Spec Kit in this repo for one journey. Borrow the acceptance format in the existing design docs. The pilot did not test plan-to-task traceability and cannot replace native UI evidence.

## Draft design checkpoint (not approved)

**Preferred:** keep the existing phone tabs and Windows flyout; add links in context between existing screens. This addresses the measured failed handoff without a new root or another taxonomy. A unified race/session hub could simplify the entire race-day experience later, but it would move more destinations at once and lacks first-use evidence. Changing labels alone would not pass the observed journey.

```text
Weekend / Qualifying → View results → Results / same session
                                     → Replay this session → Loading / Recorded / Unavailable
                                               → View replay timing or matching track
On a contextual visit: Back → same Results → same Weekend row
```

Proposed acceptance: (1) Results opens for the selected slot with no second selection and no implicit replay. (2) Classification availability is independent of replay. A loading or failed request must not relabel old frames, display old art/credit for a new circuit, or leave a terminal error looking like loading. (3) Verified recorded frames and geometry belong to the selected session/circuit; otherwise show a clear unavailable or outline-only state. (4) Contextual visits return in two native Back actions, preserving selection and usable focus; switching tabs is not Back. (5) Controls and status are visible and spoken, distinguishable without guessing icon positions. Refine route identity and replay/atlas separation in independent review before implementing.

### Independent review · completed on retry

The first reviewer hit the provider's Subscription Sharing limit. The retry completed without rerunning the device or pilot stages and endorsed the smaller contextual approach, with these constraints:

- **Truth before shortcuts.** Make replay status distinguish requested, loading, loaded, ended, and failed. On a switch clear the visible timing rows and any stale driver metadata, not just the snapshot store. The existing Season replay wording has the same premature success claim; correct that without expanding Season navigation.
- **Preserve session identity and existing roots.** Pass the actual `WeekendSchedule` and `SessionSlot`, including a nullable session key. Do not join on label, picker index or provider round. Load Results once on entry; discard stale completions. A keyless slot may explain the timetable but must not trigger telemetry. Results, Timing, and Track are registered as singletons today; a contextual push needs separate page/selection state without starting another replay runner or reusing the root page instance.
- **Use the loaded replay's own geometry.** When showing recorded markers, use the outline that frames were projected against, not an atlas outline picked by venue or requested race key. Keep the atlas independently browsable. When a selection fails, clear nonmatching imagery/credit and redraw with the settled status. Do not describe the tower's driver-number ordering as official race order.
- **Positive evidence remains a release gate.** Find an anonymously available completed session with a verified outline and recorded movement. Require zero reselections, zero false success or stale rows/markers, two native Back actions to the origin, and named operable controls. Android and Windows are the proposed minimum; if this slice ships on iPhone, verify it there before release.

**Next decision:** keep the first slice Weekend-only, or add an explicit Season race-details entry at the same time. The reviewer recommends Weekend-only, with Season replay copy corrected wherever it shares the false status. No navigation code changed.

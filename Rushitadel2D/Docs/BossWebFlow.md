# Boss completion and Player Web — 2026-12-08

After final XP and earned augments are resolved, defeating a boss now enters a saved Player Web reward step before choosing the next theme (or showing the ending for stage 3). Normal rounds still advance automatically. `CampaignState.pendingBossWeb` is backward-compatible with older JSON saves (defaults to false). `FinishBossWeb` is guarded against duplicate calls; `Depart` cannot bypass a pending Web reward.

The screen fades and rises 16 UI units over 0.3 seconds after a 0.12-second pause, using unscaled time. Only initial entry animates; selection and purchase redraws preserve the current pan. The viewport now has enough bottom padding to put the start node exactly at its centre. The reset button recentres it. Icons keep their aspect ratio, with matching polygon frames and fills. Instructions are shortened, and node details and purchase actions share a consistent right column.

Purchases in the post-boss reward step are saved immediately at the safe checkpoint. Combat-time Web purchases retain the existing next-safe-checkpoint behaviour. Pausing or reopening a saved pending reward does not grant another boss reward.

Validation: `WebFlowValidation.Run` reproduced eight failures before the change. Final Unity play-mode run passed 20 assertions for stage 1 and stage 3: boss reward entry, waiting for player input, single boss credit, exact centring, pan retention, purchase and duplicate prevention, persisted ownership, actual scene reload/continue, next-theme and ending destinations. These controlled flow tests suppress the boss XP drop to isolate the separately existing augment flow; they are not full difficulty playthroughs.

Screenshots and logs: `C:/Users/doun0/OneDrive/Documents/ChatGPT/창동/web-flow-20261208/final/`.

# Editor Play-mode lifecycle checks

Current room **CAPTURE-BINDING-v33**, original arena **LIGHT-v11**. No new human test or game build is required for this Editor-only slice. Current player receipts remain valid. Bora explicitly permits continued work while manual checks remain pending; they are not marked passed.

The repeatable batch fixture enters/exits real Play mode four times: domain reload on and off, leaving both a survivor CCTV view and eliminated first-person spectating active. Scene reload remains enabled. Spectator cycles additionally use the delayed transport preset. The fixture launches three hidden clients through the menu's shared guarded launcher, refuses duplicates, and checks one camera/listener/owner/world/voice context. It checks process cleanup, static run/network cleanup, driver-constructor reset and pre-Play volume/pointer restoration. It never enables a microphone.

The station uses an owner interaction. Capture/rescue/elimination are server-side setup through existing methods; this fixture does not replace owner combat/rescue coverage. An untracked fixture-owned game sentinel must survive launcher cleanup. Settings changes stay in an isolated copy and their original bytes are restored. The wrapper refuses the source checkout or a copy with `.git`, checks process identity during watchdog cleanup, and rejects C# warnings/errors. The normal menu still opens three visible game clients; test clients are hidden.

To repeat the engineering check, with current source and matching development build already copied into a closed isolated validation project:

1. Keep your regular Unity checkout separate. Do not run this against it.
2. From the source project's folder, run `.\Scripts\Test-EditorLifecycle.ps1 -ValidationProject "C:\path\to\isolated-copy"`.
3. Wait for four cycle lines and `PASS cycles=4 checks=108`, plus Editor exit 0 and preserved settings. No primary Editor settings change is needed.

Selected run: **108 project assertions passed, no C# warnings/errors, Editor exit 0**. It also emitted **three Unity Search indexing ArgumentOutOfRangeExceptions** with stacks in `UnityEditor.Search.SearchDatabase`. These exact engine exceptions are captured separately; unexpected other Error/Exception/Assert logs fail the fixture. This is **not an error-free Editor run**, a resolved engine issue or a new interactive/human acceptance claim. Full stacks and earlier fixture corrections are retained in [evidence](Verification/EditorPlayLifecycleEvidence.txt).

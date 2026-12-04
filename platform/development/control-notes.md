# CONTROL notes

Facts and decisions Martin has given in CONTROL sessions for this repository, newest last.
A note here is something to check, not a rule. Rule text (`CLAUDE.md`, `AGENTS.md`, guardrails,
skills) changes only once Martin approves its exact wording.

## 2026-11-13

- The agentic-dev-team reference belongs to the plugin repository, not to this one: "the
  refernce is for the plugin repo not this one". It is recorded in
  `NKDAEngineering-Delivery/docs/notes/martin-notes.md`.
- Approved both plugin plans: "both proposals are aprov9ed". The evidence behind them is in
  `platform/development/plugin-augmentation-assessment.md`.
  - **nkda-engineering-delivery:**
    1. the plugin fits this repo (P1–P4, P11);
    2. this repo writes `definition-of-workflow.md` and `.json`, and creates the missing labels
       `in-progress`, `class-c-approved` and `evidence-waived`;
    3. grooming runs through the plugin while this repo's groom and deliver workflows remain;
    4. P5–P10, P12, P13 move the delivery mechanics in, and this repo keeps its rules as data;
    5. ADR-0034's standing authorisation is amended to cover the plugin, and then the two backlog
       workflows retire.
  - **nkda-engineering-practice:** a new plugin in the NKDAEngineering-Delivery marketplace:
    1. scaffold with tests and evals (P14);
    2. `definition-of-practice.json` (P15);
    3. fix the class-level TestCategory contradiction, the per-file commits in the testcategory
       workflow and the archcheck revert risk;
    4. move the 25 items that go as they are;
    5. split and move the other 46;
    6. this repo is its first user.
  - The two plugins don't depend on each other. Plugin changes go to the plugin repo's session
    (its PROMPTS.md prompt 2).
- This repo's Definition of Workflow has a full end-to-end test, like ADMT's. It also has a
  feature comparison with ADMT, so that we don't repeat its mistakes or miss its features: "DOW
  for this repo also has a full end to end test like ADMT, but alkso has a feature comparison to
  ADMT to ensure that we dont repeate mistakes or miss featiures."
- Every skill is named in the screaming-architecture style, so that its name says what it does for
  the work, not which technique or tool it uses: "Can you ensure that you use a screaming
  archtecture naming for all skills?"
- **Decision:** class-level `[TestCategory]` tags on test classes are kept ("They should be
  kept"). `docs/testing-guide.md:84` is right; the testcategory workflow must stop deleting them.
- **Fact:** the TFS connector uses the TFS Object Model, and supports old TFS with no minimum
  version. On TFS, a capability is implemented as far as the Object Model supports it, and no
  further: "the TFS bits are to uyse the Obejct Model and support old TFS with no minimum. SO the
  TFS capacity gap can only be closed to the point that the TFS Object Model supports". So the TFS
  exemption applies where the Object Model does not expose a capability.
- A state is a stage that every item is expected to move through. Blocked is never a state; it is
  a tag. Martin asked whether ready is a tag too, and said this needs assessing in collaboration
  with the other CONTROL sessions: "blocked should never be a state... states are things that
  every item is ecpected to move through. blocked is a tag? As is ready? (This needs assessed and
  colaboration form otehr CONTROLS".
- **Instruction:** Python is never used, at any level: no Python file, script, CI step, tool or
  dependency. "At no point on any level should python ever be used." He asked for it to be locked
  down, so it must be enforced by a hook and a CI check, each with a test.
- **Correction to the instruction above:** Spec Kit and every other plugin are left as they are,
  along with what they do, including any Python they use. The rule is that the agent never creates
  Python: "Leave Spec Kit and any other plugin along with what it does. YOU are never to create any
  python".
- **Fact:** this repo's backlog is stored in GitHub issues: "In this repo we are storing teh
  backlog in github issues". Backlog Items drafted in a markdown file (such as N1–N3 in
  `engagement-gap-analysis.md`) belong there as issues, not in the repo.

## 2026-11-14

- **Instruction:** in `main.yml`, only changes that affect the product build or publish a version.
  Changing a workflow or the agent files must not build or publish one: "only the things that
  adffect teh product result in a new version of the product? So when w cahnge teh workflow or
  update the agent bits there should not be a publiched or built version".
- **Decision:** no deliberate CI run to prove that the "Build and Test" failure step fires when
  change detection fails (PR #186). The step is accepted on review: "No, leave it".

## 2026-11-16

- The full end-to-end proof is a real migration, and it covers at least two paths: REST → REST
  (the AzureDevOpsServices connector at both ends), and Object Model → REST (the
  TeamFoundationServer connector reading through the TFS Object Model, writing through REST).
  Azure DevOps Services is always used as both source and target, including for the Object Model
  path: "We also need at least: 1) REST -> REST 2) ObjectModel -> REST. Its ok to always use ADO
  Service as teh soruce and targets".
- #220 (Object Model → REST live scenario) is the most important item; it was created as the
  missing end-to-end item.
- Rulings on the #220 pre-start (blocked) questions:
  - Shape: #220 depends on #169 (one TFS → ADO job across both agents) and keeps a single migrate
    scenario file. It is not split into two sequential scenario files.
  - Per-run projects: #220 builds the minimal create, seed and clean-up of its own
    `adpe2e-<issue>-<slot>` projects; #176 later moves the other scenarios onto it.
  - TFS auth: the Object Model export signs in with the `az login` / CI federated-identity bearer
    token, as REST does; connector support for that is checked within #220.
- Ruling on Decision #192 (blocks #169, and so #220): option A. One TFS → Azure DevOps job carries
  per-phase connector demand, and the Control Plane re-routes that same job between capable
  agents phase by phase. The package is the hand-off, and the operator sees one job ID and status.
- Martin said #169 must be started, since #220 depends on it.
- Ruling on how the new Ready rule (two scenario lines) applies: "Hold all ready verdicts". No item
  moves to `ready` until the Object Model → REST scenario exists and the item names its two
  scenarios. That holds the sub-issue verdicts 200, 202, 204, 206, 207, 208, 212, 213 and 215.
  No-migration items are not exempted.
- **Correction:** Martin updated his Decision #192 ruling at 14:18 on 2026-11-16, replacing Option
  A (recorded above) with sub-jobs. A migration whose source and target need different
  connectors runs as one parent job with two child jobs on the same package: an Export child
  (source connector only) and an Import child (target connector only) that depends on it. The CLI
  splits the job; the Control Plane routes each child by its own connectors and only holds the
  Import child until the Export child completes. The operator sees one parent job ID. (Recorded as
  his ruling in the #192 comment of 2026-11-16 14:18; ADR-0035.)
- A delivery slice is only valid when it is a complete vertical slice of work that can be shipped
  to production and delivers value. #169's first pre-start proposal split one piece of work into
  three delivery slices: "Delivery slices are only valid when they are complete vertica lslices of
  work that can be shiopped to production and oproce value."
- **Decision (in CONTROL-HUB, replacing this repo's stricter slice rule):** one plugin-level rule
  for every repository. Every delivery slice is valuable on its own; a slice that only prepares for
  another is allowed only when shipping them together would fail, with the reason written on it.
  Martin: "Q2 A", choosing "Delivery Slices should be valuable on their own. The only time
  staggered delivery of value is allowed is if there would be some kind of failure if we don't",
  and "this should be plugin level stuff". Recorded in the Hub at
  `platform/development/decision-log/2026-11-16-preparing-slice-only-when-together-would-fail.md`.
- Martin approved applying the blocked sub-issue verdicts ("Yes, apply blocked"). Items 201, 203,
  205, 209, 210, 211, 214, 216, 217, 218 and 219 moved to `blocked` with their assessment comments.
  Decision #221 (what TFS "export comments" means: System.History mapping or an exemption) was
  raised for #217.

## 2026-11-17

- Martin set every open issue's GitHub Status to Backlog, except the ones being worked on ("mark all
  of my item as backlog, except for the ones we are currently working on"): 76 set; #169 (PR #222)
  and #175 (branch) left. CONTROL-ADMT was asked to do the same ("And tell CONTROL-ADMT to do the
  same").
- **Decision:** work kinds become custom GitHub Issue Types in the nkdAgility organisation,
  "Backlog Item" and "Decision" ("Custom types: Backlog Item and Decision"), replacing the
  `backlog-item` and `decision` labels. The rule wording, the workflow definition change and the
  plugin's choose-by-type storage still need Martin's approval of the exact wording.
- Martin created the types: "Product Backlog Item" and "Decision" ("done, types created (Product
  Backlog Item)"). The repo now offers Bug, Product Backlog Item and Decision; Task and Feature are
  no longer offered.
- **Decision:** Martin approved the Issue Type wording ("Approved"): a Product Backlog Item is an
  issue whose Issue Type is Product Backlog Item; a Decision is an issue whose Issue Type is
  Decision, holding no state; the workflow storage chooses work by Issue Type; every label check
  becomes a type check; the `backlog-item` and `decision` labels go once every open issue is typed.
  **Bugs flow the same way** as Product Backlog Items ("Bugs flow the same way"). CONTROL-ADMT was
  told to do the same ("and tell CONTROL-ADMT to do the same").
- Built: plugin bf6f9cf (storage.workTypes, Control: CONTROL-ADMP) and this repo 52305fe8 (the
  definition, templates, skills, workflows and consent-policy choose by Issue Type). All 78 open
  issues typed (62 Product Backlog Item, 16 Decision) and their backlog-item / decision labels
  removed. The labels themselves still exist on closed issues.

## 2026-11-18

- **Martin:** "Decisiuons hosuld NEVER be issues". CONTROL-ADMP had put the 16 open Decisions into
  the backlog by setting every open issue's Status to Backlog ("You fukcing chose to put them in
  theere"). GitHub's API cannot clear an issue's Status (setIssueStatus needs a status id), so they
  are still set. Where Decisions go instead is not yet decided.
- **Martin:** "The only think that goes in the fukcing backlog are fukcing wsork that needs done."
  The 16 Decision issues were 15 open questions Claude had raised for him and #192 (ruled; in
  ADR-0035). Martin: "Yes, delete them". Deleted.
- **Decision:** Martin approved ("sure go for it") the wording: "The backlog holds only work that
  needs to be done. When an item can't go ahead without Martin's answer, the session asks him in
  chat and tags the item `blocked`, keeping its state. His answer is recorded in the repo: an ADR
  when it is architectural, otherwise the notes file. The tag is then removed and the item is
  assessed again." `blocked` stays a hold tag (Martin: "Why would you remove a blocked tag?"); the
  blocked state, its Blocked and Unblocked gates, Decision issues and their template go.

## 2026-12-03

- **Decision:** in the product spec (`docs/specs/`), modules are not a system of their own: their
  rules go under the agent system. Martin: "module go under agent".
- **Decision:** Martin took these product choices ("Yes, all four"): lease expiry and reclaim is
  built (backlog item); azd, Container Apps, KEDA and Key Vault become one "Hosted deployment"
  backlog item, entitlements left out; a durable job store folds into that item; export writes
  `manifest.json` (schema version, tool version, created time, modules) and import checks the
  version.

## 2026-12-04

- **Decision:** Martin accepted four rulings ("accept all four"): the `/progress` and `/diagnostics`
  follow streams are removed (`/stream` is the one live stream), and the job read seam lists them
  until then; live-test cleanup deletes work items without purging the recycle bin, until a live
  run proves the purge works; on TFS, comments are the History entries of each revision, exported
  as comments; behaviour keyed on the environment name (`IsDevelopment()`) is allowed only in a
  host's startup code, for local-development conveniences.

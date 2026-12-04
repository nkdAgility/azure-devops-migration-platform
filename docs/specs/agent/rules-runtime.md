---
kind: rules
system: agent
prefix: AGT
---

# Agent rules: runtime targets

### R-AGT-046: Every net481 guard names its exemption or tracking item

Every `#if !NET481` in `src/` carries `// net481-exempt: ADR-0036 <category>` or `// net481-pending: #215`.

- **Why:** an unexplained guard hides a capability missing on the TFS agent.
- **Applies to:** `src/**`
- **Checked by:** `test:Net481GuardClauseTests.EveryNet481Guard_RecordsItsExemptionOrTrackingItem`
- **Source:** ADR-0036
- **See:** R-CON-010, R-CNX-001

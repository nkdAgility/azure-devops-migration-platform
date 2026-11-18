#requires -Version 7.0
# Martin, 2026-11-18: "Decisiuons hosuld NEVER be issues"; "The only think that goes in the fukcing
# backlog are fukcing wsork that needs done"; blocked is a hold tag ("Why would you remove a blocked
# tag?"). Approved wording ("sure go for it"): a question goes to Martin in chat, the item is tagged
# blocked and keeps its state, and his answer is recorded in the repo.
BeforeDiscovery {
    $script:surfaces = @(
        '.agents/skills/nkda-backlog-item-prestart/SKILL.md',
        '.agents/skills/nkda-backlog-item-create/SKILL.md',
        '.agents/workflows/nkda-backlog-groom-workflow.js',
        '.agents/workflows/nkda-backlog-deliver-workflow.js',
        '.agents/20-guardrails/workflow/backlog-item-workflow.md',
        '.agents/10-contracts/consent-policy.yaml',
        '.github/ISSUE_TEMPLATE/backlog-item.md',
        'platform/development/definition-of-workflow.md',
        'platform/development/definition-of-workflow.json'
    ) | ForEach-Object { @{ Path = $_ } }
}
BeforeAll {
    $script:repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
    function Read-RepoFile([string]$Rel) { Get-Content -Raw (Join-Path $script:repo $Rel) }
}

Describe 'Questions go to Martin, never into issues' {
    It 'blocked is a hold tag in the definition, not a state' {
        $def = Read-RepoFile 'platform/development/definition-of-workflow.json' | ConvertFrom-Json
        @($def.shifts | Where-Object { $_.from -eq 'blocked' -or $_.to -eq 'blocked' }) | Should -BeNullOrEmpty
        @($def.holds | ForEach-Object { $_.label }) | Should -Contain 'blocked'
    }
    It 'the definition carries the approved wording' {
        $md = (Read-RepoFile 'platform/development/definition-of-workflow.md') -replace '\s+', ' '
        $md | Should -Match ([regex]::Escape("The backlog holds only work that needs to be done. When an item can't go ahead without Martin's answer, the session asks him in chat and tags the item ``blocked``, keeping its state. His answer is recorded in the repo: an ADR when it is architectural, otherwise the notes file. The tag is then removed and the item is assessed again."))
    }
    It 'there is no Decision issue template' {
        Test-Path (Join-Path $script:repo '.github/ISSUE_TEMPLATE/decision.md') | Should -BeFalse
    }
    It '<Path> raises no Decision issue' -ForEach $script:surfaces {
        $t = Read-RepoFile $Path
        $t | Should -Not -Match '(?i)decision issue'
        $t | Should -Not -Match 'proposedDecisions|decisionsRaised|decisionsNeeded'
        $t | Should -Not -Match '(?i)(Issue Type is \*?Decision|type: "Decision"|\|Decision")'
        $t | Should -Not -Match '(?i)raise or reuse a Decision'
    }
    It 'a blocked verdict keeps the item in needs-assessment' {
        $row = ((Read-RepoFile '.agents/skills/nkda-backlog-item-prestart/SKILL.md') -split "`n") | Where-Object { $_ -match '^\| `blocked` \|' } | Select-Object -Last 1
        $row | Should -Not -BeNullOrEmpty
        $row | Should -Not -Match 'Remove `needs-assessment`'
        $row | Should -Match 'questionsForMartin'
    }
}

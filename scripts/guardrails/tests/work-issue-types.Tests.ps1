#requires -Version 7.0
# Martin, 2026-11-17: work kinds are GitHub Issue Types, not labels. A Product Backlog Item and a Bug
# are work and flow the same way; a Decision is an Issue Type and holds no state. Every label check
# for backlog-item or decision becomes a type check.
BeforeDiscovery {
    $script:repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
    $script:surfaces = @(
        '.agents/workflows/nkda-backlog-groom-workflow.js',
        '.agents/workflows/nkda-backlog-deliver-workflow.js',
        '.agents/10-contracts/consent-policy.yaml',
        '.agents/skills/nkda-backlog-item-prestart/SKILL.md',
        '.agents/skills/nkda-backlog-item-create/SKILL.md',
        'platform/development/definition-of-workflow.md',
        'platform/development/definition-of-workflow.json'
    ) | ForEach-Object { @{ Path = $_ } }
}
BeforeAll {
    $script:repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
    function Read-RepoFile([string]$Rel) { Get-Content -Raw (Join-Path $script:repo $Rel) }
}

Describe 'Work is chosen by Issue Type' {
    It 'the workflow definition lists Product Backlog Item and Bug as work types, with no work label' {
        $s = (Read-RepoFile 'platform/development/definition-of-workflow.json' | ConvertFrom-Json).storage
        @($s.workTypes) | Should -Be @('Product Backlog Item', 'Bug')
        $s.PSObject.Properties['workLabel'] | Should -BeNullOrEmpty
    }
    It 'the Backlog Item template sets the type Product Backlog Item and no backlog-item label' {
        $t = Read-RepoFile '.github/ISSUE_TEMPLATE/backlog-item.md'
        $t | Should -Match '(?m)^type:\s*"?Product Backlog Item"?\s*$'
        $t | Should -Not -Match 'labels:[^\n]*backlog-item'
    }
    It 'the Decision template sets the type Decision and no decision label' {
        $t = Read-RepoFile '.github/ISSUE_TEMPLATE/decision.md'
        $t | Should -Match '(?m)^type:\s*"?Decision"?\s*$'
        $t | Should -Not -Match 'labels:[^\n]*decision'
    }
    It '<Path> checks no backlog-item or decision label' -ForEach $script:surfaces {
        $text = Read-RepoFile $Path
        $text | Should -Not -Match '(?i)(label(l?ed|s)?|--label)[^\n]{0,40}\bbacklog-item\b(?!\.md)'
        $text | Should -Not -Match '(?i)labels=[^\s"]*backlog-item'
        $text | Should -Not -Match '(?i)(label(l?ed)?|--label)\s+`?decision`?\b'
        $text | Should -Not -Match '(?i)`(backlog-item|decision)`\s+labels?\b'
        $text | Should -Not -Match '"workLabel"'
    }
}

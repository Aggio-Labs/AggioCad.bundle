# The rules of PSScriptAnalyzer (https://github.com/PowerShell/PSScriptAnalyzer) every
# PowerShell script of Aggio Labs follows. The rule is conventions/PowerShell.md of
# Aggio-Labs/.github, and this file lives there: each repository keeps an exact copy in
# .github/linters, never edited apart.
@{
    Severity     = @('Error', 'Warning', 'Information')

    # A build script speaks to the person who runs it: Write-Host is its voice.
    ExcludeRules = @('PSAvoidUsingWriteHost')

    Rules        = @{
        PSPlaceOpenBrace           = @{ Enable = $true; OnSameLine = $true; NewLineAfter = $true; IgnoreOneLineBlock = $true }
        PSPlaceCloseBrace          = @{ Enable = $true; NewLineAfter = $false; IgnoreOneLineBlock = $true; NoEmptyLineBefore = $false }
        PSUseConsistentIndentation = @{ Enable = $true; IndentationSize = 4; Kind = 'space'; PipelineIndentation = 'IncreaseIndentationForFirstPipeline' }
        PSUseConsistentWhitespace  = @{ Enable = $true; CheckOpenBrace = $true; CheckOpenParen = $true; CheckOperator = $true; CheckSeparator = $true; CheckInnerBrace = $true; CheckPipe = $true; IgnoreAssignmentOperatorInsideHashTable = $true }
        PSAlignAssignmentStatement = @{ Enable = $true; CheckHashtable = $true }
        PSUseCorrectCasing         = @{ Enable = $true }
        PSAvoidUsingCmdletAliases  = @{ Enable = $true }
        PSProvideCommentHelp       = @{ Enable = $true; ExportedOnly = $false; BlockComment = $true; Placement = 'before' }
    }
}

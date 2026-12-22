# Failing-first checks for 6763-style shipment cancellation email on 7546.
# Exit 1 until the cancellation script, template, and hook binding exist.

$ErrorActionPreference = "Stop"
$root = "c:\Users\bstevens\AI\Cursor\7546"
$scriptPath = Join-Path $root "GAB_7546_ShippingCancelledEmail.g2u"
$templatePath = Join-Path $root "GAB_7546_DefaultCancelledEmail.txt"
$gasScript = "C:\Apps\Global\PLUGINS\GAB\GAS\GAB_7546_ShippingCancelledEmail.g2u"
$gasTemplate = "C:\Apps\Global\PLUGINS\GAB\GAS\GAB_7546_DefaultCancelledEmail.txt"
$fail = @()

function Need([string]$label, [bool]$ok) {
    if ($ok) { Write-Host "PASS  $label" }
    else { Write-Host "FAIL  $label"; $script:fail += $label }
}

Need "cancellation script exists" (Test-Path -LiteralPath $scriptPath)
Need "cancelled email template exists" (Test-Path -LiteralPath $templatePath)

$src = ""
if (Test-Path -LiteralPath $scriptPath) {
    $src = Get-Content -LiteralPath $scriptPath -Raw
}

Need "reads packing list from V.Passed.000003" ($src -match "V\.Passed\.000003")
Need "guards packing list with PassedExists" ($src -match 'PassedExists\("000003"')
Need "uses 7546 cancelled template name" ($src -match "GAB_7546_DefaultCancelledEmail\.txt")
Need "reads shipment header view" ($src -match "V_SHIPMENT_HEADER")
Need "reads shipment billto view" ($src -match "V_SHIPMENT_BILLTO")
Need "looks up salesperson email" ($src -match "V_SALESPERSONS")
Need "replaces packing list wildcard" ($src -match "%PACKINGLIST%")
Need "replaces customer PO wildcard" ($src -match "%CUSTOMERPO%")
Need "replaces contact name wildcard" ($src -match "%CONTACTNAME%")
Need "queues Courier message" ($src -match "F\.Global\.Messaging\.QueueMessage")
Need "cancellation calling program GAB_7546_C" ($src -match "GAB_7546_C")
Need "does not attach packing list PDF" (-not ($src -match "SaveReport"))
Need "does not cancel the delete" (-not ($src -match "V\.Passed\.Cancel"))
Need "hook script avoids Msgbox" (-not ($src -match "F\.Intrinsic\.UI\.Msgbox"))
Need "reads 7546 send-email registry flag" ($src -match 'Registry\.ReadValue\([^)]*"7546",7546,4000,5')
Need "skips cancellation when send-email flag is off" ($src -match 'sNotifyFlag' -and $src -match 'send email flag')

if (Test-Path -LiteralPath $templatePath) {
    $tpl = Get-Content -LiteralPath $templatePath -Raw
    Need "cancelled template has subject delimiter" ($tpl -match "\*!\*")
    Need "cancelled template has packing list wildcard" ($tpl -match "%PACKINGLIST%")
    Need "cancelled template says cancelled" ($tpl -match "cancelled")
}

Need "GAS cancellation script deployed" (Test-Path -LiteralPath $gasScript)
Need "GAS cancelled template deployed" (Test-Path -LiteralPath $gasTemplate)

if ($fail.Count -gt 0) {
    Write-Host ""
    Write-Host ("FAILED " + $fail.Count + " check(s)")
    exit 1
}
Write-Host ""
Write-Host "ALL CHECKS PASSED"
exit 0

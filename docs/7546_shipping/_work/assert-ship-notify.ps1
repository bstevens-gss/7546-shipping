# Failing-first checks for CPS Quote 16274 Load Planning shipment notification.
# Exit 1 until the Load Planning script and 7546 template contain the required pieces.

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
if (-not (Test-Path (Join-Path $root "GAB_7546_OE_ShippingReview_Load.g2u"))) {
    $root = "c:\Users\bstevens\AI\Cursor\7546"
}
$scriptPath = Join-Path $root "GAB_7546_OE_ShippingReview_Load.g2u"
$templatePath = Join-Path $root "GAB_7546_DefaultEmail.txt"
$gasTemplate = "C:\Apps\Global\PLUGINS\GAB\GAS\GAB_7546_DefaultEmail.txt"
$fail = @()

function Need([string]$label, [bool]$ok) {
    if ($ok) { Write-Host "PASS  $label" }
    else { Write-Host "FAIL  $label"; $script:fail += $label }
}

$src = Get-Content -LiteralPath $scriptPath -Raw

Need "checkbox chkShipNotify exists" ($src -match "Gui\.frmShip\.chkShipNotify\.Create\(CheckBox\)")
Need "checkbox default caption or label" ($src -match "Send Shipment Notification")
Need "registry seq 4000 read" ($src -match 'ReadValue\([^)]*"7546",7546,4000,5')
Need "registry seq 4000 save" ($src -match 'AddValue\([^)]*"7546",7546,4000')
Need "CheckShipNotify called on open" ($src -match "CallSub\(CheckShipNotify\)")
Need "notify after S40" ($src -match "CallSub\(NotifyShipLoad\)")
Need "salesperson email lookup" ($src -match "V_SALESPERSONS")
Need "customer contact email used" ($src -match "CONTACT_EMAIL")
Need "7546 template file name" ($src -match "GAB_7546_DefaultEmail\.txt")
Need "6763 wildcards replaced" (
    ($src -match "%PACKINGLIST%") -and
    ($src -match "%CUSTOMERPO%") -and
    ($src -match "%CONTACTNAME%") -and
    ($src -match "%SHIPVIA%") -and
    ($src -match "%TRACKINGNUMBER%")
)
Need "QueueMessage used" ($src -match "F\.Global\.Messaging\.QueueMessage")
Need "no WirePoll wait added" (-not ($src -match "V_WIRELESS_HDR"))
$notify = ""
if ($src -match '(?s)Program\.Sub\.NotifyShipLoad\.Start.*?Program\.Sub\.NotifyShipLoad\.End') {
    $notify = $Matches[0]
}
Need "message lists packing list" ($notify -match 'Packing list \{0\}')
Need "message says customer email sent" ($notify -match 'Customer email: sent to \{0\}')
Need "message says customer email not sent" ($notify -match 'Customer email: not sent')
Need "message says salesperson sent" ($notify -match 'Salesperson: sent to \{0\}')
Need "message says salesperson not sent" ($notify -match 'Salesperson: not sent')
Need "old ASN processed wording removed" (-not ($notify -match 'ASN \{0\} processed for notification'))
$queue = ""
if ($src -match '(?s)Program\.Sub\.QueueShipNotifyEmail\.Start.*?Program\.Sub\.QueueShipNotifyEmail\.End') {
    $queue = $Matches[0]
}
Need "6763 packing list PDF saved" ($src -match 'F\.Global\.BI\.SaveReport\("000051"')
Need "6763 PDF file name" ($src -match 'Packing List_\{0\}\.PDF')
Need "6763 logo option lookup" ($src -match "V_OP_HEADER" -and $src -match "401046")
Need "packing list PDF folder prepared" ($src -match 'CUSTOM\\7546')
Need "QueueMessage gets packing list attachment" ($queue -match 'V\.Args\.Attachment')
Need "old no-PDF comment removed" (-not ($src -match 'No packing-list PDF'))
Need "workspace template exists" (Test-Path -LiteralPath $templatePath)
if (Test-Path -LiteralPath $templatePath) {
    $tpl = Get-Content -LiteralPath $templatePath -Raw
    Need "template has subject delimiter" ($tpl -match "\*!\*")
    Need "template has packing list wildcard" ($tpl -match "%PACKINGLIST%")
}
Need "GAS template deployed" (Test-Path -LiteralPath $gasTemplate)
$ship = ""
if ($src -match '(?s)Program\.Sub\.Click_Load_Ship\.Start.*?Program\.Sub\.Click_Load_Ship\.End') {
    $ship = $Matches[0]
}
Need "Ship Load restores form focus after notification PDF" (
    $ship -match '(?s)CallSub\(NotifyShipLoad\).*?Gui\.frmShip\.\.SetFocus.*?Gui\.frmShip\.\.AlwaysOnTop\(True\).*?Gui\.frmShip\.\.AlwaysOnTop\(False\).*?Msgbox\(V\.Global\.sShipNotifyMsg'
)

if ($fail.Count -gt 0) {
    Write-Host ""
    Write-Host ("FAILED " + $fail.Count + " check(s)")
    exit 1
}
Write-Host ""
Write-Host "ALL CHECKS PASSED"
exit 0

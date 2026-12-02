[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$SmtpHost,
    [Parameter(Mandatory)][System.Net.Mail.MailAddress]$From,
    [ValidateRange(1, 65535)][int]$Port = 587,
    [string]$UserName = ''
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../backend/src/KMS.Api/KMS.Api.csproj'
$settings = @{
    'Recovery:SmtpHost' = $SmtpHost
    'Recovery:Port' = [string]$Port
    'Recovery:From' = $From.Address
    'Recovery:User' = $UserName
    'Recovery:Password' = ''
}
try {
    if ($UserName) {
        $credential = Get-Credential -UserName $UserName -Message 'SMTP xidmətinin verdiyi parolu daxil edin.'
        if (-not $credential -or -not $credential.Password.Length) { throw 'SMTP parolu tələb olunur.' }
        $settings['Recovery:User'] = $credential.UserName
        $settings['Recovery:Password'] = $credential.GetNetworkCredential().Password
    }
    $settings | ConvertTo-Json -Compress | dotnet user-secrets set --project $project
    if ($LASTEXITCODE -ne 0) { throw 'SMTP parametrləri saxlanılmadı.' }
} finally {
    $settings.Clear()
}
Write-Output 'SMTP parametrləri yerli istifadəçi üçün saxlanıldı. Development API-ni yenidən başladın.'

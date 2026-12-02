$ErrorActionPreference = 'Stop'
$env:ConnectionStrings__Kms = "Server=(localdb)\MSSQLLocalDB;Database=KmsBrowser_$env:KMS_BROWSER_RUN;Integrated Security=true;TrustServerCertificate=true"
$env:Jwt__SigningKey = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
dotnet run --project ../backend/tests/KMS.BrowserFixture
if ($LASTEXITCODE -ne 0) {exit $LASTEXITCODE}
dotnet run --configuration Release --project ../backend/src/KMS.Api --no-launch-profile --urls https://localhost:7259
exit $LASTEXITCODE


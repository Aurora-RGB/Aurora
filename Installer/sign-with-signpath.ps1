param(
    [Parameter(Mandatory)]
    [string] $FilePath
)

$ErrorActionPreference = 'Stop'
$logPath = Join-Path $env:RUNNER_TEMP 'aurora-signing.log'
trap {
    Add-Content -LiteralPath $logPath -Value ($_ | Out-String)
    Write-Error -ErrorRecord $_ -ErrorAction Continue
    exit 1
}

$file = Get-Item -LiteralPath $FilePath
$installerName = "Aurora-setup-v$env:BUILD_NUMBER"
if ($file.Name -match '^uninst\.e(32|64)\.tmp$') {
    $artifactName = "$installerName-uninstaller.exe"
} elseif ($file.Name -eq "$installerName.exe") {
    $artifactName = $file.Name
} else {
    throw "Unexpected file from Inno Setup: $($file.Name)"
}

$staging = New-Item -ItemType Directory -Path (Join-Path $env:RUNNER_TEMP "aurora-sign-$([guid]::NewGuid())")
$artifactPath = Join-Path $staging.FullName $artifactName
Copy-Item -LiteralPath $file.FullName -Destination $artifactPath

# These are the inputs and output file normally supplied by the Actions runner.
$env:GITHUB_OUTPUT = Join-Path $staging.FullName 'upload-output'
New-Item -ItemType File -Path $env:GITHUB_OUTPUT | Out-Null
$env:INPUT_PATH = $artifactPath
$env:INPUT_ARCHIVE = 'false'
$env:INPUT_OVERWRITE = 'true'
${env:INPUT_INCLUDE-HIDDEN-FILES} = 'false'
${env:INPUT_IF-NO-FILES-FOUND} = 'error'

$uploadAction = Join-Path $env:GITHUB_WORKSPACE '.release-actions/upload-artifact/dist/upload/index.js'
& node $uploadAction 2>&1 | Tee-Object -FilePath $logPath -Append
if ($LASTEXITCODE -ne 0) {
    throw "Uploading $artifactName failed with exit code $LASTEXITCODE."
}

# @actions/core writes outputs in name<<delimiter form, including single-line IDs.
$uploadOutput = Get-Content -LiteralPath $env:GITHUB_OUTPUT -Raw
if ($uploadOutput -notmatch '(?m)^artifact-id<<(?<delimiter>[^\r\n]+)\r?\n(?<id>[0-9]+)\r?\n\k<delimiter>\r?$') {
    throw "GitHub did not return an artifact ID for $artifactName."
}

${env:INPUT_GITHUB-ARTIFACT-ID} = $Matches['id']
${env:INPUT_API-TOKEN} = $env:SIGNPATH_API_TOKEN
${env:INPUT_GITHUB-TOKEN} = $env:SIGNPATH_GITHUB_TOKEN
${env:INPUT_ORGANIZATION-ID} = $env:SIGNPATH_ORG_ID
${env:INPUT_PROJECT-SLUG} = $env:SIGNPATH_PROJ_SLUG
${env:INPUT_SIGNING-POLICY-SLUG} = $env:SIGNPATH_POLICY_SLUG
${env:INPUT_ARTIFACT-CONFIGURATION-SLUG} = 'installer_sign'
${env:INPUT_CONNECTOR-URL} = 'https://githubactions.connectors.signpath.io'
${env:INPUT_WAIT-FOR-COMPLETION} = 'true'
${env:INPUT_WAIT-FOR-COMPLETION-TIMEOUT-IN-SECONDS} = '600'
${env:INPUT_SERVICE-UNAVAILABLE-TIMEOUT-IN-SECONDS} = '600'
${env:INPUT_DOWNLOAD-SIGNED-ARTIFACT-TIMEOUT-IN-SECONDS} = '300'
${env:INPUT_SKIP-DECOMPRESS} = 'true'
$signedDir = Join-Path $staging.FullName 'signed'
${env:INPUT_OUTPUT-ARTIFACT-DIRECTORY} = $signedDir

$signPathAction = Join-Path $env:GITHUB_WORKSPACE '.release-actions/signpath/index.js'
& node $signPathAction 2>&1 | Tee-Object -FilePath $logPath -Append
if ($LASTEXITCODE -ne 0) {
    throw "SignPath signing for $artifactName failed with exit code $LASTEXITCODE."
}

$signedFile = Join-Path $signedDir $artifactName
$signature = Get-AuthenticodeSignature -LiteralPath $signedFile
if ($signature.Status -ne 'Valid') {
    throw "Authenticode verification failed for ${artifactName}: $($signature.StatusMessage)"
}

Copy-Item -LiteralPath $signedFile -Destination $file.FullName -Force

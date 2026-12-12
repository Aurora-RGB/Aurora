param (
    [Parameter(Mandatory = $true)]
    [string]$TargetPath,

    [Parameter(Mandatory = $true)]
    [string[]]$LnkFiles
)

Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy Unrestricted

# Create a Shell object
$shell = New-Object -ComObject WScript.Shell

foreach ($lnkFile in $LnkFiles) {

    # Check if the file exists
    if (Test-Path $lnkFile) {
        # Get the shortcut object
        $shortcut = $shell.CreateShortcut($lnkFile)

        # Change the target path
        $shortcut.TargetPath = $TargetPath

        # Save the changes
        $shortcut.Save()

        Write-Output "Changed target for $($lnkFile) to $TargetPath"
    } else {
        Write-Output "File $($lnkFile) does not exist."
    }
}

Write-Output "All .lnk files have been updated to target $TargetPath"

<#
Creates the key that signs Daylight.apk (developer tool, run it once).

Android only installs an update if it is signed with the same key as the installed app.
So keep a copy of the whole folder somewhere safe, and never put it into the repository.

Run:  pwsh tools/create_signing_key.ps1
#>
param(
	[string]$Folder = (Join-Path $HOME '.daylight-signing'),
	[securestring]$Password
)

$ErrorActionPreference = 'Stop'
$keystore = Join-Path $Folder 'daylight.keystore'
$passwordFile = Join-Path $Folder 'password.txt'

if ((Test-Path $keystore) -or (Test-Path $passwordFile)) {
	throw "There is already a key in $Folder. Replacing it would make updates impossible, so nothing was changed."
}

$keytool = @($env:JAVA_HOME; (Get-ChildItem "$env:ProgramFiles/Android/openjdk" -Directory -ErrorAction Ignore).FullName) |
	Where-Object { $_ } |
	ForEach-Object { Join-Path $_ 'bin/keytool.exe' } |
	Where-Object { Test-Path $_ } |
	Select-Object -First 1
if (-not $keytool) {
	throw 'keytool is missing. It comes with the Java that the Android tools need.'
}

function ConvertTo-Text([securestring]$Secret) {
	[Net.NetworkCredential]::new('', $Secret).Password
}

if ($Password) {
	$text = ConvertTo-Text $Password
}
else {
	$text = ConvertTo-Text (Read-Host 'New password for the key' -AsSecureString)
	if ($text -cne (ConvertTo-Text (Read-Host 'Same password again' -AsSecureString))) {
		throw 'The passwords are different. Nothing was created.'
	}
}
if ($text -cnotmatch '^[!-~]{8,}$') {
	throw 'Use at least 8 letters, digits or symbols, without spaces or umlauts. Nothing was created.'
}

New-Item -ItemType Directory -Force $Folder | Out-Null
try {
	# The signing tool reads one line for the store and one for the key inside it. Both are the same.
	[IO.File]::WriteAllText($passwordFile, "$text`n$text`n")
	& $keytool '-J-Duser.language=en' '-J-Duser.country=US' -genkeypair -keystore $keystore -storetype PKCS12 -alias daylight -keyalg RSA -keysize 4096 `
		-validity 10950 -dname 'CN=Daylight' '-storepass:file' $passwordFile
	if ($LASTEXITCODE -ne 0 -or -not (Test-Path $keystore)) {
		throw 'keytool could not create the key.'
	}
}
catch {
	Remove-Item $keystore, $passwordFile -ErrorAction Ignore
	throw
}

Write-Host "Done. The Release build now signs Daylight.apk with the key in $Folder"
Write-Host 'Back up that folder now: without it, nobody can update the app.'

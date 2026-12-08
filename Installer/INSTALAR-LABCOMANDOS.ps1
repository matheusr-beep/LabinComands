# LabComandos - pre-instalador do Cliente (.NET Framework 4.8).
# Compativel com Windows PowerShell 2.0 / Windows 7 SP1.
# Deve ser executado somente a partir do kit exportado pelo Master.
$ErrorActionPreference = 'Stop'
$DownloadUrl = 'https://go.microsoft.com/fwlink/?linkid=2088631'
$DownloadName = 'NDP48-x86-x64-AllOS-ENU.exe'
$MinimumRelease = 528040

function Check-Net48 {
    try {
        $reg = [Microsoft.Win32.Registry]::LocalMachine.OpenSubKey('SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full')
        if ($null -eq $reg) { return $false }
        try {
            $release = $reg.GetValue('Release', 0)
            return ([int]$release -ge $MinimumRelease)
        } finally { $reg.Close() }
    } catch { return $false }
}

function Check-Admin {
    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = New-Object System.Security.Principal.WindowsPrincipal -ArgumentList $identity
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Check-MicrosoftSignature([string] $file) {
    $result = Get-AuthenticodeSignature -FilePath $file
    if ($result.Status -ne 'Valid' -or $null -eq $result.SignerCertificate -or
        $result.SignerCertificate.Subject -notmatch 'Microsoft Corporation') {
        throw ('Assinatura digital Microsoft invalida ou nao confiavel: ' + $result.Status + '. ' +
            'No Windows 7, instale primeiro as atualizacoes SHA-2 (KB4474419 e KB4490628).')
    }
}

function Check-Platform {
    $version = [Environment]::OSVersion.Version
    if ($version.Major -lt 6 -or ($version.Major -eq 6 -and $version.Minor -lt 1)) {
        throw 'O instalador requer Windows 7 SP1 ou um Windows mais recente.'
    }
    if ($version.Major -eq 6 -and $version.Minor -eq 1) {
        $os = Get-WmiObject Win32_OperatingSystem
        if ([int]$os.ServicePackMajorVersion -lt 1) {
            throw 'Este PC usa Windows 7 sem SP1. Instale o Service Pack 1 antes do .NET Framework 4.8.'
        }
    }
}

try {
    $here = Split-Path -Parent $MyInvocation.MyCommand.Path
    $client = Join-Path $here 'LabComandosCliente.exe'
    $publicKey = Join-Path $here 'update-public.xml'
    $clientKey = Join-Path $here 'client.labkey'

    if (-not (Test-Path -LiteralPath $client) -or
        -not (Test-Path -LiteralPath $publicKey) -or
        -not (Test-Path -LiteralPath $clientKey)) {
        throw 'Kit incompleto: mantenha LabComandosCliente.exe, update-public.xml e client.labkey na mesma pasta.'
    }

    if (-not (Check-Admin)) {
        Write-Host 'Esta instalacao precisa de permissao de administrador.'
        $psPath = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
        $arguments = '-NoLogo -NoProfile -ExecutionPolicy Bypass -File "' + $MyInvocation.MyCommand.Path + '"'
        $process = Start-Process -FilePath $psPath -Verb RunAs -ArgumentList $arguments -Wait -PassThru
        exit $process.ExitCode
    }

    Check-Platform
    Write-Host 'LabComandos - verificador de requisitos (.NET Framework 4.8)'
    Write-Host ''

    if (-not (Check-Net48)) {
        Write-Host '.NET Framework 4.8 nao encontrado neste PC.'
        Write-Host 'Sera instalado o runtime original da Microsoft, com verificacao da assinatura digital.'
        $answer = Read-Host 'Deseja continuar? [S/N]'
        if ($answer -notmatch '^[Ss]$') {
            Write-Host 'Operacao cancelada pelo usuario.'
            exit 2
        }
        $localOffline = Join-Path $here $DownloadName
        if (Test-Path -LiteralPath $localOffline) {
            $installer = $localOffline
            Write-Host 'Pacote offline encontrado no kit.'
        }
        else {
            $folder = Join-Path $env:TEMP 'LabComandosPrerequisitos'
            if (-not (Test-Path -LiteralPath $folder)) { New-Item -ItemType Directory -Path $folder | Out-Null }
            $installer = Join-Path $folder $DownloadName
            if (-not (Test-Path -LiteralPath $installer)) {
                Write-Host 'Baixando .NET Framework 4.8 dos servidores Microsoft...'
                try {
                    # TLS 1.2 para servidores modernos. Em Windows 7 sem atualizacoes
                    # TLS/SHA-2, o download pode falhar; o instalador offline e a alternativa.
                    [System.Net.ServicePointManager]::SecurityProtocol = [System.Net.SecurityProtocolType]3072
                    $wc = New-Object System.Net.WebClient
                    try { $wc.DownloadFile($DownloadUrl, $installer) }
                    finally { $wc.Dispose() }
                }
                catch {
                    if (Test-Path -LiteralPath $installer) { Remove-Item -LiteralPath $installer -Force -ErrorAction SilentlyContinue }
                    throw ('Download automatico indisponivel neste Windows. Baixe o pacote offline no site da Microsoft ' +
                        '(https://dotnet.microsoft.com/pt-br/download/dotnet-framework/net48), copie ' +
                        $DownloadName + ' para a pasta deste kit e execute o instalador novamente. Detalhes: ' + $_.Exception.Message)
                }
            }
        }

        Check-MicrosoftSignature $installer
        Write-Host 'Assinatura Microsoft validada. Instalando o .NET Framework 4.8...'
        $netProcess = Start-Process -FilePath $installer -ArgumentList '/passive /norestart' -PassThru -Wait
        $code = $netProcess.ExitCode
        if ($code -eq 3010 -or $code -eq 1641) {
            Write-Host 'O .NET Framework foi instalado, mas o Windows precisa reiniciar.'
            Write-Host 'Reinicie o PC e execute este mesmo INSTALAR-LABCOMANDOS.cmd para continuar.'
            exit 3010
        }
        if ($code -ne 0) {
            throw ('O instalador da Microsoft terminou com codigo ' + $code +
                '. Consulte os logs do .NET e verifique as atualizacoes necessarias do Windows 7.')
        }
        if (-not (Check-Net48)) {
            throw 'O instalador concluiu, mas o .NET Framework 4.8 nao foi detectado. Reinicie o PC e tente novamente.'
        }
        Write-Host '.NET Framework 4.8 instalado e confirmado.'
    }
    else { Write-Host '.NET Framework 4.8 ou superior ja esta instalado. Pulando download.' }

    Write-Host ''
    Write-Host 'Abrindo a instalacao do LabComandos Cliente...'
    $clientProcess = Start-Process -FilePath $client -PassThru -Wait
    if ($clientProcess.ExitCode -ne 0) {
        throw ('A instalacao do Cliente terminou com codigo ' + $clientProcess.ExitCode + '.')
    }
    Write-Host 'Instalador do LabComandos finalizado.'
    exit 0
}
catch {
    Write-Host ''
    Write-Host ('ERRO: ' + $_.Exception.Message) -ForegroundColor Red
    exit 1
}

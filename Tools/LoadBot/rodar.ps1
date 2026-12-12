# Sobe um servidor, roda um cenário de carga e derruba o servidor.
# Os bancos test_loadherc/test_loadrath e a configuração estão descritos em docs/migration/relatorio-carga.md.
# Uso: .\rodar.ps1 -Servidor hercules|rathena -Cenario crowd|spread|skill -Degraus 100,250 -MySqlCnf <arquivo> -Saida <pasta>
param(
    [Parameter(Mandatory)][ValidateSet('hercules', 'rathena')][string]$Servidor,
    [Parameter(Mandatory)][ValidateSet('crowd', 'spread', 'skill')][string]$Cenario,
    [string]$Degraus = '100,250,500,750,1000,1500,2000,2500,3000,3500,3900',
    [Parameter(Mandatory)][string]$MySqlCnf,
    [Parameter(Mandatory)][string]$Saida
)

$raiz = Resolve-Path "$PSScriptRoot\..\.."
if ($Servidor -eq 'hercules') {
    $pasta = "$raiz\Hercules-2026.09"; $banco = 'test_loadherc'
    $exes = 'build-release\src\login\login-server.exe', 'build-release\src\char\char-server.exe', 'build-release\src\map\map-server.exe'
    $env:PATH = "$pasta\build-release\runtime-lib;$env:PATH"
} else {
    $pasta = "$raiz\rathena-master"; $banco = 'test_loadrath'
    $exes = 'login-server.exe', 'char-server.exe', 'map-server.exe'
}

if (Get-Process login-server, char-server, map-server -ErrorAction SilentlyContinue) { throw 'Já há um servidor rodando; pare-o antes.' }

# Recria as contas e personagens (o servidor grava a posição ao desconectar).
$bot = "$PSScriptRoot\bin\Release\net10.0\LoadBot.dll"
New-Item -ItemType Directory -Force $Saida | Out-Null
dotnet $bot sql $Cenario 3900 | Set-Content "$Saida\$Cenario.sql" -Encoding ascii
cmd /c "mysql --defaults-extra-file=`"$MySqlCnf`" $banco < `"$Saida\$Cenario.sql`""
if (-not $?) { throw 'Falha ao carregar o SQL.' }

$processos = @()
try {
    foreach ($exe in $exes) {
        $nome = [IO.Path]::GetFileNameWithoutExtension($exe)
        $processos += Start-Process "$pasta\$exe" -WorkingDirectory $pasta -WindowStyle Hidden -PassThru `
            -RedirectStandardOutput "$Saida\$Servidor-$Cenario-$nome.log" -RedirectStandardError "$Saida\$Servidor-$Cenario-$nome.err"
    }
    $limite = (Get-Date).AddMinutes(3)
    while (-not (Get-NetTCPConnection -State Listen -LocalPort 5121 -ErrorAction SilentlyContinue)) {
        if ((Get-Date) -gt $limite -or $processos[2].HasExited) { throw 'O map-server não subiu; veja os logs.' }
        Start-Sleep -Seconds 2
    }
    Start-Sleep -Seconds 15 # o map-server ainda se registra no char-server
    dotnet $bot run $Cenario $Degraus
}
finally {
    $processos | Where-Object { -not $_.HasExited } | Stop-Process -Force
    Start-Sleep -Seconds 3
}

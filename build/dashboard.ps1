# Launch the dashboard on the local machine. The CLI prints a private sign-in link.
$ErrorActionPreference = 'Stop'
$version = '13.6.5'
$tools = Join-Path $PSScriptRoot "../obj/aspire-$version"
$aspire = Join-Path $tools 'aspire'
$previous = $env:ASPIRE_CLI_TELEMETRY_OPTOUT
try {
    $env:ASPIRE_CLI_TELEMETRY_OPTOUT = '1'
    if (!(Test-Path $aspire) -and !(Test-Path "$aspire.cmd") -and !(Test-Path "$aspire.exe")) {
        dotnet tool install Aspire.Cli --tool-path $tools --version $version
        if ($LASTEXITCODE) { throw 'Aspire CLI installation failed.' }
    }
    $options = @('dashboard', 'run', '--non-interactive', '--nologo', '--persistence', 'None',
        '--frontend-url', 'http://127.0.0.1:18888',
        '--otlp-grpc-url', 'http://127.0.0.1:4317',
        '--otlp-http-url', 'http://127.0.0.1:4318')
    & $aspire @options
    if ($LASTEXITCODE) { throw 'Aspire dashboard exited with an error.' }
}
finally {
    $env:ASPIRE_CLI_TELEMETRY_OPTOUT = $previous
}

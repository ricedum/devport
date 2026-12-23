# devport

Your dev server says the port is in use. Run `devport` with the port number to see which Windows process is listening or whether the port falls inside an active exclusion range.

```text
> devport.exe 60588
TCP 60588 | CONFLICT FOUND
  Listening   127.0.0.1:60588 (pwsh, PID 22592)
  Next        If you own the listening app, stop it normally or configure your app to use another port.
```

## Run it

**[Download devport for Windows (.zip)](https://github.com/ricedum/devport/releases/latest/download/devport-v0.1.0-windows.zip)**

Extract `devport-v0.1.0-windows.zip`, open PowerShell in the extracted folder, and run:

```powershell
.\devport.exe 3000
```

The executable uses the .NET Framework included with Windows 10 and 11. Run it in the same Windows environment as your server. The checks cover IPv4 and IPv6 listeners and active TCP exclusion ranges on the Windows host. A listener on a specific address matters when that address overlaps the one your app wants to bind. A port can change hands between the check and the next bind attempt.

| Exit code | Result |
| --- | --- |
| `0` | All checks completed with no conflict found, or help or version was requested. |
| `1` | A listener or exclusion matched, possibly with another check unavailable. |
| `2` | The check was incomplete or the port argument was invalid. |

## Build from source

```powershell
.\build.cmd
.\dist\devport.exe 3000
```

`build.cmd test` also runs the exclusion parser tests. To try a real port conflict from the repo root, start a temporary loopback listener in PowerShell:

```powershell
$server = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
try {
    $server.Start()
    .\dist\devport.exe $server.LocalEndpoint.Port
} finally {
    $server.Stop()
}
```

## License

[MIT](LICENSE)

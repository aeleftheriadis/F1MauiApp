using BenchmarkDotNet.Running;

// `dotnet run -c Release --filter *` runs everything; `--list flat` shows the set.
// No DisableOptimizationsValidator on purpose: measuring a Debug build is a wrong number, and BDN refuses it for us.
// CI runs a short job and uploads the artifacts rather than failing on wall-clock: see docs/deploy/ci.md.
BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);

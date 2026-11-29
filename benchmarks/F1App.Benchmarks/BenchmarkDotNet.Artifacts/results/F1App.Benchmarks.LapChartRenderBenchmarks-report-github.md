```

BenchmarkDotNet v0.16.0-preview.1, Windows 11 (10.0.26300.10075)
Intel Core i5-10500 CPU 3.10GHz, 1 CPU, 12 logical and 6 physical cores
Memory: 15,85 GB Total, 4,18 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method              | Mean     | Error     | StdDev    | Allocated |
|-------------------- |---------:|----------:|----------:|----------:|
| TwentyCarsSixtyLaps | 2.360 ms | 0.4274 ms | 0.0234 ms |   9.05 KB |
| WithText            | 2.392 ms | 0.3698 ms | 0.0203 ms |   9.05 KB |
